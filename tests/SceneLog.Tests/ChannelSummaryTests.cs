using SceneLog.Core;

namespace SceneLog.Tests;

public class ChannelSummaryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void 채널별로_묶어_모두_모으는_채널을_먼저_보여준다()
    {
        var channels = ChannelSummary.From(
        [
            Create("m2", VideoSource.Variety, daysAgo: 1),
            Create("woni", VideoSource.Woni, daysAgo: 2),
            Create("m2", VideoSource.MusicShow, daysAgo: 3),
            Create("kbs", VideoSource.MusicShow, daysAgo: 4),
        ]);

        Assert.Equal(["woni", "m2", "kbs"], channels.Select(c => c.Id));
        Assert.Equal(2, channels[1].VideoCount);
        Assert.Equal([VideoSource.MusicShow, VideoSource.Variety], channels[1].Sources);
        Assert.Equal(Now.AddDays(-1), channels[1].LatestAt);
    }

    private static Video Create(string channel, VideoSource source, int daysAgo) => new()
    {
        Id = $"{channel}{daysAgo}",
        Title = "",
        ChannelId = channel,
        ChannelTitle = channel,
        PublishedAt = Now.AddDays(-daysAgo),
        DurationSeconds = 60,
        Type = VideoType.Video,
        Source = source,
        Categories = [],
        Embeddable = true,
    };
}
