using SceneLog.Collector;
using SceneLog.Core;

namespace SceneLog.Tests;

public class VideoCollectorTests
{
    private readonly FakeYouTubeClient _youTube = new();
    private readonly CollectorConfig _config = new()
    {
        Channels = [new ChannelConfig("공식", "UCofficial", VideoSource.Official)],
        Playlists =
        [
            new PlaylistConfig("STAGE", "PLstage", VideoCategory.MusicShow, VideoSource.MusicShow),
            new PlaylistConfig("BASE NOTES", "PLbase", VideoCategory.Behind),
        ],
    };

    public VideoCollectorTests()
    {
        _youTube.Playlists["UUofficial"] = ["a", "b"];
        _youTube.Playlists["UULFofficial"] = ["a"];
        _youTube.Playlists["UUSHofficial"] = ["b"];
        _youTube.Playlists["PLstage"] = ["c"];
        _youTube.Playlists["PLbase"] = ["a"];
        _youTube.Add("a", day: 1);
        _youTube.Add("b", day: 2);
        _youTube.Add("c", day: 3);
    }

    [Fact]
    public async Task 최신순으로_유형과_출처를_붙인다()
    {
        var videos = await CollectAsync();

        Assert.Equal(
            [("c", VideoType.Video, VideoSource.MusicShow), ("b", VideoType.Short, VideoSource.Official), ("a", VideoType.Video, VideoSource.Official)],
            videos.Select(v => (v.Id, v.Type, v.Source)));
        Assert.Equal([VideoCategory.Behind], videos.Single(v => v.Id == "a").Categories);
    }

    [Fact]
    public async Task 공식_채널의_타이틀_이미지를_담는다()
    {
        var catalog = await new VideoCollector(_youTube, _config, TimeProvider.System).CollectAsync();

        Assert.Equal("https://example.com/UCofficial", catalog.BannerUrl);
    }

    [Fact]
    public async Task 채널_영상이_재생목록에도_있으면_채널_출처를_유지한다()
    {
        _youTube.Playlists["PLstage"] = ["a", "c"];

        var video = (await CollectAsync()).Single(v => v.Id == "a");

        Assert.Equal(VideoSource.Official, video.Source);
        Assert.Equal([VideoCategory.MusicShow, VideoCategory.Behind], video.Categories);
    }

    [Fact]
    public async Task 출처가_없는_재생목록은_영상을_추가하지_않는다()
    {
        _youTube.Playlists["PLbase"] = ["a", "x"];
        _youTube.Add("x", day: 4);

        Assert.DoesNotContain(await CollectAsync(), v => v.Id == "x");
    }

    [Fact]
    public async Task 시리즈는_적어_둔_영상을_추가하고_카테고리를_붙인다()
    {
        var config = _config with
        {
            Series = [new SeriesConfig("시리즈", VideoSource.Variety, [VideoCategory.Variety, VideoCategory.NaYeonSu], ["a", "x"])],
        };
        _youTube.Add("x", day: 4);

        var videos = await CollectAsync(config);

        var added = videos.Single(v => v.Id == "x");
        Assert.Equal(VideoSource.Variety, added.Source);
        Assert.Equal([VideoCategory.Variety, VideoCategory.NaYeonSu], added.Categories);
        Assert.Equal(VideoSource.Official, videos.Single(v => v.Id == "a").Source);
        Assert.Equal([VideoCategory.Behind, VideoCategory.Variety, VideoCategory.NaYeonSu], videos.Single(v => v.Id == "a").Categories);
    }

    [Fact]
    public async Task 예정이거나_진행_중인_라이브와_삭제된_영상은_뺀다()
    {
        _youTube.Videos["b"] = _youTube.Videos["b"] with { IsLiveOrUpcoming = true };
        _youTube.Videos.Remove("c");

        Assert.Equal(["a"], (await CollectAsync()).Select(v => v.Id));
    }

