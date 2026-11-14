using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;

public class TypoGeneratorTests
{
    private const int SyllableBase = 0xAC00;

    private static (int cho, int jung, int jong) Split(char c)
    {
        int code = c - SyllableBase;
        return (code / (21 * 28), code / 28 % 21, code % 28);
    }

    [Test]
    public void 예시_감은_검이_후보에_있고_일은_잉이_후보에_있다()
    {
        CollectionAssert.Contains(TypoGenerator.GetCandidates('감'), '검');
        CollectionAssert.Contains(TypoGenerator.GetCandidates('일'), '잉');
    }

    [Test]
    public void 오타는_원래_글자와_다르고_초성은_그대로이며_모음이나_받침_하나만_바뀐다()
    {
        // 가~힣 전체 음절에 대해 모든 후보를 검사
        for (char c = '가'; c <= '힣'; c++)
        {
            var o = Split(c);
            foreach (char typo in TypoGenerator.GetCandidates(c))
            {
                Assert.IsTrue(TypoGenerator.IsHangulSyllable(typo), $"{c}→{typo}: 한글 음절이어야 함");
                Assert.AreNotEqual(c, typo, $"{c}: 원래 글자와 같으면 오타가 아님");
                var t = Split(typo);
                Assert.AreEqual(o.cho, t.cho, $"{c}→{typo}: 초성은 바뀌면 안 됨");
                int changed = (o.jung != t.jung ? 1 : 0) + (o.jong != t.jong ? 1 : 0);
                Assert.AreEqual(1, changed, $"{c}→{typo}: 모음이나 받침 중 정확히 하나만 바뀌어야 함");
            }
        }
    }

    [Test]
    public void 모든_한글_음절에_오타_후보가_하나_이상_있다()
    {
        for (char c = '가'; c <= '힣'; c++)
        {
            Assert.IsNotEmpty(TypoGenerator.GetCandidates(c), $"{c}");
        }
    }

    [Test]
    public void 같은_노트와_글자면_항상_같은_오타()
    {
        for (int i = 0; i < 78; i++)
        {
            Assert.AreEqual(TypoGenerator.Generate('감', i), TypoGenerator.Generate('감', i));
        }
    }

    [Test]
    public void 스테이지1_오타는_고정값이다_바뀌면_의도한_변경인지_확인할_것()
    {
        // 회귀 테스트: 해시·후보 표·글을 고치면 이 값이 바뀐다. 의도한 변경이면 새 값으로 갱신한다.
        const string Expected =
            "머가인낸잉안친잉단햔쥴씅곤징윤댜뚀헌중쓴구즈온당찬바응어즉여돕당근라당가잔깅송인빠러지단샌가헐트두앖으씬당마추버운냐주엔뵤장전정잉던장쟈교츼늠거낸읠이난애겐";
        var chart = AssetDatabase.LoadAssetAtPath<StageChart>("Assets/Settings/Stage1Chart.asset");
        var doc = new TypedDocument(chart.Text);
        var actual = new System.Text.StringBuilder();
        for (int i = 0; i < doc.NoteCount; i++) actual.Append(TypoGenerator.Generate(doc.GetOriginalChar(i), i));
        Assert.AreEqual(Expected, actual.ToString());
    }

    [Test]
    public void 노트_번호가_다르면_같은_글자라도_다른_오타가_나올_수_있다()
    {
        var seen = new HashSet<char>();
        for (int i = 0; i < 50; i++) seen.Add(TypoGenerator.Generate('감', i));
        Assert.Greater(seen.Count, 1, "모든 노트가 같은 오타면 해시가 고르게 퍼지지 않는 것");
    }

    [Test]
    public void 한글_음절이_아니면_그대로()
    {
        Assert.AreEqual('A', TypoGenerator.Generate('A', 3));
        Assert.AreEqual('.', TypoGenerator.Generate('.', 3));
        Assert.AreEqual('ㄱ', TypoGenerator.Generate('ㄱ', 3));   // 낱자는 음절이 아님
        CollectionAssert.IsEmpty(TypoGenerator.GetCandidates('A'));
    }

    [Test]
    public void 스테이지1_글의_모든_노트는_원래_글자와_다른_오타를_만든다()
    {
        var chart = AssetDatabase.LoadAssetAtPath<StageChart>("Assets/Settings/Stage1Chart.asset");
        Assert.IsNotNull(chart);
        var doc = new TypedDocument(chart.Text);
        for (int i = 0; i < doc.NoteCount; i++)
        {
            char original = doc.GetOriginalChar(i);
            Assert.AreNotEqual(original, TypoGenerator.Generate(original, i), $"#{i} '{original}'");
        }
    }

    [Test]
    public void 글_전체의_오타_후보_목록에는_실제로_나오는_오타가_모두_들어있다()
    {
        var chart = AssetDatabase.LoadAssetAtPath<StageChart>("Assets/Settings/Stage1Chart.asset");
        SortedSet<char> all = TypoGenerator.GetAllCandidates(chart.Text);
        var doc = new TypedDocument(chart.Text);
        for (int i = 0; i < doc.NoteCount; i++)
        {
            char typo = TypoGenerator.Generate(doc.GetOriginalChar(i), i);
            Assert.IsTrue(all.Contains(typo), $"#{i} '{typo}'가 Static 폰트용 후보 목록에 없음");
        }
    }

}
