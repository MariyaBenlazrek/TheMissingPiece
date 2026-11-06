using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ProgressService.Api.Contracts;
using ProgressService.Domain.Enums;

namespace ProgressService.IntegrationTests;

public class ProgressFlowTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _admin, _owner, _other;
    public ProgressFlowTests(ApiFactory f)
    {
        _admin = f.ClientWith(ApiFactory.Token("progress.admin progress.read", sub: "admin"));
        _owner = f.ClientWith(ApiFactory.Token("progress.read progress.write", sub: "player"));
        _other = f.ClientWith(ApiFactory.Token("progress.read progress.write", sub: "other"));
    }

    private async Task<ProgressResponse> CreateAsync(string owner = "player")
    {
        var response = await _admin.PostAsJsonAsync("/api/progress",
            new CreateProgressRequest(Guid.NewGuid(), owner, 3, 3, 3, "hidden-culprit-secret", "hidden-motive-secret"));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ProgressResponse>())!;
    }

    [Fact]
    public async Task Create_hides_the_solution_and_starts_at_zero()
    {
        var response = await _admin.PostAsJsonAsync("/api/progress",
            new CreateProgressRequest(Guid.NewGuid(), "player", 3, 3, 3, "hidden-culprit-secret", "hidden-motive-secret"));
        var body = await response.Content.ReadAsStringAsync();
        var created = JsonSerializer.Deserialize<ProgressResponse>(body, JsonSerializerOptions.Web);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotEqual(Guid.Empty, created!.Id);
        Assert.Equal(0, created.EvidenceDiscovered);
        Assert.Equal(ProgressStatus.InProgress, created.Status);
        Assert.Equal(0, created.DiscoveryPercent);
        Assert.Null(created.FinalScorePercent);
        Assert.DoesNotContain("hidden-culprit-secret", body);
        Assert.DoesNotContain("hidden-motive-secret", body);
    }

    [Fact]
    public async Task Duplicate_investigation_is_409()
    {
        var id = Guid.NewGuid();
        var request = new CreateProgressRequest(id, "player", 1, 1, 1, "hidden-culprit-secret", "hidden-motive-secret");
        Assert.Equal(HttpStatusCode.Created, (await _admin.PostAsJsonAsync("/api/progress", request)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await _admin.PostAsJsonAsync("/api/progress", request)).StatusCode);
    }

    [Fact]
    public async Task Owner_updates_counts_and_other_subject_is_forbidden()
    {
        var created = await CreateAsync();
        var updated = await _owner.PutAsJsonAsync($"/api/progress/{created.InvestigationId}/counts", new UpdateCountsRequest(2, 2, 2));
        var scorecard = await updated.Content.ReadFromJsonAsync<ProgressResponse>();

        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal(67, scorecard!.DiscoveryPercent);
        Assert.Equal(HttpStatusCode.Forbidden, (await _other.GetAsync($"/api/progress/{created.InvestigationId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _other.PutAsJsonAsync($"/api/progress/{created.InvestigationId}/counts", new UpdateCountsRequest(3, 3, 3))).StatusCode);
    }

    [Fact]
    public async Task List_returns_only_the_callers_scorecards()
    {
        await CreateAsync("player");
        await CreateAsync("other");

        var mine = await (await _owner.GetAsync("/api/progress")).Content.ReadFromJsonAsync<List<ProgressResponse>>();
        var theirs = await (await _other.GetAsync("/api/progress")).Content.ReadFromJsonAsync<List<ProgressResponse>>();

        Assert.All(mine!, p => Assert.Equal("player", p.OwnerSubject));
        Assert.All(theirs!, p => Assert.Equal("other", p.OwnerSubject));
        Assert.DoesNotContain(mine!, p => p.OwnerSubject == "other");
    }

    [Fact]
    public async Task Matching_and_rejected_accusations_score_and_then_lock()
    {
        var matched = await CreateAsync();
        await _owner.PutAsJsonAsync($"/api/progress/{matched.InvestigationId}/counts", new UpdateCountsRequest(3, 3, 3));
        var correct = await _owner.PostAsJsonAsync($"/api/progress/{matched.InvestigationId}/accusation", new AccusationRequest("culprit-secret", "motive-secret"));
        var correctBody = await correct.Content.ReadAsStringAsync();
        var correctScore = JsonSerializer.Deserialize<ProgressResponse>(correctBody, JsonSerializerOptions.Web);

        Assert.Equal(HttpStatusCode.OK, correct.StatusCode);
        Assert.Equal(ProgressStatus.Completed, correctScore!.Status);
        Assert.Equal(100, correctScore.FinalScorePercent);
        Assert.DoesNotContain("hidden-culprit-secret", correctBody);

        var missed = await CreateAsync();
        await _owner.PutAsJsonAsync($"/api/progress/{missed.InvestigationId}/counts", new UpdateCountsRequest(3, 3, 3));
        var firstWrong = await _owner.PostAsJsonAsync($"/api/progress/{missed.InvestigationId}/accusation", new AccusationRequest("someone else", "revenge"));
        var firstBody = await firstWrong.Content.ReadAsStringAsync();
        var firstScore = JsonSerializer.Deserialize<ProgressResponse>(firstBody, JsonSerializerOptions.Web);
        Assert.Equal(ProgressStatus.InProgress, firstScore!.Status);
        Assert.Null(firstScore.FinalScorePercent);
        Assert.DoesNotContain("hidden-culprit-secret", firstBody);
        await _owner.PostAsJsonAsync($"/api/progress/{missed.InvestigationId}/accusation", new AccusationRequest("another person", "jealousy"));
        var wrong = await _owner.PostAsJsonAsync($"/api/progress/{missed.InvestigationId}/accusation", new AccusationRequest("a stranger", "debt"));
        Assert.Equal(70, (await wrong.Content.ReadFromJsonAsync<ProgressResponse>())!.FinalScorePercent);

        Assert.Equal(HttpStatusCode.BadRequest, (await _owner.PostAsJsonAsync($"/api/progress/{matched.InvestigationId}/accusation", new AccusationRequest("culprit-secret", "motive-secret"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _owner.PutAsJsonAsync($"/api/progress/{matched.InvestigationId}/counts", new UpdateCountsRequest(1, 1, 1))).StatusCode);
    }

    [Fact]
    public async Task Unknown_investigation_is_404() =>
        Assert.Equal(HttpStatusCode.NotFound, (await _owner.GetAsync($"/api/progress/{Guid.NewGuid()}")).StatusCode);
}
