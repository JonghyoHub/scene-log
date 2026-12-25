using System.Text.RegularExpressions;
using SceneLog.Core;

namespace SceneLog.Collector;

/// <param name="published">이미 배포된 목록. 외부 채널에서 앞서 찾은 영상과 채널별 검색 시각을 이어받는다.</param>
public sealed class VideoCollector(
    IYouTubeClient youTube, CollectorConfig config, TimeProvider time, VideoCatalog? published = null)
{
    // 예약 실행이 조금씩 늦거나 빨라도 하루에 한 번은 검색하도록 24시간보다 짧게 둔다.
    private static readonly TimeSpan SearchInterval = TimeSpan.FromHours(23);

    // 검색은 하루 100번까지다. 배포에 실패하면 그 수집의 검색이 헛일이 되므로 조금씩 나눈다.
    private const int MaxSearchesPerRun = 10;

    private readonly List<string> _warnings = [];

    /// <summary>수집을 멈출 정도는 아닌 문제.</summary>
    public IReadOnlyList<string> Warnings => _warnings;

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

        IReadOnlyDictionary<string, DateTimeOffset> searchedAt = new Dictionary<string, DateTimeOffset>();
        if (config.Watch is { } watch)
        {
            (var found, searchedAt) = await FindInWatchedChannelsAsync(watch, cancellationToken);
            foreach (var video in found)
            {
                var source = ExternalSourceClassifier.Classify(video.Title);
                if (!sources.TryAdd(video.Id, source)) continue;
                AddCategory(video.Id, source == VideoSource.MusicShow ? VideoCategory.MusicShow : VideoCategory.Variety);
            }
        }

        foreach (var extra in config.ExtraVideos) sources.TryAdd(extra.Id, extra.Source);

        var details = await youTube.GetVideosAsync(sources.Keys, cancellationToken);
        await MarkExternalLivesAsync(details, types, cancellationToken);

        var channelCategories = (config.Watch?.Channels ?? [])
            .Where(c => c.Category is not null)
            .ToDictionary(c => c.Id, c => c.Category!.Value);
        foreach (var video in details)
        {
            if (!channelCategories.TryGetValue(video.ChannelId, out var category)) continue;
            AddCategory(video.Id, category);
            knownCategories[video.Id].Remove(VideoCategory.Variety);
        }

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
            ChannelSearchedAt = searchedAt,
            Videos = videos,
        };

        void AddCategory(string id, VideoCategory category)
        {
            if (!knownCategories.TryGetValue(id, out var categories)) knownCategories[id] = categories = [];
            categories.Add(category);
        }
    }

    /// <summary>
    /// 앞서 찾은 영상, 채널별 최근 영상, 차례가 된 채널의 검색 결과에서 제목에 이름이 있는 것을 모은다.
    /// 앞서 찾은 영상은 최근 50개 밖으로 밀려나도 이어받으므로, 여기서 생긴 오류는 경고만 남기고 다음 수집에 맡긴다.
    /// </summary>
    private async Task<(IReadOnlyList<FoundVideo> Videos, IReadOnlyDictionary<string, DateTimeOffset> SearchedAt)> FindInWatchedChannelsAsync(
        WatchConfig watch, CancellationToken cancellationToken)
    {
        var channelIds = watch.Channels.Select(c => c.Id).ToHashSet();
        var found = (published?.Videos ?? [])
            .Where(v => channelIds.Contains(v.ChannelId))
            .Select(v => new FoundVideo(v.Id, v.Title))
            .ToList();

        foreach (var channel in watch.Channels)
        {
            try
            {
                if (await youTube.GetRecentUploadsAsync(channel.Id, cancellationToken) is { } uploads) found.AddRange(uploads);
                else _warnings.Add($"채널을 찾지 못했습니다: {channel.Name} ({channel.Id})");
            }
            catch (HttpRequestException e)
            {
                _warnings.Add($"최근 영상을 읽지 못했습니다: {channel.Name}. {e.Message}");
            }
        }

        var now = time.GetUtcNow();
        var searchedAt = (published?.ChannelSearchedAt ?? new Dictionary<string, DateTimeOffset>())
            .Where(x => channelIds.Contains(x.Key))
            .ToDictionary();
        var due = watch.Channels
            .Select(c => (Channel: c, Last: searchedAt.GetValueOrDefault(c.Id, DateTimeOffset.MinValue)))
            .Where(x => now - x.Last >= SearchInterval)
            .OrderBy(x => x.Last)
            .Take(MaxSearchesPerRun);

        // 정렬에 따라 나오는 영상이 달라서 하루씩 번갈아 쓴다.
        var order = now.DayOfYear % 2 == 0 ? SearchOrder.Date : SearchOrder.Relevance;
        var query = string.Join('|', watch.Keywords);
        try
        {
            foreach (var (channel, _) in due)
            {
                found.AddRange(await youTube.SearchChannelAsync(channel.Id, query, order, cancellationToken));
                searchedAt[channel.Id] = now;
            }
        }
        catch (HttpRequestException e)
        {
            _warnings.Add($"채널 검색을 마치지 못했습니다. {e.Message}");
        }

        // 다른 영어 단어의 일부는 빼고, 이름 뒤에 한글이나 한자가 붙는 것은 받는다.
        var name = new Regex(
            $"(?<![a-z])({string.Join('|', watch.Keywords.Select(Regex.Escape))})(?![a-z])", RegexOptions.IgnoreCase);
        var excluded = watch.ExcludedIds.ToHashSet();
        return ([.. found.DistinctBy(v => v.Id).Where(v => name.IsMatch(v.Title) && !excluded.Contains(v.Id))], searchedAt);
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
            Members = MemberClassifier.Classify(details.Title, details.Description, source),
            Songs = SongClassifier.Classify(details.Title, details.Description),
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
