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

    public float HitWindowMs => hitWindowMs;

    public Judge CreateJudge()
    {
        return new Judge(hitWindowMs);
    }
}
