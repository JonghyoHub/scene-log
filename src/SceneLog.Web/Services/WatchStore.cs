using System.Text.Json;
using Microsoft.JSInterop;
using SceneLog.Core;

namespace SceneLog.Web.Services;

/// <summary>
/// 시청 기록을 이 브라우저에 저장한다.
/// 여러 탭에서 봐도 서로의 기록을 덮어쓰지 않도록 영상마다 따로 저장한다.
/// </summary>
public sealed class WatchStore(IJSRuntime js, TimeProvider time)
{
    private const string Prefix = "scenelog.watch.";

    // Blazor WebAssembly에서는 항상 동기 호출을 쓸 수 있다. 페이지를 닫는 순간에도 저장하려면 동기여야 한다.
    private readonly IJSInProcessRuntime _js = (IJSInProcessRuntime)js;
    private Dictionary<string, WatchRecord> _records = [];

    /// <summary>다른 탭에서 바뀐 기록까지 다시 읽는다.</summary>
    public void Reload()
    {
        try
        {
            var records = new Dictionary<string, WatchRecord>();
            var count = _js.GetValue<int>("localStorage.length");
            for (var i = 0; i < count; i++)
            {
                var key = _js.Invoke<string?>("localStorage.key", i);
                if (key?.StartsWith(Prefix, StringComparison.Ordinal) != true) continue;
                if (Parse(_js.Invoke<string?>("localStorage.getItem", key)) is { } record)
                    records[key[Prefix.Length..]] = record;
            }
            _records = records;
        }
        catch (JSException)
        {
            // 저장소가 막힌 브라우저에서는 열려 있는 동안만 기억한다.
        }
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
        TryWrite(() => _js.InvokeVoid("localStorage.removeItem", Prefix + videoId));
    }

    private void Save(string videoId, WatchRecord record)
    {
        _records[videoId] = record;
        var json = JsonSerializer.Serialize(record, WatchJsonContext.Default.WatchRecord);
        TryWrite(() => _js.InvokeVoid("localStorage.setItem", Prefix + videoId, json));
    }

    private static void TryWrite(Action write)
    {
        try
        {
            write();
        }
        catch (JSException)
        {
            // 저장 공간이 없거나 막혀 있어도 재생은 계속한다.
        }
    }

    private static WatchRecord? Parse(string? json)
    {
        try
        {
            return json is null ? null : JsonSerializer.Deserialize(json, WatchJsonContext.Default.WatchRecord);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
