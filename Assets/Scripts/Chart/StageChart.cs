using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 스테이지 하나의 차트(노트 박자)와 글을 담는 데이터 에셋. 곡(오디오)과 분리해서 관리한다.
/// 노트는 구간(sections)을 적고 인스펙터 ⋮ 메뉴의 "Generate Notes From Sections"로 채운다.
/// 생성된 noteBeats는 손으로 고쳐도 된다.
/// </summary>
[CreateAssetMenu(fileName = "StageChart", menuName = "RhythmGame/Stage Chart")]
public class StageChart : ScriptableObject
{
    [Header("글")]
    [Tooltip("타이핑될 글. 공백·문장부호를 뺀 글자 수 = 필요한 노트 수.")]
    [TextArea(3, 10)]
    [SerializeField] private string text =
        "마감은 내일 아침이다. 한 줄 쓰고 지운다. 또 한 줄 쓰고 지운다. 창밖은 아직 어둡다. " +
        "그러다 갑자기 손이 빨라진다. 생각할 틈도 없이 쓴다. 맞춤법은 나중에 보자. " +
        "저장. 일단 자자. 고치는 건 내일의 나에게.";

    [Header("구간")]
    [Tooltip("스테이지가 끝나는 박자. 이 박자에 음악 페이드아웃 → 결과 화면.")]
    [SerializeField] private double endBeat = 104;

    [Tooltip("클라이맥스 시작 박자 (비트 드랍). 박자 숨쉬기 등 연출이 이 구간에서 더 커진다.")]
    [SerializeField] private double climaxStartBeat = 64;
    [Tooltip("클라이맥스 끝 박자 (이 박자부터는 클라이맥스가 아님)")]
    [SerializeField] private double climaxEndBeat = 96;

    // 노트 수 합계 78 = 글자 수. 박자 64 이전 노트가 정확히 32개여야 "그러다"의 '그'(33번째 글자)가 클라이맥스 첫 박에 온다.
    [Tooltip("노트 생성 규칙. 기본값은 CLAUDE.md의 스테이지 1 구간.")]
    [SerializeField] private List<ChartSection> sections = new List<ChartSection>
    {
        new ChartSection("그루브 도입 (4박마다)", 0, 16, 4f),                                              //  4개
        new ChartSection("그루브 (2박마다)", 16, 56, 2f),                                                   // 20개
        new ChartSection("빌드업 (매 박)", 56, 64, 1f),                                                     //  8개 → 여기까지 32
        new ChartSection("클라이맥스 (매 박 + 4번째 박 연타)", 64, 96, 1f, addBurst: true, burstBeatInBar: 3), // 40개
        new ChartSection("마무리 (매 박)", 96, 100, 1f),                                                    //  4개
        new ChartSection("마무리 (2박마다)", 100, 104, 2f),                                                 //  2개 → 합계 78
    };

    [Header("노트 (생성 결과)")]
    [Tooltip("노트 박자 목록. 박자 0 = 곡의 첫 박(21.5초). 오름차순.")]
    [SerializeField] private List<double> noteBeats = new List<double>();

    [Header("연출 큐")]
    [Tooltip("노트가 판정되면(Hit/Miss 무관) 실행할 연출. 노트 번호는 0부터.")]
    [SerializeField] private List<StageCue> cues = new List<StageCue>
    {
        new StageCue("저장.", 63, StageCueType.SaveIndicator),
        new StageCue("일단 자자.", 67, StageCueType.Darken),
    };

    public string Text => text;
    public double EndBeat => endBeat;
    public double ClimaxStartBeat => climaxStartBeat;
    public double ClimaxEndBeat => climaxEndBeat;
    public IReadOnlyList<double> NoteBeats => noteBeats;
    public IReadOnlyList<StageCue> Cues => cues;

    /// <summary>노트 순서대로 찍힐 글 조각 (공백·부호 포함).</summary>
    public List<string> GetSegments() => TypingText.SplitIntoSegments(text);

    /// <param name="minGapBeats">노트 사이 최소 간격(박). 모르면 0 (간격 검사 생략).</param>
    public List<string> Validate(double minGapBeats = 0)
    {
        List<string> problems = ChartValidator.Validate(noteBeats, text, endBeat, minGapBeats);
        // 글·차트를 고치면 노트 번호가 밀릴 수 있으므로, 범위를 벗어난 큐를 알려 준다 (그런 큐는 실행되지 않음).
        int noteCount = TypingText.CountTypeable(text);
        foreach (StageCue cue in cues)
        {
            if (cue.NoteIndex < 0 || cue.NoteIndex >= noteCount)
            {
                problems.Add($"연출 큐 {cue}의 노트 번호가 범위(0 ~ {noteCount - 1})를 벗어났습니다.");
            }
        }
        return problems;
    }

    /// <summary>구간 설정으로 만들어질 노트 목록 (에셋은 바꾸지 않음). 테스트·확인용.</summary>
    public List<double> BuildNotesFromSections() => ChartBuilder.BuildBeats(sections);

    [ContextMenu("Generate Notes From Sections")]
    private void GenerateNotesFromSections()
    {
#if UNITY_EDITOR
        // Undo 기록 + 변경 표시를 해야 Ctrl+Z가 되고, 에셋 파일에 저장된다.
        UnityEditor.Undo.RecordObject(this, "Generate Notes");
        noteBeats = BuildNotesFromSections();
        UnityEditor.EditorUtility.SetDirty(this);
        Debug.Log($"[StageChart] 노트 {noteBeats.Count}개 생성 (글자 수 {TypingText.CountTypeable(text)}개)", this);
#endif
    }

    // 인스펙터에서 값을 바꿀 때마다 호출된다. 노트 수·순서 실수를 바로 알 수 있게 경고를 띄운다.
    private void OnValidate()
    {
        if (noteBeats.Count == 0) return;   // 아직 생성 전이면 조용히
        foreach (string problem in Validate())
        {
            Debug.LogWarning($"[StageChart] {name}: {problem}", this);
        }
    }
}
