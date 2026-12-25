using System.Text.Json;
using System.Text.Json.Serialization;

namespace SceneLog.Core;

/// <summary>영상 하나를 실제로 재생한 시간. 건너뛴 구간과 멈춘 시간은 빼고, 다시 본 시간은 더한다.</summary>
public sealed record PlayTime
{
    /// <summary>
    /// 한국 날짜와 기기별로 쌓은 초. 키는 "2026-12-26/기기"다.
    /// 기기마다 자기 몫만 늘리므로 다른 기기의 기록과 합쳐도 빠지거나 두 번 더해지지 않는다.
    /// </summary>
    public IReadOnlyDictionary<string, double> Seconds { get; init; } = new Dictionary<string, double>();

    public static PlayTime Add(PlayTime? previous, string device, double seconds, DateTimeOffset now)
    {
        var total = new Dictionary<string, double>(previous?.Seconds ?? new Dictionary<string, double>());
        var key = $"{KoreanTime.From(now):yyyy-MM-dd}/{device}";
        total[key] = Math.Round(total.GetValueOrDefault(key) + seconds, 1);
        return new PlayTime { Seconds = total };
    }

    /// <summary>값은 늘기만 하므로 같은 키는 큰 쪽이 나중 기록이다.</summary>
    public static PlayTime? Merge(PlayTime? a, PlayTime? b)
    {
        if (a is null || b is null) return a ?? b;
        return new PlayTime
        {
            Seconds = a.Seconds.Concat(b.Seconds)
                .GroupBy(s => s.Key, s => s.Value)
                .ToDictionary(g => g.Key, g => g.Max()),
        };
    }

    // 동기화할 때 바뀐 기록인지 견주므로 내용으로 비교한다.
    public bool Equals(PlayTime? other) =>
        other is not null
        && Seconds.Count == other.Seconds.Count
        && Seconds.All(s => other.Seconds.TryGetValue(s.Key, out var value) && value == s.Value);

    public override int GetHashCode() =>
        Seconds.Aggregate(0, (hash, s) => hash ^ HashCode.Combine(s.Key, s.Value));
}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(PlayTime))]
public sealed partial class PlayTimeJsonContext : JsonSerializerContext;
