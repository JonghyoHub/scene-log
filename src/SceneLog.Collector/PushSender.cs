using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Google.Apis.Auth.OAuth2;

namespace SceneLog.Collector;

/// <summary>알림을 켠 기기를 Firestore에서 읽어 Firebase로 알림을 보낸다.</summary>
/// <param name="http">서비스 계정의 인증 헤더가 들어 있어야 한다.</param>
public sealed class PushSender(HttpClient http, string projectId)
{
    private const string FirestoreUrl = "https://firestore.googleapis.com/v1/";

    private readonly List<string> _warnings = [];

    /// <summary>일부 기기에만 보내지 못한 문제.</summary>
    public IReadOnlyList<string> Warnings => _warnings;

    /// <param name="serviceAccount">Firebase 콘솔에서 받은 서비스 계정 키의 JSON.</param>
    public static async Task<PushSender> ConnectAsync(HttpClient http, string serviceAccount)
    {
        var account = CredentialFactory.FromJson<ServiceAccountCredential>(serviceAccount);
        var token = await account.ToGoogleCredential()
            .CreateScoped("https://www.googleapis.com/auth/datastore", "https://www.googleapis.com/auth/firebase.messaging")
            .UnderlyingCredential.GetAccessTokenForRequestAsync();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return new PushSender(http, account.ProjectId);
    }

    /// <returns>보낸 기기 수.</returns>
    public async Task<int> SendAsync(PushNotice notice)
    {
        var sent = 0;
        foreach (var (name, token) in await GetDevicesAsync())
        {
            using var response = await http.PostAsJsonAsync(
                $"https://fcm.googleapis.com/v1/projects/{projectId}/messages:send",
                new
                {
                    message = new
                    {
                        token,
                        data = new { title = notice.Title, body = notice.Body, url = notice.Url },
                        // 꺼져 있던 기기에는 하루가 지나면 보내지 않는다.
                        webpush = new { headers = new { Urgency = "high", TTL = "86400" } },
                    },
                },
                JsonSerializerOptions.Default);
            if (response.IsSuccessStatusCode)
            {
                sent++;
            }
            else if (response.StatusCode == HttpStatusCode.NotFound)
            {
                // 앱을 지웠거나 알림을 막은 기기다.
                using var deleted = await http.DeleteAsync(FirestoreUrl + name);
                if (!deleted.IsSuccessStatusCode) _warnings.Add($"사라진 기기를 지우지 못했습니다({(int)deleted.StatusCode}).");
            }
            else
            {
                _warnings.Add($"기기 하나에 알림을 보내지 못했습니다({(int)response.StatusCode}).");
            }
        }
        return sent;
    }

    private async Task<List<(string Name, string Token)>> GetDevicesAsync()
    {
        using var response = await http.PostAsJsonAsync(
            $"{FirestoreUrl}projects/{projectId}/databases/(default)/documents:runQuery",
            new { structuredQuery = new { from = new[] { new { collectionId = "devices", allDescendants = true } } } });
        response.EnsureSuccessStatusCode();
        var rows = await response.Content.ReadFromJsonAsync<JsonElement>();

        // 기기가 하나도 없으면 document가 없는 줄만 온다.
        var devices = new List<(string, string)>();
        foreach (var row in rows.EnumerateArray())
        {
            if (row.TryGetProperty("document", out var document)
                && document.TryGetProperty("fields", out var fields)
                && fields.TryGetProperty("token", out var token)
                && token.TryGetProperty("stringValue", out var value))
            {
                devices.Add((document.GetProperty("name").GetString()!, value.GetString()!));
            }
        }
        return devices;
    }
}
