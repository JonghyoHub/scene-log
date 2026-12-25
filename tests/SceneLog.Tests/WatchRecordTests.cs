using SceneLog.Core;

namespace SceneLog.Tests;

public class WatchRecordTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-25T12:00:00Z");

    [Theory]
    [InlineData(5, 10, false)] // 짧은 쇼츠는 절반만 보고 완료되지 않는다
    [InlineData(9.6, 10, true)]
    [InlineData(569, 600, false)]
    [InlineData(570, 600, true)]
    [InlineData(7100, 7200, false)] // 긴 라이브는 마지막 30초부터
    [InlineData(7170, 7200, true)]
    [InlineData(3, 0, false)] // 길이를 아직 모를 때
    public void 끝부분에_닿으면_완료된다(double position, double duration, bool completed)
    {
        var record = WatchRecord.Advance(null, position, duration, ended: false, Now);

        Assert.Equal(completed, record.Completed);
        Assert.Equal(completed ? 0 : position, record.PositionSeconds);
    }

    [Fact]
    public void 종료_신호를_받으면_완료된다() =>
        Assert.True(WatchRecord.Advance(null, 0, 0, ended: true, Now).Completed);

    [Fact]
    public void 완료한_영상을_다시_봐도_완료로_남고_위치를_기억한다()
    {
        var completed = WatchRecord.Advance(null, 600, 600, ended: true, Now);

        var again = WatchRecord.Advance(completed, 100, 600, ended: false, Now);

        Assert.True(again.Completed);
        Assert.Equal(100, again.PositionSeconds);
    }
}
