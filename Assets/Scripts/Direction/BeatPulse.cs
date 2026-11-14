using System;

/// <summary>
/// 박자 숨쉬기의 세기 계산. MonoBehaviour와 분리된 순수 C# 클래스 (테스트용).
///
/// - 박 정각에 세기 1로 튀고, decayBeats 박 동안 0으로 줄어든다 (ease-out: (1 - t)^decayPower).
///   → 박 정각이 가장 크다 = 음악의 킥과 같은 순간에 커진다. 판정 목표 시각과도 같은 순간.
/// - startBeat 이전, endBeat 이후는 0 (숨쉬지 않음).
/// - 클라이맥스 구간 [climaxStart, climaxEnd) 여부를 알려 준다 (배율은 쓰는 쪽이 대상마다 정함).
/// 상태를 저장하지 않고 박자만으로 값이 정해지므로 재시작·프레임 끊김에도 안전하다.
/// </summary>
public class BeatPulse
{
    private readonly double startBeat;
    private readonly double endBeat;
    private readonly double climaxStartBeat;
    private readonly double climaxEndBeat;
    private readonly double decayBeats;
    private readonly double decayPower;

    public BeatPulse(double startBeat, double endBeat, double climaxStartBeat, double climaxEndBeat,
        double decayBeats, double decayPower)
    {
        if (decayBeats <= 0) throw new ArgumentOutOfRangeException(nameof(decayBeats), "0보다 커야 합니다");
        if (decayPower <= 0) throw new ArgumentOutOfRangeException(nameof(decayPower), "0보다 커야 합니다");
        this.startBeat = startBeat;
        this.endBeat = endBeat;
        this.climaxStartBeat = climaxStartBeat;
        this.climaxEndBeat = climaxEndBeat;
        this.decayBeats = decayBeats;
        this.decayPower = decayPower;
    }

    /// <summary>현재 박자에서의 세기 0 ~ 1 (구간 배율은 곱하지 않은 값).</summary>
    public float Envelope(double beat)
    {
        if (beat < startBeat || beat >= endBeat) return 0f;
        // 이번 박 정각부터 지난 시간(박 단위). 음수 박자에서도 0 ~ 1이 되도록 Floor 사용.
        double sinceBeat = beat - Math.Floor(beat);
        if (sinceBeat >= decayBeats) return 0f;
        double t = sinceBeat / decayBeats;
        return (float)Math.Pow(1.0 - t, decayPower);
    }

    /// <summary>현재 박자가 클라이맥스 구간 안인지.</summary>
    public bool IsClimax(double beat) => beat >= climaxStartBeat && beat < climaxEndBeat;
}
