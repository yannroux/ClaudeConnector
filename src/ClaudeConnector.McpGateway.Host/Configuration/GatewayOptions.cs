namespace ClaudeConnector.McpGateway.Host.Configuration;

public sealed class GatewayOptions
{
    public const string SectionName = "Gateway";

    public List<string> AllowedOrigins { get; set; } = [];

    public int RequestTimeoutSeconds { get; set; } = 30;

    public bool EnableDistributedThrottling { get; set; }

    public int DefaultConcurrencyLimit { get; set; } = 4;
}
