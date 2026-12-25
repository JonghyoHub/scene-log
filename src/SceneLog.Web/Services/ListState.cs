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
}
