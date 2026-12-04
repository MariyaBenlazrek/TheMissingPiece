using System.Net;
using System.Net.Http.Json;
using System.Web;

namespace Platform.IntegrationTests;

/// <summary>
/// Stands in for the identity provider's token endpoint: a client-credentials request with the expected
/// client id and secret gets a service token signed with the test-only key; anything else gets 401.
/// </summary>
public sealed class FakeTokenEndpoint(string clientId, string clientSecret) : HttpMessageHandler
{
    public const string ServiceSubject = "service-account-progress-service";

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
        var form = HttpUtility.ParseQueryString(body);
        if (request.Method != HttpMethod.Post
            || form["grant_type"] != "client_credentials"
            || form["client_id"] != clientId
            || form["client_secret"] != clientSecret)
            return new HttpResponseMessage(HttpStatusCode.Unauthorized);

        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new Dictionary<string, object>
            {
                ["access_token"] = TestAuth.Token(ServiceSubject, "cases.solution"),
                ["token_type"] = "Bearer",
                ["expires_in"] = 300,
            }),
        };
    }
}
