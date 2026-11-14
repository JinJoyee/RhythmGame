using System;
using NUnit.Framework;

public class TypedDocumentTests
{
    private const string Typo = "#777777";

    [Test]
    public void 시작하면_아무것도_안_보이고_노트수는_글자수와_같다()
    {
        var doc = new TypedDocument("새벽 세 시.");
        Assert.AreEqual(4, doc.NoteCount);
        Assert.AreEqual(0, doc.VisibleCharacterCount);
        Assert.AreEqual("새벽 세 시.", doc.BuildRichText(Typo));
    }

    [Test]
    public void 노트의_글자위치는_공백과_부호를_건너뛴_원문_위치다()
    {
        var doc = new TypedDocument("새벽 세 시.");
        Assert.AreEqual(0, doc.GetCharIndex(0));   // 새
        Assert.AreEqual(1, doc.GetCharIndex(1));   // 벽
        Assert.AreEqual(3, doc.GetCharIndex(2));   // 세 (공백 건너뜀)
        Assert.AreEqual(5, doc.GetCharIndex(3));   // 시
    }

    [TestCase("새벽 세 시.")]
    [TestCase("\"그래.\" 하고 웃었다.")]
    [TestCase("마감은 내일 아침이다. 한 줄 쓰고 지운다. 또 한 줄 쓰고 지운다. 창밖은 아직 어둡다. 그러다 갑자기 손이 빨라진다. 생각할 틈도 없이 쓴다. 맞춤법은 나중에 보자. 저장. 일단 자자. 고치는 건 내일의 나에게.")]
    public void 모든_노트의_글자위치에는_그_노트의_원래_글자가_있다(string text)
    {
        // Hit 연출이 엉뚱한 글자(공백·따옴표)를 튀어오르게 하지 않는지 확인
        var doc = new TypedDocument(text);
        for (int i = 0; i < doc.NoteCount; i++)
        {
            Assert.AreEqual(doc.GetOriginalChar(i), text[doc.GetCharIndex(i)], $"노트 #{i}");
        }
    }

    [Test]
    public void Hit하면_공백과_문장부호까지_같이_보인다()
    {
        var doc = new TypedDocument("새벽 세 시.");
        doc.MarkCorrect(0);   // "새"
        Assert.AreEqual(1, doc.VisibleCharacterCount);
        doc.MarkCorrect(1);   // "벽 "
        Assert.AreEqual(3, doc.VisibleCharacterCount);
        doc.MarkCorrect(2);   // "세 "
        doc.MarkCorrect(3);   // "시."
        Assert.AreEqual("새벽 세 시.".Length, doc.VisibleCharacterCount);
    }

    [Test]
    public void 오타는_그_글자만_색_태그로_바뀌고_뒤의_문장부호는_그대로다()
    {
        var doc = new TypedDocument("새벽 세 시.");
        doc.MarkCorrect(0);
        doc.MarkCorrect(1);
        doc.MarkCorrect(2);
        doc.MarkTypo(3, '사');
        Assert.AreEqual("새벽 세 <color=#777777>사</color>.", doc.BuildRichText(Typo));
        Assert.AreEqual(TypedState.Typo, doc.GetState(3));
    }

    [Test]
    public void 빈칸은_원래_글자를_투명하게_두어_자리를_유지한다()
    {
        var doc = new TypedDocument("새벽 세 시.");
        doc.MarkBlank(0);
        Assert.AreEqual("<color=#00000000>새</color>벽 세 시.", doc.BuildRichText(Typo));
        Assert.AreEqual(1, doc.VisibleCharacterCount);
    }

    [Test]
    public void 태그는_보이는_글자수에_들어가지_않는다()
    {
        var doc = new TypedDocument("새벽 세 시.");
        doc.MarkTypo(0, '세');
        doc.MarkBlank(1);
        // 태그와 상관없이 원문 기준 "새벽 " = 3글자
        Assert.AreEqual(3, doc.VisibleCharacterCount);
    }

    [Test]
    public void 글_앞의_따옴표는_첫_노트와_같이_보이고_오타는_따옴표_뒤_글자에_붙는다()
    {
        var doc = new TypedDocument("\"아.\"");
        Assert.AreEqual(1, doc.NoteCount);
        doc.MarkTypo(0, '어');
        Assert.AreEqual("\"<color=#777777>어</color>.\"", doc.BuildRichText(Typo));
        Assert.AreEqual(4, doc.VisibleCharacterCount);
        Assert.AreEqual('아', doc.GetOriginalChar(0));
    }

    [Test]
    public void 노트를_건너뛰거나_두번_기록하면_예외()
    {
        var doc = new TypedDocument("새벽 세 시.");
        Assert.Throws<InvalidOperationException>(() => doc.MarkCorrect(1));
        doc.MarkCorrect(0);
        Assert.Throws<InvalidOperationException>(() => doc.MarkCorrect(0));
    }

