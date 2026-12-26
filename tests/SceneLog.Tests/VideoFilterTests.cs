using SceneLog.Core;

namespace SceneLog.Tests;

public class VideoFilterTests
{
    private static readonly Video Sample = new()
    {
        Id = "a",
        Title = "RESCENE (리센느) 'With' Dance Practice",
        ChannelId = "UC",
        ChannelTitle = "KBS Kpop",
        PublishedAt = default,
        DurationSeconds = 60,
        Type = VideoType.Video,
        Source = VideoSource.MusicShow,
        Categories = [VideoCategory.MusicShow, VideoCategory.Dance],
        Embeddable = true,
    };

    [Theory]
    [InlineData("", true)]
    [InlineData("rescene with", true)]
    [InlineData("리센느  kbs", true)]
    [InlineData("rescene 없는말", false)]
    public void 검색어를_모두_포함해야_맞는다(string search, bool expected) =>
        Assert.Equal(expected, new VideoFilter { Search = search }.Matches(Sample));

    [Fact]
    public void 시청_완료_제외만_켠_것은_찾는_중으로_보지_않는다()
    {
        var hidesCompleted = new VideoFilter { CompletedIds = new HashSet<string> { "a" } };

        Assert.False(new VideoFilter().IsSearching);
        Assert.False(hidesCompleted.IsSearching);
        Assert.True((hidesCompleted with { Search = "with" }).IsSearching);
        Assert.True(new VideoFilter { FavoriteIds = new HashSet<string>() }.IsSearching);
    }

    [Fact]
    public void 고른_조건을_모두_만족해야_맞는다()
    {
        var filter = new VideoFilter { Category = VideoCategory.Dance, Type = VideoType.Video, Source = VideoSource.MusicShow };

        Assert.True(filter.Matches(Sample));
        Assert.False((filter with { Category = VideoCategory.Vlog }).Matches(Sample));
        Assert.False((filter with { Type = VideoType.Short }).Matches(Sample));
        Assert.False((filter with { Source = VideoSource.Official }).Matches(Sample));
        Assert.True((filter with { Category = VideoCategory.Vlog }).MatchesExceptCategory(Sample));
    }

    [Fact]
    public void 멤버를_고르면_단체_영상은_뺀다()
    {
        var filter = new VideoFilter { Member = Member.Zena };

        Assert.True(filter.Matches(Sample with { Members = [Member.May, Member.Zena] }));
        Assert.False(filter.Matches(Sample with { Members = [Member.May] }));
        Assert.False(filter.Matches(Sample with { Members = Enum.GetValues<Member>() }));
        Assert.False(filter.Matches(Sample));
    }

    [Fact]
    public void 쇼츠는_쇼츠끼리_나머지는_나머지끼리_이어진다()
    {
        var shorts = Sample with { Type = VideoType.Short };
        var live = Sample with { Type = VideoType.Live };

        Assert.True(new VideoFilter().ForNeighborsOf(shorts).Matches(shorts));
        Assert.False(new VideoFilter().ForNeighborsOf(shorts).Matches(Sample));
        Assert.True(new VideoFilter().ForNeighborsOf(Sample).Matches(live));
        Assert.False(new VideoFilter().ForNeighborsOf(Sample).Matches(shorts));

        var typed = new VideoFilter { Type = VideoType.Video };
        Assert.Equal(typed, typed.ForNeighborsOf(shorts));
    }

    [Fact]
    public void 곡을_골라_볼_수_있다()
    {
        var filter = new VideoFilter { Song = "With" };

        Assert.True(filter.Matches(Sample with { Songs = ["With", "Inside Out"] }));
        Assert.False(filter.Matches(Sample));
    }

    [Fact]
    public void 즐겨찾기만_볼_수_있다()
    {
        Assert.True(new VideoFilter { FavoriteIds = new HashSet<string> { "a" } }.Matches(Sample));
        Assert.False(new VideoFilter { FavoriteIds = new HashSet<string>() }.Matches(Sample));
    }

    [Fact]
    public void 시청_완료한_영상을_뺄_수_있다()
    {
        Assert.False(new VideoFilter { CompletedIds = new HashSet<string> { "a" } }.Matches(Sample));
        Assert.True(new VideoFilter { CompletedIds = new HashSet<string>() }.Matches(Sample));
    }

    [Theory]
    [InlineData("2026-12-18T15:00:00Z", true)] // 한국 시간 19일 0시
    [InlineData("2026-12-18T14:59:59Z", false)] // 한국 시간 18일 23시 59분
    [InlineData("2026-12-25T12:00:00Z", true)]
    public void 최근_일주일은_한국_시간으로_오늘을_포함한_7일이다(string publishedAt, bool expected) =>
        Assert.Equal(expected, KoreanTime.IsRecent(
            DateTimeOffset.Parse(publishedAt), DateTimeOffset.Parse("2026-12-25T12:30:00Z")));
}
