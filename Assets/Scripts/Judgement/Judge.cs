using System;

/// <summary>판정 등급. 나중에 3단계(Perfect/Good/Miss)로 확장할 때 여기에 추가한다.</summary>
public enum JudgementGrade
{
    Miss,
    Hit,
}

/// <summary>판정 결과: 등급과 함께 오차(ms)도 넘긴다 (UI 표시·튜닝 로그용).</summary>
public readonly struct JudgementResult
{
    public readonly JudgementGrade Grade;
    /// <summary>입력 시각 - 목표 시각 (ms). 양수 = 늦게 누름, 음수 = 일찍 누름.</summary>
    public readonly double ErrorMs;

    public JudgementResult(JudgementGrade grade, double errorMs)
    {
        Grade = grade;
        ErrorMs = errorMs;
    }
}

/// <summary>
/// 입력 시각과 목표 시각으로 판정한다. MonoBehaviour에 의존하지 않는 순수 C# 클래스 (테스트용).
/// 구조: ① 오차(ms) 계산 → ② 오차에 임계치를 적용해 등급 결정.
/// </summary>
public class Judge
{
    private readonly double hitWindowMs;

    // 부동소수점 오차 보정. 시각(초)끼리 빼면 정확히 80ms여야 할 값이 80.00000000004ms가 되어
    // 경계값인데도 Miss가 나는 경우가 있다 (예: 1000.3초 시점). 1ns 정도의 여유를 둔다.
    private const double BoundaryToleranceMs = 1e-6;

    /// <param name="hitWindowMs">Hit로 인정하는 최대 오차(ms). 경계값 포함 (오차가 정확히 이 값이면 Hit).</param>
    public Judge(double hitWindowMs)
    {
        if (hitWindowMs < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(hitWindowMs), "판정 범위는 0 이상이어야 합니다.");
        }
        this.hitWindowMs = hitWindowMs;
    }

    /// <summary>① 오차 계산. 두 시각은 같은 시계(dspTime) 기준, 초 단위.</summary>
    public static double CalculateErrorMs(double inputTimeSec, double targetTimeSec)
    {
        return (inputTimeSec - targetTimeSec) * 1000.0;
    }

    /// <summary>② 오차(ms)에 임계치를 적용해 등급을 정한다.</summary>
    public JudgementGrade GradeOf(double errorMs)
    {
        return Math.Abs(errorMs) <= hitWindowMs + BoundaryToleranceMs ? JudgementGrade.Hit : JudgementGrade.Miss;
    }

    /// <summary>①+② 한 번에.</summary>
    public JudgementResult Evaluate(double inputTimeSec, double targetTimeSec)
    {
        double errorMs = CalculateErrorMs(inputTimeSec, targetTimeSec);
        return new JudgementResult(GradeOf(errorMs), errorMs);
    }
}
