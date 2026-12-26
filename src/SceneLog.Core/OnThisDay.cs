namespace SceneLog.Core;

/// <summary>지난 해 오늘과 같은 날짜에 올라온 영상.</summary>
public static class OnThisDay
{
    /// <summary>최근 연도부터 고르고, 같은 연도에서는 쇼츠를 뒤에 둔다. 여러 가수 영상은 뺀다.</summary>
    /// <param name="videos">최신순으로 정렬된 영상.</param>
    public static IReadOnlyList<(Video Video, int YearsAgo)> Select(IEnumerable<Video> videos, DateTimeOffset now)
    {
        var today = KoreanTime.From(now);
        return
        [
            .. videos
                .Where(v => !v.IsVariousArtists)
                .Select(v => (Video: v, Date: KoreanTime.From(v.PublishedAt)))
                .Where(x => x.Date.Year < today.Year && x.Date.Month == today.Month && x.Date.Day == today.Day)
                .Select(x => (x.Video, YearsAgo: today.Year - x.Date.Year))
                .OrderBy(x => x.YearsAgo)
                .ThenBy(x => x.Video.Type == VideoType.Short),
        ];
    }
}
