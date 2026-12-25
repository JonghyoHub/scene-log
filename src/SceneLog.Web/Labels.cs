using SceneLog.Core;

namespace SceneLog.Web;

/// <summary>화면에 보여주는 이름.</summary>
public static class Labels
{
    public static string For(VideoType type) => type switch
    {
        VideoType.Video => "동영상",
        VideoType.Short => "쇼츠",
        VideoType.Live => "라이브",
        _ => type.ToString(),
    };

    public static string For(VideoSource source) => source switch
    {
        VideoSource.Official => "공식",
        VideoSource.Woni => "안원잘부",
        VideoSource.TheMuze => "더뮤즈",
        VideoSource.MusicShow => "음악방송",
        VideoSource.Variety => "예능",
        _ => source.ToString(),
    };

    public static string For(VideoCategory category) => category switch
    {
        VideoCategory.MusicVideo => "뮤직비디오",
        VideoCategory.MusicShow => "음악방송",
        VideoCategory.Fancam => "직캠",
        VideoCategory.Dance => "안무",
        VideoCategory.Behind => "비하인드",
        VideoCategory.Variety => "예능",
        VideoCategory.Vlog => "브이로그",
        VideoCategory.Showcase => "쇼케이스·공연",
        VideoCategory.Other => "기타",
        VideoCategory.Uncategorized => "미분류",
        _ => category.ToString(),
    };

    /// <summary>공식과 원이 채널은 정해 둔 이름으로, 나머지는 채널 이름으로 표시한다.</summary>
    public static string SourceTag(Video video) =>
        video.Source is VideoSource.Official or VideoSource.Woni ? For(video.Source) : video.ChannelTitle;

    public static string Duration(int seconds)
    {
        var time = TimeSpan.FromSeconds(seconds);
        return time.TotalHours >= 1
            ? $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}"
            : $"{time.Minutes}:{time.Seconds:00}";
    }
}