    [Test]
    public void 마지막_노트_뒤에_더_기록하면_예외()
    {
        var doc = new TypedDocument("아.");
        doc.MarkCorrect(0);
        Assert.Throws<InvalidOperationException>(() => doc.MarkCorrect(1));
    }

    private const string Guide = "#555555";

    [Test]
    public void 가이드는_다음에_칠_글자_하나만_회색으로_더_보여준다()
    {
        var doc = new TypedDocument("새벽 세 시.");
        Assert.AreEqual(0, doc.NextCharIndex);
        Assert.AreEqual(1, doc.VisibleCharacterCountWithGuide);
        Assert.AreEqual("<color=#555555>새</color>벽 세 시.", doc.BuildRichText(Typo, Guide));

        doc.MarkCorrect(0);
        doc.MarkCorrect(1);   // "새벽 " → 다음은 "세" (글자 위치 3)
        Assert.AreEqual(3, doc.NextCharIndex);
        Assert.AreEqual(4, doc.VisibleCharacterCountWithGuide);
        Assert.AreEqual("새벽 <color=#555555>세</color> 시.", doc.BuildRichText(Typo, Guide));
    }

    [Test]
    public void 가이드는_오타_빈칸_표시와_같이_쓸_수_있다()
    {
        var doc = new TypedDocument("새벽 세 시.");
        doc.MarkTypo(0, '세');
        doc.MarkBlank(1);
        Assert.AreEqual(
            "<color=#777777>세</color><color=#00000000>벽</color> <color=#555555>세</color> 시.",
            doc.BuildRichText(Typo, Guide));
    }

    [Test]
    public void 글_앞의_따옴표는_가이드에_같이_포함된다()
    {
        var doc = new TypedDocument("\"아.\"");
        Assert.AreEqual(1, doc.NextCharIndex);
        Assert.AreEqual(2, doc.VisibleCharacterCountWithGuide);
        Assert.AreEqual("<color=#555555>\"아</color>.\"", doc.BuildRichText(Typo, Guide));
    }

    [Test]
    public void 다_치면_가이드가_없고_커서는_글_끝에_간다()
    {
        var doc = new TypedDocument("아.");
        doc.MarkCorrect(0);
        Assert.IsTrue(doc.IsComplete);
        Assert.AreEqual(2, doc.NextCharIndex);
        Assert.AreEqual(2, doc.VisibleCharacterCountWithGuide);
        Assert.AreEqual("아.", doc.BuildRichText(Typo, Guide));
    }

    private const string Blank = "#AAAAAA";

    [Test]
    public void 결과_글은_오타는_색_빈칸은_투명_글자에_밑줄로_표시한다()
    {
        var doc = new TypedDocument("새벽 세 시.");
        doc.MarkCorrect(0);
        doc.MarkTypo(1, '빅');
        doc.MarkBlank(2);
        doc.MarkCorrect(3);
        Assert.AreEqual(
            "새<color=#777777>빅</color> <u color=#AAAAAA><color=#00000000>세</color></u> 시.",
            doc.BuildResultText(Typo, Blank));
    }

    [Test]
    public void 결과_글에서_판정_안_된_노트는_빈칸으로_표시한다()
    {
        var doc = new TypedDocument("아.");
        Assert.AreEqual("<u color=#AAAAAA><color=#00000000>아</color></u>.", doc.BuildResultText(Typo, Blank));
    }

    [Test]
    public void 상태별_노트_수를_센다()
    {
        var doc = new TypedDocument("새벽 세 시.");
        doc.MarkCorrect(0);
        doc.MarkTypo(1, '빅');
        doc.MarkBlank(2);
        Assert.AreEqual(1, doc.CountState(TypedState.Correct));
        Assert.AreEqual(1, doc.CountState(TypedState.Typo));
        Assert.AreEqual(1, doc.CountState(TypedState.Blank));
        Assert.AreEqual(1, doc.CountState(TypedState.Pending));
    }

    [Test]
    public void 스테이지1_글_전체를_치면_전체가_보인다()
    {
        string text = new StageChartTextProbe().Text;
        var doc = new TypedDocument(text);
        Assert.AreEqual(78, doc.NoteCount);
        for (int i = 0; i < doc.NoteCount; i++) doc.MarkCorrect(i);
        Assert.AreEqual(text.Length, doc.VisibleCharacterCount);
        Assert.AreEqual(text, doc.BuildRichText(Typo));
    }

    // StageChart 기본값 글을 그대로 쓴다 (ScriptableObject 생성 없이 글만 가져오기)
    private class StageChartTextProbe
    {
        public string Text
        {
            get
            {
                var chart = UnityEngine.ScriptableObject.CreateInstance<StageChart>();
                string t = chart.Text;
                UnityEngine.Object.DestroyImmediate(chart);
                return t;
            }
        }
    }
}
