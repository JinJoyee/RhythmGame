using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 판정 임계치를 담는 설정 에셋. 코드를 고치지 않고 인스펙터에서 튜닝하기 위해 분리했다.
/// </summary>
[CreateAssetMenu(fileName = "JudgementSettings", menuName = "RhythmGame/Judgement Settings")]
public class JudgementSettings : ScriptableObject
{
    [Tooltip("Hit로 인정하는 최대 오차(ms). 이 값 이하면 Hit, 초과하면 Miss.")]
    [Min(0f)]
    [SerializeField] private float hitWindowMs = 80f;

    [Tooltip("판정 대상 창(ms). 다음 노트의 ±이 범위 안 입력만 그 노트에 대한 입력으로 본다. 밖은 무시.\n" +
             "Hit 범위 이상, 노트 최소 간격의 절반 미만이어야 한다 (연타 반 박 ≈ 326ms → 163ms 미만).")]
    [Min(0f)]
    [SerializeField] private float considerWindowMs = 150f;

    public float HitWindowMs => hitWindowMs;
    public float ConsiderWindowMs => considerWindowMs;

    public Judge CreateJudge()
    {
        return new Judge(hitWindowMs);
    }

    /// <param name="noteTimesSec">노트 시각(dspTime 기준 초, 오름차순)</param>
    public NoteTracker CreateNoteTracker(IReadOnlyList<double> noteTimesSec)
    {
        return new NoteTracker(noteTimesSec, CreateJudge(), considerWindowMs, hitWindowMs);
    }

    // 인스펙터에서 창을 Hit 범위보다 작게 줄이면 바로 막는다 (NoteTracker 생성 시 예외가 나기 전에).
    private void OnValidate()
    {
        if (considerWindowMs < hitWindowMs) considerWindowMs = hitWindowMs;
    }
}
