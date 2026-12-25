namespace SceneLog.Core;

/// <summary>목록 화면의 한 영역에 보이는 영상과 순서.</summary>
public sealed record VideoList(VideoFilter Filter, bool RecentOnly = false, bool OldestFirst = false)
{
    public bool Contains(Video video, DateTimeOffset now) =>
        Filter.Matches(video) && (!RecentOnly || KoreanTime.IsRecent(video.PublishedAt, now));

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
