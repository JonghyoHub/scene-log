using System.Text.Json;
using SceneLog.Core;

namespace SceneLog.Web.Services;

/// <summary>영상마다 실제로 재생한 시간을 이 브라우저에 저장한다. 미시청으로 바꿔도 본 시간은 남는다.</summary>
public sealed class PlayTimeStore(BrowserStorage storage, TimeProvider time)
{
    private const string Prefix = "scenelog.played.";
    private const string DeviceKey = "scenelog.device";

    private Dictionary<string, PlayTime> _records = [];
    private string? _device;

    /// <summary>이 화면에서 재생한 영상의 ID를 알린다.</summary>
    public event Action<string>? Saved;

    public IReadOnlyDictionary<string, PlayTime> Records => _records;

    /// <summary>다른 탭에서 바뀐 기록까지 다시 읽는다.</summary>
    public void Reload()
    {
        if (storage.ReadAll(Prefix) is not { } saved) return;
        var records = new Dictionary<string, PlayTime>();
        foreach (var (videoId, json) in saved)
        {
            if (Parse(json) is { } record) records[videoId] = record;
        }
        _records = records;
    }

    public void Add(string videoId, double seconds)
    {
        if (seconds <= 0) return;

        // 다른 탭에서 같은 영상을 봤을 수 있으므로 저장된 값에 이어서 더한다.
        var saved = storage.Get(Prefix + videoId) is { } json ? Parse(json) : null;
        var previous = PlayTime.Merge(_records.GetValueOrDefault(videoId), saved);
        Apply(videoId, PlayTime.Add(previous, Device(), seconds, time.GetUtcNow()));
        Saved?.Invoke(videoId);
    }

    /// <summary>다른 기기의 기록과 합친 결과를 저장한다.</summary>
    public void Apply(string videoId, PlayTime record)
    {
        _records[videoId] = record;
        storage.Set(Prefix + videoId, JsonSerializer.Serialize(record, PlayTimeJsonContext.Default.PlayTime));
    }

    /// <summary>기기를 구분하려고 이 브라우저에 한 번 만들어 두는 임의의 값.</summary>
    private string Device()
    {
        if (_device is not null) return _device;
        _device = storage.Get(DeviceKey);
        if (_device is null)
        {
            _device = Guid.NewGuid().ToString("N")[..8];
            storage.Set(DeviceKey, _device);
        }
        return _device;
    }

    private static PlayTime? Parse(string json)
    {
        try
        {
            return JsonSerializer.Deserialize(json, PlayTimeJsonContext.Default.PlayTime);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
