using System.Text.Json;
using SceneLog.Core;

namespace SceneLog.Tests;

public class PlayTimeTests
{
    // 한국 시간으로 12월 26일 23시 59분.
    private static readonly DateTimeOffset BeforeMidnight = DateTimeOffset.Parse("2026-12-26T14:59:00Z");

    [Fact]
    public void 한국_날짜별로_쌓는다()
    {
        var played = PlayTime.Add(null, "pc", 5, BeforeMidnight);
        played = PlayTime.Add(played, "pc", 5.2, BeforeMidnight.AddSeconds(5));
        played = PlayTime.Add(played, "pc", 3, BeforeMidnight.AddMinutes(1));

        Assert.Equal(2, played.Seconds.Count);
        Assert.Equal(10.2, played.Seconds["2026-12-26/pc"]);
        Assert.Equal(3, played.Seconds["2026-12-27/pc"]);
    }

    [Fact]
    public void 여러_기기에서_본_시간은_합쳐도_빠지거나_두_번_더해지지_않는다()
    {
        var shared = PlayTime.Add(null, "pc", 10, BeforeMidnight);
        var pc = PlayTime.Add(shared, "pc", 20, BeforeMidnight);
        var phone = PlayTime.Add(shared, "phone", 7, BeforeMidnight);

        var merged = PlayTime.Merge(pc, phone)!;

        Assert.Equal(37, merged.Seconds.Values.Sum());
        Assert.Equal(merged, PlayTime.Merge(phone, pc));
        Assert.Equal(merged, PlayTime.Merge(merged, pc));
        Assert.Equal(merged.GetHashCode(), PlayTime.Merge(phone, pc)!.GetHashCode());
        Assert.Equal(pc, PlayTime.Merge(pc, null));
        Assert.NotEqual(pc, phone);
    }

    [Fact]
    public void 저장한_형식_그대로_다시_읽는다()
    {
        var played = PlayTime.Add(null, "pc", 12.3, BeforeMidnight);

        var json = JsonSerializer.Serialize(played, PlayTimeJsonContext.Default.PlayTime);

        Assert.Equal("""{"seconds":{"2026-12-26/pc":12.3}}""", json);
        Assert.Equal(played, JsonSerializer.Deserialize(json, PlayTimeJsonContext.Default.PlayTime));
    }
}
