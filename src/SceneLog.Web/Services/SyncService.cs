using System.Text.Json;
using Microsoft.JSInterop;
using SceneLog.Core;

namespace SceneLog.Web.Services;

public enum SyncState
{
    SignedOut,
    Syncing,
    Synced,

    /// <summary>연결하지 못했다. 다음에 바뀐 것이 있거나 화면으로 돌아오면 다시 시도한다.</summary>
    Failed,
}

/// <summary>
/// 로그인한 계정의 기록을 기기 간에 맞춘다. 기록은 늘 브라우저에 먼저 저장하고, 여기서는 바뀐 것만 주고받는다.
/// </summary>
public sealed class SyncService(
    IConfiguration configuration, IJSRuntime js, BrowserStorage storage, TimeProvider time,
    WatchStore watches, PlayTimeStore playTimes, FavoriteStore favorites, HiddenStore hidden)
{
    private const string EnabledKey = "scenelog.sync.enabled";
    private const string CursorKey = "scenelog.sync.cursor";
    private const string PendingPrefix = "scenelog.sync.pending.";

    // 값은 sync.js가 쓰고 여기서는 있는지만 본다.
    private const string DeviceKey = "scenelog.notification.device";

    // 재생 중에는 5초마다 기록이 바뀌므로 모아서 올린다.
    private static readonly TimeSpan WatchDelay = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan MarkDelay = TimeSpan.FromSeconds(2);

    private Task<IJSObjectReference>? _connection;
    private IJSObjectReference? _firebase;
    private ITimer? _timer;
    private DateTimeOffset? _dueAt;
    private Task? _running;
    private bool _again;
    private bool _started;
    private bool _enabled;
    private bool _deviceRefreshed;

    /// <summary>로그인이나 동기화 상태가 바뀌었다.</summary>
    public event Action? StateChanged;

    /// <summary>다른 기기의 기록이 들어왔다.</summary>
    public event Action? Received;

    /// <summary>Firebase 설정이 없으면 동기화 기능을 보여주지 않는다.</summary>
    public bool IsAvailable => ApiKey.Length > 0 && ProjectId.Length > 0;

    public bool IsSignedIn => _enabled;
    public SyncState State { get; private set; } = SyncState.SignedOut;
    public string? Email { get; private set; }
    public DateTimeOffset? SyncedAt { get; private set; }

    /// <summary>로그인이 풀렸거나 실패했을 때 보여줄 안내.</summary>
    public string? Message { get; private set; }

    /// <summary>알림 설정이 없으면 알림 기능을 보여주지 않는다.</summary>
    public bool CanNotify => IsAvailable && AppId.Length > 0 && MessagingSenderId.Length > 0 && VapidKey.Length > 0;

    /// <summary>이 기기로 새 영상 알림을 받는 중이다.</summary>
    public bool IsNotifying => _enabled && storage.Get(DeviceKey) is not null;

    /// <summary>알림을 켜거나 끄지 못했을 때 보여줄 안내.</summary>
    public string? NotificationMessage { get; private set; }

    /// <summary>사이트를 연 뒤의 첫 동기화. 로그인하지 않았으면 이미 끝난 상태다.</summary>
    public Task FirstSync { get; private set; } = Task.CompletedTask;

    private string ApiKey => configuration["Firebase:ApiKey"] ?? "";
    private string ProjectId => configuration["Firebase:ProjectId"] ?? "";
    private string AppId => configuration["Firebase:AppId"] ?? "";
    private string MessagingSenderId => configuration["Firebase:MessagingSenderId"] ?? "";
    private string VapidKey => configuration["Firebase:VapidKey"] ?? "";

    /// <summary>지난번에 로그인했으면 이어서 동기화한다.</summary>
    public void Start()
    {
        if (_started || !IsAvailable) return;
        _started = true;
        watches.Saved += id => MarkPending(id, WatchDelay);
        playTimes.Saved += id => MarkPending(id, WatchDelay);
        favorites.Toggled += id => MarkPending(id, MarkDelay);
        hidden.Toggled += id => MarkPending(id, MarkDelay);
        if (storage.Get(EnabledKey) is null) return;

        _enabled = true;
        FirstSync = SyncAsync();
    }

    /// <summary>로그인 창은 버튼을 누른 직후에만 열 수 있으므로 버튼을 보여줄 때 미리 연결한다.</summary>
    public async Task<bool> PrepareAsync()
    {
        try
        {
            await ConnectAsync();
            return true;
        }
        catch (JSException)
        {
            return false;
        }
    }

    public async Task SignInAsync()
    {
        Message = null;
        try
        {
            await (await ConnectAsync()).InvokeVoidAsync("signIn");
        }
        catch (JSException e)
        {
            // 창을 직접 닫은 것은 알리지 않는다.
            if (!Is(e, "auth/popup-closed-by-user") && !Is(e, "auth/cancelled-popup-request"))
            {
                Message = Is(e, "auth/popup-blocked")
                    ? "브라우저가 로그인 창을 막았어요. 팝업을 허용하고 다시 눌러 주세요."
                    : "로그인하지 못했어요. 잠시 뒤 다시 시도해 주세요.";
            }
            StateChanged?.Invoke();
            return;
        }

        ForgetProgress();
        _enabled = true;
        storage.Set(EnabledKey, "true");
        await SyncAsync();
    }

    /// <summary>이 브라우저의 기록은 그대로 두고 동기화만 멈춘다.</summary>
    public async Task SignOutAsync()
    {
        await SyncAsync();
        await DisconnectAsync(message: null);
    }

    /// <summary>서버에 있는 내 기록을 모두 지우고 로그아웃한다. 이 브라우저의 기록은 그대로 둔다.</summary>
    public async Task DeleteServerRecordsAsync()
    {
        Pause();
        if (_running is not null) await _running;
        try
        {
            await (await ConnectAsync()).InvokeVoidAsync("removeAll");
        }
        catch (JSException)
        {
            _enabled = true;
            Message = "서버 기록을 지우지 못했어요. 잠시 뒤 다시 시도해 주세요.";
            StateChanged?.Invoke();
            return;
        }
        await DisconnectAsync("서버 기록을 지우고 로그아웃했어요.");
    }

    /// <summary>이 기기의 새 영상 알림을 켜거나 끈다.</summary>
    public async Task SetNotifyingAsync(bool isOn)
    {
        NotificationMessage = null;
        try
        {
            await (await ConnectAsync()).InvokeVoidAsync(isOn ? "startNotifying" : "stopNotifying");
        }
        catch (JSException e)
        {
            NotificationMessage = Is(e, "notification-denied")
                ? "브라우저가 알림을 막고 있어요. 브라우저의 사이트 설정에서 알림을 허용하고 다시 눌러 주세요."
                : Is(e, "notification-timeout-permission")
                ? "알림 권한을 아직 받지 못했어요. 권한 창이 안 보이면 휴대폰 설정에서 크롬과 SceneLog의 알림을 허용하고 다시 눌러 주세요."
                : Is(e, "notification-unsupported") ? "이 브라우저에서는 알림을 받을 수 없어요."
                // 휴대폰에서는 콘솔을 볼 수 없으므로 원인을 함께 적는다.
                : $"알림을 {(isOn ? "켜지" : "끄지")} 못했어요. 잠시 뒤 다시 시도해 주세요. ({Reason(e)})";
        }
        StateChanged?.Invoke();
    }

    /// <summary>지금 동기화한다. 이미 하는 중이면 끝난 뒤 한 번 더 한다.</summary>
    public Task SyncAsync()
    {
        if (!_enabled) return Task.CompletedTask;
        _again = true;
        return _running ??= RunAsync();
    }

    [JSInvokable]
    public void OnPageVisibilityChanged(bool isHidden)
    {
        // 화면을 떠날 때는 올릴 것이 있을 때만, 돌아올 때는 다른 기기의 기록을 받기 위해 늘 동기화한다.
        if (!isHidden || _dueAt is not null) _ = SyncAsync();
    }

    private async Task RunAsync()
    {
        // _running이 채워진 다음에 시작해야 도중에 다시 불러도 겹치지 않는다.
        await Task.Yield();
        try
        {
            while (_again && _enabled)
            {
                _again = false;
                _dueAt = null;
                SetState(SyncState.Syncing);
                await ExchangeAsync();
                SyncedAt = time.GetUtcNow();
                Message = null;
                SetState(SyncState.Synced);
                await RefreshDeviceAsync();
            }
        }
        catch (JSException e) when (Is(e, "permission-denied"))
        {
            await DisconnectAsync("동기화가 허용되지 않은 계정이에요. 기록은 이 브라우저에만 저장돼요.");
        }
        catch (JSException e) when (Is(e, "signed-out"))
        {
            await DisconnectAsync("로그인이 풀렸어요. 계속 동기화하려면 다시 로그인해 주세요.");
        }
        catch (Exception e) when (e is JSException or JsonException)
        {
            Message = "동기화하지 못했어요. 기록은 이 브라우저에 남아 있고, 다음에 다시 시도해요.";
            SetState(SyncState.Failed);
        }
        finally
        {
            _running = null;
        }
    }

    /// <summary>사이트를 열 때 한 번, 알림을 받을 기기 정보를 새로 적는다.</summary>
    private async Task RefreshDeviceAsync()
    {
        if (_deviceRefreshed || !CanNotify || !IsNotifying) return;
        _deviceRefreshed = true;
        try
        {
            await (await ConnectAsync()).InvokeVoidAsync("refreshNotifying");
            StateChanged?.Invoke();
        }
        catch (JSException)
        {
            // 앞서 적어 둔 정보로도 대부분 받을 수 있으니 다음에 열 때 다시 한다.
        }
    }

    private async Task ExchangeAsync()
    {
        var firebase = await ConnectAsync();
        Email = await firebase.InvokeAsync<string?>("email");

        var cursor = storage.Get(CursorKey);
        var pulled = JsonSerializer.Deserialize(
            await firebase.InvokeAsync<string>("pull", cursor), SyncJsonContext.Default.SyncPage)!;

        // 다른 탭에서 바뀐 기록 위에 합친다.
        watches.Reload();
        playTimes.Reload();
        favorites.Reload();
        hidden.Reload();
        var received = false;
        foreach (var (videoId, remote) in pulled.Videos) received |= Apply(videoId, remote);
        if (received) Received?.Invoke();

        // 처음에는 서버와 다른 기록을 모두 올리고, 그 뒤에는 바뀐 것만 올린다.
        // 두 기기가 동시에 올리면 한쪽 기록이 서버에서 빠질 수 있어, 받은 것이 합친 결과와 다르면 다시 올린다.
        var pending = storage.ReadAll(PendingPrefix) ?? [];
        var changed = cursor is null
            ? AllVideoIds().Where(id => Local(id) != pulled.Videos.GetValueOrDefault(id))
            : pending.Keys.Union(pulled.Videos.Where(v => Local(v.Key) != v.Value).Select(v => v.Key));
        var outgoing = changed.ToDictionary(id => id, Local);
        if (outgoing.Count > 0)
        {
            await firebase.InvokeVoidAsync(
                "push", JsonSerializer.Serialize(new SyncPage(null, outgoing), SyncJsonContext.Default.SyncPage));
        }

        // 올리는 사이에 로그아웃했으면 진행 상황을 남기지 않는다.
        if (!_enabled) return;
        if (pulled.Cursor is not null) storage.Set(CursorKey, pulled.Cursor);
        foreach (var (videoId, stamp) in pending)
        {
            // 올리는 사이에 또 바뀐 영상은 다음에 올린다.
            if (storage.Get(PendingPrefix + videoId) == stamp) storage.Remove(PendingPrefix + videoId);
        }
    }

    private IEnumerable<string> AllVideoIds() =>
        watches.Records.Keys.Union(playTimes.Records.Keys).Union(favorites.Marks.Keys).Union(hidden.Marks.Keys);

    private SyncEntry Local(string videoId) => new()
    {
        Watch = watches.Records.GetValueOrDefault(videoId),
        Favorite = favorites.Marks.GetValueOrDefault(videoId),
        Hidden = hidden.Marks.GetValueOrDefault(videoId),
        Played = playTimes.Records.GetValueOrDefault(videoId),
    };

    private bool Apply(string videoId, SyncEntry remote)
    {
        var local = Local(videoId);
        var merged = SyncEntry.Merge(local, remote);
        if (merged == local) return false;
        if (merged.Watch is { } watch && watch != local.Watch) watches.Apply(videoId, watch);
        if (merged.Favorite is { } favorite && favorite != local.Favorite) favorites.Apply(videoId, favorite);
        if (merged.Hidden is { } hide && hide != local.Hidden) hidden.Apply(videoId, hide);
        if (merged.Played is { } played && played != local.Played) playTimes.Apply(videoId, played);
        return true;
    }

    private void MarkPending(string videoId, TimeSpan delay)
    {
        if (!_enabled) return;
        storage.Set(PendingPrefix + videoId, time.GetUtcNow().Ticks.ToString());

        var dueAt = time.GetUtcNow() + delay;
        if (_dueAt <= dueAt) return;
        _dueAt = dueAt;
        _timer ??= time.CreateTimer(_ => _ = SyncAsync(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        _timer.Change(delay, Timeout.InfiniteTimeSpan);
    }

    private async Task DisconnectAsync(string? message)
    {
        Pause();
        storage.Remove(EnabledKey);
        ForgetProgress();
        Email = null;
        SyncedAt = null;
        Message = message;
        try
        {
            if (_firebase is not null) await _firebase.InvokeVoidAsync("signOut");
        }
        catch (JSException)
        {
            // 동기화는 이미 멈췄고, 다시 로그인할 때 계정을 새로 고른다.
        }
        SetState(SyncState.SignedOut);
    }

    private void Pause()
    {
        _enabled = false;
        _dueAt = null;
        _timer?.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    /// <summary>다음 동기화 때 전체 기록을 다시 견주게 한다.</summary>
    private void ForgetProgress()
    {
        storage.Remove(CursorKey);
        foreach (var videoId in storage.ReadAll(PendingPrefix)?.Keys ?? Enumerable.Empty<string>())
            storage.Remove(PendingPrefix + videoId);
    }

    private async Task<IJSObjectReference> ConnectAsync()
    {
        _connection ??= OpenAsync();
        try
        {
            return _firebase = await _connection;
        }
        catch (JSException)
        {
            // 오프라인이었으면 다음에 다시 불러온다.
            _connection = null;
            throw;
        }
    }

    private async Task<IJSObjectReference> OpenAsync()
    {
        var module = await js.InvokeAsync<IJSObjectReference>("import", "./js/sync.js");
        return await module.InvokeAsync<IJSObjectReference>(
            "connect",
            new Dictionary<string, string>
            {
                ["apiKey"] = ApiKey,
                ["projectId"] = ProjectId,
                ["appId"] = AppId,
                ["messagingSenderId"] = MessagingSenderId,
                ["vapidKey"] = VapidKey,
            },
            DotNetObjectReference.Create(this));
    }

    private void SetState(SyncState state)
    {
        State = state;
        StateChanged?.Invoke();
    }

    /// <summary>오류 메시지에서 호출 위치를 뺀 첫 줄.</summary>
    private static string Reason(JSException e) => e.Message.Split('\n')[0].Trim();

    private static bool Is(JSException e, string code) => e.Message.Contains(code, StringComparison.Ordinal);
}
