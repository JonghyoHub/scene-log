using Microsoft.AspNetCore.Components;
using SceneLog.Core;

namespace SceneLog.Web.Services;

/// <summary>영상을 보고 돌아왔을 때 목록을 보던 그대로 되살리기 위한 상태.</summary>
public sealed class ListState
{
    public const int RecentPreviewCount = 8;
    public const int PageSize = 48;

    public VideoFilter Filter { get; set; } = new();
    public bool RecentOldestFirst { get; set; }
    public bool AllOldestFirst { get; set; }
    public int RecentLimit { get; set; } = RecentPreviewCount;
    public int AllLimit { get; set; } = PageSize;
    public double ScrollY { get; set; }

    /// <summary>쇼츠 모두 보기를 누르기 전의 위치.</summary>
    public double ScrollBeforeShorts { get; set; }

    /// <summary>고른 조건과 정렬을 담은 목록 주소. 새로고침해도 유지하고 북마크할 수도 있게 한다.</summary>
    public string ToUrl(NavigationManager navigation)
    {
        var query = new Dictionary<string, object?>
        {
            ["recentOldest"] = WatchUrl.TrueOrNone(RecentOldestFirst),
            ["oldest"] = WatchUrl.TrueOrNone(AllOldestFirst),
        };
        WatchUrl.AddFilter(query, Filter);
        return navigation.GetUriWithQueryParameters(navigation.BaseUri, query);
    }
}
