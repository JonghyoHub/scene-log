namespace SceneLog.Core;

/// <summary>날짜는 보는 기기의 시간대와 상관없이 한국 시간으로 다룬다.</summary>
public static class KoreanTime
{
    /// <summary>목록의 "최근 일주일".</summary>
    public const int WeekDays = 7;

    private static readonly TimeSpan Offset = TimeSpan.FromHours(9);

    public static DateTimeOffset From(DateTimeOffset time) => time.ToOffset(Offset);

    /// <summary>오늘을 포함한 최근 며칠 안에 게시됐는지 확인한다.</summary>
    public static bool IsRecent(DateTimeOffset publishedAt, DateTimeOffset now, int days = WeekDays) =>
        From(publishedAt).Date > From(now).Date.AddDays(-days);
}
