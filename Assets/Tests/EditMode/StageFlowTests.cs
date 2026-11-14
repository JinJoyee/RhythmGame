using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;

/// <summary>
/// 연출 큐와 엔딩 흐름 테스트.
/// 핵심 요구사항 두 가지를 실제 스테이지 1 차트로 확인한다.
/// 1) 연출 큐는 Hit든 Miss든 노트가 판정되면 실행된다 (글자를 놓쳐도 '저장됨'·'자자' 연출은 나온다).
/// 2) 엔딩은 입력과 상관없이 박자 기준으로 진행된다 (아무것도 안 눌러도 결과 화면까지 간다).
/// </summary>
public class StageFlowTests
{
    private const string ChartPath = "Assets/Settings/Stage1Chart.asset";
    private const double Bpm = 91.36;   // 씬 Conductor 값과 같게 (11/14 재측정)
    private const double SecPerBeat = 60.0 / Bpm;
    private const double HitWindowMs = 80;
    private const double ConsiderWindowMs = 150;
    private const double EndingLengthSec = 2.5;

    private StageChart chart;

    [SetUp]
    public void SetUp()
    {
        chart = AssetDatabase.LoadAssetAtPath<StageChart>(ChartPath);
        Assert.IsNotNull(chart, $"차트 에셋을 찾지 못했습니다: {ChartPath}");
        Assert.AreEqual(78, chart.NoteBeats.Count, "노트가 생성돼 있어야 합니다 (Generate Notes From Sections)");
    }

    // 박자 0 = 시각 0초로 둔 노트 시각
    private List<double> NoteTimes()
    {
        var times = new List<double>();
        foreach (double beat in chart.NoteBeats) times.Add(beat * SecPerBeat);
        return times;
    }

    private NoteTracker CreateTracker() =>
        new NoteTracker(NoteTimes(), new Judge(HitWindowMs), ConsiderWindowMs, HitWindowMs);

    // ---------- 연출 큐 데이터 ----------

    [Test]
    public void 기본_연출_큐는_저장과_자자의_마지막_글자를_가리킨다()
    {
        List<string> segments = chart.GetSegments();
        StageCue save = FindCue(StageCueType.SaveIndicator);
        StageCue darken = FindCue(StageCueType.Darken);
        Assert.AreEqual("장. ", segments[save.NoteIndex], "'저장됨'은 \"저장.\"의 마지막 글자에서");
        Assert.AreEqual("자. ", segments[darken.NoteIndex], "어두워짐은 \"일단 자자.\"의 마지막 글자에서");
        CollectionAssert.IsEmpty(chart.Validate(), "차트·큐 검사 문제 없음");
    }

    // ---------- 요구사항 1: Hit/Miss 무관하게 큐 실행 ----------

    [Test]
    public void 아무것도_안_누르면_모든_노트가_Miss지만_연출_큐는_모두_실행된다()
    {
        var runner = new StageCueRunner(chart.Cues);
        var fired = new List<StageCue>();
        var judgements = new Dictionary<int, NoteJudgement>();
        NoteTracker tracker = CreateTracker();
        tracker.NoteJudged += j =>
        {
            judgements[j.NoteIndex] = j;
            fired.AddRange(runner.HandleNoteJudged(j.NoteIndex));
        };

        tracker.ExpirePassedNotes(chart.EndBeat * SecPerBeat);   // 입력 없이 끝 박자까지

        Assert.AreEqual(0, tracker.HitCount);
        StageCue save = FindCue(StageCueType.SaveIndicator);
        Assert.IsFalse(judgements[save.NoteIndex].WasPressed, "'저장' 글자를 안 누르고 지나간 상황");
        CollectionAssert.AreEqual(new[] { StageCueType.SaveIndicator, StageCueType.Darken }, Types(fired));
        Assert.AreEqual(0, runner.PendingCount);
    }

    [Test]
    public void 타이밍이_어긋난_오타_Miss에도_연출_큐가_실행된다()
    {
        var runner = new StageCueRunner(chart.Cues);
        var fired = new List<StageCue>();
        NoteTracker tracker = CreateTracker();
        tracker.NoteJudged += j => fired.AddRange(runner.HandleNoteJudged(j.NoteIndex));

        // 모든 노트를 +120ms에 누름 → 판정 대상 창 안, Hit 범위 밖 = 오타
        foreach (double t in NoteTimes()) tracker.HandleInput(t + 0.120);

        Assert.AreEqual(0, tracker.HitCount);
        Assert.AreEqual(78, tracker.MissCount);
        CollectionAssert.AreEqual(new[] { StageCueType.SaveIndicator, StageCueType.Darken }, Types(fired));
    }

