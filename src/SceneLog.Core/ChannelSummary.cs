namespace SceneLog.Core;

/// <summary>목록에 영상이 있는 채널 하나의 요약.</summary>
public sealed record ChannelSummary(
    string Id, string Title, IReadOnlyList<VideoSource> Sources, int VideoCount, DateTimeOffset LatestAt)
{
    /// <summary>올라온 영상을 모두 모으는 채널을 먼저, 그다음은 영상이 많은 순서로 돌려준다.</summary>
    /// <param name="videos">최신순으로 정렬된 전체 영상.</param>
    public static IReadOnlyList<ChannelSummary> From(IEnumerable<Video> videos) =>
    [
        .. videos.GroupBy(v => v.ChannelId)
            .Select(g => new ChannelSummary(
                g.Key, g.First().ChannelTitle, [.. g.Select(v => v.Source).Distinct().Order()], g.Count(), g.First().PublishedAt))
            .OrderBy(c => c.Sources[0] is VideoSource.MusicShow or VideoSource.Variety)
            .ThenByDescending(c => c.VideoCount)
            .ThenBy(c => c.Title, StringComparer.Ordinal),
    ];
}
