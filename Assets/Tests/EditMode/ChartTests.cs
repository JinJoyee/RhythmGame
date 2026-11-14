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
            Assert.That(beats[beats.Count - 1], Is.EqualTo(102.0));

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
