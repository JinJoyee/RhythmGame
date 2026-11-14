using System.Collections.Generic;
using NUnit.Framework;

/// <summary>
/// 새벽 책상 장면 계산 테스트: 진행도 경계, 시계 시각·바늘 각도, 불빛 꺼짐 순서의 결정성·겹침 없음.
/// </summary>
public class DawnSceneTests
{
    private const double Tolerance = 1e-4;

    [Test]
    public void Progress_ClampsIntroAndEnd()
    {
        Assert.AreEqual(0f, DawnScene.Progress(-16, 128), Tolerance);   // 인트로
        Assert.AreEqual(0f, DawnScene.Progress(0, 128), Tolerance);
        Assert.AreEqual(0.5f, DawnScene.Progress(64, 128), Tolerance);
        Assert.AreEqual(1f, DawnScene.Progress(128, 128), Tolerance);
        Assert.AreEqual(1f, DawnScene.Progress(200, 128), Tolerance);   // 끝 박자 이후
        Assert.AreEqual(1f, DawnScene.Progress(10, 0), Tolerance);      // 끝 박자 0 이하
    }

    [Test]
    public void Clock_StartsAt3AndEndsAt550()
    {
        Assert.AreEqual(180.0, DawnScene.ClockMinutes(0f, 180, 350, 0), Tolerance);
        Assert.AreEqual(350.0, DawnScene.ClockMinutes(1f, 180, 350, 0), Tolerance);
        Assert.AreEqual(265.0, DawnScene.ClockMinutes(0.5f, 180, 350, 0), Tolerance);
    }

    [Test]
    public void Clock_StepsWhenStepIsSet()
    {
        // 180 + 170 * 0.01 = 181.7 → 1분 단위로 181
        Assert.AreEqual(181.0, DawnScene.ClockMinutes(0.01f, 180, 350, 1), Tolerance);
        Assert.AreEqual(350.0, DawnScene.ClockMinutes(1f, 180, 350, 1), Tolerance);
    }

    [Test]
    public void HandAngles_KnownTimes()
    {
        DawnScene.HandAngles(180, out float hour, out float minute);   // 03:00
        Assert.AreEqual(-90f, hour, Tolerance);
        Assert.AreEqual(0f, minute, Tolerance);

        DawnScene.HandAngles(350, out hour, out minute);               // 05:50
        Assert.AreEqual(-175f, hour, Tolerance);
        Assert.AreEqual(-300f, minute, Tolerance);

        DawnScene.HandAngles(720 + 180, out hour, out minute);         // 12시간 뒤 = 같은 모양
        Assert.AreEqual(-90f, hour, Tolerance);
    }

    [Test]
    public void LightOff_EachLightHasDistinctTime_AndKeepOnStaysLit()
    {
        const int count = 16;
        const int keepOn = 2;
        var times = new HashSet<float>();
        int stayOn = 0;
        for (int i = 0; i < count; i++)
        {
            float off = DawnScene.LightOffProgress(i, count, 0.1f, 0.95f, keepOn);
            if (float.IsPositiveInfinity(off)) { stayOn++; continue; }
            Assert.That(off, Is.InRange(0.1f, 0.95f));
            Assert.IsTrue(times.Add(off), $"불빛 {i}의 꺼지는 시점이 다른 불빛과 겹침");
        }
        Assert.AreEqual(keepOn, stayOn);
        Assert.IsTrue(times.Contains(0.1f));    // 첫 번째와 마지막이 범위 양 끝
        Assert.IsTrue(times.Contains(0.95f));
    }

    [Test]
    public void LightOff_IsDeterministic()
    {
        for (int i = 0; i < 16; i++)
        {
            Assert.AreEqual(DawnScene.LightOffProgress(i, 16, 0.1f, 0.95f, 2),
                DawnScene.LightOffProgress(i, 16, 0.1f, 0.95f, 2));
        }
    }

    [Test]
    public void LightOff_KeepOnLargerThanCount_AllStayOn()
    {
        for (int i = 0; i < 3; i++)
        {
            Assert.IsTrue(float.IsPositiveInfinity(DawnScene.LightOffProgress(i, 3, 0f, 1f, 5)));
        }
    }

    [Test]
    public void LightLevel_FadesOverWidth()
    {
        Assert.AreEqual(1f, DawnScene.LightLevel(0.49f, 0.5f, 0.01f), Tolerance);
        Assert.AreEqual(1f, DawnScene.LightLevel(0.5f, 0.5f, 0.01f), Tolerance);   // 꺼지기 시작하는 순간
        Assert.AreEqual(0.5f, DawnScene.LightLevel(0.505f, 0.5f, 0.01f), Tolerance);
        Assert.AreEqual(0f, DawnScene.LightLevel(0.51f, 0.5f, 0.01f), Tolerance);
        Assert.AreEqual(0f, DawnScene.LightLevel(0.5f, 0.5f, 0f), Tolerance);     // 폭 0 = 바로 꺼짐
        Assert.AreEqual(1f, DawnScene.LightLevel(1f, float.PositiveInfinity, 0.01f), Tolerance);
    }
}
