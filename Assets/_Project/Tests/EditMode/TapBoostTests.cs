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
    }
}
