using System;
using System.Collections.Generic;
using NUnit.Framework;

public class NoteTrackerTests
{
    private const double HitWindowMs = 80.0;
    private const double ConsiderWindowMs = 150.0;

    // 노트 0과 1은 반 박(92BPM ≈ 326ms) 간격의 연타, 노트 2는 떨어져 있다.
    private static readonly double[] Notes = { 10.0, 10.326, 12.0 };

    private NoteTracker tracker;
    private List<NoteJudgement> judged;

    [SetUp]
    public void SetUp()
    {
        tracker = new NoteTracker(Notes, new Judge(HitWindowMs), ConsiderWindowMs, HitWindowMs);
        judged = new List<NoteJudgement>();
        tracker.NoteJudged += judged.Add;
    }

    private static double Ms(double ms) => ms / 1000.0;

    // ── 입력 판정 ──

    [TestCase(0.0)]
    [TestCase(80.0)]     // Hit 경계 포함
    [TestCase(-80.0)]
    public void Input_WithinHitWindow_IsHit(double errorMs)
    {
        Assert.That(tracker.HandleInput(Notes[0] + Ms(errorMs)), Is.True);
        Assert.That(judged[0].Grade, Is.EqualTo(JudgementGrade.Hit));
        Assert.That(judged[0].WasPressed, Is.True);
    }

    [TestCase(80.1)]
    [TestCase(-80.1)]
    [TestCase(150.0)]    // 판정 대상 창 경계 포함 → 무시가 아니라 Miss(오타)
    [TestCase(-150.0)]
    public void Input_OutsideHitButInsideConsiderWindow_IsPressedMiss(double errorMs)
    {
        Assert.That(tracker.HandleInput(Notes[0] + Ms(errorMs)), Is.True);
        Assert.That(judged[0].Grade, Is.EqualTo(JudgementGrade.Miss));
        Assert.That(judged[0].WasPressed, Is.True, "입력이 있었으므로 오타 Miss여야 한다");
        Assert.That(tracker.NextNoteIndex, Is.EqualTo(1));
    }

    [Test]
    public void Input_TooEarly_IsIgnored()
    {
        Assert.That(tracker.HandleInput(Notes[0] - Ms(150.1)), Is.False);
        Assert.That(judged, Is.Empty);
        Assert.That(tracker.NextNoteIndex, Is.EqualTo(0), "무시된 입력은 노트를 소비하지 않는다");
    }

    [Test]
    public void FirstInputInWindow_ConsumesNote()
    {
        tracker.HandleInput(Notes[0] - Ms(120));   // 이른 입력 → Miss로 노트 0 소비
        tracker.HandleInput(Notes[0]);             // 정확한 입력이지만 노트 0은 이미 판정됨 → 노트 1 기준으로는 창 밖이라 무시

        Assert.That(judged.Count, Is.EqualTo(1));
        Assert.That(judged[0].Grade, Is.EqualTo(JudgementGrade.Miss));
        Assert.That(tracker.NextNoteIndex, Is.EqualTo(1));
    }

    [Test]
    public void MashingEvery50ms_DoesNotGetHits()
    {
        // 연타 구간(노트 0, 1)을 50ms 간격으로 마구 누르는 경우
        for (double t = Notes[0] - Ms(300); t <= Notes[1] + Ms(200); t += Ms(50))
        {
            tracker.HandleInput(t);
        }
        Assert.That(tracker.HitCount, Is.EqualTo(0), "창에 처음 들어간 입력이 노트를 소비하므로 Hit가 나오지 않아야 한다");
        Assert.That(tracker.MissCount, Is.EqualTo(2));
    }

    [Test]
    public void Burst_BothNotesHit_WhenTimedCorrectly()
    {
        tracker.HandleInput(Notes[0] + Ms(10));
        tracker.HandleInput(Notes[1] - Ms(10));

        Assert.That(tracker.HitCount, Is.EqualTo(2));
        Assert.That(judged[1].NoteIndex, Is.EqualTo(1));
    }

    // ── 지나간 노트 ──

    [Test]
    public void Expire_AtWindowEdge_DoesNotExpire()
    {
        tracker.ExpirePassedNotes(Notes[0] + Ms(150));
        Assert.That(judged, Is.Empty, "창 끝과 정확히 같은 시각은 아직 입력 가능");
    }

    [Test]
    public void Expire_AfterWindow_IsUnpressedMiss()
    {
        tracker.ExpirePassedNotes(Notes[0] + Ms(150.1));

        Assert.That(judged.Count, Is.EqualTo(1));
        Assert.That(judged[0].Grade, Is.EqualTo(JudgementGrade.Miss));
        Assert.That(judged[0].WasPressed, Is.False);
        Assert.That(double.IsNaN(judged[0].ErrorMs), Is.True);
    }

    [Test]
    public void Expire_LongFrameHitch_ExpiresAllPassedNotesInOrder()
    {
        tracker.ExpirePassedNotes(Notes[1] + Ms(500));   // 프레임이 길게 끊긴 경우

        Assert.That(judged.Count, Is.EqualTo(2));
        Assert.That(judged[0].NoteIndex, Is.EqualTo(0));
        Assert.That(judged[1].NoteIndex, Is.EqualTo(1));
    }

    [Test]
    public void Input_AfterSkippedNote_ExpiresSkippedFirst()
    {
        // 노트 0은 안 누르고, 노트 1만 정확히 누름 (Update보다 입력이 먼저 처리되는 경우)
        tracker.HandleInput(Notes[1]);

        Assert.That(judged.Count, Is.EqualTo(2));
        Assert.That(judged[0].WasPressed, Is.False, "노트 0은 입력 없음 Miss");
        Assert.That(judged[1].Grade, Is.EqualTo(JudgementGrade.Hit), "노트 1은 Hit");
    }

    // ── 끝 ──

    [Test]
    public void AfterAllNotes_IsFinished_AndInputIsIgnored()
    {
        tracker.ExpirePassedNotes(100.0);

        Assert.That(tracker.IsFinished, Is.True);
        Assert.That(tracker.HandleInput(100.0), Is.False);
        Assert.That(tracker.HitCount + tracker.MissCount, Is.EqualTo(Notes.Length));
    }

    // ── 생성자 검사 ──

    [Test]
    public void Constructor_Throws_WhenNotesNotAscending()
    {
        Assert.Throws<ArgumentException>(() =>
            new NoteTracker(new[] { 2.0, 1.0 }, new Judge(HitWindowMs), ConsiderWindowMs, HitWindowMs));
    }

    [Test]
    public void Constructor_Throws_WhenConsiderWindowSmallerThanHitWindow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new NoteTracker(Notes, new Judge(HitWindowMs), 50.0, HitWindowMs));
    }
}
