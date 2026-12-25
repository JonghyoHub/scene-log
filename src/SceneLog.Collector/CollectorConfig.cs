using System.Text.Json;
using System.Text.Json.Serialization;
using SceneLog.Core;

namespace SceneLog.Collector;

/// <summary>config/collector.json의 내용.</summary>
public sealed record CollectorConfig
{
    /// <summary>올라온 영상을 모두 가져오는 채널.</summary>
    public required IReadOnlyList<ChannelConfig> Channels { get; init; }

    /// <summary>영상 추가나 카테고리 지정에 쓰는 재생목록.</summary>
    public IReadOnlyList<PlaylistConfig> Playlists { get; init; } = [];

    /// <summary>영상이 더 늘지 않아 영상 ID를 고정해 둔 시리즈.</summary>
    public IReadOnlyList<SeriesConfig> Series { get; init; } = [];

    /// <summary>제목에 이름이 있는 영상만 찾아 넣는 외부 채널.</summary>
    public WatchConfig? Watch { get; init; }

    /// <summary>자동으로 찾지 못해 직접 추가하는 영상.</summary>
    public IReadOnlyList<ExtraVideoConfig> ExtraVideos { get; init; } = [];

    /// <summary>영상 ID별 직접 지정.</summary>
    public IReadOnlyDictionary<string, OverrideConfig> Overrides { get; init; } =
        new Dictionary<string, OverrideConfig>();

    public static CollectorConfig Load(string path)
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            Converters = { new JsonStringEnumConverter() },
        };
        return JsonSerializer.Deserialize<CollectorConfig>(File.ReadAllText(path), options)
            ?? throw new InvalidDataException($"설정 파일이 비어 있습니다: {path}");
    }
}

public sealed record ChannelConfig(string Name, string Id, VideoSource Source);

/// <param name="Source">값이 있으면 목록의 영상을 추가하고, 없으면 이미 모은 영상의 카테고리에만 쓴다.</param>
public sealed record PlaylistConfig(string Name, string Id, VideoCategory Category, VideoSource? Source = null);

public sealed record SeriesConfig(
    string Name, VideoSource Source, IReadOnlyList<VideoCategory> Categories, IReadOnlyList<string> VideoIds);

/// <param name="PublishedUrl">배포된 목록의 주소. 앞서 찾은 영상을 여기서 이어받는다. 첫 배포 전에는 비워 둔다.</param>
/// <param name="ExcludedIds">이름은 있지만 목록에 넣지 않을 영상.</param>
public sealed record WatchConfig(
    Uri? PublishedUrl,
    IReadOnlyList<string> Keywords,
    IReadOnlyList<WatchChannelConfig> Channels,
    IReadOnlyList<string> ExcludedIds);

/// <param name="Category">이 채널의 영상을 예능 대신 넣을 카테고리. 공식 재생목록으로 들어온 영상에도 쓴다.</param>
public sealed record WatchChannelConfig(string Name, string Id, VideoCategory? Category = null);

public sealed record ExtraVideoConfig(string Id, VideoSource Source);

public sealed record OverrideConfig(IReadOnlyList<VideoCategory>? Categories = null, VideoType? Type = null);
