using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SceneLog.Core;

namespace SceneLog.Collector;

/// <summary>이어받을 영상이 빠진 목록이 배포되지 않도록, 읽지 못하면 예외를 던져 수집을 멈춘다.</summary>
public static class PublishedCatalog
{
    /// <summary>이미 배포된 목록을 읽는다.</summary>
    public static async Task<VideoCatalog> LoadAsync(HttpClient http, Uri url)
    {
        using var response = await http.GetAsync(url);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new InvalidOperationException(
                $"배포된 목록이 없습니다: {url}. 사라졌으면 백업으로 복구하고, 첫 배포면 설정의 publishedUrl을 비워 주세요.");
        }
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync(CatalogJsonContext.Default.VideoCatalog)
            ?? throw new InvalidOperationException($"배포된 목록이 비어 있습니다: {url}");
    }

    /// <summary>백업해 둔 목록 파일을 읽는다.</summary>
    public static async Task<VideoCatalog> LoadBackupAsync(string path)
    {
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync(stream, CatalogJsonContext.Default.VideoCatalog)
            ?? throw new InvalidOperationException($"백업한 목록이 비어 있습니다: {path}");
    }
}
