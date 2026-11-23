using InvestigationService.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text;
using Xunit;

namespace InvestigationService.IntegrationTests;

/// <summary>
/// Contract tests for <see cref="EvidenceClient"/>: request shape sent to
/// EvidenceService, fallback behavior on dependency failure, and log redaction.
/// Closes M4-08 (contract) and M4-12 (redaction).
/// </summary>
public sealed class EvidenceClientContractTests
{
    private const string DownstreamBase = "http://evidence-internal:5004/";
    private const string CallerToken = "eyJ.caller.token.value";
    private static readonly Guid InvestigationId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    // ---------------- fake handlers ----------------

    private sealed class CapturingHandler : HttpMessageHandler
    {
        public string? Method { get; private set; }
        public string? Path { get; private set; }
        public string? Authorization { get; private set; }
        public string? Host { get; private set; }
        public Func<HttpResponseMessage> Respond { get; set; } = () => Json("[]");

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Method = request.Method.Method;
            Path = request.RequestUri?.PathAndQuery;
            Host = request.RequestUri?.GetLeftPart(UriPartial.Authority);
            Authorization = request.Headers.Authorization?.ToString();
            return Task.FromResult(Respond());
        }
    }

    private sealed class DelayingHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("unreachable");
        }
    }

    private sealed class CapturingLogger : ILogger<EvidenceClient>
    {
        public List<(LogLevel Level, string Message, string? Exception)> Entries { get; } = new();
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
            => Entries.Add((logLevel, formatter(state, exception), exception?.Message));

        public string Flatten() =>
            string.Join("\n", Entries.Select(e => $"{e.Level}|{e.Message}|{e.Exception}"));
    }

    private static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static EvidenceClient Build(HttpMessageHandler handler, CapturingLogger? logger = null,
        string? callerToken = CallerToken)
    {
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri(DownstreamBase) };
        var ctx = new DefaultHttpContext();
        if (!string.IsNullOrEmpty(callerToken))
            ctx.Request.Headers.Authorization = $"Bearer {callerToken}";
        var accessor = new HttpContextAccessor { HttpContext = ctx };
        return new EvidenceClient(httpClient, accessor, logger ?? new CapturingLogger());
    }

    // ============================================================
    // M4-08: request contract
    // ============================================================

    [Fact]
    public async Task Sends_GET_to_discoveries_endpoint_with_forwarded_bearer()
    {
        var handler = new CapturingHandler();
        var client = Build(handler);

        await client.GetEvidenceForInvestigationAsync(InvestigationId);

        Assert.Equal("GET", handler.Method);
        Assert.Equal($"/discoveries/investigation/{InvestigationId}", handler.Path);
        Assert.Equal($"Bearer {CallerToken}", handler.Authorization);
        Assert.Equal(DownstreamBase.TrimEnd('/'), handler.Host);
    }

    [Fact]
    public async Task Omits_authorization_when_caller_has_none()
    {
        var handler = new CapturingHandler();
        var client = Build(handler, callerToken: null);

        await client.GetEvidenceForInvestigationAsync(InvestigationId);

        Assert.Null(handler.Authorization);
    }

    [Fact]
    public async Task Returns_empty_list_for_empty_json_but_does_not_throw()
    {
        var handler = new CapturingHandler { Respond = () => Json("[]") };
        var client = Build(handler);

        var result = await client.GetEvidenceForInvestigationAsync(InvestigationId);

        Assert.NotNull(result);
        Assert.Empty(result);
    }

    // ============================================================
    // M4-08: dependency failure -> empty list, no throw
    // ============================================================

    [Fact]
    public async Task Returns_empty_list_on_5xx()
    {
        var handler = new CapturingHandler
        {
            Respond = () => new HttpResponseMessage(HttpStatusCode.InternalServerError)
        };
        var client = Build(handler);

        var result = await client.GetEvidenceForInvestigationAsync(InvestigationId);

        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public async Task Returns_empty_list_on_malformed_json()
    {
        var handler = new CapturingHandler { Respond = () => Json("not-json-{{{") };
        var client = Build(handler);

        var result = await client.GetEvidenceForInvestigationAsync(InvestigationId);

        Assert.Empty(result);
    }

    [Fact]
    public async Task Returns_empty_list_on_timeout()
    {
        var client = Build(new DelayingHandler());
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        var result = await client.GetEvidenceForInvestigationAsync(InvestigationId, cts.Token);

        Assert.Empty(result);
    }

    // ============================================================
    // M4-12: redaction - failure logs must not leak URL, token, or body
    // ============================================================

    [Fact]
    public async Task Failure_log_does_not_leak_url_token_or_body()
    {
        const string secretBody = """{"leak":"raw-body-secret"}""";
        var handler = new CapturingHandler
        {
            Respond = () => new HttpResponseMessage(HttpStatusCode.InternalServerError)
            {
                Content = new StringContent(secretBody, Encoding.UTF8, "application/json")
            }
        };
        var logger = new CapturingLogger();
        var client = Build(handler, logger);

        await client.GetEvidenceForInvestigationAsync(InvestigationId);

        var flat = logger.Flatten();
        Assert.DoesNotContain(DownstreamBase.TrimEnd('/'), flat);
        Assert.DoesNotContain("evidence-internal", flat);
        Assert.DoesNotContain("Bearer", flat);
        Assert.DoesNotContain(CallerToken, flat);
        Assert.DoesNotContain(secretBody, flat);
        Assert.DoesNotContain("raw-body-secret", flat);
    }

    [Fact]
    public async Task Malformed_response_log_does_not_leak_body_or_url()
    {
        const string body = """{"oops":"malformed-secret"}""";
        var handler = new CapturingHandler { Respond = () => Json("{{{ " + body) };
        var logger = new CapturingLogger();
        var client = Build(handler, logger);

        await client.GetEvidenceForInvestigationAsync(InvestigationId);

        var flat = logger.Flatten();
        Assert.DoesNotContain("malformed-secret", flat);
        Assert.DoesNotContain(DownstreamBase.TrimEnd('/'), flat);
        Assert.DoesNotContain("Bearer", flat);
    }
}
