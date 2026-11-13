using System;
using System.Collections.Generic;

/// <summary>노트 하나의 판정 결과.</summary>
public readonly struct NoteJudgement
{
    public readonly int NoteIndex;
    public readonly JudgementGrade Grade;
    /// <summary>입력 시각 - 노트 시각 (ms). 안 누르고 지나간 노트는 NaN.</summary>
    public readonly double ErrorMs;
    /// <summary>입력이 있었는지. Miss 중 true = 타이밍이 어긋난 입력(오타), false = 안 누르고 지나감(빈칸).</summary>
    public readonly bool WasPressed;

    public NoteJudgement(int noteIndex, JudgementGrade grade, double errorMs, bool wasPressed)
    {
        NoteIndex = noteIndex;
        Grade = grade;
        ErrorMs = errorMs;
        WasPressed = wasPressed;
    }

    public override string ToString() =>
        WasPressed ? $"#{NoteIndex} {Grade} ({ErrorMs:+0.0;-0.0}ms)" : $"#{NoteIndex} {Grade} (입력 없음)";
}

/// <summary>
/// 노트 목록을 순서대로 판정해 나간다. MonoBehaviour와 분리된 순수 C# 클래스 (테스트용).
///
/// 규칙
/// - 항상 "다음 미판정 노트" 하나만 본다.
/// - 그 노트의 판정 대상 창(±considerWindowMs) 안에 들어온 입력만 그 노트에 대한 입력이다. 창 밖 입력은 무시.
/// - 창 안에서는 첫 입력이 노트를 소비한다 → Judge로 Hit/Miss 결정. (연타 남발 방지)
/// - 아무 입력 없이 창이 지나가면 Miss(입력 없음).
/// 시각은 모두 같은 시계(dspTime) 기준 초 단위.
/// </summary>
public class NoteTracker
{
    // Judge와 같은 이유의 부동소수점 여유: 시각끼리 빼서 정확히 150ms여야 할 값이 150.00000001ms가 되는 경우 대비
    private const double BoundaryToleranceMs = 1e-6;

    private readonly IReadOnlyList<double> noteTimesSec;
    private readonly Judge judge;
    private readonly double considerWindowMs;

    /// <summary>노트가 판정될 때마다 호출된다 (입력으로 판정됐든, 지나가서 판정됐든).</summary>
    public event Action<NoteJudgement> NoteJudged;

    public int NoteCount => noteTimesSec.Count;
    /// <summary>다음에 판정할 노트 번호. 모두 끝나면 NoteCount와 같다.</summary>
    public int NextNoteIndex { get; private set; }
    public bool IsFinished => NextNoteIndex >= noteTimesSec.Count;
    public int HitCount { get; private set; }
    public int MissCount { get; private set; }

    /// <param name="noteTimesSec">노트 시각(초, 오름차순)</param>
    /// <param name="judge">Hit/Miss 등급을 정하는 판정기</param>
    /// <param name="considerWindowMs">판정 대상 창(ms). Hit 범위 이상이어야 한다.</param>
    /// <param name="hitWindowMs">considerWindowMs 검사용 Hit 범위(ms)</param>
    public NoteTracker(IReadOnlyList<double> noteTimesSec, Judge judge, double considerWindowMs, double hitWindowMs)
    {
        if (noteTimesSec == null) throw new ArgumentNullException(nameof(noteTimesSec));
        if (judge == null) throw new ArgumentNullException(nameof(judge));
        if (considerWindowMs < hitWindowMs)
        {
            throw new ArgumentOutOfRangeException(nameof(considerWindowMs),
                "판정 대상 창은 Hit 범위 이상이어야 합니다. 작으면 Hit 범위 안의 입력이 무시될 수 있습니다.");
        }
        for (int i = 1; i < noteTimesSec.Count; i++)
        {
            if (noteTimesSec[i] <= noteTimesSec[i - 1])
            {
                throw new ArgumentException($"노트 시각은 오름차순이어야 합니다 (노트 {i - 1}, {i}).", nameof(noteTimesSec));
            }
        }

        this.noteTimesSec = noteTimesSec;
        this.judge = judge;
        this.considerWindowMs = considerWindowMs;
    }

    /// <summary>
    /// 입력 처리. 판정된 노트가 있으면 true, 창 밖이라 무시됐으면 false.
    /// 입력 시각 이전에 이미 창이 지나간 노트는 먼저 "입력 없음 Miss"로 처리한다.
    /// </summary>
    public bool HandleInput(double inputTimeSec)
    {
        ExpirePassedNotes(inputTimeSec);
        if (IsFinished) return false;

        int index = NextNoteIndex;
        JudgementResult result = judge.Evaluate(inputTimeSec, noteTimesSec[index]);
        if (Math.Abs(result.ErrorMs) > considerWindowMs + BoundaryToleranceMs)
        {
            return false;   // 너무 이른 입력 → 무시 (늦은 쪽은 위에서 이미 만료 처리됨)
        }

        Complete(new NoteJudgement(index, result.Grade, result.ErrorMs, wasPressed: true));
        return true;
    }

    /// <summary>
    /// 현재 시각 기준으로, 창이 지나도록 입력이 없던 노트를 Miss 처리한다. 매 프레임 호출.
    /// 창 끝(+considerWindowMs)과 정확히 같은 시각은 아직 입력 가능으로 본다.
    /// </summary>
    public void ExpirePassedNotes(double nowSec)
    {
        while (!IsFinished)
        {
            double sinceNoteMs = Judge.CalculateErrorMs(nowSec, noteTimesSec[NextNoteIndex]);
            if (sinceNoteMs <= considerWindowMs + BoundaryToleranceMs) break;
            Complete(new NoteJudgement(NextNoteIndex, JudgementGrade.Miss, double.NaN, wasPressed: false));
        }
    }

    private void Complete(NoteJudgement judgement)
    {
        if (judgement.Grade == JudgementGrade.Hit) HitCount++;
        else MissCount++;
        NextNoteIndex++;
        NoteJudged?.Invoke(judgement);
    }
}
