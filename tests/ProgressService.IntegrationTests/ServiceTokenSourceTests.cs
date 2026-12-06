using System.Net;
using System.Net.Http.Json;
using System.Web;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using ProgressService.Api.Services;

namespace ProgressService.IntegrationTests;

/// <summary>Contract with the identity provider's token endpoint. No network: a fake handler answers.</summary>
public class ServiceTokenSourceTests
{
    private const string Endpoint = "http://idp.test/realms/missingpiece/protocol/openid-connect/token";

    private static ClientCredentialsTokenSource Source(FakeIdp idp, string? secret = "s3cret", string? authority = "http://idp.test/realms/missingpiece")
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Auth:Authority"] = authority,
            ["ServiceAuth:ClientId"] = "progress-service",
            ["ServiceAuth:ClientSecret"] = secret,
        }).Build();
        return new ClientCredentialsTokenSource(new Factory(idp), config, TimeProvider.System, NullLogger<ClientCredentialsTokenSource>.Instance);
    }

    [Fact]
    public async Task Posts_client_credentials_to_the_realm_token_endpoint()
    {
        var idp = new FakeIdp(HttpStatusCode.OK, "tok-1", 300);
        Assert.Equal("tok-1", await Source(idp).GetTokenAsync());

        var sent = Assert.Single(idp.Requests);
        Assert.Equal(HttpMethod.Post, sent.Method);
        Assert.Equal(Endpoint, sent.Uri);
        Assert.Equal("client_credentials", sent.Form["grant_type"]);
        Assert.Equal("progress-service", sent.Form["client_id"]);
        Assert.Equal("s3cret", sent.Form["client_secret"]);
        Assert.Equal("cases.solution", sent.Form["scope"]);
    }

    [Fact]
    public async Task Token_is_cached_until_close_to_expiry()
    {
        var idp = new FakeIdp(HttpStatusCode.OK, "tok-1", 300);
        var source = Source(idp);
        await source.GetTokenAsync();
        await source.GetTokenAsync();
        Assert.Single(idp.Requests);
    }

    [Fact]
    public async Task Short_lived_token_is_requested_again()
    {
        var idp = new FakeIdp(HttpStatusCode.OK, "tok-1", 10); // under the 30 s refresh margin
        var source = Source(idp);
        await source.GetTokenAsync();
        await source.GetTokenAsync();
        Assert.Equal(2, idp.Requests.Count);
    }

    [Fact]
    public async Task No_secret_means_no_request_and_no_token()
    {
        var idp = new FakeIdp(HttpStatusCode.OK, "tok-1", 300);
        Assert.Null(await Source(idp, secret: null).GetTokenAsync());
        Assert.Empty(idp.Requests);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Refused_request_gives_no_token(HttpStatusCode status) =>
        Assert.Null(await Source(new FakeIdp(status, "tok-1", 300)).GetTokenAsync());

    [Fact]
    public async Task Unreachable_identity_provider_gives_no_token() =>
        Assert.Null(await Source(new FakeIdp(throwOnSend: true)).GetTokenAsync());

    [Fact]
    public async Task Response_without_access_token_gives_no_token() =>
        Assert.Null(await Source(new FakeIdp(HttpStatusCode.OK, null, 300)).GetTokenAsync());

    private sealed record SentRequest(HttpMethod Method, string Uri, System.Collections.Specialized.NameValueCollection Form);

    private sealed class FakeIdp(HttpStatusCode status = HttpStatusCode.OK, string? token = null, int expiresIn = 0, bool throwOnSend = false) : HttpMessageHandler
    {
        public List<SentRequest> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (throwOnSend) throw new HttpRequestException("connection refused");
            var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(new SentRequest(request.Method, request.RequestUri!.ToString(), HttpUtility.ParseQueryString(body)));
            var response = new HttpResponseMessage(status);
            if (status == HttpStatusCode.OK)
                response.Content = JsonContent.Create(new Dictionary<string, object?> { ["access_token"] = token, ["expires_in"] = expiresIn });
            return response;
        }
    }

    private sealed class Factory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }
}
