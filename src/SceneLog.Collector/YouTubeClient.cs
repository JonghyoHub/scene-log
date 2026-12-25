using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Xml;

namespace SceneLog.Collector;

public sealed record VideoDetails
{
    public required string Id { get; init; }
    public required string Title { get; init; }

    /// <summary>멤버와 곡을 찾는 데만 쓰고 목록에는 남기지 않는다.</summary>
    public string Description { get; init; } = "";
    public required string ChannelId { get; init; }
    public required string ChannelTitle { get; init; }
    public required DateTimeOffset PublishedAt { get; init; }
    public required TimeSpan Duration { get; init; }
    public required bool IsPortrait { get; init; }

    /// <summary>실시간 방송이었거나 최초 공개로 올라온 영상.</summary>
    public required bool HasLiveDetails { get; init; }

    /// <summary>예정됐거나 진행 중인 방송.</summary>
    public required bool IsLiveOrUpcoming { get; init; }
    public required bool Embeddable { get; init; }
}

public sealed record FoundVideo(string Id, string Title);

public enum SearchOrder
{
    Date,
    Relevance,
}

public interface IYouTubeClient
{
    /// <summary>채널에 최근 올라온 영상을 최대 50개 돌려준다. 채널이 없으면 null.</summary>
    Task<IReadOnlyList<FoundVideo>?> GetRecentUploadsAsync(string channelId, CancellationToken cancellationToken);

    /// <summary>채널 안을 검색해 최대 50개 돌려준다. 검색어와 비슷하기만 한 영상도 섞여 나온다.</summary>
    Task<IReadOnlyList<FoundVideo>> SearchChannelAsync(
        string channelId, string query, SearchOrder order, CancellationToken cancellationToken);

    /// <summary>재생목록의 영상 ID를 순서대로 돌려준다. 재생목록이 없으면 null.</summary>
    Task<IReadOnlyList<string>?> GetPlaylistVideoIdsAsync(string playlistId, CancellationToken cancellationToken);

    /// <summary>재생목록이 없거나 영상이 들어 있지 않으면 false.</summary>
    Task<bool> IsInPlaylistAsync(string playlistId, string videoId, CancellationToken cancellationToken);

    /// <summary>채널에 타이틀 이미지가 없으면 null.</summary>
    Task<string?> GetBannerUrlAsync(string channelId, CancellationToken cancellationToken);

    /// <summary>삭제되거나 비공개인 영상은 결과에서 빠진다.</summary>
    Task<IReadOnlyList<VideoDetails>> GetVideosAsync(IReadOnlyCollection<string> ids, CancellationToken cancellationToken);
}

public sealed class YouTubeClient : IYouTubeClient
{
    private const int PageSize = 50;
    private const int MaxAttempts = 4;

    private readonly HttpClient _http;

    public YouTubeClient(HttpClient http, string apiKey)
    {
        _http = http;
        _http.BaseAddress = new Uri("https://www.googleapis.com/youtube/v3/");
        // 주소에 넣으면 오류 메시지나 로그에 남을 수 있어 헤더로 보낸다.
        _http.DefaultRequestHeaders.Add("X-goog-api-key", apiKey);
    }

    /// <summary>API 호출 수. 모두 호출당 1 단위지만, 검색은 하루 100번 한도가 따로 있다.</summary>
    public int CallCount { get; private set; }

    public int SearchCount { get; private set; }

