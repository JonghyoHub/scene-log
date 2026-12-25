namespace SceneLog.Web.Services;

/// <summary>즐겨찾기를 이 브라우저에 저장한다. 여러 탭이 서로 덮어쓰지 않도록 영상마다 따로 저장한다.</summary>
public sealed class FavoriteStore(BrowserStorage storage, TimeProvider time)
{
    private const string Prefix = "scenelog.favorite.";

    private readonly HashSet<string> _ids = [];

    /// <summary>즐겨찾기가 바뀐 영상의 ID를 알린다.</summary>
    public event Action<string>? Changed;

    public IReadOnlySet<string> Ids => _ids;

    /// <summary>다른 탭에서 바뀐 것까지 다시 읽는다.</summary>
    public void Reload()
    {
        if (storage.ReadAll(Prefix) is not { } saved) return;
        _ids.Clear();
        _ids.UnionWith(saved.Keys);
    }

    public void Toggle(string videoId)
    {
        if (_ids.Remove(videoId))
        {
            storage.Remove(Prefix + videoId);
        }
        else
        {
            _ids.Add(videoId);
            storage.Set(Prefix + videoId, time.GetUtcNow().ToString("O"));
        }
        Changed?.Invoke(videoId);
    }
}
