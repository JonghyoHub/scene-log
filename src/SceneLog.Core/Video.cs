namespace SceneLog.Core;

/// <summary>영상 유형 태그.</summary>
public enum VideoType
{
    Video,
    Short,
    Live,
}

/// <summary>영상 출처. 출처 태그와 출처 선택에 쓴다.</summary>
public enum VideoSource
{
    Official,
    Woni,
    TheMuze,
    MusicShow,
    Variety,
}

public enum VideoCategory
{
    MusicVideo,
    MusicShow,
    Fancam,
    Dance,
    Behind,
    Variety,
    Vlog,
    Showcase,
    Other,
    Uncategorized,
}

public sealed record Video
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string ChannelId { get; init; }
    public required string ChannelTitle { get; init; }
    public required DateTimeOffset PublishedAt { get; init; }
    public required int DurationSeconds { get; init; }
    public required VideoType Type { get; init; }
    public required VideoSource Source { get; init; }
    public required IReadOnlyList<VideoCategory> Categories { get; init; }

    /// <summary>false면 사이트 안에서 재생할 수 없어 유튜브로 연다.</summary>
    public required bool Embeddable { get; init; }
}

/// <summary>수집 프로그램이 만들고 화면이 읽는 영상 목록 파일의 내용.</summary>
public sealed record VideoCatalog
{
    public required DateTimeOffset GeneratedAt { get; init; }

    /// <summary>공식 채널의 타이틀 이미지. 뒤에 =w1024 같은 크기 지정을 붙여 쓴다.</summary>
    public string? BannerUrl { get; init; }
    public required IReadOnlyList<Video> Videos { get; init; }
}
