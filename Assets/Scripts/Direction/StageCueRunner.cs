using System.Collections.Generic;

/// <summary>
/// 연출 큐 실행 순서 관리. MonoBehaviour와 분리된 순수 C# 클래스 (테스트용).
///
/// - 판정 결과(Hit/Miss)는 받지 않는다. "몇 번 노트까지 판정됐는지"만 보고 큐를 실행한다
///   → 해당 글자를 놓쳐도(Miss, 안 누름) 연출은 반드시 나온다.
/// - 판정 번호가 건너뛰어 들어와도 그 앞의 큐까지 빠짐없이 실행한다.
/// - 같은 큐는 한 번만 실행한다.
/// </summary>
public class StageCueRunner
{
    private readonly List<StageCue> pending;

    public StageCueRunner(IEnumerable<StageCue> cues)
    {
        pending = new List<StageCue>(cues);
        // 노트 번호 순으로 실행되도록 정렬 (같은 번호는 목록 순서 유지)
        pending.Sort(new StableNoteIndexComparer(pending));
    }

    public int PendingCount => pending.Count;

    /// <summary>noteIndex번 노트가 판정됐을 때 호출. 이번에 실행할 큐를 순서대로 돌려준다.</summary>
    public List<StageCue> HandleNoteJudged(int noteIndex)
    {
        var fired = new List<StageCue>();
        while (pending.Count > 0 && pending[0].NoteIndex <= noteIndex)
        {
            fired.Add(pending[0]);
            pending.RemoveAt(0);
        }
        return fired;
    }

    // List.Sort는 안정 정렬이 아니므로, 원래 순서를 함께 비교해 같은 번호의 순서를 지킨다.
    private class StableNoteIndexComparer : IComparer<StageCue>
    {
        private readonly Dictionary<StageCue, int> order = new Dictionary<StageCue, int>();

        public StableNoteIndexComparer(List<StageCue> original)
        {
            for (int i = 0; i < original.Count; i++) order[original[i]] = i;
        }

        public int Compare(StageCue a, StageCue b)
        {
            int byIndex = a.NoteIndex.CompareTo(b.NoteIndex);
            return byIndex != 0 ? byIndex : order[a].CompareTo(order[b]);
        }
    }
}
