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

    [Fact]
    public void 저장소의_설정_파일을_읽을_수_있다()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root.FullName, "SceneLog.slnx"))) root = root.Parent!;

        var config = CollectorConfig.Load(Path.Combine(root.FullName, "config", "collector.json"));

        Assert.Contains(config.Channels, c => c.Source == VideoSource.Official);
    }

    private async Task<IReadOnlyList<Video>> CollectAsync(CollectorConfig? config = null) =>
        (await new VideoCollector(_youTube, config ?? _config, TimeProvider.System).CollectAsync()).Videos;

    private sealed class FakeYouTubeClient : IYouTubeClient
    {
        public Dictionary<string, IReadOnlyList<string>> Playlists { get; } = [];
        public Dictionary<string, VideoDetails> Videos { get; } = [];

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
