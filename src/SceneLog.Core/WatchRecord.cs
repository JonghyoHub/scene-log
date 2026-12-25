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
        };
    }
}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(WatchRecord))]
public sealed partial class WatchJsonContext : JsonSerializerContext;
