using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ClaudeConnector.McpGateway.Application.Abstractions.Security;
using ClaudeConnector.McpGateway.Domain.Errors;
using ClaudeConnector.McpGateway.Domain.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace ClaudeConnector.McpGateway.Infrastructure.Authentication;

public sealed class JwtCanonicalTokenValidator : ICanonicalTokenValidator
{
    private static readonly JwtSecurityTokenHandler Handler = new();

    private readonly TokenValidationParameters _validationParameters;
    private readonly TimeProvider _timeProvider;

    public JwtCanonicalTokenValidator(IConfiguration configuration, TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;

        string issuer = configuration["Authentication:Issuer"] ?? string.Empty;
        string audience = configuration["Authentication:Audience"] ?? string.Empty;
        string signingKey = configuration["Authentication:SigningKey"] ?? string.Empty;
        int clockSkewSeconds = configuration.GetValue<int?>("Authentication:ClockSkewSeconds") ?? 60;

        if (string.IsNullOrWhiteSpace(signingKey) || Encoding.UTF8.GetByteCount(signingKey) < 32)
        {
            throw new InvalidOperationException(
                "Authentication:SigningKey must be configured and at least 32 bytes for HS256.");
        }

        if (string.IsNullOrWhiteSpace(issuer))
        {
            throw new InvalidOperationException("Authentication:Issuer must be configured.");
        }

        if (string.IsNullOrWhiteSpace(audience))
        {
            throw new InvalidOperationException("Authentication:Audience must be configured.");
        }

        _validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(clockSkewSeconds),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
        };
    }

    public Task<ClaudeConnector.McpGateway.Application.Abstractions.Security.TokenValidationResult> ValidateAsync(string bearerToken, CancellationToken cancellationToken)
    {
        string tokenValue = bearerToken.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? bearerToken["Bearer ".Length..].Trim()
            : bearerToken.Trim();

        if (string.IsNullOrWhiteSpace(tokenValue))
        {
            return Task.FromResult(ClaudeConnector.McpGateway.Application.Abstractions.Security.TokenValidationResult.Failure(
                GatewayErrorCode.AuthenticationFailed, "Authentication failed. Reauthenticate and retry."));
        }

        try
        {
            ClaimsPrincipal principal = Handler.ValidateToken(tokenValue, _validationParameters, out SecurityToken validatedToken);

            if (validatedToken is not JwtSecurityToken jwtToken)
            {
                return Task.FromResult(ClaudeConnector.McpGateway.Application.Abstractions.Security.TokenValidationResult.Failure(
                    GatewayErrorCode.AuthenticationFailed, "Token validation failed."));
            }

            List<Claim> canonicalClaims = principal.Claims.ToList();

            AddIfMissing(canonicalClaims, "iss", jwtToken.Issuer);
            AddIfMissing(canonicalClaims, "aud", jwtToken.Audiences.FirstOrDefault());
            AddIfMissing(canonicalClaims, "sub", jwtToken.Subject);
            AddIfMissing(canonicalClaims, "iat", new DateTimeOffset(jwtToken.ValidFrom).ToUnixTimeSeconds().ToString());
            AddIfMissing(canonicalClaims, "exp", new DateTimeOffset(jwtToken.ValidTo).ToUnixTimeSeconds().ToString());

            bool success = CanonicalAccessToken.TryCreate(
                canonicalClaims,
                _timeProvider.GetUtcNow(),
                out CanonicalAccessToken? accessToken,
                out GatewayErrorCode errorCode);

            return Task.FromResult(success && accessToken is not null
                ? ClaudeConnector.McpGateway.Application.Abstractions.Security.TokenValidationResult.Success(accessToken)
                : ClaudeConnector.McpGateway.Application.Abstractions.Security.TokenValidationResult.Failure(errorCode, "Canonical token claims are invalid."));
        }
        catch (SecurityTokenException)
        {
            return Task.FromResult(ClaudeConnector.McpGateway.Application.Abstractions.Security.TokenValidationResult.Failure(
                GatewayErrorCode.AuthenticationFailed, "Token validation failed."));
        }
        catch (ArgumentException)
        {
            // Configuration is validated at startup, so ArgumentException here
            // indicates a malformed token (e.g. not valid Base64/JWT structure).
            return Task.FromResult(ClaudeConnector.McpGateway.Application.Abstractions.Security.TokenValidationResult.Failure(
                GatewayErrorCode.AuthenticationFailed, "Token validation failed."));
        }
    }

    private static void AddIfMissing(List<Claim> claims, string type, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value)
            && !claims.Any(claim => string.Equals(claim.Type, type, StringComparison.OrdinalIgnoreCase)))
        {
            claims.Add(new Claim(type, value));
        }
    }
}
