namespace ClaudeConnector.McpGateway.Host.Configuration;

public sealed class AuthenticationOptions
{
    public const string SectionName = "Authentication";

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public string SigningKey { get; set; } = string.Empty;

    public int ClockSkewSeconds { get; set; } = 60;
}
