using SceneLog.Core;

namespace SceneLog.Web.Services;

/// <summary>영상에 켜고 끄는 표시를 이 브라우저에 저장한다. 여러 탭이 서로 덮어쓰지 않도록 영상마다 따로 저장한다.</summary>
public abstract class VideoMarkStore(BrowserStorage storage, TimeProvider time, string prefix)
{
    private readonly Dictionary<string, VideoMark> _marks = [];
    private readonly HashSet<string> _ids = [];

    /// <summary>직접 누르거나 다른 기기에서 받아서 표시가 바뀐 영상의 ID를 알린다.</summary>
    public event Action<string>? Changed;

    /// <summary>이 화면에서 직접 바꾼 영상의 ID를 알린다.</summary>
    public event Action<string>? Toggled;

    /// <summary>표시가 켜진 영상.</summary>
    public IReadOnlySet<string> Ids => _ids;

    /// <summary>껐던 표시까지 담은 기록.</summary>
    public IReadOnlyDictionary<string, VideoMark> Marks => _marks;

    /// <summary>다른 탭에서 바뀐 것까지 다시 읽는다.</summary>
    public void Reload()
    {
        if (storage.ReadAll(prefix) is not { } saved) return;
        _marks.Clear();
        _ids.Clear();
        foreach (var (videoId, text) in saved) Remember(videoId, VideoMark.Parse(text));
    }

    public void Toggle(string videoId)
    {
        Apply(videoId, new VideoMark(!_ids.Contains(videoId), time.GetUtcNow()));
        Toggled?.Invoke(videoId);
    }

    /// <summary>다른 기기의 기록과 합친 결과를 저장한다.</summary>
    public void Apply(string videoId, VideoMark mark)
    {
        Remember(videoId, mark);
        storage.Set(prefix + videoId, mark.Format());
        Changed?.Invoke(videoId);
    }

    private void Remember(string videoId, VideoMark mark)
    {
        _marks[videoId] = mark;
        if (mark.On) _ids.Add(videoId);
        else _ids.Remove(videoId);
    }
}

public sealed class FavoriteStore(BrowserStorage storage, TimeProvider time)
    : VideoMarkStore(storage, time, "scenelog.favorite.");

/// <summary>숨긴 영상. 목록과 몰아보기에서 빠지고 관리 화면에만 나온다.</summary>
public sealed class HiddenStore(BrowserStorage storage, TimeProvider time)
    : VideoMarkStore(storage, time, "scenelog.hidden.");
