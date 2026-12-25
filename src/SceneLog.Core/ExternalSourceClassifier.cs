using System.Text.RegularExpressions;

namespace SceneLog.Core;

/// <summary>한 채널이 무대와 예능을 함께 올리므로, 찾은 영상의 출처를 제목으로 정한다. 무대라는 단서가 없으면 예능이다.</summary>
public static partial class ExternalSourceClassifier
{
    public static VideoSource Classify(string title) =>
        Stage().IsMatch(title) && !NotStage().IsMatch(title) ? VideoSource.MusicShow : VideoSource.Variety;

    [GeneratedRegex(
        """
        인기가요|inkigayo|음악중심|music\s?core|뮤직뱅크|music\s?bank|m\s?countdown|엠카|쇼!?\s?챔|show\s?champion
        |더쇼|the\s?show\b|simply\s?k-?pop|SBS\s\d{6}\s방송|가요대|gayo|\#(AAA|MMA)\d{4}\]\sRESCENE\b|\d{4}\s?MAMA|드림콘서트|dream\s?concert
        |super\s?live|music\sden\sstage|x\sstage|preshow|직캠|페이스캠|fan\s?cam|full\s?cam|facecam|안방1열|앵콜|encore|컴백\s?무대
        """,
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex Stage();

    [GeneratedRegex(
        """
        UP코노|매점가요|직캠보고서|보이스캠|비하인드|behind|인터뷰|interview|리액션|reaction|엠씨|\bMC\b|챌린지|challenge
        |teaser|티저|예고|선공개|playlist|모음|공항|출국|귀국|입국|red\s?carpet
        """,
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex NotStage();
}
