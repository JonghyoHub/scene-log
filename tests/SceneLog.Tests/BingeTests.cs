using SceneLog.Core;

namespace SceneLog.Tests;

public class BingeTests
{
    // 최신순
    private static readonly Video[] Videos =
    [
        Create("5", VideoType.Video),
        Create("4", VideoType.Short),
        Create("3", VideoType.Video, embeddable: false),
        Create("2", VideoType.Live),
        Create("1", VideoType.Video),
    ];

    private static readonly VideoFilter All = new();
    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch.AddDays(9);

    [Fact]
    public void 쇼츠와_재생_제한_영상을_빼고_오래된순으로_재생한다() =>
        Assert.Equal(["1", "2", "5"], Play(new Binge(OldestFirst(All), IncludeShorts: false)));

    [Fact]
    public void 쇼츠를_포함하면_게시일_순서대로_섞는다() =>
        Assert.Equal(["1", "2", "4", "5"], Play(new Binge(OldestFirst(All), IncludeShorts: true)));

    [Fact]
    public void 유형을_쇼츠로_고르면_설정과_상관없이_쇼츠를_재생한다() =>
        Assert.Equal(["4"], Play(new Binge(OldestFirst(All with { Type = VideoType.Short }), IncludeShorts: false)));

    [Fact]
    public void 완료한_영상은_빠진다() =>
        Assert.Equal(["2", "5"], Play(new Binge(OldestFirst(All), IncludeShorts: false), completed: "1"));

    [Fact]
    public void 완료한_영상도_포함할_수_있다()
    {
        var binge = new Binge(OldestFirst(All), IncludeShorts: false, IncludeCompleted: true);

        Assert.Equal(["1", "2", "5"], Play(binge, completed: "2"));
        Assert.Equal(["2", "5"], Play(binge, completed: "2", afterId: "1"));
    }

    [Fact]
    public void 지금_영상_다음부터_이어진다()
    {
        var binge = new Binge(OldestFirst(All), IncludeShorts: false);

        Assert.Equal(["5"], Play(binge, afterId: "2"));
        Assert.Equal(["5"], Play(binge, afterId: "3"));
        Assert.Empty(Play(binge, afterId: "5"));
    }

    [Fact]
    public void 최신순으로도_이어_볼_수_있다()
    {
        var binge = new Binge(new VideoList(All), IncludeShorts: false);

        Assert.Equal(["5", "2", "1"], Play(binge));
        Assert.Equal(["1"], Play(binge, afterId: "2"));
    }

    [Fact]
    public void 최근_며칠만_이어_볼_수_있다()
    {
        Assert.Equal(["4", "5"], Play(Recent(7)));
        Assert.Equal(["2", "4", "5"], Play(Recent(8)));

        static Binge Recent(int days) =>
            new(new VideoList(All, RecentDays: days, OldestFirst: true), IncludeShorts: true);
    }

    [Fact]
    public void 여러_가수_영상은_그_카테고리를_골랐을_때만_재생한다()
    {
        Video[] videos = [Create("6", VideoType.Video) with { Categories = [VideoCategory.VariousArtists] }, .. Videos];

        Assert.Equal(["1", "2", "5"], PlayAll(All));
        Assert.Equal(["6"], PlayAll(All with { Category = VideoCategory.VariousArtists }));

        IEnumerable<string> PlayAll(VideoFilter filter) =>
            new Binge(OldestFirst(filter), IncludeShorts: false).Remaining(videos, _ => false, Now).Select(v => v.Id);
    }

    private static VideoList OldestFirst(VideoFilter filter) => new(filter, OldestFirst: true);

    private static IEnumerable<string> Play(Binge binge, string? completed = null, string? afterId = null) =>
        binge.Remaining(Videos, id => id == completed, Now, afterId).Select(v => v.Id);

    private static Video Create(string id, VideoType type, bool embeddable = true) => new()
    {
        Id = id,
        Title = id,
        ChannelId = "UC",
        ChannelTitle = "RESCENE",
        PublishedAt = DateTimeOffset.UnixEpoch.AddDays(int.Parse(id)),
        DurationSeconds = 60,
        Type = type,
        Source = VideoSource.Official,
        Categories = [VideoCategory.Other],
        Embeddable = embeddable,
    };
}
