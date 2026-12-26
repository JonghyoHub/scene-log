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

    public static string For(Member member) => member switch
    {
        Member.Woni => "원이",
        Member.Liv => "리브",
        Member.Minami => "미나미",
        Member.May => "메이",
        Member.Zena => "제나",
        _ => member.ToString(),
    };

    public static string For(VideoCategory category) => category switch
    {
        VideoCategory.MusicVideo => "뮤직비디오",
        VideoCategory.Song => "노래",
        VideoCategory.MusicShow => "음악방송",
        VideoCategory.Fancam => "직캠",
        VideoCategory.Dance => "안무",
        VideoCategory.Behind => "비하인드",
        VideoCategory.Variety => "예능",
        VideoCategory.NaYeonSu => "나연수",
        VideoCategory.Ad => "광고",
        VideoCategory.Vlog => "브이로그",
        VideoCategory.Showcase => "쇼케이스·공연",
        VideoCategory.Live => "라이브",
        VideoCategory.VariousArtists => "여러 가수",
        VideoCategory.Other => "기타",
        VideoCategory.Uncategorized => "미분류",
        _ => category.ToString(),
    };

    public static string For(WatchStatus status) => status switch
    {
        WatchStatus.Unwatched => "미시청",
        WatchStatus.Watching => "보는 중",
        WatchStatus.Completed => "시청 완료",
        _ => status.ToString(),
    };

    /// <summary>고른 조건을 "안무, 공식"처럼 한 줄로 적는다.</summary>
    public static string For(VideoFilter filter)
    {
        string?[] parts =
        [
            filter.Category is { } category ? For(category) : null,
            filter.Member is { } member ? For(member) : null,
            filter.Song,
            filter.Type is { } type ? For(type) : null,
            filter.Source is { } source ? For(source) : null,
            filter.FavoriteIds is null ? null : "즐겨찾기",
            filter.CompletedIds is null ? null : "시청 완료 제외",
            filter.Search is "" ? null : $"'{filter.Search}' 검색",
        ];
        return string.Join(", ", parts.OfType<string>());
    }

    /// <summary>영역, 고른 조건, 순서를 한 줄로 적는다.</summary>
    public static string For(VideoList list)
    {
        var area = list.RecentDays switch
        {
            null => "전체 영상",
            KoreanTime.WeekDays => "최근 일주일",
            var days => $"최근 {days}일",
        };
        var filter = list.Filter == new VideoFilter() ? "" : $", {For(list.Filter)}";
        return $"{area}{filter}, {(list.OldestFirst ? "오래된순" : "최신순")}";
    }

    /// <summary>공식과 원이 채널은 정해 둔 이름으로, 나머지는 채널 이름으로 표시한다.</summary>
    public static string SourceTag(Video video) =>
        video.Source is VideoSource.Official or VideoSource.Woni ? For(video.Source) : video.ChannelTitle;

    public static string Ago(TimeSpan age) => age switch
    {
        { TotalMinutes: < 1 } => "방금",
        { TotalHours: < 1 } => $"{(int)age.TotalMinutes}분 전",
        { TotalDays: < 1 } => $"{(int)age.TotalHours}시간 전",
        _ => $"{(int)age.TotalDays}일 전",
    };

    public static string Duration(int seconds)
    {
        var time = TimeSpan.FromSeconds(seconds);
        return time.TotalHours >= 1
            ? $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}"
            : $"{time.Minutes}:{time.Seconds:00}";
    }
}
