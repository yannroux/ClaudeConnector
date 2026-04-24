namespace ClaudeConnector.McpGateway.Application.Sessions.EstablishSession;

public sealed record EstablishSessionRequest(
    string BearerToken,
    string? ClientId,
    string? Origin,
    string CorrelationId);
