using System.Text.Json;
using Google.Apis.Auth.OAuth2.Responses;
using Microsoft.Extensions.Configuration;
using SceneLog.Collector;
using SceneLog.Core;

// 사용법: SceneLog.Collector [설정 파일] [출력 파일] [백업 파일]
// 백업 파일을 주면 배포된 목록 대신 백업에서 앞서 찾은 영상을 이어받는다.
// 알림 보내기: SceneLog.Collector notify [알림 JSON]
// 로컬은 user-secrets, GitHub Actions는 환경 변수 YouTube__ApiKey, Firebase__ServiceAccount를 쓴다.
var settings = new ConfigurationBuilder()
    .AddUserSecrets<Program>(optional: true)
    .AddEnvironmentVariables()
    .Build();
if (args is ["notify", var noticeJson]) return await NotifyAsync(noticeJson, settings["Firebase:ServiceAccount"]);

var configPath = args.ElementAtOrDefault(0) ?? "config/collector.json";
var outputPath = args.ElementAtOrDefault(1) ?? "src/SceneLog.Web/wwwroot/data/videos.json";
var backupPath = args.ElementAtOrDefault(2);

var apiKey = settings["YouTube:ApiKey"];
if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.Error.WriteLine("YouTube:ApiKey가 없습니다. user-secrets나 환경 변수 YouTube__ApiKey에 넣어 주세요.");
    return 1;
}

try
{
    using var http = new HttpClient();
    var youTube = new YouTubeClient(http, apiKey);
    var config = CollectorConfig.Load(configPath);

    VideoCatalog? published = null;
    if (backupPath is not null)
    {
        published = await PublishedCatalog.LoadBackupAsync(backupPath);
    }
    else if (config.Watch?.PublishedUrl is { } publishedUrl)
    {
        // API 키 헤더가 다른 서버로 가지 않도록 따로 만든다.
        using var publishedHttp = new HttpClient();
        published = await PublishedCatalog.LoadAsync(publishedHttp, publishedUrl);
    }

    var collector = new VideoCollector(youTube, config, TimeProvider.System, published);
    var catalog = await collector.CollectAsync();
    foreach (var warning in collector.Warnings) Console.WriteLine($"::warning::{warning}");

    // 쓰다가 멈춰도 기존 파일이 깨지지 않도록 임시 파일에 쓴 뒤 바꾼다.
    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);
    var temporaryPath = outputPath + ".tmp";
    await using (var stream = File.Create(temporaryPath))
    {
        await JsonSerializer.SerializeAsync(stream, catalog, CatalogJsonContext.Default.VideoCatalog);
    }
    File.Move(temporaryPath, outputPath, overwrite: true);

    // 알림은 배포가 끝난 뒤에 보내므로 내용만 남긴다. 복구할 때는 예전 목록과 견주게 되므로 만들지 않는다.
    if (settings["Notification:Path"] is { Length: > 0 } noticePath && published is not null && backupPath is null
        && PushNotice.ForNewVideos(published, catalog, catalog.GeneratedAt) is { } notice)
    {
        await File.WriteAllTextAsync(noticePath, notice.ToJson());
    }

    Console.WriteLine($"영상 {catalog.Videos.Count}개, API 호출 {youTube.CallCount}회(검색 {youTube.SearchCount}회) -> {outputPath}");
    PrintCounts("유형", catalog.Videos.GroupBy(v => v.Type));
    PrintCounts("출처", catalog.Videos.GroupBy(v => v.Source));
    PrintCounts("멤버", catalog.Videos.SelectMany(v => v.Members).GroupBy(m => m));
    PrintCounts("곡", catalog.Videos.SelectMany(v => v.Songs).GroupBy(s => s));
    PrintCounts("카테고리", catalog.Videos.SelectMany(v => v.Categories).GroupBy(c => c));
    return 0;
}
catch (Exception e) when (e is HttpRequestException or InvalidOperationException or IOException or JsonException)
{
    Console.Error.WriteLine($"수집 실패: {e.Message}");
    return 1;
}

static async Task<int> NotifyAsync(string noticeJson, string? serviceAccount)
{
    if (string.IsNullOrWhiteSpace(serviceAccount))
    {
        Console.WriteLine("::warning::Firebase:ServiceAccount가 없어 알림을 보내지 않았습니다.");
        return 0;
    }

    try
    {
        using var http = new HttpClient();
        var sender = await PushSender.ConnectAsync(http, serviceAccount);
        var sent = await sender.SendAsync(PushNotice.Parse(noticeJson));
        foreach (var warning in sender.Warnings) Console.WriteLine($"::warning::{warning}");
        Console.WriteLine($"알림을 기기 {sent}대에 보냈습니다.");
        return 0;
    }
    catch (Exception e) when (e is HttpRequestException or InvalidOperationException or JsonException or TokenResponseException)
    {
        Console.Error.WriteLine($"알림 실패: {e.Message}");
        return 1;
    }
}

static void PrintCounts<TKey, TItem>(string label, IEnumerable<IGrouping<TKey, TItem>> groups) =>
    Console.WriteLine($"{label}: {string.Join(", ", groups.OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}"))}");
