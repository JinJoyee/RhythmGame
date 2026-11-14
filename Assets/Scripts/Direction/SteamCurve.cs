using System;

/// <summary>
/// 머그컵 김 한 줄기의 모양. MonoBehaviour와 분리된 순수 C# (테스트용).
/// 김 한 줄기는 life(0 ~ 1)를 따라 올라가며 나타났다 사라지고, 끝나면 다시 아래에서 시작한다.
/// </summary>
public static class SteamCurve
{
    /// <summary>
    /// 0 ~ 1 사이로 감은 life. 음수·1 이상도 반복되는 값으로 바꾼다 (예: 1.25 → 0.25, -0.25 → 0.75).
    /// </summary>
    public static double Wrap(double life)
    {
        double w = life - Math.Floor(life);
        return w >= 1.0 ? 0.0 : w;
    }

    /// <summary>
    /// 진하기 0 ~ 1. 시작·끝에서 0, fadeIn 구간 동안 빠르게 나타나고 나머지 구간 동안 천천히 사라진다
    /// (김은 컵에서 바로 진하게 나와 위로 갈수록 흐려지므로).
    /// </summary>
    public static float Alpha(double life, double fadeIn)
    {
        double t = Wrap(life);
        if (fadeIn <= 0) return (float)(1.0 - t);
        if (fadeIn >= 1) return (float)t;
        if (t < fadeIn) return (float)(t / fadeIn);
        return (float)((1.0 - t) / (1.0 - fadeIn));
    }

    /// <summary>좌우 흔들림 -1 ~ 1. 줄기마다 다른 위상(phase), 올라갈수록 waves번 흔들린다.</summary>
    public static float Sway(double life, double waves, double phase)
    {
        return (float)Math.Sin(2.0 * Math.PI * (Wrap(life) * waves + phase));
    }
}