    [Test]
    public void 모두_Hit해도_연출_큐가_실행된다()
    {
        var runner = new StageCueRunner(chart.Cues);
        var fired = new List<StageCue>();
        NoteTracker tracker = CreateTracker();
        tracker.NoteJudged += j => fired.AddRange(runner.HandleNoteJudged(j.NoteIndex));

        foreach (double t in NoteTimes()) tracker.HandleInput(t);

        Assert.AreEqual(78, tracker.HitCount);
        CollectionAssert.AreEqual(new[] { StageCueType.SaveIndicator, StageCueType.Darken }, Types(fired));
    }

    [Test]
    public void 큐는_해당_노트_판정_전에는_실행되지_않고_한_번만_실행된다()
    {
        var runner = new StageCueRunner(new[] { new StageCue("a", 5, StageCueType.SaveIndicator) });
        CollectionAssert.IsEmpty(runner.HandleNoteJudged(4));
        Assert.AreEqual(1, runner.HandleNoteJudged(5).Count);
        CollectionAssert.IsEmpty(runner.HandleNoteJudged(5));
        CollectionAssert.IsEmpty(runner.HandleNoteJudged(6));
    }

    [Test]
    public void 판정_번호가_건너뛰어도_앞의_큐까지_순서대로_실행된다()
    {
        var runner = new StageCueRunner(new[]
        {
            new StageCue("뒤", 67, StageCueType.Darken),
            new StageCue("앞", 63, StageCueType.SaveIndicator),
        });
        CollectionAssert.AreEqual(new[] { StageCueType.SaveIndicator, StageCueType.Darken }, Types(runner.HandleNoteJudged(70)));
    }

    // ---------- 요구사항 2: 엔딩은 박자 기준 ----------

    [Test]
    public void 엔딩은_끝_박자_전에는_시작하지_않는다()
    {
        var timeline = new EndingTimeline(104, SecPerBeat, EndingLengthSec);
        Assert.AreEqual(EndingPhase.Playing, timeline.Evaluate(103.999).Phase);
    }

    [Test]
    public void 엔딩은_끝_박자에_시작하고_정해진_시간_뒤_결과_화면()
    {
        var timeline = new EndingTimeline(104, SecPerBeat, EndingLengthSec);
        EndingState start = timeline.Evaluate(104);
        Assert.AreEqual(EndingPhase.Ending, start.Phase);
        Assert.AreEqual(0, start.ElapsedSec, 1e-9);

        double finishBeat = 104 + EndingLengthSec / SecPerBeat;
        Assert.AreEqual(EndingPhase.Ending, timeline.Evaluate(finishBeat - 0.01).Phase);
        Assert.AreEqual(EndingPhase.Finished, timeline.Evaluate(finishBeat).Phase);
    }

    [Test]
    public void 아무것도_안_눌러도_박자만_흐르면_모든_노트가_판정되고_결과_화면까지_간다()
    {
        // 게임 루프 흉내: 1/60초마다 시간을 흘리며 만료 처리 + 엔딩 계산. 입력은 한 번도 없다.
        NoteTracker tracker = CreateTracker();
        var timeline = new EndingTimeline(chart.EndBeat, SecPerBeat, EndingLengthSec);
        bool sawEnding = false;
        bool allJudgedWhenEndingStarted = false;
        EndingPhase phase = EndingPhase.Playing;

        for (double t = -8 * SecPerBeat; t < (chart.EndBeat + 20) * SecPerBeat; t += 1.0 / 60)
        {
            tracker.ExpirePassedNotes(t);
            phase = timeline.Evaluate(t / SecPerBeat).Phase;
            if (phase == EndingPhase.Ending && !sawEnding)
            {
                sawEnding = true;
                allJudgedWhenEndingStarted = tracker.IsFinished;
            }
            if (phase == EndingPhase.Finished) break;
        }

        Assert.IsTrue(sawEnding, "엔딩(모니터 꺼짐)이 시작돼야 합니다");
        Assert.IsTrue(allJudgedWhenEndingStarted, "엔딩 시작 전에 마지막 노트까지 판정이 끝나 있어야 합니다");
        Assert.AreEqual(EndingPhase.Finished, phase, "결과 화면까지 가야 합니다");
        Assert.AreEqual(78, tracker.MissCount);
    }

    [Test]
    public void 마지막_노트의_판정_대상_창은_끝_박자_전에_닫힌다()
    {
        double lastNoteBeat = chart.NoteBeats[chart.NoteBeats.Count - 1];
        double windowCloseBeat = lastNoteBeat + ConsiderWindowMs / 1000.0 / SecPerBeat;
        Assert.Less(windowCloseBeat, chart.EndBeat, "마지막 노트가 엔딩과 겹치면 입력이 잘릴 수 있습니다");
    }

    // ---------- 도우미 ----------

    private StageCue FindCue(StageCueType type)
    {
        foreach (StageCue cue in chart.Cues)
        {
            if (cue.Type == type) return cue;
        }
        Assert.Fail($"{type} 큐가 차트에 없습니다");
        return null;
    }

    private static List<StageCueType> Types(List<StageCue> cues)
    {
        var types = new List<StageCueType>();
        foreach (StageCue c in cues) types.Add(c.Type);
        return types;
    }
}
