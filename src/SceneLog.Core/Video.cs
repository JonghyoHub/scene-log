using System.Text.Json.Serialization;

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

/// <summary>화면에서도 이 순서로 보여준다.</summary>
public enum Member
{
    Woni,
    Liv,
    Minami,
    May,
    Zena,
}

/// <summary>화면의 카테고리 칩도 이 순서로 보여준다.</summary>
public enum VideoCategory
{
    /// <summary>공식 채널의 라이브. 다른 채널의 라이브는 넣지 않는다.</summary>
    Live,
    MusicVideo,

    /// <summary>공식 채널과 원이 채널의 커버, 라이브 클립, 수록곡, 플레이리스트.</summary>
    Song,
    MusicShow,
    Fancam,
    Dance,
    Behind,
    Variety,

    /// <summary>예능 시리즈 "나의연수아저씨".</summary>
    NaYeonSu,
    Ad,
    Vlog,
    Showcase,

    /// <summary>여러 가수의 곡이나 무대를 모은 영상. 리센느는 그중 일부라서 설정 파일에 직접 지정한다.</summary>
    VariousArtists,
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

    /// <summary>제목이나 해시태그에 이름이 적힌 멤버. 적히지 않은 영상은 비어 있다.</summary>
    public IReadOnlyList<Member> Members { get => field ?? []; init; } = [];

    public IReadOnlyList<string> Songs { get => field ?? []; init; } = [];

    /// <summary>false면 사이트 안에서 재생할 수 없어 유튜브로 연다.</summary>
    public required bool Embeddable { get; init; }

    [JsonIgnore]
    public bool IsVariousArtists => Categories.Contains(VideoCategory.VariousArtists);
}

/// <summary>수집 프로그램이 만들고 화면이 읽는 영상 목록 파일의 내용.</summary>
public sealed record VideoCatalog
{
    public required DateTimeOffset GeneratedAt { get; init; }

    /// <summary>공식 채널의 타이틀 이미지. 뒤에 =w1024 같은 크기 지정을 붙여 쓴다.</summary>
    public string? BannerUrl { get; init; }

    /// <summary>외부 채널 ID별로 마지막으로 검색한 시각. 다음 수집이 읽어 차례가 된 채널만 검색한다.</summary>
    public IReadOnlyDictionary<string, DateTimeOffset> ChannelSearchedAt { get; init; } =
        new Dictionary<string, DateTimeOffset>();
    public required IReadOnlyList<Video> Videos { get; init; }
}
