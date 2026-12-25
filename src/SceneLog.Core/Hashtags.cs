using System.Text.RegularExpressions;

namespace SceneLog.Core;

internal static partial class Hashtags
{
    /// <summary>본문에는 다른 출연자나 곡 목록이 섞여 있어 해시태그만 모은다.</summary>
    public static string Of(string text) => string.Join(' ', Tag().Matches(text).Select(m => m.Value));

    [GeneratedRegex(@"#\w+")]
    private static partial Regex Tag();
}
