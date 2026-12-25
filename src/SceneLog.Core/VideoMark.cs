using System.Globalization;

namespace SceneLog.Core;

/// <summary>즐겨찾기나 숨김처럼 켜고 끄는 표시. 끈 것도 시각과 함께 남겨야 다른 기기의 옛 기록이 되살아나지 않는다.</summary>
public sealed record VideoMark(bool On, DateTimeOffset UpdatedAt)
{
    private const char OffPrefix = '-';

    /// <summary>브라우저에 저장하는 형식. 켠 표시는 시각만, 끈 표시는 앞에 -를 붙여 적는다.</summary>
    public string Format()
    {
        var time = UpdatedAt.ToString("O", CultureInfo.InvariantCulture);
        return On ? time : OffPrefix + time;
    }

    /// <summary>시각을 읽을 수 없으면 가장 오래된 표시로 본다.</summary>
    public static VideoMark Parse(string text)
    {
        var on = !text.StartsWith(OffPrefix);
        var known = DateTimeOffset.TryParse(
            on ? text : text[1..], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var time);
        return new VideoMark(on, known ? time : DateTimeOffset.UnixEpoch);
    }

    /// <summary>나중에 바꾼 쪽을 따른다. 시각이 같으면 켠 쪽을 따라 어느 기기에서 합쳐도 결과가 같다.</summary>
    public static VideoMark? Merge(VideoMark? a, VideoMark? b)
    {
        if (a is null || b is null) return a ?? b;
        if (a.UpdatedAt == b.UpdatedAt) return a.On ? a : b;
        return a.UpdatedAt > b.UpdatedAt ? a : b;
    }
}
