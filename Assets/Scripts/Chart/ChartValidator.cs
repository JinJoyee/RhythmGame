using System.Collections.Generic;

/// <summary>
/// 차트 데이터의 실수를 찾아낸다. 순수 C# (테스트용).
/// 문제 목록을 문자열로 돌려주고, StageChart가 인스펙터 값이 바뀔 때마다 경고로 띄운다.
/// </summary>
public static class ChartValidator
{
    /// <param name="noteBeats">노트 박자 목록</param>
    /// <param name="text">스테이지 글</param>
    /// <param name="endBeat">스테이지 끝 박자. 모든 노트는 이보다 앞에 있어야 한다.</param>
    /// <param name="minGapBeats">
    /// 노트 사이 최소 간격(박). 판정 대상 창이 서로 겹치지 않으려면 (창 × 2)보다 넓어야 한다.
    /// </param>
    public static List<string> Validate(IReadOnlyList<double> noteBeats, string text, double endBeat, double minGapBeats)
    {
        var problems = new List<string>();

        int typeable = TypingText.CountTypeable(text);
        if (noteBeats.Count != typeable)
        {
            problems.Add($"노트 수({noteBeats.Count})와 입력할 글자 수({typeable})가 다릅니다.");
        }

        for (int i = 0; i < noteBeats.Count; i++)
        {
            if (noteBeats[i] < 0)
            {
                problems.Add($"노트 {i}의 박자({noteBeats[i]})가 0보다 앞입니다.");
            }
            if (noteBeats[i] >= endBeat)
            {
                problems.Add($"노트 {i}의 박자({noteBeats[i]})가 끝 박자({endBeat}) 이후입니다.");
            }
            if (i > 0)
            {
                double gap = noteBeats[i] - noteBeats[i - 1];
                if (gap <= 0)
                {
                    problems.Add($"노트 {i - 1}, {i}의 순서가 잘못됐거나 같은 박자입니다 ({noteBeats[i - 1]}, {noteBeats[i]}).");
                }
                else if (gap < minGapBeats)
                {
                    problems.Add($"노트 {i - 1}, {i}의 간격({gap}박)이 최소 간격({minGapBeats:F3}박)보다 좁습니다.");
                }
            }
        }
        return problems;
    }
}