    [Fact]
    public async Task 직접_지정이_자동_분류보다_우선한다()
    {
        var config = _config with
        {
            ExtraVideos = [new ExtraVideoConfig("x", VideoSource.Variety)],
            Overrides = new Dictionary<string, OverrideConfig>
            {
                ["a"] = new([VideoCategory.Dance], VideoType.Live),
            },
        };
        _youTube.Add("x", day: 4);

        var videos = await CollectAsync(config);

        var video = videos.Single(v => v.Id == "a");
        Assert.Equal(VideoType.Live, video.Type);
        Assert.Equal([VideoCategory.Dance], video.Categories);
        Assert.Equal(VideoSource.Variety, videos.Single(v => v.Id == "x").Source);
    }

    [Theory]
    [InlineData("UUofficial")]
    [InlineData("PLstage")]
    public async Task 필요한_목록을_못_읽으면_중단한다(string playlistId)
    {
        _youTube.Playlists.Remove(playlistId);

        await Assert.ThrowsAsync<InvalidOperationException>(() => CollectAsync());
    }

    [Theory]
    [InlineData(true, 180, VideoType.Short)]
    [InlineData(true, 200, VideoType.Video)]
    [InlineData(false, 30, VideoType.Video)]
    public void 외부_영상은_화면_비율과_길이로_유형을_추정한다(bool portrait, int seconds, VideoType expected)
    {
        var details = FakeYouTubeClient.Details("x", day: 1) with
        {
            IsPortrait = portrait,
            Duration = TimeSpan.FromSeconds(seconds),
        };

        Assert.Equal(expected, VideoCollector.GuessType(details));
    }

    [Theory]
    [InlineData(true, VideoType.Live)]
    [InlineData(false, VideoType.Video)]
    public async Task 외부_영상은_라이브_재생목록에_있을_때만_라이브다(bool inLivePlaylist, VideoType expected)
    {
        _youTube.Videos["c"] = _youTube.Videos["c"] with { HasLiveDetails = true };
        if (inLivePlaylist) _youTube.Playlists["UULVchannel"] = ["c"];

        Assert.Equal(expected, (await CollectAsync()).Single(v => v.Id == "c").Type);
    }

    private static readonly WatchConfig Watch =
        new(new Uri("https://example.com/videos.json"), ["리센느", "RESCENE"], [new("방송", "UCchannel")], ["excluded"]);

    private CollectorConfig WatchingConfig => _config with { Watch = Watch };

    private void AddFound(string id, string title)
    {
        _youTube.Add(id, day: 4);
        _youTube.Videos[id] = _youTube.Videos[id] with { Title = title };
    }

    private static VideoCatalog Published(TimeSpan searchedAgo, params FoundVideo[] videos) => new()
    {
        GeneratedAt = DateTimeOffset.UtcNow,
        ChannelSearchedAt = new Dictionary<string, DateTimeOffset> { ["UCchannel"] = DateTimeOffset.UtcNow - searchedAgo },
        Videos =
        [
            .. videos.Select(v => new Video
            {
                Id = v.Id, Title = v.Title, ChannelId = "UCchannel", ChannelTitle = "방송",
                PublishedAt = DateTimeOffset.UtcNow, DurationSeconds = 60, Type = VideoType.Video,
                Source = VideoSource.Variety, Categories = [VideoCategory.Variety], Embeddable = true,
            }),
        ],
    };

    [Fact]
    public async Task 외부_채널에서는_제목에_이름이_있는_영상만_넣는다()
    {
        AddFound("stage", "RESCENE高 무대 | SBS 261115 방송");
        AddFound("talk", "리센느의 하루");
        AddFound("other", "다른 가수의 무대");
        AddFound("word", "RESCENED");
        AddFound("excluded", "리센느 제외");
        _youTube.Uploads["UCchannel"] = ["stage", "talk", "other", "word", "excluded"];

        var videos = await CollectAsync(WatchingConfig);

        Assert.Equal(["stage", "talk"], videos.Select(v => v.Id).Except(["a", "b", "c"]).Order());
        Assert.Equal((VideoSource.MusicShow, VideoCategory.MusicShow), SourceAndCategory(videos, "stage"));
        Assert.Equal((VideoSource.Variety, VideoCategory.Variety), SourceAndCategory(videos, "talk"));

        static (VideoSource, VideoCategory) SourceAndCategory(IReadOnlyList<Video> videos, string id)
        {
            var video = videos.Single(v => v.Id == id);
            return (video.Source, Assert.Single(video.Categories));
        }
    }

