using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 박자 표시 커서. 다음에 칠 글자(가이드 글자) 칸을 덮는 블록 커서로, 텍스트 뒤에 그린다.
/// (한글은 글자 사이 간격이 거의 없어 세로 막대 커서는 앞 글자와 겹치므로 블록 커서로 했다)
/// - 카운트인(첫 노트 전 8박): 박마다 또렷하게 깜빡임 → 템포를 익힌다
/// - 카운트다운(노트 1박 전): 아래에서 위로 차오름, 꽉 차는 순간 = 누를 타이밍 (연타는 반 박씩 두 번)
/// - 노트 사이: 박마다 약하게 깜빡임
/// 타이밍 계산은 CursorTiming(순수 C#)이 하고, 이 클래스는 위치·모양만 반영한다.
/// </summary>
public class TypewriterCursor : MonoBehaviour
{
    [SerializeField] private TypewriterView view;
    [SerializeField] private StageController stage;
    [SerializeField] private Conductor conductor;

    [Header("커서 오브젝트")]
    [Tooltip("커서 전체 (위치·크기를 맞출 대상). 텍스트보다 먼저 그려지도록 텍스트 앞 형제로 둔다")]
    [SerializeField] private RectTransform cursorRect;
    [Tooltip("배경 막대 (깜빡임 표시)")]
    [SerializeField] private Image track;
    [Tooltip("차오르는 막대 (pivot이 아래쪽이어야 아래에서 위로 찬다)")]
    [SerializeField] private RectTransform fillRect;

    [Header("박자 표시")]
    [Tooltip("카운트인 길이(박). 첫 노트 이만큼 전부터 박마다 깜빡인다. 8 = 2마디")]
    [SerializeField] private double countInBeats = 8;
    [Tooltip("카운트다운 길이(박). 연타처럼 노트 간격이 더 짧으면 그 간격으로 줄어든다")]
    [SerializeField] private double countdownBeats = 1;
    [Tooltip("카운트인 전(인트로) 깜빡임 주기(초). 박자와 무관한 대기 표시")]
    [SerializeField] private float introBlinkPeriodSec = 1.0f;

    [Header("모양")]
    [Tooltip("글자 칸보다 커서를 얼마나 크게 그릴지 (양옆·위아래 여백)")]
    [SerializeField] private float padding = 3f;
    [Tooltip("다 쳤을 때 마지막 글자 뒤에 놓는 커서 폭")]
    [SerializeField] private float endWidth = 24f;
    [SerializeField] private Color color = new Color(0.86f, 0.85f, 0.95f);   // #DCD8F2
    [Tooltip("배경 칸의 가장 흐린 알파 / 카운트인 최대 알파 / 노트 사이 최대 알파 / 인트로 켜짐 알파")]
    [SerializeField] private float minAlpha = 0.06f;
    [SerializeField] private float countInMaxAlpha = 0.6f;
    [SerializeField] private float idleMaxAlpha = 0.3f;
    [SerializeField] private float introOnAlpha = 0.3f;
    [Tooltip("카운트다운 중 배경 칸 알파 (차오를 빈 칸) / 차오르는 부분 알파")]
    [SerializeField] private float countdownTrackAlpha = 0.12f;
    [SerializeField] private float fillAlpha = 0.85f;

    private CursorTiming timing;
    private Image fillImage;

    /// <summary>마지막으로 계산한 커서 상태 (디버그·테스트 확인용).</summary>
    public CursorFrame LastFrame { get; private set; }

    private void Awake()
    {
        fillImage = fillRect.GetComponent<Image>();
    }

    private void OnEnable()
    {
        conductor.SongStarted += RebuildTiming;
    }

    private void OnDisable()
    {
        conductor.SongStarted -= RebuildTiming;
    }

    private void RebuildTiming()
    {
        timing = new CursorTiming(stage.Chart.NoteBeats, countInBeats, countdownBeats);
    }

    // 텍스트 갱신(TypewriterView) 이후에 위치를 읽도록 LateUpdate
    private void LateUpdate()
    {
        if (timing == null) RebuildTiming();

        LastFrame = EvaluateFrame();
        ApplyLook(LastFrame);
        PlaceAtNextChar();
    }

    private CursorFrame EvaluateFrame()
    {
        // 판정과 같은 시계(dspTime 추정 + 레이턴시 보정)로 박자를 잰다 → 꽉 차는 순간 = 판정 목표 시각
        double beat = conductor.IsPlaying
            ? conductor.GetBeatAtDspTime(conductor.CurrentDspTime)
            : double.NegativeInfinity;
        int nextNote = stage.Tracker != null ? stage.Tracker.NextNoteIndex : 0;
        return timing.Evaluate(beat, nextNote);
    }

    private void ApplyLook(CursorFrame frame)
    {
        float trackAlpha;
        float fill = 0f;
        switch (frame.Mode)
        {
            case CursorMode.Intro:
                // 박자와 무관한 대기 표시 (비주얼 전용이라 프레임 시간 사용)
                trackAlpha = Mathf.Repeat(Time.unscaledTime, introBlinkPeriodSec) < introBlinkPeriodSec * 0.5f ? introOnAlpha : minAlpha;
                break;
            case CursorMode.CountIn:
                trackAlpha = Mathf.Lerp(minAlpha, countInMaxAlpha, frame.Pulse * frame.Pulse);
                break;
            case CursorMode.Countdown:
                trackAlpha = countdownTrackAlpha;
                fill = frame.Fill;
                break;
            default:
                trackAlpha = Mathf.Lerp(minAlpha, idleMaxAlpha, frame.Pulse * frame.Pulse);
                break;
        }

        track.color = new Color(color.r, color.g, color.b, trackAlpha);
        fillImage.color = new Color(color.r, color.g, color.b, fillAlpha);
        fillRect.localScale = new Vector3(1f, fill, 1f);
    }

    // 다음에 칠 글자 칸에 커서를 둔다. 글자 위치는 TMP가 계산한 값(전체 글 기준이라 줄바꿈이 고정)을 그대로 쓴다.
    private void PlaceAtNextChar()
    {
        TMP_Text text = view.DocumentText;
        TMP_TextInfo info = text.textInfo;
        if (info == null || info.characterCount == 0) return;

        int index = view.Document.NextCharIndex;
        float left, right;
        TMP_LineInfo line;
        if (index < info.characterCount)
        {
            TMP_CharacterInfo ci = info.characterInfo[index];
            left = ci.origin;
            right = ci.xAdvance;
            line = info.lineInfo[ci.lineNumber];
        }
        else
        {
            // 다 쳤으면 마지막 글자 뒤
            TMP_CharacterInfo last = info.characterInfo[info.characterCount - 1];
            left = last.xAdvance;
            right = left + endWidth;
            line = info.lineInfo[last.lineNumber];
        }

        float top = line.ascender;
        float bottom = line.descender;
        // TMP 글자 좌표는 텍스트 RectTransform의 로컬 좌표 → 월드 좌표로 바꿔 커서(다른 부모 아래)에 적용
        Vector3 localCenter = new Vector3((left + right) * 0.5f, (top + bottom) * 0.5f, 0f);
        cursorRect.position = text.rectTransform.TransformPoint(localCenter);
        cursorRect.sizeDelta = new Vector2(right - left + padding * 2f, top - bottom + padding * 2f);
    }
}
