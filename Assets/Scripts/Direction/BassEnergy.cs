using System;
using System.Collections.Generic;

/// <summary>
/// 음악 샘플에서 저음(킥·베이스) 에너지 곡선을 뽑는다. MonoBehaviour와 분리된 순수 C# 클래스 (테스트용).
///
/// - 샘플을 조금씩 Feed로 넣으면 (큰 배열을 한 번에 만들지 않게) 프레임마다 저음 RMS를 쌓는다.
/// - 저음 범위: lowCutHz 아래(웅웅거리는 초저음)를 깎고, highCutHz 위(멜로디·하이햇)를 깎는다.
///   필터는 1차 하이패스 1번 + 1차 로우패스 2번 (가볍고 결정적).
/// - 오디오 파일 원본 샘플을 읽으므로, 재생 중 AudioSource 뒤에 걸리는 먹먹함 필터의 영향을 받지 않는다.
/// </summary>
public class BassEnergyAnalyzer
{
    private readonly int channels;
    private readonly int samplesPerFrame;
    private readonly double highPassCoef;
    private readonly double lowPassCoef;

    private double hpLow;          // 하이패스용 (lowCut 이하 성분을 따라가서 빼냄)
    private double lp1, lp2;       // 로우패스 2단
    private double sumSquares;
    private int samplesInFrame;
    private readonly List<float> frames = new List<float>();

    public BassEnergyAnalyzer(int sampleRate, int channels, double lowCutHz, double highCutHz, double frameSec)
    {
        if (sampleRate <= 0) throw new ArgumentOutOfRangeException(nameof(sampleRate));
        if (channels <= 0) throw new ArgumentOutOfRangeException(nameof(channels));
        if (lowCutHz < 0 || highCutHz <= lowCutHz)
            throw new ArgumentOutOfRangeException(nameof(highCutHz), "0 ≤ lowCut < highCut 이어야 합니다");
        if (frameSec <= 0) throw new ArgumentOutOfRangeException(nameof(frameSec));

        this.channels = channels;
        FrameSec = frameSec;
        samplesPerFrame = Math.Max(1, (int)Math.Round(sampleRate * frameSec));
        // 1차 필터 계수: a = 1 - e^(-2π·fc / sr)
        highPassCoef = 1.0 - Math.Exp(-2.0 * Math.PI * lowCutHz / sampleRate);
        lowPassCoef = 1.0 - Math.Exp(-2.0 * Math.PI * highCutHz / sampleRate);
    }

    public double FrameSec { get; }

    /// <summary>지금까지 완성된 프레임별 저음 RMS.</summary>
    public IReadOnlyList<float> Frames => frames;

    /// <summary>채널이 섞여 있는(interleaved) 샘플을 넣는다. count = 배열에서 읽을 float 개수.</summary>
    public void Feed(float[] interleaved, int count)
    {
        for (int i = 0; i + channels <= count; i += channels)
        {
            // 채널 평균 (모노로)
            double x = 0;
            for (int c = 0; c < channels; c++) x += interleaved[i + c];
            x /= channels;

            hpLow += highPassCoef * (x - hpLow);
            double band = x - hpLow;
            lp1 += lowPassCoef * (band - lp1);
            lp2 += lowPassCoef * (lp1 - lp2);

            sumSquares += lp2 * lp2;
            samplesInFrame++;
            if (samplesInFrame == samplesPerFrame)
            {
                frames.Add((float)Math.Sqrt(sumSquares / samplesPerFrame));
                sumSquares = 0;
                samplesInFrame = 0;
            }
        }
    }
}

/// <summary>
/// 저음 RMS 곡선 → 화면에 쓸 0 ~ 1 반응 곡선으로 다듬고, 재생 위치에서 값을 읽는다.
/// </summary>
public static class BassEnvelope
{
    /// <param name="gain">반응 세기. 곡에서 가장 센 저음 = 1에 곱한다 (1보다 크면 더 자주 최대에 닿음)</param>
    /// <param name="threshold">이 값(0 ~ 1) 아래의 저음은 0으로 본다 → 조용한 부분은 거의 안 움직임</param>
    /// <param name="power">1 = 그대로, 클수록 센 소리만 크게 남음 (대비 강조)</param>
    /// <param name="releaseHalfLifeSec">커졌다가 절반으로 줄어드는 시간(초). 작을수록 톡톡 끊김</param>
    public static float[] Shape(IReadOnlyList<float> raw, double frameSec,
        float gain, float threshold, float power, float releaseHalfLifeSec)
    {
        var shaped = new float[raw.Count];
        float max = 0f;
        foreach (float v in raw) max = Math.Max(max, v);
        if (max <= 0f) return shaped;

        threshold = Math.Min(Math.Max(threshold, 0f), 0.999f);
        power = Math.Max(power, 0.01f);
        double decay = releaseHalfLifeSec > 0 ? Math.Pow(0.5, frameSec / releaseHalfLifeSec) : 0.0;

        float previous = 0f;
        for (int i = 0; i < raw.Count; i++)
        {
            float level = raw[i] / max * gain;
            float gated = Math.Min(Math.Max((level - threshold) / (1f - threshold), 0f), 1f);
            float target = (float)Math.Pow(gated, power);
            // 올라갈 때는 바로(킥의 순간에 맞춤), 내려갈 때는 반감기에 맞춰 천천히
            float released = (float)(previous * decay);
            previous = Math.Max(target, released);
            shaped[i] = previous;
        }
        return shaped;
    }

    /// <summary>재생 위치(초)의 값. 프레임 사이는 선형 보간, 범위 밖은 0.</summary>
    public static float Sample(float[] shaped, double frameSec, double timeSec)
    {
        if (shaped == null || shaped.Length == 0 || timeSec < 0) return 0f;
        // 프레임 i의 값은 그 프레임 구간 [i, i+1) * frameSec 전체를 대표하므로 구간 중앙 기준으로 보간
        double position = timeSec / frameSec - 0.5;
        if (position >= shaped.Length) return 0f;
        if (position <= 0) return shaped[0];
        int i = (int)Math.Floor(position);
        if (i >= shaped.Length - 1) return shaped[shaped.Length - 1];
        float t = (float)(position - i);
        return shaped[i] + (shaped[i + 1] - shaped[i]) * t;
    }
}