    [Fact]
    public async Task 광고주_채널의_영상은_예능_대신_광고에_넣는다()
    {
        _youTube.Uploads["UCchannel"] = ["found"];
        AddFound("found", "리센느 비하인드");
        AddFound("listed", "새 모델");
        var config = _config with
        {
            Playlists = [.. _config.Playlists, new PlaylistConfig("Archive", "PLarchive", VideoCategory.Variety, VideoSource.Variety)],
            Watch = Watch with { Channels = [new("광고주", "UCchannel", VideoCategory.Ad)] },
        };
        _youTube.Playlists["PLarchive"] = ["listed"];

        var videos = await CollectAsync(config);

        Assert.Equal([VideoCategory.Behind, VideoCategory.Ad], videos.Single(v => v.Id == "found").Categories);
        Assert.Equal([VideoCategory.Ad], videos.Single(v => v.Id == "listed").Categories);
    }

    [Fact]
    public async Task 최근_영상에서_밀려나도_배포된_목록에서_이어받는다()
    {
        AddFound("old", "리센느 예전 영상");
        var published = Published(TimeSpan.FromHours(1), new FoundVideo("old", "리센느 예전 영상"));

        var catalog = await new VideoCollector(_youTube, WatchingConfig, TimeProvider.System, published).CollectAsync();

        Assert.Contains(catalog.Videos, v => v.Id == "old");
        Assert.Equal(published.ChannelSearchedAt, catalog.ChannelSearchedAt);
        Assert.Equal(0, _youTube.SearchCount);
    }

    [Fact]
    public async Task 마지막_검색이_하루_전이면_다시_검색한다()
    {
        AddFound("hidden", "리센느 숨은 영상");
        _youTube.SearchResults["UCchannel"] = ["hidden"];
        var published = Published(TimeSpan.FromHours(24));

        var catalog = await new VideoCollector(_youTube, WatchingConfig, TimeProvider.System, published).CollectAsync();

        Assert.Contains(catalog.Videos, v => v.Id == "hidden");
        Assert.True(catalog.ChannelSearchedAt["UCchannel"] > published.ChannelSearchedAt["UCchannel"]);
    }

    [Fact]
    public async Task 검색이_실패하면_경고만_남기고_다음에_다시_검색한다()
    {
        _youTube.SearchFails = true;
        var published = Published(TimeSpan.FromHours(24));
        var collector = new VideoCollector(_youTube, WatchingConfig, TimeProvider.System, published);

        var catalog = await collector.CollectAsync();

        Assert.Equal(3, catalog.Videos.Count);
        Assert.Equal(published.ChannelSearchedAt, catalog.ChannelSearchedAt);
        Assert.Contains(collector.Warnings, w => w.Contains("검색"));
    }

    [Fact]
    public async Task 검색한_지_오래된_채널부터_나눠서_검색한다()
    {
        WatchChannelConfig[] channels = [.. Enumerable.Range(1, 25).Select(i => new WatchChannelConfig($"방송 {i}", $"UC{i}"))];
        var config = _config with { Watch = Watch with { Channels = channels } };
        VideoCatalog? catalog = null;

        List<int> searched = [];
        for (var run = 0; run < 4; run++)
        {
            catalog = await new VideoCollector(_youTube, config, TimeProvider.System, catalog).CollectAsync();
            searched.Add(catalog.ChannelSearchedAt.Count);
        }

        Assert.Equal([10, 20, 25, 25], searched);
        Assert.Equal(25, _youTube.SearchCount);
    }

