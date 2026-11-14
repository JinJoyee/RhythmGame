using TMPro;
using UnityEngine;

/// <summary>
/// 판정 결과를 문서 텍스트에 찍는다.
/// 줄바꿈 위치가 처음부터 고정되도록, TMP에는 시작부터 전체 글을 넣어 두고
/// maxVisibleCharacters(보이는 글자 수)만 늘린다. → 타이핑 중에 단어가 다음 줄로 툭 넘어가지 않는다.
/// 상태 계산은 TypedDocument(순수 C#)가 하고, 이 클래스는 TMP에 반영만 한다.
/// </summary>
public class TypewriterView : MonoBehaviour
{
    [SerializeField] private StageController stage;
    [SerializeField] private Conductor conductor;
    [SerializeField] private TMP_Text documentText;

    [Header("색")]
    [Tooltip("오타 글자 색 (흐리게)")]
    [SerializeField] private Color typoColor = new Color(0.43f, 0.41f, 0.54f);   // #6E6A8A
    [Tooltip("가이드 글자(다음에 칠 글자) 색 (회색)")]
    [SerializeField] private Color guideColor = new Color(0.36f, 0.35f, 0.44f);  // #5C5970

    private TypedDocument document;
    private string typoColorHex;
    private string guideColorHex;

    /// <summary>현재 문서 상태 (커서가 다음 글자 위치·다음 노트 번호를 읽는다).</summary>
    public TypedDocument Document => document;
    public TMP_Text DocumentText => documentText;

    private void Awake()
    {
        typoColorHex = "#" + ColorUtility.ToHtmlStringRGBA(typoColor);
        guideColorHex = "#" + ColorUtility.ToHtmlStringRGBA(guideColor);
        ResetDocument();
    }

    private void OnEnable()
    {
        stage.NoteJudged += HandleNoteJudged;
        conductor.SongStarted += ResetDocument;   // 재시작하면 빈 문서로
    }

    private void OnDisable()
    {
        stage.NoteJudged -= HandleNoteJudged;
        conductor.SongStarted -= ResetDocument;
    }

    private void ResetDocument()
    {
        document = new TypedDocument(stage.Chart.Text);
        Refresh();
    }

    private void HandleNoteJudged(NoteJudgement judgement)
    {
        int index = judgement.NoteIndex;
        if (judgement.Grade == JudgementGrade.Hit)
        {
            document.MarkCorrect(index);
        }
        else if (judgement.WasPressed)
        {
            // 모음·받침 하나만 바꾼 오타 (같은 노트는 항상 같은 오타)
            document.MarkTypo(index, TypoGenerator.Generate(document.GetOriginalChar(index), index));
        }
        else
        {
            document.MarkBlank(index);
        }
        Refresh();
    }

    private void Refresh()
    {
        // 전체 글은 항상 그대로 넣고 보이는 글자 수만 바꾼다 → 줄바꿈 위치 고정
        documentText.text = document.BuildRichText(typoColorHex, guideColorHex);
        documentText.maxVisibleCharacters = document.VisibleCharacterCountWithGuide;
        // 커서가 같은 프레임에 글자 위치(textInfo)를 읽을 수 있도록 바로 갱신
        documentText.ForceMeshUpdate();
    }
}
