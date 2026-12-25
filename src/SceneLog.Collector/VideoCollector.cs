using SceneLog.Core;

namespace SceneLog.Collector;

public sealed class VideoCollector(IYouTubeClient youTube, CollectorConfig config, TimeProvider time)
{
    // 유튜브가 채널마다 자동으로 만드는 유형별 재생목록. 공식 문서에는 없는 방식이다.
    private static readonly (string Prefix, VideoType Type)[] TypedPlaylists =
    [
        ("UULF", VideoType.Video),
        ("UUSH", VideoType.Short),
        ("UULV", VideoType.Live),
    ];

    private static readonly TimeSpan MaxShortDuration = TimeSpan.FromMinutes(3);

    public async Task<VideoCatalog> CollectAsync(CancellationToken cancellationToken = default)
    {
        var sources = new Dictionary<string, VideoSource>();
        var types = new Dictionary<string, VideoType>();
        var knownCategories = new Dictionary<string, HashSet<VideoCategory>>();

        // 먼저 등록된 출처가 남으므로 채널, 재생목록, 직접 추가 순서로 읽는다.
        foreach (var channel in config.Channels)
        {
            var suffix = ChannelSuffix(channel);
            var uploads = await GetRequiredPlaylistAsync(channel.Name, $"UU{suffix}", cancellationToken);
            foreach (var id in uploads) sources.TryAdd(id, channel.Source);

            foreach (var (prefix, type) in TypedPlaylists)
            {
                // 해당 유형의 영상이 하나도 없는 채널에는 재생목록 자체가 없다.
                var typed = await youTube.GetPlaylistVideoIdsAsync($"{prefix}{suffix}", cancellationToken) ?? [];
                foreach (var id in typed)
                {
                    types[id] = type;
                    sources.TryAdd(id, channel.Source);
                }
            }
        }

        foreach (var playlist in config.Playlists)
        {
            foreach (var id in await GetRequiredPlaylistAsync(playlist.Name, playlist.Id, cancellationToken))
            {
                if (playlist.Source is { } source) sources.TryAdd(id, source);
                AddCategory(id, playlist.Category);
            }
        }

        foreach (var series in config.Series)
        {
            foreach (var id in series.VideoIds)
            {
                sources.TryAdd(id, series.Source);
                foreach (var category in series.Categories) AddCategory(id, category);
            }
        }

        foreach (var extra in config.ExtraVideos) sources.TryAdd(extra.Id, extra.Source);

        var details = await youTube.GetVideosAsync(sources.Keys, cancellationToken);
        await MarkExternalLivesAsync(details, types, cancellationToken);

        var videos = details
            .Where(d => !d.IsLiveOrUpcoming)
            .Select(d => ToVideo(d, sources[d.Id], types, knownCategories))
            .OrderByDescending(v => v.PublishedAt)
            .ThenBy(v => v.Id, StringComparer.Ordinal)
            .ToList();

        var official = config.Channels.FirstOrDefault(c => c.Source == VideoSource.Official);
        return new VideoCatalog
        {
            GeneratedAt = time.GetUtcNow(),
            BannerUrl = official is null ? null : await youTube.GetBannerUrlAsync(official.Id, cancellationToken),
            Videos = videos,
        };

        void AddCategory(string id, VideoCategory category)
        {
            if (!knownCategories.TryGetValue(id, out var categories)) knownCategories[id] = categories = [];
            categories.Add(category);
        }
    }

    /// <summary>
    /// 최초 공개로 올린 일반 영상에도 방송 정보가 붙으므로, 외부 채널 영상은 그 채널의 라이브 재생목록에 있는지 확인한다.
    /// </summary>
    private async Task MarkExternalLivesAsync(
        IEnumerable<VideoDetails> details, Dictionary<string, VideoType> types, CancellationToken cancellationToken)
    {
        foreach (var video in details.Where(d => d.HasLiveDetails && !d.IsLiveOrUpcoming && !types.ContainsKey(d.Id)))
        {
            if (await youTube.IsInPlaylistAsync($"UULV{video.ChannelId[2..]}", video.Id, cancellationToken))
            {
                types[video.Id] = VideoType.Live;
            }
        }
    }

    private Video ToVideo(
        VideoDetails details,
        VideoSource source,
        Dictionary<string, VideoType> types,
        Dictionary<string, HashSet<VideoCategory>> knownCategories)
    {
        var manual = config.Overrides.GetValueOrDefault(details.Id);
        var type = manual?.Type ?? (types.TryGetValue(details.Id, out var known) ? known : GuessType(details));

        return new Video
        {
            Id = details.Id,
            Title = details.Title,
            ChannelId = details.ChannelId,
            ChannelTitle = details.ChannelTitle,
            PublishedAt = details.PublishedAt,
            DurationSeconds = (int)details.Duration.TotalSeconds,
            Type = type,
            Source = source,
            Categories = manual?.Categories
                ?? CategoryClassifier.Classify(
                    details.Title, type, source, knownCategories.GetValueOrDefault(details.Id) ?? []),
            Embeddable = details.Embeddable,
        };
    }

    /// <summary>유형별 재생목록을 읽지 않는 외부 채널 영상의 유형을 추정한다.</summary>
    // 길이를 초 단위로 올림해 알려주므로 1초 여유를 둔다.
    internal static VideoType GuessType(VideoDetails details) =>
        details.IsPortrait && details.Duration <= MaxShortDuration + TimeSpan.FromSeconds(1)
            ? VideoType.Short
            : VideoType.Video;

    /// <summary>꼭 있어야 할 목록이 비면 중단해, 반쪽짜리 목록이 배포되지 않게 한다.</summary>
    private async Task<IReadOnlyList<string>> GetRequiredPlaylistAsync(
        string name, string playlistId, CancellationToken cancellationToken)
    {
        var ids = await youTube.GetPlaylistVideoIdsAsync(playlistId, cancellationToken);
        return ids is { Count: > 0 }
            ? ids
            : throw new InvalidOperationException($"재생목록을 읽지 못했습니다: {name} ({playlistId})");
    }

    private static string ChannelSuffix(ChannelConfig channel) =>
        channel.Id.StartsWith("UC", StringComparison.Ordinal)
            ? channel.Id[2..]
            : throw new InvalidOperationException($"채널 ID는 UC로 시작해야 합니다: {channel.Name} ({channel.Id})");
}
