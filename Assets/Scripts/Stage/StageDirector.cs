using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 스테이지 연출 담당: 연출 큐('저장됨', 어두워짐)와 엔딩(모니터 꺼짐 + 음악 페이드아웃 → 결과 화면).
///
/// - 연출 큐: 노트가 판정되면 Hit/Miss와 상관없이 실행 (StageCueRunner).
/// - 엔딩: 입력과 상관없이 박자만 보고 진행 (EndingTimeline). 아무것도 안 눌러도 결과 화면까지 간다.
/// 계산은 순수 C# 클래스가 하고, 이 클래스는 화면·소리에 반영만 한다.
/// </summary>
public class StageDirector : MonoBehaviour
{
    [SerializeField] private StageController stage;
    [SerializeField] private Conductor conductor;
    [Tooltip("페이드아웃할 음악 (Conductor의 AudioSource)")]
    [SerializeField] private AudioSource music;
    [SerializeField] private ResultScreen resultScreen;
    [Tooltip("결과 화면에 넘길 문서 상태(오타·빈칸)를 가진 타이핑 화면")]
    [SerializeField] private TypewriterView typewriterView;

    [Header("'저장됨' 표시")]
    [SerializeField] private CanvasGroup saveIndicator;
    [Tooltip("'저장됨'이 나타나는 데 걸리는 시간(초)")]
    [SerializeField] private float saveFadeInSec = 0.4f;

    [Header("어두워짐 (\"일단 자자.\")")]
    [Tooltip("화면 전체를 덮는 어두운 막 (알파 0으로 시작)")]
    [SerializeField] private Image dimmer;
    [SerializeField] private Color darkenColor = new Color(0f, 0f, 0f, 0.4f);
    [Tooltip("어두워지는 데 걸리는 시간(초)")]
    [SerializeField] private float darkenSec = 1.5f;

    [Header("모니터 꺼짐 (끝 박자)")]
    [Tooltip("모니터 화면 안의 내용(글·커서·저장됨). 이것을 납작하게 접어 끈다")]
    [SerializeField] private RectTransform screenContent;
    [SerializeField] private CanvasGroup screenContentGroup;
    [Tooltip("모니터 화면 배경")]
    [SerializeField] private Image screenImage;
    [SerializeField] private Color screenOffColor = new Color(0.02f, 0.02f, 0.05f);
    [Tooltip("모니터가 꺼지는 데 걸리는 시간(초)")]
    [SerializeField] private float monitorOffSec = 0.6f;
    [Tooltip("꺼질 때 세로로 먼저 접히는 비율 (나머지 시간 동안 가로로 사라짐)")]
    [Range(0.1f, 0.9f)]
    [SerializeField] private float verticalCollapsePortion = 0.6f;

    [Header("음악·결과 화면")]
    [Tooltip("음악 페이드아웃 시간(초)")]
    [SerializeField] private float musicFadeSec = 2f;
    [Tooltip("모니터 꺼짐·페이드아웃이 끝난 뒤 결과 화면까지 기다리는 시간(초)")]
    [SerializeField] private float resultDelaySec = 0.5f;

    /// <summary>연출 큐가 실행될 때마다 (같은 판정 흐름 안에서). 책상 소품 등 다른 연출이 같은 큐에 맞춰 반응할 때 쓴다.</summary>
    public event System.Action<StageCueType> CueFired;

    private StageCueRunner cueRunner;
    private EndingTimeline ending;
    private bool finished;
    private float saveShownAt = -1f;
    private float darkenStartedAt = -1f;

    // 시작 상태 (재시작할 때 되돌리기용)
    private float musicStartVolume;
    private Color screenStartColor;

    private void Awake()
    {
        musicStartVolume = music.volume;
        screenStartColor = screenImage.color;
    }

    private void OnEnable()
    {
        stage.NoteJudged += HandleNoteJudged;
        conductor.SongStarted += ResetStage;
    }

    private void OnDisable()
    {
        stage.NoteJudged -= HandleNoteJudged;
        conductor.SongStarted -= ResetStage;
    }

