using System.Net;
using System.Text.Json;
using SceneLog.Collector;

namespace SceneLog.Tests;

public class PublishedCatalogTests
{
    private const string Json = """
        {"generatedAt":"2026-12-26T00:00:00+00:00","channelSearchedAt":{"UCwatch":"2026-12-25T00:00:00+00:00"},"videos":[]}
        """;

    private static readonly Uri Url = new("https://example.com/videos.json");

    [Fact]
    public async Task 배포된_목록을_읽는다()
    {
        var catalog = await LoadAsync(HttpStatusCode.OK, Json);

        Assert.Contains("UCwatch", catalog.ChannelSearchedAt.Keys);
    }

    [Fact]
    public async Task 멤버와_곡이_없는_예전_목록도_읽는다()
    {
        const string old = """
            {"generatedAt":"2026-12-26T00:00:00+00:00","videos":[{"id":"a","title":"t","channelId":"UC","channelTitle":"c",
            "publishedAt":"2026-12-25T00:00:00+00:00","durationSeconds":1,"type":"Video","source":"Official","categories":[],"embeddable":true}]}
            """;

        var video = Assert.Single((await LoadAsync(HttpStatusCode.OK, old)).Videos);

        Assert.Empty(video.Members);
        Assert.Empty(video.Songs);
    }

    [Fact]
    public Task 배포된_목록이_사라졌으면_수집을_멈춘다() =>
        Assert.ThrowsAsync<InvalidOperationException>(() => LoadAsync(HttpStatusCode.NotFound, ""));

    [Fact]
    public Task 서버_오류면_수집을_멈춘다() =>
        Assert.ThrowsAsync<HttpRequestException>(() => LoadAsync(HttpStatusCode.InternalServerError, ""));

    [Fact]
    public Task 배포된_목록이_깨졌으면_수집을_멈춘다() =>
        Assert.ThrowsAsync<JsonException>(() => LoadAsync(HttpStatusCode.OK, "{"));

    [Fact]
    public async Task 백업한_목록을_읽는다()
    {
        var path = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(path, Json);

            var catalog = await PublishedCatalog.LoadBackupAsync(path);

            Assert.Contains("UCwatch", catalog.ChannelSearchedAt.Keys);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static async Task<Core.VideoCatalog> LoadAsync(HttpStatusCode status, string body)
    {
        using var http = new HttpClient(new FakeHandler(status, body));
        return await PublishedCatalog.LoadAsync(http, Url);
    }

    private sealed class FakeHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
    }
}
