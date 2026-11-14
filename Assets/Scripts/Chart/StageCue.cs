using System;
using UnityEngine;

/// <summary>연출 종류. 새 연출이 생기면 여기에 추가한다.</summary>
public enum StageCueType
{
    SaveIndicator,  // 화면에 '저장됨' 표시
    Darken,         // 화면이 어두워짐 (엔딩까지 유지)
}

/// <summary>
/// 연출 큐 하나: "noteIndex번 노트가 판정되면 type 연출 실행".
/// Hit든 Miss든(안 누르고 지나간 노트 포함) 판정되면 실행한다 → 해당 글자를 놓쳐도 연출은 나온다.
/// </summary>
[Serializable]
public class StageCue
{
    [Tooltip("알아보기 쉬운 이름 (예: \"저장.\"). 동작에는 영향 없음")]
    [SerializeField] private string label;

    [Tooltip("이 번호의 노트가 판정되면 실행 (0부터)")]
    [SerializeField] private int noteIndex;

    [SerializeField] private StageCueType type;

    public string Label => label;
    public int NoteIndex => noteIndex;
    public StageCueType Type => type;

    public StageCue(string label, int noteIndex, StageCueType type)
    {
        this.label = label;
        this.noteIndex = noteIndex;
        this.type = type;
    }

    public override string ToString() => $"#{noteIndex} {type} \"{label}\"";
}
