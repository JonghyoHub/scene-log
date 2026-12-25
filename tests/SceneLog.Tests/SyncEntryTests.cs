using System.Text.Json;
using SceneLog.Core;

namespace SceneLog.Tests;

public class SyncEntryTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.Parse("2026-12-26T12:00:00Z");

    private static DateTimeOffset At(int minutes) => Start.AddMinutes(minutes);

    private static WatchRecord Watching(double position, int minutes, WatchRecord? previous = null) =>
        WatchRecord.Advance(previous, position, 600, ended: false, At(minutes));

    private static WatchRecord Completed(int minutes) =>
        WatchRecord.Advance(null, 600, 600, ended: true, At(minutes));

    /// <summary>어느 기기에서 합쳐도 결과가 같아야 한다.</summary>
    private static WatchRecord Merge(WatchRecord a, WatchRecord b)
    {
        var merged = WatchRecord.Merge(a, b)!;
        Assert.Equal(merged, WatchRecord.Merge(b, a));
        Assert.Equal(merged, WatchRecord.Merge(merged, a));
        Assert.Equal(merged, WatchRecord.Merge(merged, b));
        return merged;
    }

    [Fact]
    public void 나중에_본_위치를_따른다() =>
        Assert.Equal(200, Merge(Watching(300, 1), Watching(200, 2)).PositionSeconds);

    [Fact]
    public void 다른_기기에서_완료했으면_나중에_다시_봐도_완료로_남는다()
    {
        var merged = Merge(Completed(1), Watching(100, 2));

        Assert.True(merged.Completed);
        Assert.Equal(100, merged.PositionSeconds);
    }

    [Fact]
    public void 미시청으로_바꾸면_그_전의_완료_기록이_되살아나지_않는다() =>
        Assert.True(Merge(Completed(1), WatchRecord.Clear(At(2))).IsCleared);

    [Fact]
    public void 미시청으로_바꾸고_다시_보기_시작해도_그_전의_완료_기록은_무시한다()
    {
        var watchingAgain = Watching(50, 3, previous: WatchRecord.Clear(At(2)));

        var merged = Merge(Completed(1), watchingAgain);

        Assert.False(merged.Completed);
        Assert.False(merged.IsCleared);
    }

    [Fact]
    public void 미시청으로_바꾼_뒤에_완료하면_완료로_남는다()
    {
        var merged = Merge(WatchRecord.Clear(At(1)), Completed(2));

        Assert.True(merged.Completed);
        Assert.False(merged.IsCleared);
    }

    [Fact]
    public void 시각이_같아도_순서와_상관없이_같은_결과가_나온다() =>
        Assert.Equal(300, Merge(Watching(300, 1), Watching(200, 1)).PositionSeconds);

    [Fact]
    public void 표시는_나중에_바꾼_쪽을_따른다()
    {
        var on = new VideoMark(true, At(1));
        var off = new VideoMark(false, At(2));

        Assert.Equal(off, VideoMark.Merge(on, off));
        Assert.Equal(off, VideoMark.Merge(off, on));
        Assert.Equal(on, VideoMark.Merge(on, null));
    }

    [Fact]
    public void 표시를_저장한_형식_그대로_다시_읽는다()
    {
        var on = new VideoMark(true, At(1));
        var off = new VideoMark(false, At(1));

        Assert.Equal(on, VideoMark.Parse(on.Format()));
        Assert.Equal(off, VideoMark.Parse(off.Format()));
    }

    [Fact]
    public void 예전에_저장한_표시와_시청_기록도_읽는다()
    {
        Assert.Equal(new VideoMark(true, Start), VideoMark.Parse("2026-12-26T12:00:00.0000000+00:00"));

        var record = JsonSerializer.Deserialize(
            """{"positionSeconds":12.5,"completed":false,"updatedAt":"2026-12-26T12:00:00+00:00"}""",
            WatchJsonContext.Default.WatchRecord)!;

        Assert.Equal(12.5, record.PositionSeconds);
        Assert.False(record.IsCleared);
    }

    [Fact]
    public void 서버를_거쳐도_기록이_그대로다()
    {
        // 다르게 읽히면 바뀐 기록으로 보고 매번 다시 올리게 된다.
        var entry = new SyncEntry
        {
            Watch = Watching(123.456789, 1, WatchRecord.Clear(Start.AddTicks(1234567))),
            Favorite = new VideoMark(true, Start.AddTicks(7654321)),
            Played = PlayTime.Add(PlayTime.Add(null, "pc", 12.34, Start), "phone", 300, Start),
        };
        var page = new SyncPage("1:2", new() { ["abc"] = entry });

        var json = JsonSerializer.Serialize(page, SyncJsonContext.Default.SyncPage);

        Assert.DoesNotContain("hidden", json);
        Assert.Equal(entry, JsonSerializer.Deserialize(json, SyncJsonContext.Default.SyncPage)!.Videos["abc"]);
    }
}
