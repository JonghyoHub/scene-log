using SceneLog.Core;

namespace SceneLog.Tests;

public class ContinueWatchingTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-26T12:00:00Z");

    [Fact]
    public void 보다_만_영상을_최근에_본_순서로_고른다()
    {
        var records = new Dictionary<string, WatchRecord>
        {
            ["예전"] = Watched(position: 10, minutesAgo: 60),
            ["방금"] = Watched(position: 20, minutesAgo: 1),
            ["완료"] = Watched(position: 30, minutesAgo: 2) with { Completed = true },
            ["미시청으로"] = WatchRecord.Clear(Now),
            ["쇼츠"] = Watched(position: 5, minutesAgo: 3),
            ["여러 가수"] = Watched(position: 5, minutesAgo: 4),
        };
        Video[] videos =
        [
            Create("예전"), Create("완료"), Create("쇼츠", VideoType.Short), Create("미시청으로"), Create("안 봄"), Create("방금"),
            Create("여러 가수") with { Categories = [VideoCategory.VariousArtists] },
        ];

        var watching = ContinueWatching.Select(videos, records.GetValueOrDefault);

        Assert.Equal(["방금", "예전"], watching.Select(v => v.Id));
    }

    private static WatchRecord Watched(double position, int minutesAgo) =>
        new() { PositionSeconds = position, UpdatedAt = Now.AddMinutes(-minutesAgo) };

    private static Video Create(string id, VideoType type = VideoType.Video) => new()
    {
        Id = id,
        Title = id,
        ChannelId = "UC",
        ChannelTitle = "RESCENE",
        PublishedAt = Now,
        DurationSeconds = 60,
        Type = type,
        Source = VideoSource.Official,
        Categories = [VideoCategory.Other],
        Embeddable = true,
    };
}
