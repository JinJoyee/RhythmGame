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

    private TypedDocument document;
    private string typoColorHex;

    private void Awake()
    {
        typoColorHex = "#" + ColorUtility.ToHtmlStringRGBA(typoColor);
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
            // TODO(오타 생성기): 모음·받침 하나 바꾼 글자로 교체. 지금은 원래 글자를 흐린 색으로 찍는다.
            document.MarkTypo(index, document.GetOriginalChar(index));
        }
        else
        {
            document.MarkBlank(index);
        }
        Refresh();
    }

    private void Refresh()
    {
        documentText.text = document.BuildRichText(typoColorHex);
        documentText.maxVisibleCharacters = document.VisibleCharacterCount;
    }
}
