using System.Net;
using System.Text;
using CaseService.Api.Services;
using Microsoft.Extensions.Logging;

namespace CaseService.IntegrationTests;

/// <summary>
/// Contract for the Identity revocation call: path, 204/404, and failures that do not leak the token or the body.
/// </summary>
public class RevocationClientContractTests
{
    private const string Jti = "abc123def456";
    private const string SecretBody = """{"leak":"raw-body-secret"}""";

    [Fact]
    public async Task Asks_identity_by_token_id_without_forwarding_a_bearer_token()
    {
        var handler = new CapturingHandler();
        var client = Build(handler);

        var result = await client.CheckAsync(Jti);

        Assert.Equal(RevocationResult.Active, result);
        Assert.Equal(HttpMethod.Get.Method, handler.Method);
        Assert.Equal("/api/revocations/" + Jti, handler.Path);
        Assert.Null(handler.Authorization);
    }

    [Fact]
    public async Task No_content_means_revoked_and_not_found_means_active()
    {
        Assert.Equal(RevocationResult.Revoked, await Build(new CapturingHandler { Status = HttpStatusCode.NoContent }).CheckAsync(Jti));
        Assert.Equal(RevocationResult.Active, await Build(new CapturingHandler { Status = HttpStatusCode.NotFound }).CheckAsync(Jti));
    }

    [Fact]
    public async Task Server_error_is_unavailable_and_the_log_omits_the_body_and_the_token_id()
    {
        var handler = new CapturingHandler
        {
            Status = HttpStatusCode.InternalServerError,
            Body = SecretBody,
        };
        var logger = new CapturingLogger();

        var result = await Build(handler, logger).CheckAsync(Jti);

        Assert.Equal(RevocationResult.Unavailable, result);
        var flat = logger.Flatten();
        Assert.DoesNotContain(SecretBody, flat);
        Assert.DoesNotContain("raw-body-secret", flat);
        Assert.DoesNotContain(Jti, flat);
        Assert.DoesNotContain("Bearer", flat);
        Assert.DoesNotContain("http", flat, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Malformed_success_body_is_unavailable_and_is_not_logged()
    {
        var handler = new CapturingHandler { Status = HttpStatusCode.OK, Body = """{"oops":"malformed-secret"}""" };
        var logger = new CapturingLogger();

        var result = await Build(handler, logger).CheckAsync(Jti);

        Assert.Equal(RevocationResult.Unavailable, result);
        var flat = logger.Flatten();
        Assert.DoesNotContain("malformed-secret", flat);
        Assert.DoesNotContain(Jti, flat);
    }

    [Fact]
    public async Task Timeout_is_unavailable_and_the_log_omits_the_address()
    {
        var logger = new CapturingLogger();
        var client = Build(new DelayingHandler(), logger);

        var result = await client.CheckAsync(Jti);

        Assert.Equal(RevocationResult.Unavailable, result);
        var flat = logger.Flatten();
        Assert.DoesNotContain(Jti, flat);
        Assert.DoesNotContain("http", flat, StringComparison.OrdinalIgnoreCase);
    }

    private static HttpRevocationLookup Build(HttpMessageHandler handler, CapturingLogger? logger = null)
    {
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://identity.test/"), Timeout = TimeSpan.FromMilliseconds(100) };
        return new HttpRevocationLookup(http, logger ?? new CapturingLogger());
    }

    private sealed class CapturingHandler : HttpMessageHandler
    {
        public string? Method { get; private set; }
        public string? Path { get; private set; }
        public string? Authorization { get; private set; }
        public HttpStatusCode Status { get; set; } = HttpStatusCode.NotFound;
        public string Body { get; set; } = "";

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Method = request.Method.Method;
            Path = request.RequestUri?.PathAndQuery;
            Authorization = request.Headers.Authorization?.ToString();
            return Task.FromResult(new HttpResponseMessage(Status)
            {
                Content = new StringContent(Body, Encoding.UTF8, "application/json"),
            });
        }
    }

    private sealed class DelayingHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("unreachable");
        }
    }

    private sealed class CapturingLogger : ILogger<HttpRevocationLookup>
    {
        public List<string> Entries { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Entries.Add(formatter(state, exception) + exception?.Message);
        public string Flatten() => string.Join("\n", Entries);
    }
}
