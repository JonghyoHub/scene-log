namespace SceneLog.Web;

/// <param name="Changes">쓰는 사람이 느낄 수 있는 변화만 적는다.</param>
public sealed record Release(string Version, DateOnly Date, IReadOnlyList<string> Changes);

/// <summary>버전 기록. 새 버전은 맨 위에 추가하고, 화면의 현재 버전도 여기서 읽는다.</summary>
public static class Releases
{
    public static string Current => All[0].Version;

    public static IReadOnlyList<Release> All { get; } =
    [
        new("1.3", new DateOnly(2026, 12, 26),
        [
            "멤버와 곡으로 영상을 찾을 수 있어요. 휴대폰에서는 \"조건\"을 누르면 나와요.",
        ]),
        new("1.2", new DateOnly(2026, 12, 26),
        [
            "다 본 영상을 목록에서 뺄 수 있어요.",
            "목록에서 고른 조건과 정렬이 새로고침해도 남아요. 자주 보는 조건은 북마크해 둘 수 있어요.",
        ]),
        new("1.1", new DateOnly(2026, 12, 26),
        [
            "보다 만 영상을 첫 화면 맨 위의 이어보기에서 바로 이어 볼 수 있어요.",
            "몰아보기를 버튼 하나로 합치고, 범위와 순서, 쇼츠 포함 여부를 고르고 시작하게 했어요. 최근 며칠까지 볼지도 정할 수 있어요.",
            "휴대폰에서 영상이 더 위에 보이도록 첫 화면 위쪽을 줄였어요.",
            "카테고리를 접고 펼칠 수 있어요.",
            "버전 기록을 추가했어요.",
        ]),
        new("1.0", new DateOnly(2026, 12, 26),
        [
            "공식 채널과 안원잘부 채널, 음악방송과 예능에 나온 리센느 영상을 2시간마다 모아요.",
            "카테고리, 유형, 출처, 검색으로 영상을 찾을 수 있어요.",
            "보던 위치부터 이어서 재생하고, 아직 안 본 영상을 몰아볼 수 있어요.",
            "마음에 드는 영상은 즐겨찾기하고, 보고 싶지 않은 영상은 숨길 수 있어요.",
            "로그인하면 시청 기록과 즐겨찾기, 숨긴 영상을 기기 간에 맞춰요.",
        ]),
    ];
}
