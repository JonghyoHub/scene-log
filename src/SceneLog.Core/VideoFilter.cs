namespace SceneLog.Core;

/// <summary>목록 화면에서 고른 조건. null이면 전체다.</summary>
public sealed record VideoFilter
{
    public VideoCategory? Category { get; init; }
    public VideoType? Type { get; init; }
    public VideoSource? Source { get; init; }

    /// <summary>쇼츠를 따로 보여주는 목록에서 쓴다.</summary>
    public bool ExcludeShorts { get; init; }
    /// <summary>고르면 다섯 명이 모두 적힌 단체 영상은 뺀다.</summary>
    public Member? Member { get; init; }
    public string? Song { get; init; }
    public string Search { get; init; } = "";

    /// <summary>즐겨찾기만 볼 때 즐겨찾기한 영상의 ID.</summary>
    public IReadOnlySet<string>? FavoriteIds { get; init; }

    /// <summary>시청 완료를 뺄 때 다 본 영상의 ID.</summary>
    public IReadOnlySet<string>? CompletedIds { get; init; }

    private static readonly int MemberCount = Enum.GetValues<Member>().Length;

    public bool Matches(Video video) =>
        MatchesExceptCategory(video) && (Category is not { } category || video.Categories.Contains(category));

    /// <summary>유형을 고르지 않았으면 쇼츠는 쇼츠끼리, 나머지는 나머지끼리 이어지게 한다.</summary>
    public VideoFilter ForNeighborsOf(Video video) => this switch
    {
        { Type: not null } => this,
        _ when video.Type == VideoType.Short => this with { Type = VideoType.Short },
        _ => this with { ExcludeShorts = true },
    };

    /// <summary>카테고리 칩의 개수를 셀 때 쓴다.</summary>
    public bool MatchesExceptCategory(Video video) =>
        (Type is null || video.Type == Type)
        && (!ExcludeShorts || video.Type != VideoType.Short)
        && (Source is null || video.Source == Source)
        && (Member is not { } member || (video.Members.Count < MemberCount && video.Members.Contains(member)))
        && (Song is null || video.Songs.Contains(Song))
        && (FavoriteIds is null || FavoriteIds.Contains(video.Id))
        && (CompletedIds is null || !CompletedIds.Contains(video.Id))
        && Search.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(word =>
            video.Title.Contains(word, StringComparison.OrdinalIgnoreCase)
            || video.ChannelTitle.Contains(word, StringComparison.OrdinalIgnoreCase));
}
