using NUnit.Framework;

public class CursorTimingTests
{
    private const float Eps = 1e-5f;

    // 첫 노트 0박, 그다음 4박, 6박, 7박, 7.5박(반 박 연타), 8박
    private static readonly double[] Notes = { 0, 4, 6, 7, 7.5, 8 };

    private static CursorTiming Create() => new CursorTiming(Notes, countInBeats: 8, countdownBeats: 1);

    [Test]
    public void 카운트인_전은_Intro()
    {
        Assert.AreEqual(CursorMode.Intro, Create().Evaluate(-8.001, 0).Mode);
    }

    [Test]
    public void 카운트인은_첫_노트_8박_전부터_시작하고_박이_시작될_때_가장_밝다()
    {
        CursorFrame f = Create().Evaluate(-8.0, 0);
        Assert.AreEqual(CursorMode.CountIn, f.Mode);
        Assert.AreEqual(1f, f.Pulse, Eps);

        CursorFrame mid = Create().Evaluate(-5.5, 0);
        Assert.AreEqual(CursorMode.CountIn, mid.Mode);
        Assert.AreEqual(0.5f, mid.Pulse, Eps);
    }

    [Test]
    public void 카운트인_마지막_박은_첫_노트_카운트다운이_우선한다()
    {
        CursorFrame f = Create().Evaluate(-1.0, 0);
        Assert.AreEqual(CursorMode.Countdown, f.Mode);
        Assert.AreEqual(0f, f.Fill, Eps);
    }

    [Test]
    public void 카운트다운은_노트_1박_전부터_차올라_노트_시각에_꽉_찬다()
    {
        CursorTiming t = Create();
        Assert.AreEqual(CursorMode.Idle, t.Evaluate(2.999, 1).Mode);
        Assert.AreEqual(0f, t.Evaluate(3.0, 1).Fill, Eps);
        Assert.AreEqual(0.5f, t.Evaluate(3.5, 1).Fill, Eps);
        Assert.AreEqual(1f, t.Evaluate(4.0, 1).Fill, Eps);
    }

    [Test]
    public void 노트_시각이_지나도_판정_전까지는_꽉_찬_상태를_유지한다()
    {
        CursorFrame f = Create().Evaluate(4.2, 1);
        Assert.AreEqual(CursorMode.Countdown, f.Mode);
        Assert.AreEqual(1f, f.Fill, Eps);
    }

    [Test]
    public void 반_박_연타는_반_박씩_두_번_차오른다()
    {
        CursorTiming t = Create();
        // 7박 노트: 뒤 노트(7.5)와 간격이 0.5박 → 6.5박부터 차오름
        Assert.AreEqual(0.5, t.GetCountdownLengthBeats(3), 1e-9);
        Assert.AreEqual(CursorMode.Idle, t.Evaluate(6.4, 3).Mode);
        Assert.AreEqual(0.5f, t.Evaluate(6.75, 3).Fill, Eps);
        Assert.AreEqual(1f, t.Evaluate(7.0, 3).Fill, Eps);

        // 7.5박 노트: 앞 노트(7)와 간격 0.5박 → 7박(앞 노트 판정 직후)부터 다시 0에서 차오름
        Assert.AreEqual(0f, t.Evaluate(7.0, 4).Fill, Eps);
        Assert.AreEqual(0.5f, t.Evaluate(7.25, 4).Fill, Eps);
        Assert.AreEqual(1f, t.Evaluate(7.5, 4).Fill, Eps);
    }

    [Test]
    public void 연타_바로_뒤_노트도_반_박으로_줄어_겹치지_않는다()
    {
        // 8박 노트: 앞 노트(7.5)와 간격 0.5박
        Assert.AreEqual(0.5, Create().GetCountdownLengthBeats(5), 1e-9);
    }

    [Test]
    public void 노트_사이는_Idle로_박마다_깜빡인다()
    {
        CursorFrame f = Create().Evaluate(1.0, 1);
        Assert.AreEqual(CursorMode.Idle, f.Mode);
        Assert.AreEqual(1f, f.Pulse, Eps);
    }

    [Test]
    public void 모든_노트가_끝나면_Idle()
    {
        Assert.AreEqual(CursorMode.Idle, Create().Evaluate(20, Notes.Length).Mode);
    }

    [Test]
    public void 노트가_없으면_항상_Idle()
    {
        Assert.AreEqual(CursorMode.Idle, new CursorTiming(new double[0]).Evaluate(-100, 0).Mode);
    }
}
