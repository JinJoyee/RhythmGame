using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class ChartTests
{
    // ── 글 조각 나누기 ──

    [Test]
    public void Segments_AttachSpacesAndPunctuationToPreviousChar()
    {
        List<string> segments = TypingText.SplitIntoSegments("새벽 세 시.");
        Assert.That(segments, Is.EqualTo(new[] { "새", "벽 ", "세 ", "시." }));
    }

    [Test]
    public void Segments_LeadingPunctuationAttachesToFirstChar()
    {
        List<string> segments = TypingText.SplitIntoSegments("\"아\"");
        Assert.That(segments, Is.EqualTo(new[] { "\"아\"" }));
    }

    [TestCase("", 0)]
    [TestCase("  ...  ", 0)]
    [TestCase("새벽 세 시, 커서.", 6)]
    [TestCase("줄\n바꿈", 3)]
    public void CountTypeable_IgnoresSpacesAndPunctuation(string text, int expected)
    {
        Assert.That(TypingText.CountTypeable(text), Is.EqualTo(expected));
        Assert.That(TypingText.SplitIntoSegments(text).Count, Is.EqualTo(expected), "조각 수 = 노트 수");
    }

    [Test]
    public void Segments_JoinedBackEqualsOriginalText()
    {
        const string text = " 새벽, 세 시… 끝. ";
        Assert.That(string.Concat(TypingText.SplitIntoSegments(text)), Is.EqualTo(text), "글자가 빠지거나 중복되면 안 된다");
    }

    // ── 문장 끝 (⑨ "띵") ──

    [TestCase("다.", true)]
    [TestCase("다. ", true)]
    [TestCase("요?\n", true)]
    [TestCase("아!", true)]
    [TestCase("데…", true)]
    [TestCase("벽 ", false)]
    [TestCase("시,", false)]
    [TestCase("", false)]
    [TestCase(null, false)]
    public void EndsSentence_OnlySentenceEndMarks(string segment, bool expected)
    {
        Assert.That(TypingText.EndsSentence(segment), Is.EqualTo(expected));
    }

    [Test]
    public void SentenceEndNotes_Stage1_MatchDesign()
    {
        // CLAUDE.md "마침표가 찍히는 노트" 목록과 같아야 한다 (글을 고치면 같이 갱신)
        var chart = ScriptableObject.CreateInstance<StageChart>();
        Assert.That(TypingText.FindSentenceEndNotes(chart.Text),
            Is.EqualTo(new[] { 8, 15, 23, 31, 43, 52, 61, 63, 67, 77 }));
        Object.DestroyImmediate(chart);
    }

    [Test]
    public void SentenceEndNotes_NoTypeableText_Empty()
    {
        Assert.That(TypingText.FindSentenceEndNotes("..."), Is.Empty);
    }

    // ── 구간 → 노트 ──

    [Test]
    public void Build_IntervalSection()
    {
        var beats = ChartBuilder.BuildBeats(new[] { new ChartSection("a", 0, 8, 2f) });
        Assert.That(beats, Is.EqualTo(new[] { 0.0, 2.0, 4.0, 6.0 }), "끝 박자(8)는 포함하지 않는다");
    }

    [Test]
    public void Build_BurstAddsHalfBeatNoteEveryBar()
    {
        var beats = ChartBuilder.BuildBeats(new[] { new ChartSection("a", 64, 72, 1f, addBurst: true, burstBeatInBar: 3) });
        Assert.That(beats, Is.EqualTo(new[] { 64.0, 65, 66, 67, 67.5, 68, 69, 70, 71, 71.5 }));
    }

    [Test]
    public void Build_PatternSection_RepeatsHalfBeatPattern()
    {
        // "x...x.x." = 마디의 1·3·4박. 2마디 반복.
        var beats = ChartBuilder.BuildBeats(new[] { new ChartSection("a", 40, 48, "x...x.x.") });
        Assert.That(beats, Is.EqualTo(new[] { 40.0, 42, 43, 44, 46, 47 }));
    }

    [Test]
    public void Build_PatternSection_BurstThenRest()
    {
        var beats = ChartBuilder.BuildBeats(new[] { new ChartSection("a", 84, 88, "xx..x.x.") });
        Assert.That(beats, Is.EqualTo(new[] { 84.0, 84.5, 86, 87 }), "연타(84·84.5) 뒤 85는 쉼");
    }

    [Test]
    public void Build_PatternSection_StopsAtEndBeat()
    {
        // 패턴이 구간보다 길어도 끝 박자(미포함)에서 멈춘다
        var beats = ChartBuilder.BuildBeats(new[] { new ChartSection("a", 0, 2, "x.x.x.x.") });
        Assert.That(beats, Is.EqualTo(new[] { 0.0, 1.0 }));
    }

    [Test]
    public void Build_PatternSection_RejectsUnknownCharacters()
    {
        Assert.Throws<System.ArgumentException>(() =>
            ChartBuilder.BuildBeats(new[] { new ChartSection("a", 0, 4, "x-x-") }));
    }

    // ── 검사 ──

    [Test]
    public void Validate_ReportsCountMismatch()
    {
        var problems = ChartValidator.Validate(new[] { 0.0, 1.0 }, "가나다", 4, 0);
        Assert.That(problems.Count, Is.EqualTo(1));
    }

    [Test]
    public void Validate_ReportsUnsortedTooCloseAndPastEnd()
    {
        Assert.That(ChartValidator.Validate(new[] { 1.0, 0.0 }, "가나", 4, 0), Is.Not.Empty, "순서 뒤바뀜");
        Assert.That(ChartValidator.Validate(new[] { 0.0, 0.25 }, "가나", 4, 0.46), Is.Not.Empty, "간격 부족");
        Assert.That(ChartValidator.Validate(new[] { 0.0, 4.0 }, "가나", 4, 0), Is.Not.Empty, "끝 박자 이후");
    }

    // ── 기본 스테이지 1 데이터 ──

    [Test]
    public void DefaultStageChart_IsConsistent()
    {
        var chart = ScriptableObject.CreateInstance<StageChart>();
        try
        {
            List<double> beats = chart.BuildNotesFromSections();

            // 판정 대상 창 ±150ms가 겹치지 않으려면 노트 간격 > 300ms. 곡 BPM(91.36) 기준 박 단위로 환산.
            double minGapBeats = 0.300 / (60.0 / 91.36);
            Assert.That(ChartValidator.Validate(beats, chart.Text, chart.EndBeat, minGapBeats), Is.Empty);
            Assert.That(beats.Count, Is.EqualTo(78));
            Assert.That(beats[0], Is.EqualTo(0.0));
            Assert.That(beats[beats.Count - 1], Is.EqualTo(126.0));

            // 연타(반 박 노트)는 클라이맥스 후반 2번뿐 ("쓴다."·"법은"), 연타 바로 뒤 박은 쉼
            List<double> halfBeatNotes = beats.FindAll(b => b % 1 != 0);
            Assert.That(halfBeatNotes, Is.EqualTo(new[] { 84.5, 88.5 }));
            Assert.That(chart.GetSegments()[beats.IndexOf(84.0)], Does.StartWith("쓴"));
            foreach (double burst in halfBeatNotes)
            {
                Assert.That(beats.Contains(burst + 0.5), Is.False, $"연타 {burst} 바로 뒤 박은 쉼이어야 한다");
            }

            // 브레이크(56~63, 저음 빠짐)는 노트 2개만
            Assert.That(beats.FindAll(b => b >= 56 && b < 64).Count, Is.EqualTo(2));

            // "그러다"의 '그'가 클라이맥스 첫 박(64)에 와야 한다.
            int climaxNote = beats.IndexOf(64.0);
            Assert.That(climaxNote, Is.GreaterThanOrEqualTo(0), "박자 64에 노트가 있어야 한다");
            Assert.That(chart.GetSegments()[climaxNote], Does.StartWith("그"));
            Assert.That(chart.GetSegments()[climaxNote - 1], Does.StartWith("다"), "직전 글자는 '어둡다'의 '다'");
        }
        finally
        {
            Object.DestroyImmediate(chart);
        }
    }
}
