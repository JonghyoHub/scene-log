using SceneLog.Collector;
using SceneLog.Core;

namespace SceneLog.Tests;

public class PushNoticeTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void 새_영상이_하나면_그_영상으로_보낸다()
    {
        var notice = PushNotice.ForNewVideos(Catalog(Video("a")), Catalog(Video("a"), Video("b")), Now);

        Assert.Equal(new PushNotice("리센느 새 영상", "제목 b", "watch/b"), notice);
    }

    [Fact]
    public void 새_영상이_여럿이면_최신_영상_이름으로_묶는다()
    {
        var notice = PushNotice.ForNewVideos(Catalog(), Catalog(Video("a", hoursAgo: 3), Video("b", hoursAgo: 1)), Now);

        Assert.Equal(new PushNotice("리센느 새 영상 2개", "제목 b 외 1개", ""), notice);
    }

    [Fact]
    public void 이미_배포했거나_오래됐거나_공식이_아니면_보내지_않는다()
    {
        var current = Catalog(Video("a"), Video("b", hoursAgo: 49), Video("c", source: VideoSource.Variety));

        Assert.Null(PushNotice.ForNewVideos(Catalog(Video("a")), current, Now));
    }

    [Fact]
    public void 한_줄로_쓰고_그대로_읽는다()
    {
        var notice = new PushNotice("제목", "첫 줄\n\"둘째\" 줄", "watch/a");

        Assert.DoesNotContain('\n', notice.ToJson());
        Assert.Equal(notice, PushNotice.Parse(notice.ToJson()));
    }

    private static VideoCatalog Catalog(params Video[] videos) => new() { GeneratedAt = Now, Videos = videos };

    private static Video Video(string id, int hoursAgo = 1, VideoSource source = VideoSource.Official) => new()
    {
        Id = id,
        Title = $"제목 {id}",
        ChannelId = "UC",
        ChannelTitle = "채널",
        PublishedAt = Now.AddHours(-hoursAgo),
        DurationSeconds = 60,
        Type = VideoType.Video,
        Source = source,
        Categories = [],
        Embeddable = true,
    };
}
