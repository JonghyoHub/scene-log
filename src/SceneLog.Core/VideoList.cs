namespace SceneLog.Core;

/// <summary>목록 화면의 한 영역이나 몰아보기에 나오는 영상과 순서.</summary>
/// <param name="RecentDays">오늘을 포함해 최근 며칠 안의 영상만. null이면 전체.</param>
public sealed record VideoList(VideoFilter Filter, int? RecentDays = null, bool OldestFirst = false)
{
    public const int MaxRecentDays = 3650;

    public bool Contains(Video video, DateTimeOffset now) =>
        Filter.Matches(video)
        && (RecentDays is not { } days || (Filter.Features(video) && KoreanTime.IsRecent(video.PublishedAt, now, days)));

    /// <param name="videos">최신순으로 정렬된 전체 영상.</param>
    public IReadOnlyList<Video> Select(IReadOnlyList<Video> videos, DateTimeOffset now)
    {
        var selected = videos.Where(v => Contains(v, now)).ToList();
        if (OldestFirst) selected.Reverse();
        return selected;
    }

    /// <summary>목록에서 바로 앞과 뒤에 있는 영상.</summary>
    public (Video? Previous, Video? Next) Neighbors(IReadOnlyList<Video> videos, string videoId, DateTimeOffset now)
    {
        var list = Select(videos, now);
        for (var i = 0; i < list.Count; i++)
        {
            if (list[i].Id == videoId) return (list.ElementAtOrDefault(i - 1), list.ElementAtOrDefault(i + 1));
        }
        return (null, null);
    }
}
