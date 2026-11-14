using TMPro;
using UnityEngine;

/// <summary>
/// 결과 화면: 정확도·Hit·Miss(오타/빈칸) + 내가 친 글과 원래 글을 위아래로.
/// 내가 친 글에서 오타는 typoColor, 빈칸은 blankColor 밑줄로 표시한다 (오타와 빈칸은 다른 색).
/// 씬에서는 켜 둔 채 알파 0으로 숨겨 두고, Show()에서 서서히 나타난다.
/// </summary>
public class ResultScreen : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text summaryText;
    [Tooltip("내가 친 글 (오타·빈칸 포함)")]
    [SerializeField] private TMP_Text typedText;
    [Tooltip("원래 글")]
    [SerializeField] private TMP_Text originalText;

    [Header("색")]
    [Tooltip("내가 친 글에서 오타 글자 색")]
    [SerializeField] private Color typoColor = new Color(0.91f, 0.53f, 0.62f);   // #E8879E 장밋빛 (주황은 Hit 색이라 피함)
    [Tooltip("내가 친 글에서 빈칸 밑줄 색")]
    [SerializeField] private Color blankColor = new Color(0.45f, 0.62f, 0.95f);  // #739EF2 파랑

    [Header("연출")]
    [Tooltip("결과 화면이 나타나는 데 걸리는 시간(초)")]
    [SerializeField] private float fadeInSec = 0.6f;

    private float shownAt = -1f;

    public bool IsShown => shownAt >= 0f;

    private void Awake()
    {
        Hide();
    }

    public void Hide()
    {
        shownAt = -1f;
        group.alpha = 0f;
        group.blocksRaycasts = false;
    }

    /// <param name="document">이번 판의 문서 상태 (오타·빈칸 위치)</param>
    public void Show(int hitCount, int missCount, TypedDocument document)
    {
        int total = document.NoteCount;
        float accuracy = total > 0 ? 100f * hitCount / total : 0f;
        int typos = document.CountState(TypedState.Typo);
        int blanks = total - document.CountState(TypedState.Correct) - typos;   // 빈칸 + 판정 안 된 노트

        string typoHex = "#" + ColorUtility.ToHtmlStringRGB(typoColor);
        string blankHex = "#" + ColorUtility.ToHtmlStringRGB(blankColor);
        summaryText.text =
            $"정확도 {accuracy:0.0}%\n" +
            $"<size=70%>Hit {hitCount}    Miss {missCount}  " +
            $"(<color={typoHex}>오타 {typos}</color> · <color={blankHex}>빈칸 {blanks}</color>)</size>";
        typedText.text = document.BuildResultText(typoHex, blankHex);
        originalText.text = document.OriginalText;
        shownAt = Time.unscaledTime;
    }

    private void Update()
    {
        if (!IsShown) return;
        group.alpha = fadeInSec <= 0f ? 1f : Mathf.Clamp01((Time.unscaledTime - shownAt) / fadeInSec);
    }
}
