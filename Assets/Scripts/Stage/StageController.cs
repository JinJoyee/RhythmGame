using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 스테이지 진행을 맡는다: 차트의 노트 박자를 시각으로 바꾸고, Confirm 입력을 NoteTracker에 넘겨 판정한다.
/// 판정 결과는 NoteJudged 이벤트로 알린다 → 타이핑 화면·소리·로우패스 등이 이 이벤트를 듣는다.
/// 판정 규칙 자체는 NoteTracker/Judge(순수 C#)에 있고, 이 클래스는 Unity 쪽 연결만 한다.
/// </summary>
public class StageController : MonoBehaviour
{
    [SerializeField] private Conductor conductor;
    [SerializeField] private ConfirmInput confirmInput;
    [SerializeField] private StageChart chart;
    [SerializeField] private JudgementSettings judgementSettings;

    [Header("디버그")]
    [Tooltip("판정마다 콘솔에 출력 (확인 후 끌 것)")]
    [SerializeField] private bool logJudgements = false;

    /// <summary>노트가 판정될 때마다 (Hit / 오타 Miss / 입력 없음 Miss).</summary>
    public event Action<NoteJudgement> NoteJudged;

    /// <summary>끝 박자에 도달했을 때 한 번.</summary>
    public event Action StageFinished;

    private NoteTracker tracker;
    private bool finished;

    public StageChart Chart => chart;
    public NoteTracker Tracker => tracker;

    private void OnEnable()
    {
        conductor.SongStarted += HandleSongStarted;
        confirmInput.OnConfirm += HandleConfirm;
    }

    private void OnDisable()
    {
        conductor.SongStarted -= HandleSongStarted;
        confirmInput.OnConfirm -= HandleConfirm;
        // tracker 구독은 풀지 않는다: tracker는 이 컴포넌트가 직접 호출할 때만 이벤트를 내므로, 비활성 중엔 어차피 조용하다.
    }

    private void Start()
    {
        // 이미 재생 중이면(다른 스크립트가 먼저 시작한 경우) 바로 준비한다.
        if (conductor.IsPlaying && tracker == null) HandleSongStarted();
    }

    // 곡 재생이 예약되면 노트 박자 → dspTime으로 바꿔 새 NoteTracker를 만든다.
    // 재시작할 때도 이 경로를 그대로 탄다.
    private void HandleSongStarted()
    {
        WarnIfChartHasProblems();

        var noteTimes = new List<double>(chart.NoteBeats.Count);
        foreach (double beat in chart.NoteBeats)
        {
            noteTimes.Add(conductor.GetDspTimeOfBeat(beat));
        }

        if (tracker != null) tracker.NoteJudged -= HandleNoteJudged;
        tracker = judgementSettings.CreateNoteTracker(noteTimes);
        tracker.NoteJudged += HandleNoteJudged;
        finished = false;
    }

    private void HandleConfirm(double inputDspTime)
    {
        if (tracker == null || finished) return;
        tracker.HandleInput(inputDspTime);
    }

    private void Update()
    {
        if (tracker == null || finished) return;

        // 안 누르고 지나간 노트 처리. 입력 이벤트는 Update보다 먼저 처리되므로,
        // 창 끝 직전에 누른 입력이 여기서 먼저 만료되는 일은 없다.
        tracker.ExpirePassedNotes(conductor.CurrentDspTime);

        if (conductor.SongPositionBeats >= chart.EndBeat)
        {
            finished = true;
            if (logJudgements)
            {
                Debug.Log($"[StageController] 끝: Hit {tracker.HitCount} / Miss {tracker.MissCount} / 전체 {tracker.NoteCount}");
            }
            StageFinished?.Invoke();
        }
    }

    private void HandleNoteJudged(NoteJudgement judgement)
    {
        if (logJudgements)
        {
            List<string> segments = chart.GetSegments();
            string segment = judgement.NoteIndex < segments.Count ? segments[judgement.NoteIndex] : "?";
            Debug.Log($"[StageController] {judgement} \"{segment}\"");
        }
        NoteJudged?.Invoke(judgement);
    }

    // 판정 대상 창(±)이 노트끼리 겹치면 입력이 엉뚱한 노트로 갈 수 있으므로, 시작할 때 차트를 검사한다.
    private void WarnIfChartHasProblems()
    {
        double minGapBeats = 2.0 * judgementSettings.ConsiderWindowMs / 1000.0 / conductor.SecPerBeat;
        foreach (string problem in chart.Validate(minGapBeats))
        {
            Debug.LogWarning($"[StageController] 차트 문제: {problem}", chart);
        }
    }
}
