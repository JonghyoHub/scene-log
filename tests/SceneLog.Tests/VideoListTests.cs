using SceneLog.Core;

namespace SceneLog.Tests;

public class VideoListTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-25T12:00:00Z");

    // 최신순
    private static readonly Video[] Videos =
    [
        Create("d", daysAgo: 0, VideoType.Video),
        Create("c", daysAgo: 1, VideoType.Short),
        Create("b", daysAgo: 2, VideoType.Video),
        Create("a", daysAgo: 30, VideoType.Video),
    ];

    [Fact]
    public void 목록에_보이는_순서대로_앞뒤_영상을_찾는다()
    {
        Assert.Equal(("c", "a"), Neighbors(new VideoList(new VideoFilter()), "b"));
        Assert.Equal(("a", "c"), Neighbors(new VideoList(new VideoFilter(), OldestFirst: true), "b"));
    }

    [Fact]
    public void 고른_조건에_없는_영상은_건너뛴다() =>
        Assert.Equal(("d", "a"), Neighbors(new VideoList(new VideoFilter { Type = VideoType.Video }), "b"));

    [Fact]
    public void 최근_일주일에서는_더_예전_영상으로_넘어가지_않는다() =>
        Assert.Equal(("c", null), Neighbors(new VideoList(new VideoFilter(), RecentDays: 7), "b"));

    [Fact]
    public void 여러_가수_영상은_전체에는_있고_최근_목록에는_그_카테고리를_골랐을_때만_있다()
    {
        var video = Create("v", daysAgo: 0, VideoType.Video) with { Categories = [VideoCategory.VariousArtists] };
        var chosen = new VideoFilter { Category = VideoCategory.VariousArtists };

        Assert.True(new VideoList(new VideoFilter()).Contains(video, Now));
        Assert.False(new VideoList(new VideoFilter(), RecentDays: 7).Contains(video, Now));
        Assert.True(new VideoList(chosen, RecentDays: 7).Contains(video, Now));
    }

    [Fact]
    public void 목록에_없는_영상은_앞뒤가_없다() =>
        Assert.Equal((null, null), Neighbors(new VideoList(new VideoFilter()), "x"));

    private static (string?, string?) Neighbors(VideoList list, string id)
    {
        var (previous, next) = list.Neighbors(Videos, id, Now);
        return (previous?.Id, next?.Id);
    }

    private static Video Create(string id, int daysAgo, VideoType type) => new()
    {
        Id = id,
        Title = id,
        ChannelId = "UC",
        ChannelTitle = "RESCENE",
        PublishedAt = Now.AddDays(-daysAgo),
        DurationSeconds = 60,
        Type = type,
        Source = VideoSource.Official,
        Categories = [VideoCategory.Other],
        Embeddable = true,
    };
}
