using System;
using NUnit.Framework;

/// <summary>
/// 저음 에너지 분석 테스트: 저음은 통과·고음은 걸러짐, 프레임 수, 다듬기(정규화·문턱·반감기), 재생 위치 읽기.
/// </summary>
public class BassEnergyTests
{
    private const int SampleRate = 48000;
    private const double FrameSec = 0.02;

    // 스테레오 사인파 (두 채널 같은 값)
    private static float[] Sine(double hz, double seconds, float amplitude = 1f)
    {
        int frames = (int)(SampleRate * seconds);
        var data = new float[frames * 2];
        for (int i = 0; i < frames; i++)
        {
            float v = amplitude * (float)Math.Sin(2 * Math.PI * hz * i / SampleRate);
            data[i * 2] = v;
            data[i * 2 + 1] = v;
        }
        return data;
    }

    private static float AverageAfterWarmup(float[] samples)
    {
        var analyzer = new BassEnergyAnalyzer(SampleRate, 2, 30, 150, FrameSec);
        analyzer.Feed(samples, samples.Length);
        // 필터가 자리 잡는 앞 0.2초는 빼고 평균
        double sum = 0; int n = 0;
        for (int i = 10; i < analyzer.Frames.Count; i++) { sum += analyzer.Frames[i]; n++; }
        return (float)(sum / n);
    }

    [Test]
    public void Kick_Range_Passes_And_Melody_Range_Is_Filtered()
    {
        float bass = AverageAfterWarmup(Sine(60, 1));
        float treble = AverageAfterWarmup(Sine(2000, 1));
        Assert.Greater(bass, 0.3f, "60Hz(킥·베이스)는 대부분 남아야 함");
        Assert.Less(treble, bass * 0.05f, "2000Hz(멜로디·하이햇)는 거의 걸러져야 함");
    }

    [Test]
    public void Silence_IsZero()
    {
        Assert.AreEqual(0f, AverageAfterWarmup(new float[SampleRate * 2]), 1e-6);
    }

    [Test]
    public void FrameCount_MatchesDuration_EvenWhenFedInChunks()
    {
        float[] samples = Sine(60, 1);
        var analyzer = new BassEnergyAnalyzer(SampleRate, 2, 30, 150, FrameSec);
        // 실제 사용처처럼 조각으로 나눠 넣어도 결과가 같아야 함 (청크 경계는 채널 수의 배수)
        const int chunk = 4096 * 2;
        var buffer = new float[chunk];
        for (int offset = 0; offset < samples.Length; offset += chunk)
        {
            int count = Math.Min(chunk, samples.Length - offset);
            Array.Copy(samples, offset, buffer, 0, count);
            analyzer.Feed(buffer, count);
        }
        Assert.AreEqual(50, analyzer.Frames.Count);   // 1초 / 0.02초

        var whole = new BassEnergyAnalyzer(SampleRate, 2, 30, 150, FrameSec);
        whole.Feed(samples, samples.Length);
        for (int i = 0; i < whole.Frames.Count; i++) Assert.AreEqual(whole.Frames[i], analyzer.Frames[i], 1e-6);
    }

    [Test]
    public void Shape_NormalizesLoudestToOne()
    {
        float[] shaped = BassEnvelope.Shape(new[] { 0.1f, 0.4f, 0.2f }, FrameSec, 1f, 0f, 1f, 0f);
        Assert.AreEqual(0.25f, shaped[0], 1e-5);
        Assert.AreEqual(1f, shaped[1], 1e-5);
        Assert.AreEqual(0.5f, shaped[2], 1e-5);
    }

    [Test]
    public void Shape_Threshold_SilencesQuietParts()
    {
        float[] shaped = BassEnvelope.Shape(new[] { 0.2f, 1f, 0.6f }, FrameSec, 1f, 0.3f, 1f, 0f);
        Assert.AreEqual(0f, shaped[0], 1e-5);                    // 0.2 < 문턱 0.3
        Assert.AreEqual(1f, shaped[1], 1e-5);
        Assert.AreEqual((0.6f - 0.3f) / 0.7f, shaped[2], 1e-5);   // 문턱 위만 0 ~ 1로 다시 펼침
    }

    [Test]
    public void Shape_Release_HalvesAfterHalfLife()
    {
        // 한 번 세게 친 뒤 조용 → 반감기(0.1초 = 5프레임) 뒤 절반
        var raw = new float[10];
        raw[0] = 1f;
        float[] shaped = BassEnvelope.Shape(raw, FrameSec, 1f, 0f, 1f, 0.1f);
        Assert.AreEqual(1f, shaped[0], 1e-5);
        Assert.AreEqual(0.5f, shaped[5], 1e-4);
    }

    [Test]
    public void Shape_AllSilent_IsZero_NotNaN()
    {
        float[] shaped = BassEnvelope.Shape(new float[5], FrameSec, 1f, 0.3f, 2f, 0.1f);
        foreach (float v in shaped) Assert.AreEqual(0f, v);
    }

    [Test]
    public void Sample_InterpolatesBetweenFrameCenters_AndIsZeroOutside()
    {
        var shaped = new[] { 0f, 1f };
        Assert.AreEqual(0f, BassEnvelope.Sample(shaped, FrameSec, 0.01), 1e-5);   // 프레임 0 중앙
        Assert.AreEqual(0.5f, BassEnvelope.Sample(shaped, FrameSec, 0.02), 1e-5);  // 두 중앙 사이
        Assert.AreEqual(1f, BassEnvelope.Sample(shaped, FrameSec, 0.03), 1e-5);    // 프레임 1 중앙
        Assert.AreEqual(0f, BassEnvelope.Sample(shaped, FrameSec, -0.1), 1e-5);    // 곡 시작 전
        Assert.AreEqual(0f, BassEnvelope.Sample(shaped, FrameSec, 0.05), 1e-5);    // 곡 끝 뒤
    }
}
