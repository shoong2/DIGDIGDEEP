using NUnit.Framework;
using UnityEngine;

namespace DigDeep.Tests
{
    /// <summary>탭 가속: 두드리면 게이지가 차고, 멈추면 잠깐 버티다 빠지며, 그동안 더 자주 친다.</summary>
    public class TapBoostTests
    {
        BalanceConfig _cfg;
        ToolData _pickaxe;

        [SetUp]
        public void SetUp()
        {
            _cfg = ScriptableObject.CreateInstance<BalanceConfig>();
            _pickaxe = ScriptableObject.CreateInstance<ToolData>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_cfg);
            Object.DestroyImmediate(_pickaxe);
        }

        GameSession NewSession() => new GameSession(_cfg, PlayerState.CreateNew(_cfg), new[] { _pickaxe }, new System.Random(1));

        [Test]
        public void Tap_fills_heat_up_to_one()
        {
            var g = NewSession();
            Assert.AreEqual(0f, g.TapHeat);
            Assert.AreEqual(1f, g.SpeedBoost, 1e-6);
            g.Tap();
            Assert.AreEqual(_cfg.tapHeatPerTap, g.TapHeat, 1e-6);
            for (int i = 0; i < 100; i++) g.Tap();
            Assert.AreEqual(1f, g.TapHeat, 1e-6);
            Assert.AreEqual(_cfg.tapMaxBoost, g.SpeedBoost, 1e-6);
        }

        [Test]
        public void Heat_holds_briefly_then_decays_to_zero()
        {
            var g = NewSession();
            for (int i = 0; i < 100; i++) g.Tap();
            g.Tick(_cfg.tapHoldTime * 0.9f);
            Assert.AreEqual(1f, g.TapHeat, 1e-6, "멈춘 직후에는 줄지 않는다");
            for (int i = 0; i < 200; i++) g.Tick(0.05f);   // 10초
            Assert.AreEqual(0f, g.TapHeat, "결국 다 빠진다");
            Assert.AreEqual(1f, g.SpeedBoost, 1e-6);
        }

        [Test]
        public void Full_heat_swings_more_often()
        {
            int Hits(bool tapping)
            {
                var g = NewSession();
                int hits = 0;
                g.OnBlockHit += _ => hits++;
                for (int i = 0; i < 400; i++)   // 20초
                {
                    if (tapping) g.Tap();
                    g.Tick(0.05f);
                }
                return hits;
            }

            int idle = Hits(false), boosted = Hits(true);
            Assert.Greater(idle, 0);
            Assert.Greater(boosted, idle * 1.6f, $"가속 {boosted}회 vs 기본 {idle}회");
        }

        [Test]
        public void Tapping_does_not_inflate_offline_income_rate()
        {
            // 최대 가속(×2)을 유지한 채, cps가 갱신될 때마다(약 1초) 그 사이 기록된 수입과 실제로 번 골드를 비교한다.
            // cps = 이전×0.8 + 기록×0.2 이므로 기록 = (새 cps − 이전×0.8) / 0.2
            var g = NewSession();
            for (int i = 0; i < 100; i++) g.Tap();
            double earned = 0, earnedTotal = 0, recordedTotal = 0;
            g.OnGoldEarned += (_, gold) => earned += gold;
            double prev = g.State.cps;
            for (int i = 0; i < 400; i++)   // 20초
            {
                g.Tap();
                g.Tick(0.05f);
                if (g.State.cps != prev)
                {
                    recordedTotal += (g.State.cps - prev * 0.8) / 0.2;
                    earnedTotal += earned;
                    earned = 0;
                    prev = g.State.cps;
                }
            }
            Assert.Greater(earnedTotal, 0);
            Assert.AreEqual(_cfg.tapMaxBoost, g.SpeedBoost, 1e-6);
            Assert.AreEqual(earnedTotal / _cfg.tapMaxBoost, recordedTotal, earnedTotal * 0.1,
                $"실제 {earnedTotal:0.##} 중 cps에 기록된 것 {recordedTotal:0.##}: 가속분은 오프라인 보상 기준에서 빠져야 한다");
        }
    }
}
