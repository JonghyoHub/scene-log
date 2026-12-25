using System.Text.Json;
using SceneLog.Core;

namespace SceneLog.Web.Services;

/// <summary>시청 기록을 이 브라우저에 저장한다. 여러 탭이 서로 덮어쓰지 않도록 영상마다 따로 저장한다.</summary>
public sealed class WatchStore(BrowserStorage storage, TimeProvider time)
{
    private const string Prefix = "scenelog.watch.";

    private Dictionary<string, WatchRecord> _records = [];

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
    }

    public WatchRecord? Get(string videoId) => _records.GetValueOrDefault(videoId);

    public WatchStatus GetStatus(string videoId) => Get(videoId) switch
    {
        null => WatchStatus.Unwatched,
        { Completed: true } => WatchStatus.Completed,
        _ => WatchStatus.Watching,
    };

    public void Advance(string videoId, double positionSeconds, double durationSeconds, bool ended) =>
        Save(videoId, WatchRecord.Advance(Get(videoId), positionSeconds, durationSeconds, ended, time.GetUtcNow()));

    /// <summary>멈춘 위치는 남겨 둬서, 다시 열면 그 자리부터 이어 볼 수 있다.</summary>
    public void MarkCompleted(string videoId) => Save(videoId, new WatchRecord
    {
        PositionSeconds = Get(videoId)?.PositionSeconds ?? 0,
        Completed = true,
        UpdatedAt = time.GetUtcNow(),
    });

    public void MarkUnwatched(string videoId)
    {
        _records.Remove(videoId);
        storage.Remove(Prefix + videoId);
    }

    private void Save(string videoId, WatchRecord record)
    {
        _records[videoId] = record;
        storage.Set(Prefix + videoId, JsonSerializer.Serialize(record, WatchJsonContext.Default.WatchRecord));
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
