using TMPro;
using UnityEngine;

/// <summary>
/// 결과 화면. 지금은 정확도·Hit·Miss만 (② 결과 화면 작업에서 친 글 vs 원래 글을 추가한다).
/// 씬에서는 켜 둔 채 알파 0으로 숨겨 두고, Show()에서 서서히 나타난다.
/// </summary>
public class ResultScreen : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text summaryText;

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

    public void Show(int hitCount, int missCount, int noteCount)
    {
        float accuracy = noteCount > 0 ? 100f * hitCount / noteCount : 0f;
        summaryText.text = $"정확도 {accuracy:0.0}%\n\nHit {hitCount}    Miss {missCount}";
        shownAt = Time.unscaledTime;
    }

    private void Update()
    {
        if (!IsShown) return;
        group.alpha = fadeInSec <= 0f ? 1f : Mathf.Clamp01((Time.unscaledTime - shownAt) / fadeInSec);
    }
}
