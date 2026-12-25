using SceneLog.Core;

namespace SceneLog.Tests;

public class MemberClassifierTests
{
    [Theory]
    [InlineData("[안방1열 직캠4K] 리센느 원이 'With' (RESCENE WONI FanCam)", Member.Woni)]
    [InlineData("리브랑 놀자 🥲", Member.Liv)]
    [InlineData("HAPPY BIRTHDAY TO MINAMI 🎂💙", Member.Minami)]
    [InlineData("그립감이 좋은 햇살 메이 섬유유연제 CF", Member.May)]
    [InlineData("리센느 신라공주 👑 제나가 부르는 ‘만약에’", Member.Zena)]
    public void 제목의_이름으로_찾는다(string title, Member expected) =>
        Assert.Equal([expected], Classify(title));

    [Theory]
    [InlineData("언제나 함께하는 메이킹 필름")]
    [InlineData("올리브영에서 만난 직원이 추천한 메이크업")]
    [InlineData("LIVE | Maybe")]
    public void 다른_낱말의_일부는_찾지_않는다(string title) => Assert.Empty(Classify(title));

    [Fact]
    public void 제목에_없으면_해시태그에서_찾는다() =>
        Assert.Equal([Member.Liv, Member.Zena], Classify("🖤💜의 Love game", "#LIV #리브 #ZENA #제나\n#RESCENE"));

    [Fact]
    public void 설명_본문의_이름은_쓰지_않는다() => Assert.Empty(Classify("인터뷰", "원이와 메이가 나와요"));

    [Fact]
    public void 다섯_명을_모두_태그했으면_제목을_따른다() =>
        Assert.Equal([Member.Minami], Classify("(b˙◁˙ )b💙 #미나미", "#원이 #리브 #미나미 #메이 #제나"));

    [Fact]
    public void 원이_채널은_이름이_없으면_원이로_본다()
    {
        Assert.Equal([Member.Woni], Classify("치바갸루와 거제갸루", source: VideoSource.Woni));
        Assert.Equal([Member.Minami], Classify("미나미의 볼터치교실", source: VideoSource.Woni));
    }

    private static IReadOnlyList<Member> Classify(
        string title, string description = "", VideoSource source = VideoSource.Official) =>
        MemberClassifier.Classify(title, description, source);
}
