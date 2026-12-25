using SceneLog.Core;

namespace SceneLog.Tests;

public class SongClassifierTests
{
    [Theory]
    [InlineData("RESCENE (리센느) 'With' Official MV", "With")]
    [InlineData("With - RESCENE (리센느) | SBS 261115 방송", "With")]
    [InlineData("[#음중직캠] RESCENE LIV (리센느 리브) – With FanCam | 쇼! 음악중심", "With")]
    [InlineData("[FAN CAM 4K] 백화요란 (Inside Out) - RESCENE", "Inside Out")]
    [InlineData("리센느 원이 데자부 챌린지", "Deja Vu")]
    [InlineData("[쇼챔직캠 4K] RESCENE - UhUh (리센느 - 어어)", "UhUh")]
    [InlineData("[THE SHOW] RESCENE, YoYo (리센느, YoYo)", "YoYo")]
    public void 제목의_곡명으로_찾는다(string title, string expected) =>
        Assert.Equal([expected], SongClassifier.Classify(title, ""));

    [Theory]
    [InlineData("With 규빈🩶toxic till the end (acoustic cover)")]
    [InlineData("갸루 미러전 (with 리센느 미나미)")]
    [InlineData("It's time to shine my bloom with #tripleS")]
    [InlineData("프리티걸즈💝한순간도, 눈을 뗄 수가 없잖아😍")]
    public void 흔한_단어나_비슷한_말은_곡으로_보지_않는다(string title) =>
        Assert.Empty(SongClassifier.Classify(title, ""));

    [Fact]
    public void 해시태그에서도_찾는다() =>
        Assert.Equal(["With", "Pretty Girl"], SongClassifier.Classify("Yeah", "#With_challenge #PrettyGirl_challenge"));

    [Fact]
    public void 설명_본문의_곡_목록은_쓰지_않는다() =>
        Assert.Empty(SongClassifier.Classify("플레이리스트", "00:00 LOVE ATTACK\n03:00 Runaway"));
}
