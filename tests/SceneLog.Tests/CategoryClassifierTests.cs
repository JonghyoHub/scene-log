using SceneLog.Core;

namespace SceneLog.Tests;

public class CategoryClassifierTests
{
    [Theory]
    [InlineData("RESCENE (리센느) 'With' Official MV", VideoCategory.MusicVideo)]
    [InlineData("RESCENE (리센느) 'Runaway' Dance Practice", VideoCategory.Dance)]
    [InlineData("RESCENE (리센느) 'Walk Like This' CHOREOGRAPHY", VideoCategory.Dance)]
    [InlineData("미나미 (MINAMI) 'TITANIUM' COVER (원곡: David Guetta)", VideoCategory.Song)]
    [InlineData("RESCENE (리센느) 'PULSE' Album Live", VideoCategory.Song)]
    [InlineData("𝗥𝗘𝗦𝗖𝗘𝗡𝗘 𝗣𝗟𝗔𝗬𝗟𝗜𝗦𝗧 | 산책할 때 듣기 좋은 플레이리스트💿", VideoCategory.Song)]
    [InlineData("RESCENE (리센느) 'Glow Up' Album Unboxing", VideoCategory.Variety)]
    [InlineData("[Special Clip] RESCENE (리센느) 2026 추석 인사 영상", VideoCategory.Other)]
    [InlineData("RESCENE (리센느) 2026 KGMA Behind", VideoCategory.Behind)]
    [InlineData("다들 많이 기다렸지?💃ㅣRESCENE (리센느) 'Runaway' Dance Practice Behind", VideoCategory.Behind)]
    [InlineData("[K-Choreo 8K] 리센느 직캠 'With' (RESCENE Choreography) @MusicBank 261106", VideoCategory.Fancam)]
    [InlineData("리마인 우리 안아🫂ㅣRESCENE (리센느) 'With' MV Behind", VideoCategory.Behind)]
    [InlineData("[안방1열 직캠4K] 리센느 원이 'With' (RESCENE WONI FanCam)", VideoCategory.Fancam)]
    [InlineData("[#음중풀캠8K] RESCENE (리센느) – With FullCam", VideoCategory.Fancam)]
    [InlineData("미나미 브이로그지🎁 ㅣ MINAMI’s B-Day Vlog", VideoCategory.Vlog)]
    [InlineData("RESCENE 4th Mini Album [PULSE] SHOWCASE LIVE", VideoCategory.Showcase)]
    [InlineData("Playlist 🎧 | 2025 RESCENE 1st FAN-CON : Project 326", VideoCategory.Showcase)]
    public void 제목_규칙으로_분류한다(string title, VideoCategory expected)
    {
        Assert.Equal([expected], Classify(title));
    }

    [Theory]
    [InlineData("RESCENE (리센느) ‘LOVE ATTACK’ Official MV Teaser #2")]
    [InlineData("RESCENE (리센느) 'With' MV Reaction")]
    [InlineData("RESCENE (리센느) 'With' 응원법 (Fanchant Guide)")]
    public void 티저와_리액션과_응원법은_기타로_분류한다(string title)
    {
        Assert.Equal([VideoCategory.Other], Classify(title));
    }

    [Fact]
    public void 다른_카테고리가_있으면_기타를_붙이지_않는다()
    {
        Assert.Equal([VideoCategory.Behind], Classify("RESCENE (리센느) 'With' MV Teaser Behind"));
    }

    [Theory]
    [InlineData(VideoSource.Official, "SHOWCASE LIVE", new[] { VideoCategory.Live, VideoCategory.Showcase })]
    [InlineData(VideoSource.Official, "메라디오🍀☀️", new[] { VideoCategory.Live })]
    [InlineData(VideoSource.Variety, "라디오 생방송", new[] { VideoCategory.Variety })]
    [InlineData(VideoSource.Woni, "메라디오🍀☀️", new[] { VideoCategory.Other })]
    public void 공식_채널의_라이브만_라이브에_넣는다(VideoSource source, string title, VideoCategory[] expected)
    {
        Assert.Equal(expected, CategoryClassifier.Classify(title, VideoType.Live, source, []));
    }

    [Fact]
    public void 재생목록과_제목의_카테고리를_함께_붙인다()
    {
        var result = CategoryClassifier.Classify(
            "[안방1열 직캠4K] 리센느 원이 'With'", VideoType.Video, VideoSource.MusicShow, [VideoCategory.MusicShow]);

        Assert.Equal([VideoCategory.MusicShow, VideoCategory.Fancam], result);
    }

    [Theory]
    [InlineData(VideoSource.MusicShow, VideoType.Video, VideoCategory.MusicShow)]
    [InlineData(VideoSource.Variety, VideoType.Short, VideoCategory.Variety)]
    [InlineData(VideoSource.Official, VideoType.Video, VideoCategory.Uncategorized)]
    [InlineData(VideoSource.Woni, VideoType.Video, VideoCategory.Variety)]
    [InlineData(VideoSource.Official, VideoType.Short, VideoCategory.Other)]
    [InlineData(VideoSource.Official, VideoType.Live, VideoCategory.Live)]
    public void 맞는_규칙이_없으면_출처와_유형으로_정한다(VideoSource source, VideoType type, VideoCategory expected)
    {
        Assert.Equal([expected], CategoryClassifier.Classify("메라디오🍀☀️", type, source, []));
    }

    private static IReadOnlyList<VideoCategory> Classify(string title) =>
        CategoryClassifier.Classify(title, VideoType.Video, VideoSource.Official, []);
}
