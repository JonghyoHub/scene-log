using SceneLog.Core;

namespace SceneLog.Tests;

public class OnThisDayTests
{
    // 한국 시간으로 2026년 12월 26일 0시 30분.
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-25T15:30:00Z");

    [Fact]
    public void 지난_해_같은_한국_날짜의_영상을_최근_연도부터_쇼츠를_뒤에_두고_고른다()
    {
        Video[] videos =
        [
            Create("올해", "2026-12-25T15:10:00Z"),
            Create("다음 날", "2025-12-26T15:00:00Z"),
            Create("1년 전 쇼츠", "2025-12-26T14:59:00Z", VideoType.Short),
            Create("1년 전", "2025-12-25T15:00:00Z"),
            Create("여러 가수", "2025-12-25T15:00:00Z") with { Categories = [VideoCategory.VariousArtists] },
            Create("전날", "2025-12-25T14:59:00Z"),
            Create("2년 전", "2024-12-26T03:00:00Z"),
        ];

        var selected = OnThisDay.Select(videos, Now);

        Assert.Equal([("1년 전", 1), ("1년 전 쇼츠", 1), ("2년 전", 2)], selected.Select(x => (x.Video.Id, x.YearsAgo)));
    }

    private static Video Create(string id, string publishedAt, VideoType type = VideoType.Video) => new()
    {
        Id = id,
        Title = id,
        ChannelId = "UC",
        ChannelTitle = "RESCENE",
        PublishedAt = DateTimeOffset.Parse(publishedAt),
        DurationSeconds = 60,
        Type = type,
        Source = VideoSource.Official,
        Categories = [VideoCategory.Other],
        Embeddable = true,
    };
}
