using System.Text;
using System.Text.RegularExpressions;

namespace SceneLog.Core;

/// <summary>제목과 설명의 해시태그에 적힌 이름으로 영상에 나온 멤버를 찾는다.</summary>
public static class MemberClassifier
{
    // 언제나, 메이킹, 올리브영처럼 다른 낱말의 일부인 것을 거르려고 이름 뒤에는 조사와 호칭만 받는다.
    private const string KoreanEnd = "(?=$|[^가-힣]|[이가은는을를의와과랑도만에님양씨아야]|이랑|한테|언니|쨩|짱)";

    private static readonly (Member Member, Regex Name)[] Names =
    [
        Create(Member.Woni, "원이", "WONI|Woni", "ウォニ"),
        Create(Member.Liv, "리브", "LIV|Liv", "リブ"),
        Create(Member.Minami, "미나미", "MINAMI|Minami", "ミナミ"),
        Create(Member.May, "메이", "MAY", "メイ"),
        Create(Member.Zena, "제나", "ZENA|Zena", "ゼナ"),
    ];

    public static IReadOnlyList<Member> Classify(string title, string description, VideoSource source)
    {
        var inTitle = Find(title.Normalize(NormalizationForm.FormKC));
        var inTags = Find(Hashtags.Of(description));

        // 데뷔 초에는 한 명만 나와도 다섯 명을 모두 태그했으므로 제목을 먼저 믿는다.
        var isTaggedAsGroup = inTags.Count == Names.Length;
        IEnumerable<Member> members = inTitle.Count == 0 ? inTags
            : isTaggedAsGroup ? inTitle
            : inTitle.Union(inTags);

        // 원이 채널은 본인 이름을 거의 적지 않는다.
        if (!members.Any() && source == VideoSource.Woni) members = [Member.Woni];
        return [.. members.Order()];
    }

    private static List<Member> Find(string text) =>
        [.. Names.Where(n => n.Name.IsMatch(text)).Select(n => n.Member)];

    private static (Member, Regex) Create(Member member, string korean, string english, string japanese) => (member, new Regex(
        $"(?<![가-힣]){korean}{KoreanEnd}|(?<![A-Za-z])(?:{english})(?![A-Za-z])|{japanese}(?![ァ-ヶー])"));
}
