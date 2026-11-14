using System;
using System.Collections.Generic;

public enum CursorMode
{
    Intro,      // 카운트인 전 (박자와 무관하게 천천히 깜빡임)
    CountIn,    // 첫 노트 전 카운트인 구간: 박마다 또렷하게 깜빡임
    Countdown,  // 노트 직전: 아래에서 위로 차오름. 꽉 차는 순간 = 누를 타이밍
    Idle,       // 노트 사이: 박마다 약하게 깜빡임
}

/// <summary>한 프레임의 커서 상태.</summary>
public readonly struct CursorFrame
{
    public readonly CursorMode Mode;
    /// <summary>Countdown 차오른 정도 0~1. 1 = 누를 타이밍. 다른 모드에선 0.</summary>
    public readonly float Fill;
    /// <summary>박 깜빡임 세기 0~1. 박이 시작되는 순간 1, 다음 박 직전 0. Intro·Countdown에선 0.</summary>
    public readonly float Pulse;

    public CursorFrame(CursorMode mode, float fill, float pulse)
    {
        Mode = mode;
        Fill = fill;
        Pulse = pulse;
    }

    public override string ToString() => $"{Mode} fill={Fill:0.00} pulse={Pulse:0.00}";
}

/// <summary>
/// 박자 표시(커서) 타이밍 계산. MonoBehaviour와 분리된 순수 C# 클래스 (테스트용).
/// 시각은 모두 "박자" 단위. 판정과 같은 시계로 잰 박자를 넣어야 꽉 차는 순간이 판정 목표 시각과 일치한다.
///
/// 규칙
/// - 카운트인: 첫 노트 countInBeats박 전부터 첫 노트까지 박마다 깜빡임.
/// - 카운트다운: 다음 노트 countdownBeats박 전부터 차오른다.
///   단, 앞·뒤 노트와의 간격보다 길게 잡지 않는다 → 반 박 연타는 반 박씩 두 번 빠르게 차오른다.
///   (카운트인 마지막 박은 첫 노트의 카운트다운과 겹치므로 카운트다운이 우선)
/// - 노트 시각이 지나도 판정되기 전(판정 대상 창 안)까지는 꽉 찬 상태를 유지한다.
/// </summary>
public class CursorTiming
{
    private readonly IReadOnlyList<double> noteBeats;
    private readonly double countInBeats;
    private readonly double countdownBeats;

    public CursorTiming(IReadOnlyList<double> noteBeats, double countInBeats = 8, double countdownBeats = 1)
    {
        if (noteBeats == null) throw new ArgumentNullException(nameof(noteBeats));
        if (countdownBeats <= 0) throw new ArgumentOutOfRangeException(nameof(countdownBeats));
        for (int i = 1; i < noteBeats.Count; i++)
        {
            if (noteBeats[i] <= noteBeats[i - 1])
            {
                throw new ArgumentException($"노트 박자는 오름차순이어야 합니다 (노트 {i - 1}, {i}).", nameof(noteBeats));
            }
        }
        this.noteBeats = noteBeats;
        this.countInBeats = countInBeats;
        this.countdownBeats = countdownBeats;
    }

    /// <summary>노트가 차오르기 시작하는 박자.</summary>
    public double GetCountdownStartBeat(int noteIndex) => noteBeats[noteIndex] - GetCountdownLengthBeats(noteIndex);

    /// <summary>노트가 차오르는 데 걸리는 박 수 = min(기본 길이, 앞 노트 간격, 뒤 노트 간격).</summary>
    public double GetCountdownLengthBeats(int noteIndex)
    {
        double length = countdownBeats;
        if (noteIndex > 0) length = Math.Min(length, noteBeats[noteIndex] - noteBeats[noteIndex - 1]);
        if (noteIndex + 1 < noteBeats.Count) length = Math.Min(length, noteBeats[noteIndex + 1] - noteBeats[noteIndex]);
        return length;
    }

    /// <param name="beat">현재 박자 (소수)</param>
    /// <param name="nextNoteIndex">아직 판정 안 된 다음 노트 번호. 다 끝났으면 노트 수 이상.</param>
    public CursorFrame Evaluate(double beat, int nextNoteIndex)
    {
        if (nextNoteIndex < noteBeats.Count)
        {
            double start = GetCountdownStartBeat(nextNoteIndex);
            if (beat >= start)
            {
                double fill = (beat - start) / GetCountdownLengthBeats(nextNoteIndex);
                return new CursorFrame(CursorMode.Countdown, (float)Math.Min(fill, 1.0), 0f);
            }
        }

        if (noteBeats.Count > 0 && nextNoteIndex == 0)
        {
            double countInStart = noteBeats[0] - countInBeats;
            if (beat < countInStart) return new CursorFrame(CursorMode.Intro, 0f, 0f);
            return new CursorFrame(CursorMode.CountIn, 0f, PulseAt(beat));
        }

        return new CursorFrame(CursorMode.Idle, 0f, PulseAt(beat));
    }

    // 박이 시작되는 순간 1에서 다음 박 직전 0으로 줄어든다.
    private static float PulseAt(double beat)
    {
        double frac = beat - Math.Floor(beat);
        return (float)(1.0 - frac);
    }
}
