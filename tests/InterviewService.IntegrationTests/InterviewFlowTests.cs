using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using InterviewService.Api.Contracts;
using InterviewService.Domain.Enums;

namespace InterviewService.IntegrationTests;

public class InterviewFlowTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _f;
    private readonly HttpClient _owner, _other;
    public InterviewFlowTests(ApiFactory f)
    {
        _f = f;
        _owner = f.ClientWith(ApiFactory.Token("interviews.read interviews.write", sub: "player"));
        _other = f.ClientWith(ApiFactory.Token("interviews.read interviews.write", sub: "other"));
    }

    private async Task<InterviewResponse> StartAsync()
    {
        var response = await _owner.PostAsJsonAsync("/api/interviews", new StartInterviewRequest(Guid.NewGuid(), Guid.NewGuid(), "James"));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<InterviewResponse>())!;
    }

    [Fact]
    public async Task Start_hides_the_botpress_conversation_id()
    {
        var response = await _owner.PostAsJsonAsync("/api/interviews", new StartInterviewRequest(Guid.NewGuid(), Guid.NewGuid(), "James"));
        var body = await response.Content.ReadAsStringAsync();
        var created = JsonSerializer.Deserialize<InterviewResponse>(body, JsonSerializerOptions.Web);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotEqual(Guid.Empty, created!.Id);
        Assert.Equal(InterviewStatus.InProgress, created.Status);
        Assert.DoesNotContain("fake-conversation", body);
    }

    [Fact]
    public async Task Duplicate_open_interview_is_409()
    {
        var investigationId = Guid.NewGuid();
        var suspectId = Guid.NewGuid();
        var request = new StartInterviewRequest(investigationId, suspectId, "James");
        Assert.Equal(HttpStatusCode.Created, (await _owner.PostAsJsonAsync("/api/interviews", request)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await _owner.PostAsJsonAsync("/api/interviews", request)).StatusCode);
    }

    [Fact]
    public async Task Message_stores_the_player_line_and_the_suspect_reply()
    {
        var created = await StartAsync();
        var response = await _owner.PostAsJsonAsync($"/api/interviews/{created.Id}/messages", new SendMessageRequest("Where were you?", ["Restaurant receipt"], null, null));
        var session = await response.Content.ReadFromJsonAsync<InterviewResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["Where were you?", "I was at home."], session!.Messages.Select(m => m.Text));
        Assert.Equal([Speaker.Player, Speaker.Suspect], session.Messages.Select(m => m.Speaker));
    }

    [Fact]
    public async Task Bot_failure_keeps_the_player_line()
    {
        var created = await StartAsync();
        _f.Bot.Fail = true;
        try
        {
            var sent = await _owner.PostAsJsonAsync($"/api/interviews/{created.Id}/messages", new SendMessageRequest("Where were you?", null, null, null));
            Assert.Equal(HttpStatusCode.BadGateway, sent.StatusCode);
        }
        finally
        {
            _f.Bot.Fail = false;
        }

        var session = await (await _owner.GetAsync($"/api/interviews/{created.Id}")).Content.ReadFromJsonAsync<InterviewResponse>();
        Assert.Equal(["Where were you?"], session!.Messages.Select(m => m.Text));
    }

    [Fact]
    public async Task Other_subject_cannot_read_or_write()
    {
        var created = await StartAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await _other.GetAsync($"/api/interviews/{created.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _other.PostAsJsonAsync($"/api/interviews/{created.Id}/messages", new SendMessageRequest("Hello", null, null, null))).StatusCode);
    }

    [Fact]
    public async Task Completed_interview_rejects_another_message_and_a_second_complete()
    {
        var created = await StartAsync();
        Assert.Equal(HttpStatusCode.OK, (await _owner.PostAsync($"/api/interviews/{created.Id}/complete", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _owner.PostAsJsonAsync($"/api/interviews/{created.Id}/messages", new SendMessageRequest("Where were you?", null, null, null))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _owner.PostAsync($"/api/interviews/{created.Id}/complete", null)).StatusCode);
    }

    [Fact]
    public async Task Unknown_interview_is_404() =>
        Assert.Equal(HttpStatusCode.NotFound, (await _owner.GetAsync($"/api/interviews/{Guid.NewGuid()}")).StatusCode);
}
