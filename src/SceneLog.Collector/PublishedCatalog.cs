using System.Net;
using System.Net.Http.Json;
using SceneLog.Core;

namespace SceneLog.Collector;

public static class PublishedCatalog
{
    /// <summary>
    /// 이미 배포된 목록을 읽는다. 아직 배포한 적이 없으면 null.
    /// 그 밖의 오류는 그대로 던져, 이어받을 영상이 빠진 목록이 배포되지 않게 한다.
    /// </summary>
    public static async Task<VideoCatalog?> LoadAsync(HttpClient http, Uri url)
    {
        using var response = await http.GetAsync(url);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync(CatalogJsonContext.Default.VideoCatalog);
    }
}