    public async Task<IReadOnlyList<FoundVideo>?> GetRecentUploadsAsync(
        string channelId, CancellationToken cancellationToken)
    {
        var url = $"playlistItems?part=snippet&maxResults={PageSize}&playlistId=UU{Uri.EscapeDataString(channelId[2..])}";
        if (await GetAsync(url, notFoundReason: "playlistNotFound", cancellationToken) is not { } page) return null;

        return [.. page.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("snippet"))
            .Select(s => new FoundVideo(
                s.GetProperty("resourceId").GetProperty("videoId").GetString()!, s.GetProperty("title").GetString()!))];
    }

    public async Task<IReadOnlyList<FoundVideo>> SearchChannelAsync(
        string channelId, string query, SearchOrder order, CancellationToken cancellationToken)
    {
        SearchCount++;
        var url = $"search?part=snippet&type=video&maxResults={PageSize}&channelId={Uri.EscapeDataString(channelId)}"
            + $"&q={Uri.EscapeDataString(query)}&order={(order == SearchOrder.Date ? "date" : "relevance")}";
        var page = await GetAsync(url, notFoundReason: null, cancellationToken);

        // 검색 결과의 제목만 &amp;처럼 바뀐 채로 온다.
        return [.. page!.Value.GetProperty("items").EnumerateArray()
            .Select(item => new FoundVideo(
                item.GetProperty("id").GetProperty("videoId").GetString()!,
                WebUtility.HtmlDecode(item.GetProperty("snippet").GetProperty("title").GetString()!)))];
    }

    public async Task<IReadOnlyList<string>?> GetPlaylistVideoIdsAsync(
        string playlistId, CancellationToken cancellationToken)
    {
        var ids = new List<string>();
        string? pageToken = null;
        do
        {
            var url = $"playlistItems?part=contentDetails&maxResults={PageSize}&playlistId={Uri.EscapeDataString(playlistId)}";
            if (pageToken is not null) url += $"&pageToken={Uri.EscapeDataString(pageToken)}";

            if (await GetAsync(url, notFoundReason: "playlistNotFound", cancellationToken) is not { } page) return null;

            foreach (var item in page.GetProperty("items").EnumerateArray())
            {
                ids.Add(item.GetProperty("contentDetails").GetProperty("videoId").GetString()!);
            }
            pageToken = page.TryGetProperty("nextPageToken", out var next) ? next.GetString() : null;
        } while (pageToken is not null);

        return ids;
    }

    public async Task<bool> IsInPlaylistAsync(string playlistId, string videoId, CancellationToken cancellationToken)
    {
        var url = $"playlistItems?part=id&playlistId={Uri.EscapeDataString(playlistId)}&videoId={Uri.EscapeDataString(videoId)}";
        return await GetAsync(url, notFoundReason: "playlistNotFound", cancellationToken) is { } page
            && page.GetProperty("items").GetArrayLength() > 0;
    }

    public async Task<string?> GetBannerUrlAsync(string channelId, CancellationToken cancellationToken)
    {
        var url = $"channels?part=brandingSettings&id={Uri.EscapeDataString(channelId)}";
        var page = await GetAsync(url, notFoundReason: null, cancellationToken);
        return page!.Value.TryGetProperty("items", out var items)
            && items.GetArrayLength() > 0
            && items[0].TryGetProperty("brandingSettings", out var branding)
            && branding.TryGetProperty("image", out var image)
            && image.TryGetProperty("bannerExternalUrl", out var banner)
                ? banner.GetString()
                : null;
    }

    public async Task<IReadOnlyList<VideoDetails>> GetVideosAsync(
        IReadOnlyCollection<string> ids, CancellationToken cancellationToken)
    {
        var videos = new List<VideoDetails>(ids.Count);
        foreach (var chunk in ids.Chunk(PageSize))
        {
            // maxWidth와 maxHeight를 함께 줘야 화면 비율을 알 수 있는 embedWidth, embedHeight가 온다.
            var url = "videos?part=snippet,contentDetails,status,liveStreamingDetails,player&maxWidth=720&maxHeight=720"
                + $"&id={string.Join(',', chunk)}";
            var page = await GetAsync(url, notFoundReason: null, cancellationToken);
            videos.AddRange(page!.Value.GetProperty("items").EnumerateArray().Select(ParseVideo));
        }
        return videos;
    }

    internal static VideoDetails ParseVideo(JsonElement item)
    {
        var snippet = item.GetProperty("snippet");
        return new VideoDetails
        {
            Id = item.GetProperty("id").GetString()!,
            Title = snippet.GetProperty("title").GetString()!,
            Description = snippet.TryGetProperty("description", out var description) ? description.GetString()! : "",
            ChannelId = snippet.GetProperty("channelId").GetString()!,
            ChannelTitle = snippet.GetProperty("channelTitle").GetString()!,
            PublishedAt = snippet.GetProperty("publishedAt").GetDateTimeOffset(),
            Duration = item.GetProperty("contentDetails").TryGetProperty("duration", out var duration)
                ? XmlConvert.ToTimeSpan(duration.GetString()!)
                : TimeSpan.Zero,
            IsPortrait = item.TryGetProperty("player", out var player)
                && ReadSize(player, "embedHeight") > ReadSize(player, "embedWidth"),
            HasLiveDetails = item.TryGetProperty("liveStreamingDetails", out _),
            IsLiveOrUpcoming = snippet.TryGetProperty("liveBroadcastContent", out var live)
                && live.GetString() is "live" or "upcoming",
            Embeddable = item.GetProperty("status").GetProperty("embeddable").GetBoolean(),
        };
    }

    // 숫자가 문자열로 온다.
    private static long ReadSize(JsonElement player, string name) =>
        player.TryGetProperty(name, out var value) && long.TryParse(value.ToString(), out var size) ? size : 0;

    private async Task<JsonElement?> GetAsync(string url, string? notFoundReason, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            CallCount++;
            HttpResponseMessage response;
            try
            {
                response = await _http.GetAsync(url, cancellationToken);
            }
            catch (HttpRequestException) when (attempt < MaxAttempts)
            {
                await DelayAsync(attempt, cancellationToken);
                continue;
            }

            using (response)
            {
                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
                }

                if (response.StatusCode >= HttpStatusCode.InternalServerError && attempt < MaxAttempts)
                {
                    await DelayAsync(attempt, cancellationToken);
                    continue;
                }

                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                var reason = ReadErrorReason(body);
                if (response.StatusCode == HttpStatusCode.NotFound && reason == notFoundReason && reason is not null)
                {
                    return null;
                }
                throw new HttpRequestException(
                    $"유튜브 API 오류 {(int)response.StatusCode} ({reason ?? "알 수 없음"}): {url}",
                    inner: null, response.StatusCode);
            }
        }
    }

    private static Task DelayAsync(int attempt, CancellationToken cancellationToken) =>
        Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt - 1)), cancellationToken);

    private static string? ReadErrorReason(string body)
    {
        try
        {
            using var json = JsonDocument.Parse(body);
            return json.RootElement.GetProperty("error").GetProperty("errors")[0].GetProperty("reason").GetString();
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
        {
            return null;
        }
    }
}
