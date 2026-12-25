namespace SceneLog.Core;

/// <summary>목록 화면에서 고른 조건. null이면 전체다.</summary>
public sealed record VideoFilter
{
    public VideoCategory? Category { get; init; }
    public VideoType? Type { get; init; }
    public VideoSource? Source { get; init; }
    public string Search { get; init; } = "";

    /// <summary>즐겨찾기만 볼 때 즐겨찾기한 영상의 ID.</summary>
    public IReadOnlySet<string>? FavoriteIds { get; init; }

    /// <summary>시청 완료를 뺄 때 다 본 영상의 ID.</summary>
    public IReadOnlySet<string>? CompletedIds { get; init; }

    public bool Matches(Video video) =>
        MatchesExceptCategory(video) && (Category is not { } category || video.Categories.Contains(category));

    /// <summary>카테고리 칩의 개수를 셀 때 쓴다.</summary>
    public bool MatchesExceptCategory(Video video) =>
        (Type is null || video.Type == Type)
        && (Source is null || video.Source == Source)
        && (FavoriteIds is null || FavoriteIds.Contains(video.Id))
        && (CompletedIds is null || !CompletedIds.Contains(video.Id))
        && Search.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(word =>
            video.Title.Contains(word, StringComparison.OrdinalIgnoreCase)
            || video.ChannelTitle.Contains(word, StringComparison.OrdinalIgnoreCase));
}
