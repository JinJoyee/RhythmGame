using System;
using System.Collections.Generic;

/// <summary>구간 목록을 노트 박자 목록으로 펼친다. 순수 C# (테스트용).</summary>
public static class ChartBuilder
{
    public const int BeatsPerBar = 4;

    /// <summary>
    /// 각 구간을 노트 박자로 펼쳐 오름차순으로 돌려준다.
    /// 연타 노트는 "기준 박 + 0.5박"에 추가된다 (기준 박에도 노트가 있어야 2연타가 된다).
    /// </summary>
    public static List<double> BuildBeats(IEnumerable<ChartSection> sections)
    {
        var beats = new List<double>();
        foreach (ChartSection section in sections)
        {
            if (section.IntervalBeats <= 0)
            {
                throw new ArgumentException($"구간 '{section.Label}'의 간격은 0보다 커야 합니다.");
            }

            // 박자를 더해 가지 않고 i * 간격으로 계산한다 (0.25 같은 값을 반복해서 더할 때 생기는 누적 오차 방지).
            for (int i = 0; ; i++)
            {
                double beat = section.StartBeat + i * (double)section.IntervalBeats;
                if (beat >= section.EndBeat) break;
                beats.Add(beat);

                double beatInBar = (beat - section.StartBeat) % BeatsPerBar;
                if (section.AddBurst && beatInBar == section.BurstBeatInBar)
                {
                    beats.Add(beat + 0.5);
                }
            }
        }
        beats.Sort();
        return beats;
    }
}
