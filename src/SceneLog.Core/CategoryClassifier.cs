using System.Text.RegularExpressions;

namespace SceneLog.Core;

/// <summary>
/// 시리즈 재생목록과 제목 규칙으로 카테고리를 모으고, 하나도 없으면 출처 기본값을 쓴다.
/// 설정 파일의 직접 지정은 이 결과보다 우선하므로 호출하는 쪽에서 먼저 확인한다.
/// </summary>
public static partial class CategoryClassifier
{
    public static IReadOnlyList<VideoCategory> Classify(
        string title,
        VideoType type,
        VideoSource source,
        IEnumerable<VideoCategory> playlistCategories)
    {
        var categories = new SortedSet<VideoCategory>(playlistCategories);

        if (MusicVideo().IsMatch(title) && !NotMusicVideo().IsMatch(title)) categories.Add(VideoCategory.MusicVideo);
        if (Fancam().IsMatch(title)) categories.Add(VideoCategory.Fancam);
        if (Dance().IsMatch(title)) categories.Add(VideoCategory.Dance);
        if (Behind().IsMatch(title)) categories.Add(VideoCategory.Behind);
        if (Vlog().IsMatch(title)) categories.Add(VideoCategory.Vlog);
        if (Showcase().IsMatch(title)) categories.Add(VideoCategory.Showcase);

        if (categories.Count == 0 && GetDefault(title, type, source) is { } fallback) categories.Add(fallback);
        if (IsOfficialLive(type, source)) categories.Add(VideoCategory.Live);

        return [.. categories];
    }

    private static bool IsOfficialLive(VideoType type, VideoSource source) =>
        type == VideoType.Live && source == VideoSource.Official;

    private static VideoCategory? GetDefault(string title, VideoType type, VideoSource source) => source switch
    {
        VideoSource.MusicShow => VideoCategory.MusicShow,
        VideoSource.Variety => VideoCategory.Variety,
        _ when IsOfficialLive(type, source) => null,
        // 쇼츠와 라이브는 수가 많아 미분류에 넣으면 확인할 동영상이 묻힌다.
        _ when type != VideoType.Video || Other().IsMatch(title) => VideoCategory.Other,
        _ => VideoCategory.Uncategorized,
    };

    [GeneratedRegex(@"\bM/?V\b|뮤직비디오", RegexOptions.IgnoreCase)]
    private static partial Regex MusicVideo();

    [GeneratedRegex("teaser|티저|reaction|리액션|behind|비하인드", RegexOptions.IgnoreCase)]
    private static partial Regex NotMusicVideo();

    [GeneratedRegex("teaser|티저|reaction|리액션|fanchant|응원법", RegexOptions.IgnoreCase)]
    private static partial Regex Other();

    [GeneratedRegex(@"직캠|fan\s?cam|full\s?cam", RegexOptions.IgnoreCase)]
    private static partial Regex Fancam();

    [GeneratedRegex(@"dance\s?practice|performance", RegexOptions.IgnoreCase)]
    private static partial Regex Dance();

    [GeneratedRegex("behind|비하인드", RegexOptions.IgnoreCase)]
    private static partial Regex Behind();

    [GeneratedRegex("vlog|브이로그", RegexOptions.IgnoreCase)]
    private static partial Regex Vlog();

    [GeneratedRegex(@"showcase|쇼케이스|fan-?con\b|팬콘", RegexOptions.IgnoreCase)]
    private static partial Regex Showcase();
}