    [Theory]
    [InlineData("RESCENE (리센느) ‘Runaway’ | Simply K-Pop EP.04 260501", VideoSource.MusicShow)]
    [InlineData("[#2026MAMA] RESCENE (리센느) - With (MAMA Ver.)", VideoSource.MusicShow)]
    [InlineData("[#AAA2026] RESCENE (리센느) – ‘LOVE ATTACK’", VideoSource.MusicShow)]
    [InlineData("[#AAA2026] 리센느(RESCENE), '쪽지 하나에 꺄르르'", VideoSource.Variety)]
    [InlineData("리센느, \"뮤직뱅크 글로벌 페스티벌 출국\" [공항]", VideoSource.Variety)]
    [InlineData("#인기가요끝나면매점가요2 EP.14 #RESCENE", VideoSource.Variety)]
    [InlineData("[릴레이댄스] 리센느(RESCENE) - Runaway (4K)", VideoSource.Variety)]
    public void 외부_영상의_출처를_제목으로_정한다(string title, VideoSource expected) =>
        Assert.Equal(expected, ExternalSourceClassifier.Classify(title));

    [Fact]
    public void 저장소의_설정_파일을_읽을_수_있다()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root.FullName, "SceneLog.slnx"))) root = root.Parent!;

        var config = CollectorConfig.Load(Path.Combine(root.FullName, "config", "collector.json"));

        Assert.Contains(config.Channels, c => c.Source == VideoSource.Official);
        Assert.All(config.Watch!.Channels, c => Assert.Matches("^UC.{22}$", c.Id));
    }

    private async Task<IReadOnlyList<Video>> CollectAsync(CollectorConfig? config = null) =>
        (await new VideoCollector(_youTube, config ?? _config, TimeProvider.System).CollectAsync()).Videos;

    private sealed class FakeYouTubeClient : IYouTubeClient
    {
        public Dictionary<string, IReadOnlyList<string>> Playlists { get; } = [];
        public Dictionary<string, VideoDetails> Videos { get; } = [];

        public Dictionary<string, IReadOnlyList<string>> Uploads { get; } = [];
        public Dictionary<string, IReadOnlyList<string>> SearchResults { get; } = [];
        public bool SearchFails { get; set; }
        public int SearchCount { get; private set; }

        public Task<IReadOnlyList<FoundVideo>?> GetRecentUploadsAsync(string channelId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<FoundVideo>?>(Find(Uploads, channelId));

        public Task<IReadOnlyList<FoundVideo>> SearchChannelAsync(
            string channelId, string query, SearchOrder order, CancellationToken cancellationToken)
        {
            SearchCount++;
            return SearchFails
                ? throw new HttpRequestException("한도 초과")
                : Task.FromResult(Find(SearchResults, channelId));
        }

        private IReadOnlyList<FoundVideo> Find(Dictionary<string, IReadOnlyList<string>> source, string channelId) =>
            [.. source.GetValueOrDefault(channelId, []).Select(id => new FoundVideo(id, Videos[id].Title))];

        public void Add(string id, int day) => Videos[id] = Details(id, day);

        public static VideoDetails Details(string id, int day) => new()
        {
            Id = id,
            Title = $"영상 {id}",
            ChannelId = "UCchannel",
            ChannelTitle = "채널",
            PublishedAt = new DateTimeOffset(2026, 12, day, 0, 0, 0, TimeSpan.Zero),
            Duration = TimeSpan.FromMinutes(5),
            IsPortrait = false,
            HasLiveDetails = false,
            IsLiveOrUpcoming = false,
            Embeddable = true,
        };

        public Task<IReadOnlyList<string>?> GetPlaylistVideoIdsAsync(string playlistId, CancellationToken cancellationToken) =>
            Task.FromResult(Playlists.GetValueOrDefault(playlistId));

        public Task<string?> GetBannerUrlAsync(string channelId, CancellationToken cancellationToken) =>
            Task.FromResult<string?>($"https://example.com/{channelId}");

        public Task<bool> IsInPlaylistAsync(string playlistId, string videoId, CancellationToken cancellationToken) =>
            Task.FromResult(Playlists.GetValueOrDefault(playlistId)?.Contains(videoId) ?? false);

        public Task<IReadOnlyList<VideoDetails>> GetVideosAsync(
            IReadOnlyCollection<string> ids, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<VideoDetails>>(
                [.. ids.Where(Videos.ContainsKey).Select(id => Videos[id])]);
    }
}
