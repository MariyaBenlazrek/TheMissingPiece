namespace Platform.IntegrationTests;

/// <summary>
/// Sends an outbound service call to the matching in-memory test host.
/// The handler is chosen when the request is sent, after every host has started.
/// </summary>
public sealed class HostRouter
{
    private readonly Dictionary<string, HttpMessageInvoker> _routes = new(StringComparer.OrdinalIgnoreCase);

    public void Map(string host, HttpMessageHandler handler) =>
        _routes[host] = new HttpMessageInvoker(handler, disposeHandler: false);

    public Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var host = request.RequestUri?.Host
            ?? throw new InvalidOperationException("Outbound request has no host.");
        if (!_routes.TryGetValue(host, out var invoker))
            throw new InvalidOperationException($"No test host is mapped for '{request.RequestUri}'.");
        return invoker.SendAsync(request, cancellationToken);
    }
}

/// <summary>Primary handler for every outbound HttpClient. Disposal does not dispose the shared router.</summary>
public sealed class ForwardingHandler(HostRouter router) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        router.SendAsync(request, cancellationToken);
}
