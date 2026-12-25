using System.Text.Json;
using SceneLog.Core;

namespace SceneLog.Web.Services;

/// <summary>시청 기록을 이 브라우저에 저장한다. 여러 탭이 서로 덮어쓰지 않도록 영상마다 따로 저장한다.</summary>
public sealed class WatchStore(BrowserStorage storage, TimeProvider time)
{
    private const string Prefix = "scenelog.watch.";

    private Dictionary<string, WatchRecord> _records = [];
    private readonly HashSet<string> _completedIds = [];

    /// <summary>이 화면에서 기록이 바뀐 영상의 ID를 알린다.</summary>
    public event Action<string>? Saved;

    /// <summary>미시청으로 바꾼 것까지 담은 기록.</summary>
    public IReadOnlyDictionary<string, WatchRecord> Records => _records;

    /// <summary>다 본 영상. 기록이 바뀌면 함께 바뀐다.</summary>
    public IReadOnlySet<string> CompletedIds => _completedIds;

    /// <summary>다른 탭에서 바뀐 기록까지 다시 읽는다.</summary>
    public void Reload()
    {
        if (storage.ReadAll(Prefix) is not { } saved) return;
        var records = new Dictionary<string, WatchRecord>();
        foreach (var (videoId, json) in saved)
        {
            if (Parse(json) is { } record) records[videoId] = record;
        }
        _records = records;
        _completedIds.Clear();
        _completedIds.UnionWith(records.Keys.Where(IsCompleted));
    }

    /// <returns>미시청이면 null.</returns>
    public WatchRecord? Get(string videoId) =>
        _records.GetValueOrDefault(videoId) is { IsCleared: false } record ? record : null;

    public WatchStatus GetStatus(string videoId) => Get(videoId) switch
    {
        null => WatchStatus.Unwatched,
        { Completed: true } => WatchStatus.Completed,
        _ => WatchStatus.Watching,
    };

    public void Advance(string videoId, double positionSeconds, double durationSeconds, bool ended) =>
        Save(videoId, WatchRecord.Advance(
            _records.GetValueOrDefault(videoId), positionSeconds, durationSeconds, ended, time.GetUtcNow()));

    /// <summary>멈춘 위치는 남겨 둬서, 다시 열면 그 자리부터 이어 볼 수 있다.</summary>
    public void MarkCompleted(string videoId) => Save(videoId, new WatchRecord
    {
        PositionSeconds = Get(videoId)?.PositionSeconds ?? 0,
        Completed = true,
        UpdatedAt = time.GetUtcNow(),
        ClearedAt = _records.GetValueOrDefault(videoId)?.ClearedAt,
    });

    public void MarkUnwatched(string videoId) => Save(videoId, WatchRecord.Clear(time.GetUtcNow()));

    /// <summary>다른 기기의 기록과 합친 결과를 저장한다.</summary>
    public void Apply(string videoId, WatchRecord record)
    {
        _records[videoId] = record;
        if (IsCompleted(videoId)) _completedIds.Add(videoId);
        else _completedIds.Remove(videoId);
        storage.Set(Prefix + videoId, JsonSerializer.Serialize(record, WatchJsonContext.Default.WatchRecord));
    }

    private bool IsCompleted(string videoId) => GetStatus(videoId) == WatchStatus.Completed;

    private void Save(string videoId, WatchRecord record)
    {
        Apply(videoId, record);
        Saved?.Invoke(videoId);
    }

    private static WatchRecord? Parse(string json)
    {
        try
        {
            return JsonSerializer.Deserialize(json, WatchJsonContext.Default.WatchRecord);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
