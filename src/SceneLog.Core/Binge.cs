namespace SceneLog.Core;

/// <summary>목록의 한 영역에서 영상을 순서대로 이어 보는 방법.</summary>
/// <param name="IncludeShorts">유형을 쇼츠로 고르면 이 값과 상관없이 쇼츠를 재생한다.</param>
/// <param name="IncludeCompleted">다 본 영상도 다시 재생할지. 아니면 아직 다 보지 않은 영상만 재생한다.</param>
public sealed record Binge(VideoList List, bool IncludeShorts, bool IncludeCompleted = false)
{
    /// <param name="videos">최신순으로 정렬된 전체 영상.</param>
    /// <param name="afterId">재생 순서에서 이 영상보다 뒤에 있는 것만 고른다. null이면 처음부터.</param>
    public IEnumerable<Video> Remaining(
        IReadOnlyList<Video> videos, Func<string, bool> isCompleted, DateTimeOffset now, string? afterId = null)
    {
        var ordered = List.OldestFirst ? videos.Reverse() : videos;
        if (afterId is not null)
            ordered = ordered.SkipWhile(v => v.Id != afterId).Skip(1);
        return ordered.Where(v => CanPlay(v, now) && (IncludeCompleted || !isCompleted(v.Id)));
    }

    private bool CanPlay(Video video, DateTimeOffset now) =>
        video.Embeddable
        && List.Contains(video, now)
        && List.Filter.Features(video)
        && (IncludeShorts || List.Filter.Type == VideoType.Short || video.Type != VideoType.Short);
}
