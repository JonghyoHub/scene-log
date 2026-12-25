using System.Net.Http.Json;
using System.Text.Json;
using SceneLog.Core;

namespace SceneLog.Web.Services;

/// <summary>영상 목록을 한 번만 받아 화면끼리 함께 쓴다.</summary>
public sealed class CatalogService(HttpClient http)
{
    private VideoCatalog? _catalog;

    /// <returns>불러오지 못하면 null. 다시 부르면 새로 시도한다.</returns>
    public async Task<VideoCatalog?> GetAsync()
    {
        if (_catalog is not null) return _catalog;
        try
        {
            return _catalog = await http.GetFromJsonAsync("data/videos.json", CatalogJsonContext.Default.VideoCatalog);
        }
        catch (Exception e) when (e is HttpRequestException or JsonException)
        {
            return null;
        }
    }
}
