using System.Text.Json;
using SceneLog.Core;

namespace SceneLog.Collector;

/// <summary>휴대폰에 보낼 알림 하나.</summary>
/// <param name="Url">누르면 열 주소. 사이트 주소를 기준으로 한 상대 주소다.</param>
public sealed record PushNotice(string Title, string Body, string Url)
{
    // 수집이 며칠 멈췄거나 예전 영상이 뒤늦게 공개됐을 때 지난 영상으로 울리지 않게 한다.
    private static readonly TimeSpan MaxAge = TimeSpan.FromDays(2);

    /// <summary>공식 채널에 새로 올라온 영상을 알림 하나로 묶는다. 없으면 null.</summary>
    /// <param name="published">앞서 배포된 목록.</param>
    public static PushNotice? ForNewVideos(VideoCatalog published, VideoCatalog current, DateTimeOffset now)
    {
        var known = published.Videos.Select(v => v.Id).ToHashSet();
        var videos = current.Videos
            .Where(v => v.Source == VideoSource.Official && !known.Contains(v.Id) && now - v.PublishedAt <= MaxAge)
            .OrderByDescending(v => v.PublishedAt)
            .ToList();
        return videos switch
        {
            [] => null,
            [var video] => new("리센느 새 영상", video.Title, $"watch/{video.Id}"),
            [var latest, ..] => new($"리센느 새 영상 {videos.Count}개", $"{latest.Title} 외 {videos.Count - 1}개", ""),
        };
    }

    /// <summary>GitHub Actions의 출력 값으로 넘길 수 있게 한 줄로 쓴다.</summary>
    public string ToJson() => JsonSerializer.Serialize(this, JsonSerializerOptions.Web);

    public static PushNotice Parse(string json) =>
        JsonSerializer.Deserialize<PushNotice>(json, JsonSerializerOptions.Web)
        ?? throw new JsonException("알림 내용이 비어 있습니다.");
}
