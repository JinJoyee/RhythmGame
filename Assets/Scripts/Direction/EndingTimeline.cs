using System;

public enum EndingPhase
{
    Playing,    // 끝 박자 전
    Ending,     // 모니터 꺼짐 + 음악 페이드아웃 중
    Finished,   // 결과 화면을 띄울 때
}

public readonly struct EndingState
{
    public readonly EndingPhase Phase;
    /// <summary>끝 박자부터 지난 시간(초). Playing이면 0.</summary>
    public readonly double ElapsedSec;

    public EndingState(EndingPhase phase, double elapsedSec)
    {
        Phase = phase;
        ElapsedSec = elapsedSec;
    }

    public override string ToString() => $"{Phase} ({ElapsedSec:0.00}s)";
}

/// <summary>
/// 엔딩 진행 계산. MonoBehaviour와 분리된 순수 C# 클래스 (테스트용).
/// 입력은 "현재 박자"뿐이다 → 플레이어 입력·판정과 상관없이 박자만으로 엔딩이 진행된다.
/// 끝 박자에 엔딩 시작, 그로부터 endingLengthSec 뒤에 결과 화면.
/// </summary>
public class EndingTimeline
{
    // 박자 → 초 변환에서 2.5초가 2.4999999초가 되는 부동소수점 오차 대비 (Judge·NoteTracker와 같은 이유)
    private const double BoundaryToleranceSec = 1e-9;

    private readonly double endBeat;
    private readonly double secPerBeat;
    private readonly double endingLengthSec;

    public EndingTimeline(double endBeat, double secPerBeat, double endingLengthSec)
    {
        if (secPerBeat <= 0) throw new ArgumentOutOfRangeException(nameof(secPerBeat));
        if (endingLengthSec < 0) throw new ArgumentOutOfRangeException(nameof(endingLengthSec));
        this.endBeat = endBeat;
        this.secPerBeat = secPerBeat;
        this.endingLengthSec = endingLengthSec;
    }

    public EndingState Evaluate(double beat)
    {
        if (beat < endBeat) return new EndingState(EndingPhase.Playing, 0);
        double elapsed = (beat - endBeat) * secPerBeat;
        return elapsed + BoundaryToleranceSec >= endingLengthSec
            ? new EndingState(EndingPhase.Finished, elapsed)
            : new EndingState(EndingPhase.Ending, elapsed);
    }
}
