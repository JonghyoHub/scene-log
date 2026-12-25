using Microsoft.JSInterop;

namespace SceneLog.Web.Services;

/// <summary>이번 몰아보기에서 재생한 순서. 새로고침해도 남고, 탭을 닫으면 사라진다.</summary>
public sealed class BingeHistory(IJSRuntime js)
{
    private const string Key = "scenelog.binge";

    private readonly IJSInProcessRuntime _js = (IJSInProcessRuntime)js;
    private List<string>? _ids;

    private List<string> Ids => _ids ??= Read();

    public void Start()
    {
        _ids = [];
        Write();
    }

    public void Visit(string videoId)
    {
        if (Ids.Contains(videoId)) return;
        Ids.Add(videoId);
        Write();
    }

    /// <summary>재생할 수 없는 영상으로 되돌아가지 않게 뺀다.</summary>
    public void Remove(string videoId)
    {
        Ids.Remove(videoId);
        Write();
    }

    public string? Before(string videoId) => Ids.ElementAtOrDefault(Ids.IndexOf(videoId) - 1);

    public string? After(string videoId) =>
        Ids.IndexOf(videoId) is >= 0 and var index ? Ids.ElementAtOrDefault(index + 1) : null;

    private List<string> Read()
    {
        try
        {
            var saved = _js.Invoke<string?>("sessionStorage.getItem", Key);
            return [.. (saved ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)];
        }
        catch (JSException)
        {
            return [];
        }
    }

    private void Write()
    {
        try
        {
            _js.InvokeVoid("sessionStorage.setItem", Key, string.Join(',', Ids));
        }
        catch (JSException)
        {
            // 저장소가 막힌 브라우저에서는 열려 있는 동안만 기억한다.
        }
    }
}
