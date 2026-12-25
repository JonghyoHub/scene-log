namespace SceneLog.Core;

/// <summary>보다 만 영상 목록.</summary>
public static class ContinueWatching
{
    /// <summary>최근에 본 순서로 고른다. 쇼츠는 늘 처음부터 재생하므로 뺀다.</summary>
    /// <param name="getRecord">영상 ID로 시청 기록을 찾는다. 미시청이면 null.</param>
    public static IReadOnlyList<Video> Select(IEnumerable<Video> videos, Func<string, WatchRecord?> getRecord) =>
    [
        .. videos
            .Where(v => v.Type != VideoType.Short)
            .Select(v => (Video: v, Record: getRecord(v.Id)))
            .Where(x => x.Record is { Completed: false, PositionSeconds: > 0 })
            .OrderByDescending(x => x.Record!.UpdatedAt)
            .Select(x => x.Video),
    ];
}
