using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 시작 화면과 "다시 하기" 흐름.
/// - 씬이 열리면 시작 화면("Space를 눌러 시작")을 보여 주고, Confirm을 누르면 곡을 시작한다 (Conductor.StartSong).
///   → Conductor의 Play On Start는 꺼 둔다.
/// - 결과 화면이 뜨고 잠시 뒤 Confirm을 누르면 씬을 다시 불러와 시작 화면으로 돌아간다.
///   씬을 다시 부르는 이유: 모든 연출·판정 상태가 처음 상태로 확실히 돌아간다 (컴포넌트마다 리셋을 빠뜨릴 위험이 없음).
/// - 키 이름은 Confirm 액션의 바인딩에서 읽는다 (코드에 키 하드코딩 X, 리바인딩하면 안내도 바뀜).
/// </summary>
public class StartScreen : MonoBehaviour
{
    private enum State { Title, Playing, Result }

    [SerializeField] private Conductor conductor;
    [SerializeField] private ConfirmInput confirmInput;
    [SerializeField] private ResultScreen resultScreen;

    [Header("시작 화면")]
    [Tooltip("시작 화면 전체 (제목·안내·크레딧). 알파로 나타나고 사라진다")]
    [SerializeField] private CanvasGroup titleGroup;
    [Tooltip("\"Space를 눌러 시작\" 안내 글")]
    [SerializeField] private TMP_Text promptText;
    [Tooltip("{0} 자리에 키 이름이 들어간다")]
    [SerializeField] private string promptFormat = "{0}를 눌러 시작";
    [Tooltip("조작법 안내 글 (없어도 됨)")]
    [SerializeField] private TMP_Text hintText;
    [Tooltip("{0} 자리에 키 이름이 들어간다. 줄바꿈은 \\n")]
    [TextArea(2, 4)]
    [SerializeField] private string hintFormat = "{0} 키 하나만 씁니다\n커서 칸이 꽉 차는 순간에 누르세요";
    [Tooltip("시작을 누른 뒤 시작 화면이 사라지는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float titleFadeOutSec = 0.8f;

    [Header("안내 글 깜빡임")]
    [Tooltip("한 번 흐려졌다 돌아오는 주기(초)")]
    [Min(0.1f)]
    [SerializeField] private float promptBlinkSec = 1.6f;
    [Tooltip("가장 흐릴 때 알파")]
    [Range(0f, 1f)]
    [SerializeField] private float promptMinAlpha = 0.35f;

    [Header("결과 화면 → 다시 하기")]
    [Tooltip("결과 화면 안의 \"Space를 눌러 처음으로\" 안내 글 (없어도 됨)")]
    [SerializeField] private TMP_Text restartPromptText;
    [Tooltip("{0} 자리에 키 이름이 들어간다")]
    [SerializeField] private string restartFormat = "{0}를 눌러 처음으로";
    [Tooltip("결과 화면이 뜬 뒤 이 시간(초)이 지나야 다시 하기 입력을 받는다 (마지막 노트를 치던 손에 바로 넘어가지 않게)")]
    [Min(0f)]
    [SerializeField] private float restartDelaySec = 1.5f;

    private State state = State.Title;
    private float startedAt = -1f;
    private float resultShownAt = -1f;

    private void OnEnable()
    {
        confirmInput.OnConfirm += HandleConfirm;
    }

    private void OnDisable()
    {
        confirmInput.OnConfirm -= HandleConfirm;
    }

    private void Start()
    {
        string key = confirmInput.KeyDisplayName();
        if (promptText != null) promptText.text = string.Format(promptFormat, key);
        if (hintText != null) hintText.text = string.Format(hintFormat, key);
        if (restartPromptText != null)
        {
            restartPromptText.text = string.Format(restartFormat, key);
            SetAlpha(restartPromptText, 0f);
        }
        titleGroup.alpha = 1f;
        state = State.Title;
    }

    private void HandleConfirm(double inputDspTime)
    {
        switch (state)
        {
            case State.Title:
                state = State.Playing;
                startedAt = Time.unscaledTime;
                conductor.StartSong();
                break;
            case State.Result:
                if (Time.unscaledTime - resultShownAt >= restartDelaySec)
                {
                    SceneManager.LoadScene(gameObject.scene.buildIndex);
                }
                break;
        }
    }

    private void Update()
    {
        switch (state)
        {
            case State.Title:
                if (promptText != null) SetAlpha(promptText, Blink());
                break;

            case State.Playing:
                titleGroup.alpha = titleFadeOutSec <= 0f
                    ? 0f
                    : 1f - Mathf.Clamp01((Time.unscaledTime - startedAt) / titleFadeOutSec);
                if (resultScreen.IsShown)
                {
                    state = State.Result;
                    resultShownAt = Time.unscaledTime;
                }
                break;

            case State.Result:
                // 다시 하기 입력을 받을 수 있게 된 뒤부터 안내 글이 깜빡이며 나타난다
                if (restartPromptText != null)
                {
                    bool ready = Time.unscaledTime - resultShownAt >= restartDelaySec;
                    SetAlpha(restartPromptText, ready ? Blink() : 0f);
                }
                break;
        }
    }

    // 1 → promptMinAlpha → 1 (코사인)
    private float Blink()
    {
        float phase = Mathf.Repeat(Time.unscaledTime / promptBlinkSec, 1f);
        float wave = 0.5f + 0.5f * Mathf.Cos(phase * 2f * Mathf.PI);
        return Mathf.Lerp(promptMinAlpha, 1f, wave);
    }

    private static void SetAlpha(TMP_Text text, float a)
    {
        Color c = text.color;
        c.a = a;
        text.color = c;
    }
}
