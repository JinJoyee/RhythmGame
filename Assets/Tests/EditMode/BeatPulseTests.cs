using System;
using NUnit.Framework;

/// <summary>
/// 박자 숨쉬기 세기 테스트: 박 정각 최대, decay 후 0, 시작·끝 경계, 클라이맥스 경계.
/// </summary>
public class BeatPulseTests
{
    private const double Tolerance = 1e-5;

    // 카운트인(-8)부터 끝 박자 104까지, 클라이맥스 64 ~ 96, 반 박 동안 선형으로 줄어듦
    private static BeatPulse Linear() => new BeatPulse(-8, 104, 64, 96, decayBeats: 0.5, decayPower: 1);

    [Test]
    public void OnBeat_IsFull()
    {
        Assert.AreEqual(1f, Linear().Envelope(10), Tolerance);
    }

    [Test]
    public void HalfwayThroughDecay_IsHalf_WhenLinear()
    {
        Assert.AreEqual(0.5f, Linear().Envelope(10.25), Tolerance);
    }

    [Test]
    public void AfterDecay_IsZero_UntilNextBeat()
    {
        BeatPulse pulse = Linear();
        Assert.AreEqual(0f, pulse.Envelope(10.5), Tolerance);
        Assert.AreEqual(0f, pulse.Envelope(10.99), Tolerance);
        Assert.AreEqual(1f, pulse.Envelope(11), Tolerance);
    }

    [Test]
    public void DecayPower_MakesFallFasterAtStart()
    {
        var curved = new BeatPulse(-8, 104, 64, 96, decayBeats: 0.5, decayPower: 2);
        Assert.AreEqual(0.25f, curved.Envelope(10.25), Tolerance);   // (1 - 0.5)^2
    }

    [Test]
    public void NegativeBeats_InCountIn_StillPulseOnBeat()
    {
        // Floor 기준이라 -3.0 정각이 최대, -2.75는 반쯤 줄어듦 (Truncate였다면 어긋남)
        BeatPulse pulse = Linear();
        Assert.AreEqual(1f, pulse.Envelope(-3), Tolerance);
        Assert.AreEqual(0.5f, pulse.Envelope(-2.75), Tolerance);
    }

    [Test]
    public void BeforeStartBeat_IsZero()
    {
        BeatPulse pulse = Linear();
        Assert.AreEqual(0f, pulse.Envelope(-9), Tolerance);
        Assert.AreEqual(0f, pulse.Envelope(-8.0001), Tolerance);
        Assert.AreEqual(1f, pulse.Envelope(-8), Tolerance);
    }

    [Test]
    public void FromEndBeat_IsZero()
    {
        BeatPulse pulse = Linear();
        Assert.AreEqual(1f, pulse.Envelope(103), Tolerance);
        Assert.AreEqual(0f, pulse.Envelope(104), Tolerance);   // 끝 박자 = 모니터 꺼짐, 숨쉬지 않음
        Assert.AreEqual(0f, pulse.Envelope(120), Tolerance);
    }

    [Test]
    public void Climax_StartInclusive_EndExclusive()
    {
        BeatPulse pulse = Linear();
        Assert.IsFalse(pulse.IsClimax(63.99));
        Assert.IsTrue(pulse.IsClimax(64));
        Assert.IsTrue(pulse.IsClimax(95.99));
        Assert.IsFalse(pulse.IsClimax(96));
    }

    [Test]
    public void InvalidDecay_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BeatPulse(0, 104, 64, 96, 0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new BeatPulse(0, 104, 64, 96, 0.5, 0));
    }
}
