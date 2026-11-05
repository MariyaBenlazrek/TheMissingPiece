using System.Net;

namespace Platform.IntegrationTests;

[Collection("platform")]
public sealed class PlatformAccessTests(PlatformFixture platform)
{
    [Theory]
    [InlineData("identity")]
    [InlineData("case")]
    [InlineData("investigation")]
    [InlineData("evidence")]
    [InlineData("interview")]
    [InlineData("progress")]
    public async Task Health_is_public(string service)
    {
        var response = await Client(service).GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("identity", "/api/users/me")]
    [InlineData("case", "/api/cases")]
    [InlineData("investigation", "/api/investigations")]
    [InlineData("evidence", "/api/evidence/00000000-0000-0000-0000-000000000001")]
    [InlineData("interview", "/api/interviews?investigationId=00000000-0000-0000-0000-000000000001")]
    [InlineData("progress", "/api/progress")]
    public async Task Protected_call_without_a_token_is_unauthorized(string service, string path)
    {
        var response = await Client(service).GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private HttpClient Client(string service) => service switch
    {
        "identity" => platform.Identity,
        "case" => platform.Cases,
        "investigation" => platform.Investigations,
        "evidence" => platform.Evidence,
        "interview" => platform.Interviews,
        "progress" => platform.Progress,
        _ => throw new ArgumentOutOfRangeException(nameof(service)),
    };
}
