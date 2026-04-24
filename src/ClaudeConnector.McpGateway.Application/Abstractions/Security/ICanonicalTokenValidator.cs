using ClaudeConnector.McpGateway.Domain.Errors;
using ClaudeConnector.McpGateway.Domain.Security;

namespace ClaudeConnector.McpGateway.Application.Abstractions.Security;

public interface ICanonicalTokenValidator
{
    Task<TokenValidationResult> ValidateAsync(string bearerToken, CancellationToken cancellationToken);
}

public sealed record TokenValidationResult(
    bool Succeeded,
    CanonicalAccessToken? Token,
    GatewayErrorCode? ErrorCode,
    string Message)
{
    public static TokenValidationResult Success(CanonicalAccessToken token) => new(true, token, null, "Token validated.");

    public static TokenValidationResult Failure(GatewayErrorCode errorCode, string message) =>
        new(false, null, errorCode, message);
}
