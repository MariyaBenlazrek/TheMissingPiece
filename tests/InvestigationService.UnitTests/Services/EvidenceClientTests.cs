using System.Net;
using InvestigationService.Api.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Xunit;

namespace InvestigationService.UnitTests.Services;

public class EvidenceClientTests
{
    private const string TestKey = "unit-test-signing-key-0123456789-abcdefghij";

    private static IConfiguration Config() => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "https://unit-test-issuer",
            ["Jwt:Audience"] = "unit-test-audience",
            ["Jwt:SigningKey"] = TestKey
        })
        .Build();

    private static (EvidenceClient Client, CapturingLogger Logger, HttpClient Http) Create(HttpMessageHandler handler)
    {
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://evidence.test/api/") };
        var logger = new CapturingLogger();
        return (new EvidenceClient(http, Config(), logger), logger, http);
    }

    [Fact]
    public async Task Success_ReturnsDiscoveredEvidence()
    {
        var investigationId = Guid.NewGuid();
        var evidenceId = Guid.NewGuid();
        var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                $"[{{\"discoveryId\":\"{Guid.NewGuid()}\",\"investigationId\":\"{investigationId}\",\"evidenceId\":\"{evidenceId}\",\"discoveredAt\":\"2026-01-01T00:00:00+00:00\"}}]")
        });
        var (client, logger, _) = Create(handler);

        var result = await client.GetEvidenceForInvestigationAsync(investigationId);

        Assert.Single(result);
        Assert.Equal(evidenceId, result[0].EvidenceId);
        Assert.Empty(logger.Warnings);
        Assert.Equal("Bearer", handler.LastRequest!.Headers.Authorization!.Scheme);
        Assert.Contains($"discoveries/investigation/{investigationId}", handler.LastRequest.RequestUri!.ToString());
    }

    [Fact]
    public async Task NonSuccessStatus_ReturnsEmptyListAndLogsWarning()
    {
        var (client, logger, _) = Create(new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)));

        var result = await client.GetEvidenceForInvestigationAsync(Guid.NewGuid());

        Assert.Empty(result);
        Assert.Single(logger.Warnings);
    }

    [Fact]
    public async Task NetworkFailure_ReturnsEmptyListAndLogsWarning()
    {
        var (client, logger, _) = Create(new FakeHandler(_ => throw new HttpRequestException("connection refused")));

        var result = await client.GetEvidenceForInvestigationAsync(Guid.NewGuid());

        Assert.Empty(result);
        Assert.Single(logger.Warnings);
    }

    [Fact]
    public async Task Timeout_ReturnsEmptyListAndLogsWarning()
    {
        var (client, logger, _) = Create(new FakeHandler(_ => throw new TaskCanceledException("timed out")));

        var result = await client.GetEvidenceForInvestigationAsync(Guid.NewGuid());

        Assert.Empty(result);
        Assert.Single(logger.Warnings);
    }

    [Fact]
    public void Constructor_SetsTenSecondTimeout()
    {
        var (_, _, http) = Create(new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));

        Assert.Equal(TimeSpan.FromSeconds(10), http.Timeout);
    }

    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(respond(request));
        }
    }

    private sealed class CapturingLogger : ILogger<EvidenceClient>
    {
        public List<string> Warnings { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Warning)
                Warnings.Add(formatter(state, exception));
        }
    }
}