    private void Start()
    {
        if (cueRunner == null) ResetStage();
    }

    private void ResetStage()
    {
        cueRunner = new StageCueRunner(stage.Chart.Cues);
        ending = new EndingTimeline(stage.Chart.EndBeat, conductor.SecPerBeat,
            Mathf.Max(monitorOffSec, musicFadeSec) + resultDelaySec);
        finished = false;
        saveShownAt = -1f;
        darkenStartedAt = -1f;

        saveIndicator.alpha = 0f;
        dimmer.color = new Color(darkenColor.r, darkenColor.g, darkenColor.b, 0f);
        screenContent.localScale = Vector3.one;
        screenContentGroup.alpha = 1f;
        screenImage.color = screenStartColor;
        music.volume = musicStartVolume;
        resultScreen.Hide();
    }

    // 판정 결과(Hit/Miss)는 보지 않는다 → 글자를 놓쳐도 연출은 나온다
    private void HandleNoteJudged(NoteJudgement judgement)
    {
        if (cueRunner == null) return;
        List<StageCue> fired = cueRunner.HandleNoteJudged(judgement.NoteIndex);
        foreach (StageCue cue in fired)
        {
            switch (cue.Type)
            {
                case StageCueType.SaveIndicator:
                    saveShownAt = Time.unscaledTime;
                    break;
                case StageCueType.Darken:
                    darkenStartedAt = Time.unscaledTime;
                    break;
            }
            CueFired?.Invoke(cue.Type);
        }
    }

    private void Update()
    {
        if (cueRunner == null || finished) return;

        UpdateCueEffects();

        // 엔딩은 박자만 본다 (판정과 같은 시계). 곡이 아직 예약 전이면 진행하지 않는다.
        if (!conductor.IsPlaying) return;
        double beat = conductor.GetBeatAtDspTime(conductor.CurrentDspTime);
        EndingState state = ending.Evaluate(beat);
        if (state.Phase == EndingPhase.Playing) return;

        float elapsed = (float)state.ElapsedSec;
        ApplyMonitorOff(elapsed);
        music.volume = musicStartVolume * (1f - Progress(elapsed, musicFadeSec));

        if (state.Phase == EndingPhase.Finished)
        {
            finished = true;   // 이후로는 박자를 다시 보지 않는다 (음악을 멈춰도 결과 화면 유지)
            music.Stop();
            NoteTracker tracker = stage.Tracker;
            int hit = tracker != null ? tracker.HitCount : 0;
            int miss = tracker != null ? tracker.MissCount : 0;
            resultScreen.Show(hit, miss, typewriterView.Document);
        }
    }

    private void UpdateCueEffects()
    {
        if (saveShownAt >= 0f)
        {
            saveIndicator.alpha = Progress(Time.unscaledTime - saveShownAt, saveFadeInSec);
        }
        if (darkenStartedAt >= 0f)
        {
            float a = darkenColor.a * Progress(Time.unscaledTime - darkenStartedAt, darkenSec);
            dimmer.color = new Color(darkenColor.r, darkenColor.g, darkenColor.b, a);
        }
    }

    // 브라운관 TV가 꺼지듯: 세로로 납작하게 접힌 뒤 가로로 사라진다
    private void ApplyMonitorOff(float elapsed)
    {
        float t = Progress(elapsed, monitorOffSec);
        float vertical = Mathf.Clamp01(t / verticalCollapsePortion);
        float horizontal = Mathf.Clamp01((t - verticalCollapsePortion) / (1f - verticalCollapsePortion));

        float scaleY = Mathf.Lerp(1f, 0.01f, vertical * vertical);
        float scaleX = Mathf.Lerp(1f, 0f, horizontal);
        screenContent.localScale = new Vector3(scaleX, scaleY, 1f);
        screenContentGroup.alpha = 1f - horizontal;
        screenImage.color = Color.Lerp(screenStartColor, screenOffColor, t);
    }

    private static float Progress(float elapsed, float duration) =>
        duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);
}
