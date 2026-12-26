using System.Net;
using System.Text.Json;
using SceneLog.Collector;

namespace SceneLog.Tests;

public class PushSenderTests
{
    private const string Prefix = "projects/p/databases/(default)/documents/users/u/devices/";
    private static readonly PushNotice Notice = new("제목", "내용", "watch/a");

    [Fact]
    public async Task 켜_둔_기기마다_보낸다()
    {
        var server = new FakeServer(Devices("one", "two"));
        var sender = new PushSender(new HttpClient(server), "p");

        Assert.Equal(2, await sender.SendAsync(Notice));

        var message = JsonDocument.Parse(server.Sent[0]).RootElement.GetProperty("message");
        Assert.Equal("one", message.GetProperty("token").GetString());
        Assert.Equal("watch/a", message.GetProperty("data").GetProperty("url").GetString());
        Assert.Equal("86400", message.GetProperty("webpush").GetProperty("headers").GetProperty("TTL").GetString());
    }

    [Fact]
    public async Task 사라진_기기는_지우고_나머지에는_보낸다()
    {
        var server = new FakeServer(Devices("gone", "two"));
        var sender = new PushSender(new HttpClient(server), "p");

        Assert.Equal(1, await sender.SendAsync(Notice));
        Assert.EndsWith("/devices/gone", Assert.Single(server.Deleted));
        Assert.Empty(sender.Warnings);
    }

    [Fact]
    public async Task 일시적인_오류면_기기를_지우지_않고_알린다()
    {
        var server = new FakeServer(Devices("busy"));
        var sender = new PushSender(new HttpClient(server), "p");

        Assert.Equal(0, await sender.SendAsync(Notice));
        Assert.Empty(server.Deleted);
        Assert.Single(sender.Warnings);
    }

    [Fact]
    public async Task 켠_기기가_없으면_보내지_않는다()
    {
        var server = new FakeServer("""[{"readTime":"2026-12-26T00:00:00Z"}]""");

        Assert.Equal(0, await new PushSender(new HttpClient(server), "p").SendAsync(Notice));
        Assert.Empty(server.Sent);
    }

    private static string Devices(params string[] tokens) => JsonSerializer.Serialize(tokens.Select(token => new
    {
        document = new { name = Prefix + token, fields = new { token = new { stringValue = token } } },
    }));

    private sealed class FakeServer(string devices) : HttpMessageHandler
    {
        public List<string> Sent { get; } = [];
        public List<string> Deleted { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Method == HttpMethod.Delete)
            {
                Deleted.Add(request.RequestUri!.AbsolutePath);
                return new HttpResponseMessage(HttpStatusCode.OK);
            }
            if (request.RequestUri!.Host == "firestore.googleapis.com")
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(devices) };

            var body = await request.Content!.ReadAsStringAsync(cancellationToken);
            Sent.Add(body);
            return new HttpResponseMessage(
                body.Contains("\"gone\"") ? HttpStatusCode.NotFound
                : body.Contains("\"busy\"") ? HttpStatusCode.ServiceUnavailable
                : HttpStatusCode.OK);
        }
    }
}
