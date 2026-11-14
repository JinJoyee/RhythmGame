using System;

/// <summary>
/// 새벽 책상 장면(창문·벽시계)의 계산. MonoBehaviour와 분리된 순수 C# (테스트용).
/// 모두 "곡 진행도"(0 ~ 1)만으로 정해진다 → 상태 저장 없음, 재시작·곡 중간 재생에도 안전.
/// </summary>
public static class DawnScene
{
    /// <summary>
    /// 진행도 = 박자 / 끝 박자, 0 ~ 1로 자름. 인트로(박자 0 이전)는 0, 끝 박자 이후는 1.
    /// 끝 박자가 0 이하면 1 (이미 끝난 것으로 봄).
    /// </summary>
    public static float Progress(double beat, double endBeat)
    {
        if (endBeat <= 0) return 1f;
        double p = beat / endBeat;
        return (float)(p < 0 ? 0 : p > 1 ? 1 : p);
    }

    /// <summary>
    /// 벽시계가 가리키는 시각(자정부터 분). 진행도 0 → startMinutes, 1 → endMinutes로 고르게.
    /// stepMinutes > 0이면 그 단위로 끊어서 넘어간다 (예: 1 = 1분마다 똑딱).
    /// </summary>
    public static double ClockMinutes(float progress, double startMinutes, double endMinutes, double stepMinutes)
    {
        double p = progress < 0 ? 0 : progress > 1 ? 1 : progress;
        double minutes = startMinutes + (endMinutes - startMinutes) * p;
        if (stepMinutes > 0) minutes = Math.Floor(minutes / stepMinutes + 1e-9) * stepMinutes;
        return minutes;
    }

    /// <summary>
    /// 시계 바늘 각도(도, Unity UI 기준 반시계 +). 12시 = 0, 3시 = -90.
    /// 시침은 분에 따라 조금씩 움직인다 (3시 30분 = 3과 4 사이).
    /// </summary>
    public static void HandAngles(double minutes, out float hourAngle, out float minuteAngle)
    {
        double m = minutes % 720.0;
        if (m < 0) m += 720.0;
        minuteAngle = (float)(-(m % 60.0) * 6.0);
        hourAngle = (float)(-(m / 60.0) * 30.0);
    }

    /// <summary>
    /// count개 불빛 중 index번 불빛이 꺼지는 진행도. 꺼지는 순서는 index로 정해지는 섞인 순서(결정적, 재현 가능).
    /// 처음 keepOnCount개(섞인 순서의 마지막)는 끝까지 안 꺼지고 float.PositiveInfinity를 돌려준다
    /// (나처럼 밤새는 사람들). 나머지는 [start, end]에 고르게 퍼진다.
    /// </summary>
    public static float LightOffProgress(int index, int count, float start, float end, int keepOnCount)
    {
        if (count <= 0 || index < 0 || index >= count) throw new ArgumentOutOfRangeException(nameof(index));
        int turnOff = Math.Max(0, count - Math.Max(0, keepOnCount));
        int rank = ShuffledRank(index, count);
        if (rank >= turnOff) return float.PositiveInfinity;
        if (turnOff == 1) return start;
        float t = (float)rank / (turnOff - 1);
        return start * (1f - t) + end * t;   // 양 끝이 정확히 start, end가 되도록
    }

    /// <summary>불빛 밝기 0 ~ 1. offProgress부터 fadeWidth(진행도 단위) 동안 1 → 0. fadeWidth 0이면 바로 꺼짐.</summary>
    public static float LightLevel(float progress, float offProgress, float fadeWidth)
    {
        if (progress < offProgress) return 1f;
        if (fadeWidth <= 0f) return 0f;
        float t = (progress - offProgress) / fadeWidth;
        return t >= 1f ? 0f : 1f - t;
    }

    // index의 섞인 순서(0 ~ count-1, 겹치지 않음). 해시값으로 정렬한 순위 → 런타임·버전과 상관없이 같음.
    private static int ShuffledRank(int index, int count)
    {
        uint mine = Hash(index);
        int rank = 0;
        for (int i = 0; i < count; i++)
        {
            uint other = Hash(i);
            if (other < mine || (other == mine && i < index)) rank++;
        }
        return rank;
    }

    private static uint Hash(int i)
    {
        uint h = (uint)i * 2654435761u + 0x9E3779B9u;
        h ^= h >> 16;
        h *= 0x85EBCA6Bu;
        h ^= h >> 13;
        return h;
    }
}
