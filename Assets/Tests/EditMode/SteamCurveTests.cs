using NUnit.Framework;

/// <summary>
/// 머그컵 김 곡선 테스트: life 감기 경계, 진하기가 양 끝 0·fadeIn에서 최대, 좌우 흔들림 범위.
/// </summary>
public class SteamCurveTests
{
    private const double Tolerance = 1e-5;

    [Test]
    public void Wrap_RepeatsIntoZeroToOne()
    {
        Assert.AreEqual(0.25, SteamCurve.Wrap(1.25), Tolerance);
        Assert.AreEqual(0.75, SteamCurve.Wrap(-0.25), Tolerance);
        Assert.AreEqual(0.0, SteamCurve.Wrap(1.0), Tolerance);
        Assert.AreEqual(0.0, SteamCurve.Wrap(0.0), Tolerance);
    }

    [Test]
    public void Alpha_ZeroAtEnds_FullAtFadeIn()
    {
        Assert.AreEqual(0f, SteamCurve.Alpha(0.0, 0.2), Tolerance);
        Assert.AreEqual(0.5f, SteamCurve.Alpha(0.1, 0.2), Tolerance);
        Assert.AreEqual(1f, SteamCurve.Alpha(0.2, 0.2), Tolerance);
        Assert.AreEqual(0.5f, SteamCurve.Alpha(0.6, 0.2), Tolerance);
        Assert.AreEqual(0f, SteamCurve.Alpha(1.0, 0.2), Tolerance);   // 1 = 다음 줄기의 0
    }

    [Test]
    public void Alpha_FadeInEdgeValues()
    {
        Assert.AreEqual(1f, SteamCurve.Alpha(0.0, 0), Tolerance);     // 나타나는 구간 없음 = 바로 진함
        Assert.AreEqual(0.5f, SteamCurve.Alpha(0.5, 1), Tolerance);   // 사라지는 구간 없음
    }

    [Test]
    public void Sway_StaysInRange_AndPhaseShifts()
    {
        for (double life = 0; life < 1; life += 0.05)
        {
            Assert.That(SteamCurve.Sway(life, 1.5, 0.3), Is.InRange(-1f, 1f));
        }
        Assert.AreEqual(0f, SteamCurve.Sway(0, 1, 0), Tolerance);
        Assert.AreEqual(1f, SteamCurve.Sway(0, 1, 0.25), Tolerance);
    }
}
