using System;
using NUnit.Framework;

/// <summary>
/// 먹먹함 단계 규칙 테스트: Miss마다 +1, 연속 Hit N회마다 -1, 범위(0 ~ 최대) 유지.
/// </summary>
public class MuffleStateTests
{
    private const int MaxLevel = 4;
    private const int HitsToRecover = 4;

    private MuffleState state;

    [SetUp]
    public void SetUp()
    {
        state = new MuffleState(MaxLevel, HitsToRecover);
    }

    private void Feed(bool isHit, int count)
    {
        for (int i = 0; i < count; i++) state.HandleJudged(isHit);
    }

    [Test]
    public void StartsAtLevelZero()
    {
        Assert.AreEqual(0, state.Level);
        Assert.AreEqual(0, state.HitStreak);
    }

    [Test]
    public void EachMiss_RaisesOneLevel()
    {
        Assert.IsTrue(state.HandleJudged(false));
        Assert.AreEqual(1, state.Level);
        state.HandleJudged(false);
        Assert.AreEqual(2, state.Level);
    }

    [Test]
    public void Miss_AtMaxLevel_StaysAtMax()
    {
        Feed(false, MaxLevel);
        Assert.AreEqual(MaxLevel, state.Level);

        Assert.IsFalse(state.HandleJudged(false), "최대 단계에서는 단계가 바뀌지 않아야 합니다");
        Assert.AreEqual(MaxLevel, state.Level);
    }

    [Test]
    public void Hits_AtLevelZero_DoNothing()
    {
        Feed(true, 10);
        Assert.AreEqual(0, state.Level);
        Assert.AreEqual(0, state.HitStreak, "0단계에서는 연속 Hit를 쌓지 않아야 합니다");
    }

    [Test]
    public void HitStreakAtLevelZero_DoesNotCancelNextMiss()
    {
        Feed(true, HitsToRecover * 2);
        state.HandleJudged(false);
        Assert.AreEqual(1, state.Level);
    }

    // 경계값: N-1번까지는 그대로, N번째 Hit에서 회복
    [Test]
    public void Recovers_ExactlyOnNthConsecutiveHit()
    {
        Feed(false, 2);
        Feed(true, HitsToRecover - 1);
        Assert.AreEqual(2, state.Level);
        Assert.AreEqual(HitsToRecover - 1, state.HitStreak);

        Assert.IsTrue(state.HandleJudged(true));
        Assert.AreEqual(1, state.Level);
        Assert.AreEqual(0, state.HitStreak, "회복 후 연속 수는 0부터 다시 세야 합니다");
    }

    [Test]
    public void RecoversOneLevelPerNHits()
    {
        Feed(false, 3);
        Feed(true, HitsToRecover * 2);
        Assert.AreEqual(1, state.Level);
        Feed(true, HitsToRecover);
        Assert.AreEqual(0, state.Level);
    }

    [Test]
    public void Miss_ResetsHitStreak()
    {
        Feed(false, 1);
        Feed(true, HitsToRecover - 1);
        state.HandleJudged(false);
        Assert.AreEqual(2, state.Level);
        Assert.AreEqual(0, state.HitStreak);

        Feed(true, HitsToRecover - 1);
        Assert.AreEqual(2, state.Level, "Miss 전에 쌓은 Hit는 회복에 쓰이지 않아야 합니다");
    }

    [Test]
    public void Reset_ReturnsToLevelZero()
    {
        Feed(false, 3);
        Feed(true, 2);
        state.Reset();
        Assert.AreEqual(0, state.Level);
        Assert.AreEqual(0, state.HitStreak);
    }

    [Test]
    public void HitsToRecoverOne_RecoversOnEveryHit()
    {
        state = new MuffleState(MaxLevel, 1);
        Feed(false, 2);
        state.HandleJudged(true);
        Assert.AreEqual(1, state.Level);
    }

    [Test]
    public void InvalidArguments_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MuffleState(-1, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => new MuffleState(4, 0));
    }
}
