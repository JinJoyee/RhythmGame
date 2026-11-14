using System;

/// <summary>
/// Hit 연출(글자 튀어오름·주황 포인트·화면 흔들림)의 시간 곡선. MonoBehaviour와 분리된 순수 C# (테스트용).
/// - 판정 순간(elapsed = 0)에 가장 크고, duration 동안 (1 - t)^power로 줄어든다.
///   → 누른 순간 바로 최대로 보여 판정 피드백이 늦게 느껴지지 않는다.
/// </summary>
public static class HitPop
{
    /// <summary>경과 시간(초)에서의 세기 0 ~ 1. 시작 전·끝난 뒤·길이 0 이하는 0.</summary>
    public static float Amount(double elapsedSec, double durationSec, double power)
    {
        if (durationSec <= 0 || elapsedSec < 0 || elapsedSec >= durationSec) return 0f;
        double t = elapsedSec / durationSec;
        return (float)Math.Pow(1.0 - t, Math.Max(power, 0.01));
    }

    /// <summary>
    /// 화면 흔들림 방향(-1 ~ 1, x·y). 노트 번호로 정해지는 위상에서 시작해 frequencyHz로 흔들린다.
    /// 같은 노트는 항상 같은 모양으로 흔들린다 (재현 가능).
    /// </summary>
    public static void ShakeDirection(int noteIndex, double elapsedSec, double frequencyHz, out float x, out float y)
    {
        uint h = (uint)noteIndex * 2654435761u;
        h ^= h >> 15;
        double phase = (h % 1000u) / 1000.0 * 2.0 * Math.PI;
        double angle = 2.0 * Math.PI * frequencyHz * elapsedSec + phase;
        x = (float)Math.Sin(angle);
        y = (float)Math.Cos(angle * 1.3);   // x와 다른 속도로 → 한 방향으로만 흔들리지 않게
    }
}
