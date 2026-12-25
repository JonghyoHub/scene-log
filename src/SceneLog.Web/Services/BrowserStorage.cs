using Microsoft.JSInterop;

namespace SceneLog.Web.Services;

/// <summary>
/// 이 브라우저의 localStorage. 저장소가 막히거나 가득 차도 화면은 계속 동작해야 하므로 실패는 무시한다.
/// </summary>
public sealed class BrowserStorage(IJSRuntime js)
{
    // Blazor WebAssembly에서는 항상 동기 호출을 쓸 수 있다. 페이지를 닫는 순간에도 저장하려면 동기여야 한다.
    private readonly IJSInProcessRuntime _js = (IJSInProcessRuntime)js;

    public string? Get(string key)
    {
        try
        {
            return _js.Invoke<string?>("localStorage.getItem", key);
        }
        catch (JSException)
        {
            return null;
        }
    }

    public void Set(string key, string value) => TryWrite(() => _js.InvokeVoid("localStorage.setItem", key, value));

    public void Remove(string key) => TryWrite(() => _js.InvokeVoid("localStorage.removeItem", key));

    /// <summary>앞부분이 prefix인 항목을 모두 읽는다. 키에서 prefix는 뺀다.</summary>
    /// <returns>저장소를 읽을 수 없으면 null.</returns>
    public Dictionary<string, string>? ReadAll(string prefix)
    {
        try
        {
            var entries = new Dictionary<string, string>();
            var count = _js.GetValue<int>("localStorage.length");
            for (var i = 0; i < count; i++)
            {
                var key = _js.Invoke<string?>("localStorage.key", i);
                if (key?.StartsWith(prefix, StringComparison.Ordinal) == true && Get(key) is { } value)
                    entries[key[prefix.Length..]] = value;
            }
            return entries;
        }
        catch (JSException)
        {
            return null;
        }
    }

    private static void TryWrite(Action write)
    {
        try
        {
            write();
        }
        catch (JSException)
        {
            // 열려 있는 동안은 각 저장 클래스가 기억하고 있다.
        }
    }
}
