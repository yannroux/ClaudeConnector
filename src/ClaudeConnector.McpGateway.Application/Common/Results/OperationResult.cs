using ClaudeConnector.McpGateway.Domain.Errors;

namespace ClaudeConnector.McpGateway.Application.Common.Results;

public sealed record OperationResult<T>(
    bool Succeeded,
    T? Value,
    GatewayErrorCode? ErrorCode,
    string Message,
    int StatusCode)
{
    public static OperationResult<T> Success(T value, string message = "OK", int statusCode = 200) =>
        new(true, value, null, message, statusCode);

    public static OperationResult<T> Failure(GatewayErrorCode errorCode, string message, int statusCode) =>
        new(false, default, errorCode, message, statusCode);
}
