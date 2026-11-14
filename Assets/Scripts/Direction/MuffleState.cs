using System;

/// <summary>
/// "흐려지는 음악"의 먹먹함 단계 계산. MonoBehaviour와 분리된 순수 C# 클래스 (테스트용).
///
/// - Miss(오타든 안 누름이든)마다 한 단계 오른다. 최대 단계에서는 더 오르지 않는다.
/// - 연속 Hit가 hitsToRecover번 쌓일 때마다 한 단계 내려간다 (내려간 뒤 연속 수는 0부터 다시).
/// - Miss가 나면 연속 Hit 수는 0으로 돌아간다.
/// - 0단계(먹먹하지 않음)에서는 연속 Hit를 세지 않는다 → 미리 쌓아 둔 Hit로 다음 Miss를 바로 상쇄하지 못한다.
/// </summary>
public class MuffleState
{
    private readonly int maxLevel;
    private readonly int hitsToRecover;

    public MuffleState(int maxLevel, int hitsToRecover)
    {
        if (maxLevel < 0) throw new ArgumentOutOfRangeException(nameof(maxLevel), "0 이상이어야 합니다");
        if (hitsToRecover < 1) throw new ArgumentOutOfRangeException(nameof(hitsToRecover), "1 이상이어야 합니다");
        this.maxLevel = maxLevel;
        this.hitsToRecover = hitsToRecover;
    }

    /// <summary>현재 단계 (0 = 먹먹하지 않음 ~ MaxLevel).</summary>
    public int Level { get; private set; }

    /// <summary>회복을 향해 쌓인 연속 Hit 수.</summary>
    public int HitStreak { get; private set; }

    public int MaxLevel => maxLevel;

    /// <summary>노트 하나가 판정될 때마다 호출. 단계가 바뀌었으면 true.</summary>
    public bool HandleJudged(bool isHit)
    {
        int before = Level;
        if (isHit)
        {
            if (Level > 0)
            {
                HitStreak++;
                if (HitStreak >= hitsToRecover)
                {
                    Level--;
                    HitStreak = 0;
                }
            }
        }
        else
        {
            HitStreak = 0;
            if (Level < maxLevel) Level++;
        }
        return Level != before;
    }

    public void Reset()
    {
        Level = 0;
        HitStreak = 0;
    }
}
