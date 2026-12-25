using System.Text.Json;
using System.Text.Json.Serialization;

namespace SceneLog.Core;

/// <summary>기기 간에 맞추는 영상 하나의 기록.</summary>
public sealed record SyncEntry
{
    public WatchRecord? Watch { get; init; }
    public VideoMark? Favorite { get; init; }
    public VideoMark? Hidden { get; init; }
    public PlayTime? Played { get; init; }

    public static SyncEntry Merge(SyncEntry a, SyncEntry b) => new()
    {
        Watch = WatchRecord.Merge(a.Watch, b.Watch),
        Favorite = VideoMark.Merge(a.Favorite, b.Favorite),
        Hidden = VideoMark.Merge(a.Hidden, b.Hidden),
        Played = PlayTime.Merge(a.Played, b.Played),
    };
}

/// <summary>서버에서 받은 기록.</summary>
/// <param name="Cursor">다음에는 이 뒤에 바뀐 것만 받는다. 받은 기록이 없으면 null.</param>
public sealed record SyncPage(string? Cursor, Dictionary<string, SyncEntry> Videos);

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(SyncPage))]
public sealed partial class SyncJsonContext : JsonSerializerContext;
