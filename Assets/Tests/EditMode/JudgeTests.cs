using System;
using NUnit.Framework;

public class JudgeTests
{
    private const double HitWindowMs = 80.0;
    private Judge judge;

    [SetUp]
    public void SetUp()
    {
        judge = new Judge(HitWindowMs);
    }

    // ── ① 오차 계산 ──

    [Test]
    public void ErrorMs_IsPositive_WhenInputIsLate()
    {
        Assert.That(Judge.CalculateErrorMs(10.05, 10.0), Is.EqualTo(50.0).Within(1e-6));
    }

    [Test]
    public void ErrorMs_IsNegative_WhenInputIsEarly()
    {
        Assert.That(Judge.CalculateErrorMs(9.95, 10.0), Is.EqualTo(-50.0).Within(1e-6));
    }

    // ── ② 등급: 경계값 ──

    [TestCase(0.0)]
    [TestCase(79.9)]
    [TestCase(80.0)]     // 경계값 포함
    [TestCase(-79.9)]
    [TestCase(-80.0)]
    public void Grade_IsHit_WithinWindow(double errorMs)
    {
        Assert.That(judge.GradeOf(errorMs), Is.EqualTo(JudgementGrade.Hit));
    }

    [TestCase(80.1)]
    [TestCase(-80.1)]
    [TestCase(326.0)]    // 반 박 어긋남 (92BPM)
    [TestCase(-326.0)]
    public void Grade_IsMiss_OutsideWindow(double errorMs)
    {
        Assert.That(judge.GradeOf(errorMs), Is.EqualTo(JudgementGrade.Miss));
    }

    // ── 회귀 테스트: 부동소수점 오차 ──
    // 시각을 빼서 오차를 구하면 정확히 80ms가 80.00000000004ms가 되는 시점이 있다 (1.0초, 1000.3초 등).
    // 이때도 경계값으로 인정해 Hit여야 한다.

    [TestCase(1.0)]
    [TestCase(21.5)]
    [TestCase(1000.3)]
    [TestCase(12345.678)]
    public void Evaluate_ExactBoundaryFromTimestamps_IsHit(double targetTimeSec)
    {
        Assert.That(judge.Evaluate(targetTimeSec + 0.08, targetTimeSec).Grade, Is.EqualTo(JudgementGrade.Hit), "늦게 80ms");
        Assert.That(judge.Evaluate(targetTimeSec - 0.08, targetTimeSec).Grade, Is.EqualTo(JudgementGrade.Hit), "일찍 80ms");
    }

    // ── Evaluate 결과에 오차가 함께 담기는지 ──

    [Test]
    public void Evaluate_ReturnsErrorMs()
    {
        JudgementResult result = judge.Evaluate(10.03, 10.0);
        Assert.That(result.ErrorMs, Is.EqualTo(30.0).Within(1e-6));
        Assert.That(result.Grade, Is.EqualTo(JudgementGrade.Hit));
    }

    // ── 잘못된 설정 ──

    [Test]
    public void Constructor_Throws_WhenWindowIsNegative()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Judge(-1.0));
    }
}
