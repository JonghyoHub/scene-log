using System.Text.Json;
using System.Text.Json.Serialization;

namespace SceneLog.Core;

public enum WatchStatus
{
    Unwatched,
    Watching,
    Completed,
}

/// <summary>영상 하나의 시청 기록. 기록이 없으면 미시청이다.</summary>
public sealed record WatchRecord
{
    // 엔딩 화면을 끝까지 보지 않아도 완료로 본다. 긴 영상은 최대 30초, 짧은 영상은 길이의 5%까지다.
    private const double EndingRatio = 0.05;
    private const double MaxEndingSeconds = 30;

    /// <summary>다음에 이어서 재생할 위치.</summary>
    public double PositionSeconds { get; init; }
    public bool Completed { get; init; }
    public required DateTimeOffset UpdatedAt { get; init; }

    /// <summary>마지막으로 직접 미시청으로 바꾼 시각. 다른 기기에 남은 그 전의 완료 기록을 무시하는 데 쓴다.</summary>
    public DateTimeOffset? ClearedAt { get; init; }

    /// <summary>미시청으로 바꾼 뒤 다시 보지 않았는지.</summary>
    [JsonIgnore]
    public bool IsCleared => ClearedAt == UpdatedAt;

    /// <summary>재생 위치를 반영한 새 기록을 만든다. 완료한 영상은 다시 봐도 완료로 남는다.</summary>
    public static WatchRecord Advance(
        WatchRecord? previous, double positionSeconds, double durationSeconds, bool ended, DateTimeOffset now)
    {
        var ending = Math.Min(durationSeconds * EndingRatio, MaxEndingSeconds);
        var finished = ended || (durationSeconds > 0 && positionSeconds >= durationSeconds - ending);
        return new WatchRecord
        {
            PositionSeconds = finished ? 0 : positionSeconds,
            Completed = finished || previous is { Completed: true },
            UpdatedAt = now,
            ClearedAt = previous?.ClearedAt,
        };
    }

    /// <summary>미시청으로 바꾼 기록.</summary>
    public static WatchRecord Clear(DateTimeOffset now) => new() { UpdatedAt = now, ClearedAt = now };

    /// <summary>나중 기록을 따르되, 완료는 그 뒤에 직접 미시청으로 바꾼 적이 없으면 유지한다.</summary>
    public static WatchRecord? Merge(WatchRecord? a, WatchRecord? b)
    {
        if (a is null || b is null) return a ?? b;

        // 시각이 같아도 어느 기기에서 합치든 결과가 같도록 위치까지 비교한다.
        var newer = (a.UpdatedAt, a.PositionSeconds).CompareTo((b.UpdatedAt, b.PositionSeconds)) >= 0 ? a : b;
        var clearedAt = a.ClearedAt is null || b.ClearedAt > a.ClearedAt ? b.ClearedAt : a.ClearedAt;
        return newer with
        {
            Completed = IsStillCompleted(a) || IsStillCompleted(b),
            ClearedAt = clearedAt,
        };

        bool IsStillCompleted(WatchRecord record) =>
            record.Completed && (clearedAt is null || record.UpdatedAt > clearedAt);
    }
}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(WatchRecord))]
public sealed partial class WatchJsonContext : JsonSerializerContext;
