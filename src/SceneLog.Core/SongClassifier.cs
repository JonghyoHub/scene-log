using System.Text;
using System.Text.RegularExpressions;

namespace SceneLog.Core;

/// <summary>제목과 설명의 해시태그로 어느 곡의 영상인지 찾는다. 타이틀곡과 활동곡만 다룬다.</summary>
public static class SongClassifier
{
    /// <summary>새 곡은 맨 위에 추가한다. 화면에서도 이 순서로 보여준다.</summary>
    private static readonly (string Title, Regex Name)[] Songs =
    [
        CommonWord("With"),
        Create("Inside Out", @"백화요란|inside[ _]?out"),
        Create("Pretty Girl", "pretty[ _]?girl(?!s)|프리티 ?걸(?!즈)"),
        Create("Runaway", "runaway|런어웨이"),
        Create("Busy Boy", "busy[ _]?boy"),
        CommonWord("Bloom"),
        Create("Heart Drop", "heart[ _]?drop|하트 ?드롭"),
        Create("Deja Vu", "deja[ _]?vu|데자뷰|데자부"),
        Create("Glow Up", "glow[ _]?up|글로우 ?업"),
        Create("Pinball", "pinball|핀볼|ピンボール"),
        Create("LOVE ATTACK", "love[ _]?attack|러브 ?어택"),
        Create("UhUh", @"\buh[ _]?uh(?![a-z])"),
        Create("YoYo", @"\byo-?yo(?![a-z])"),
    ];

    public static IReadOnlyList<string> All { get; } = [.. Songs.Select(s => s.Title)];

    public static IReadOnlyList<string> Classify(string title, string description)
    {
        title = title.Normalize(NormalizationForm.FormKC);
        var tags = Hashtags.Of(description);
        return [.. Songs.Where(s => s.Name.IsMatch(title) || s.Name.IsMatch(tags)).Select(s => s.Title)];
    }

    private static (string, Regex) Create(string title, string pattern) =>
        (title, new Regex(pattern, RegexOptions.IgnoreCase));

    /// <summary>평범한 영어 단어이기도 한 곡은 따옴표 안, 곡명을 적는 자리, 해시태그에 있을 때만 받는다.</summary>
    private static (string, Regex) CommonWord(string title) => Create(title,
        $@"[‘'“""’]{title}[’'”""‘]"
        + $@"|[-–] ?{title}(?= *(?:$|[|(@#ㅣ]|fan ?cam|full ?cam))"
        + $@"|(?:^|[\]|+,]) ?{title} ?(?:[-–] ?(?:RESCENE|리센느)|[+|’'])"
        + $@"|#{title}(?:_?challenge)?(?!\w)");
}
