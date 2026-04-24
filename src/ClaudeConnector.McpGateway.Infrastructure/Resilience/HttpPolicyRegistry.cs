using Polly;
using Polly.Extensions.Http;

namespace ClaudeConnector.McpGateway.Infrastructure.Resilience;

public static class HttpPolicyRegistry
{
    public static IAsyncPolicy<HttpResponseMessage> CreateStandardPolicy() =>
        HttpPolicyExtensions
            .HandleTransientHttpError()
            .WaitAndRetryAsync(2, static retryAttempt => TimeSpan.FromMilliseconds(100 * retryAttempt));
}
