namespace SceneLog.Web.Services;

/// <summary>영상에 켜고 끄는 표시를 이 브라우저에 저장한다. 여러 탭이 서로 덮어쓰지 않도록 영상마다 따로 저장한다.</summary>
public abstract class VideoMarkStore(BrowserStorage storage, TimeProvider time, string prefix)
{
    private readonly HashSet<string> _ids = [];

    /// <summary>표시가 바뀐 영상의 ID를 알린다.</summary>
    public event Action<string>? Changed;

    public IReadOnlySet<string> Ids => _ids;

    /// <summary>다른 탭에서 바뀐 것까지 다시 읽는다.</summary>
    public void Reload()
    {
        if (storage.ReadAll(prefix) is not { } saved) return;
        _ids.Clear();
        _ids.UnionWith(saved.Keys);
    }

    public void Toggle(string videoId)
    {
        if (_ids.Remove(videoId))
        {
            storage.Remove(prefix + videoId);
        }
        else
        {
            _ids.Add(videoId);
            storage.Set(prefix + videoId, time.GetUtcNow().ToString("O"));
        }
        Changed?.Invoke(videoId);
    }
}

public sealed class FavoriteStore(BrowserStorage storage, TimeProvider time)
    : VideoMarkStore(storage, time, "scenelog.favorite.");

/// <summary>숨긴 영상. 목록과 몰아보기에서 빠지고 관리 화면에만 나온다.</summary>
public sealed class HiddenStore(BrowserStorage storage, TimeProvider time)
    : VideoMarkStore(storage, time, "scenelog.hidden.");
