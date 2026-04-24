using System.Globalization;
using System.Security.Claims;
using ClaudeConnector.McpGateway.Domain.Errors;

namespace ClaudeConnector.McpGateway.Domain.Security;

public sealed record CanonicalAccessToken(
    string Issuer,
    string Audience,
    DateTimeOffset IssuedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    string CompanyId,
    string UserId,
    string Subject,
    IReadOnlyCollection<string> Scopes,
    IReadOnlyCollection<string> Roles,
    string Jti,
    string AuthSource)
{
    public static bool TryCreate(
        IEnumerable<Claim> claims,
        DateTimeOffset now,
        out CanonicalAccessToken? token,
        out GatewayErrorCode errorCode)
    {
        Dictionary<string, List<string>> lookup = claims
            .GroupBy(static claim => claim.Type, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                static group => group.Key,
                static group => group.Select(static claim => claim.Value).ToList(),
                StringComparer.OrdinalIgnoreCase);

        token = null;
        errorCode = GatewayErrorCode.AuthenticationFailed;

        string? companyId = GetSingleValue(lookup, "companyId");
        string? userId = GetSingleValue(lookup, "userId");
        string? issuer = GetSingleValue(lookup, ClaimTypes.Uri) ?? GetSingleValue(lookup, "iss");
        string? audience = GetSingleValue(lookup, "aud");
        string? subject = GetSingleValue(lookup, ClaimTypes.NameIdentifier) ?? GetSingleValue(lookup, "sub");
        string? jti = GetSingleValue(lookup, "jti");
        string? exp = GetSingleValue(lookup, "exp");
        string? iat = GetSingleValue(lookup, "iat");

        if (string.IsNullOrWhiteSpace(companyId) || string.IsNullOrWhiteSpace(userId))
        {
            errorCode = GatewayErrorCode.TenantContextInvalid;
            return false;
        }

        if (string.IsNullOrWhiteSpace(issuer)
            || string.IsNullOrWhiteSpace(audience)
            || string.IsNullOrWhiteSpace(subject)
            || string.IsNullOrWhiteSpace(jti)
            || string.IsNullOrWhiteSpace(exp)
            || string.IsNullOrWhiteSpace(iat))
        {
            return false;
        }

        if (!long.TryParse(exp, NumberStyles.Integer, CultureInfo.InvariantCulture, out long expUnix)
            || !long.TryParse(iat, NumberStyles.Integer, CultureInfo.InvariantCulture, out long iatUnix))
        {
            return false;
        }

        DateTimeOffset expiresAtUtc = DateTimeOffset.FromUnixTimeSeconds(expUnix);
        if (expiresAtUtc <= now)
        {
            return false;
        }

        DateTimeOffset issuedAtUtc = DateTimeOffset.FromUnixTimeSeconds(iatUnix);
        string authSource = GetSingleValue(lookup, "authSource") ?? "SaaSManaged";
        string[] scopes = GetValues(lookup, "scope", "scp")
            .SelectMany(static value => value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        string[] roles = GetValues(lookup, ClaimTypes.Role, "roles", "role")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        token = new CanonicalAccessToken(
            issuer,
            audience,
            issuedAtUtc,
            expiresAtUtc,
            companyId,
            userId,
            subject,
            scopes,
            roles,
            jti,
            authSource);

        return true;
    }

    private static string? GetSingleValue(IReadOnlyDictionary<string, List<string>> lookup, params string[] keys)
        => GetValues(lookup, keys).FirstOrDefault(static value => !string.IsNullOrWhiteSpace(value));

    private static IEnumerable<string> GetValues(IReadOnlyDictionary<string, List<string>> lookup, params string[] keys)
        => keys.Where(lookup.ContainsKey).SelectMany(key => lookup[key]);
}
