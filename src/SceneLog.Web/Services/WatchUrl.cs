using Microsoft.AspNetCore.Components;
using SceneLog.Core;

namespace SceneLog.Web.Services;

/// <summary>어떤 목록이나 몰아보기에서 열었는지 주소에 담아, 새로고침해도 이전과 다음 영상이 유지되게 한다.</summary>
public static class WatchUrl
{
    public static string For(NavigationManager navigation, string videoId, VideoList list) =>
        Build(navigation, videoId, list, []);

    public static string For(NavigationManager navigation, string videoId, Binge binge) =>
        Build(navigation, videoId, binge.List, new()
        {
            ["binge"] = true,
            ["shorts"] = TrueOrNone(binge.IncludeShorts),
            ["completed"] = TrueOrNone(binge.IncludeCompleted),
        });

    public static VideoFilter ParseFilter(
        string? category, string? member, string? song, string? type, string? source, string? search,
        IReadOnlySet<string>? favoriteIds, IReadOnlySet<string>? completedIds) => new()
    {
        Category = ParseEnum<VideoCategory>(category),
        Member = ParseEnum<Member>(member),
        Song = SongClassifier.All.FirstOrDefault(s => s == song),
        Type = ParseEnum<VideoType>(type),
        Source = ParseEnum<VideoSource>(source),
        Search = search ?? "",
        FavoriteIds = favoriteIds,
        CompletedIds = completedIds,
    };

    /// <summary>범위를 벗어난 값은 전체로 본다.</summary>
    public static int? ParseRecentDays(string? text) =>
        int.TryParse(text, out var days) && days is > 0 and <= VideoList.MaxRecentDays ? days : null;

    private static string Build(
        NavigationManager navigation, string videoId, VideoList list, Dictionary<string, object?> query)
    {
        query["recent"] = list.RecentDays;
        query["oldest"] = TrueOrNone(list.OldestFirst);
        AddFilter(query, list.Filter);
        return navigation.GetUriWithQueryParameters($"watch/{videoId}", query);
    }

    /// <summary>ParseFilter로 다시 읽을 수 있게 담는다.</summary>
    public static void AddFilter(Dictionary<string, object?> query, VideoFilter filter)
    {
        query["category"] = filter.Category?.ToString();
        query["member"] = filter.Member?.ToString();
        query["song"] = filter.Song;
        query["type"] = filter.Type?.ToString();
        query["source"] = filter.Source?.ToString();
        query["favorites"] = TrueOrNone(filter.FavoriteIds is not null);
        query["hideCompleted"] = TrueOrNone(filter.CompletedIds is not null);
        query["q"] = filter.Search is "" ? null : filter.Search;
    }

    public static object? TrueOrNone(bool value) => value ? true : null;

    private static T? ParseEnum<T>(string? text) where T : struct, Enum =>
        Enum.TryParse<T>(text, out var value) && Enum.IsDefined(value) ? value : null;
}
