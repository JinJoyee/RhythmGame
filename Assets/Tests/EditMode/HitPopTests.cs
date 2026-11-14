using NUnit.Framework;

/// <summary>
/// Hit 연출 곡선 테스트: 판정 순간 최대, 끝나면 0, 경계값, 흔들림 결정성.
/// </summary>
public class HitPopTests
{
    private const double Tolerance = 1e-5;

    [Test]
    public void AtHitMoment_IsFull()
    {
        Assert.AreEqual(1f, HitPop.Amount(0, 0.2, 2), Tolerance);
    }

    [Test]
    public void Halfway_FollowsPower()
    {
        Assert.AreEqual(0.5f, HitPop.Amount(0.1, 0.2, 1), Tolerance);
        Assert.AreEqual(0.25f, HitPop.Amount(0.1, 0.2, 2), Tolerance);
    }

    [Test]
    public void AtAndAfterDuration_IsZero()
    {
        Assert.AreEqual(0f, HitPop.Amount(0.2, 0.2, 2), Tolerance);
        Assert.AreEqual(0f, HitPop.Amount(5, 0.2, 2), Tolerance);
    }

    [Test]
    public void BeforeStart_OrZeroDuration_IsZero()
    {
        Assert.AreEqual(0f, HitPop.Amount(-0.01, 0.2, 2), Tolerance);
        Assert.AreEqual(0f, HitPop.Amount(0, 0, 2), Tolerance);
    }

    [Test]
    public void Shake_SameNote_SameMotion_DifferentNote_DifferentStart()
    {
        HitPop.ShakeDirection(12, 0.03, 30, out float x1, out float y1);
        HitPop.ShakeDirection(12, 0.03, 30, out float x2, out float y2);
        Assert.AreEqual(x1, x2);
        Assert.AreEqual(y1, y2);

        HitPop.ShakeDirection(13, 0, 30, out float x3, out _);
        HitPop.ShakeDirection(12, 0, 30, out float x4, out _);
        Assert.AreNotEqual(x3, x4);
    }

    [Test]
    public void Shake_StaysInUnitRange()
    {
        for (int note = 0; note < 78; note++)
        {
            for (double t = 0; t < 0.2; t += 0.01)
            {
                HitPop.ShakeDirection(note, t, 30, out float x, out float y);
                Assert.That(x, Is.InRange(-1f, 1f));
                Assert.That(y, Is.InRange(-1f, 1f));
            }
        }
    }
}
