using NUnit.Framework;
using UnityEngine;

namespace DigDeep.Tests
{
    /// <summary>필수 ④ 영구 강화: 환생석으로 사고, 환생해도 유지되며, 다음 회차를 빠르게 한다.</summary>
    public class Stage4Tests
    {
        BalanceConfig _cfg;
        ToolData _pickaxe;

        [SetUp]
        public void SetUp()
        {
            _cfg = ScriptableObject.CreateInstance<BalanceConfig>();
            _pickaxe = ScriptableObject.CreateInstance<ToolData>();
            _pickaxe.bossMultiplier = 1.5f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_cfg);
            Object.DestroyImmediate(_pickaxe);
        }

        GameSession NewSession(PlayerState s, int seed = 1)
            => new GameSession(_cfg, s, new[] { _pickaxe }, new System.Random(seed));

        [Test]
        public void Cost_grows_2_4_6_and_spends_stones()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.rebirthStones = 12;
            Assert.AreEqual(2, PermanentUpgradeSystem.Cost(_cfg, s, StatKind.Power));
            Assert.IsTrue(PermanentUpgradeSystem.TryBuy(_cfg, s, StatKind.Power));
            Assert.AreEqual(4, PermanentUpgradeSystem.Cost(_cfg, s, StatKind.Power));
            Assert.IsTrue(PermanentUpgradeSystem.TryBuy(_cfg, s, StatKind.Power));
            Assert.AreEqual(6, PermanentUpgradeSystem.Cost(_cfg, s, StatKind.Power));
            Assert.IsTrue(PermanentUpgradeSystem.TryBuy(_cfg, s, StatKind.Power));
            Assert.AreEqual(0, s.rebirthStones);
            Assert.AreEqual(3, s.perm.pow);
            Assert.IsFalse(PermanentUpgradeSystem.TryBuy(_cfg, s, StatKind.Speed), "환생석이 없으면 못 산다");
            Assert.AreEqual(0, s.perm.spd);
        }

        [Test]
        public void Each_stat_costs_independently()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.perm.pow = 5;
            Assert.AreEqual(12, PermanentUpgradeSystem.Cost(_cfg, s, StatKind.Power));
            Assert.AreEqual(2, PermanentUpgradeSystem.Cost(_cfg, s, StatKind.Money));
        }

        [TestCase(StatKind.Power, 2, 1.6, 60)]   // 파워 × (1 + 0.3×lv)
        [TestCase(StatKind.Speed, 3, 1.3, 30)]   // 속도 × (1 + 0.1×lv)
        [TestCase(StatKind.Money, 1, 1.3, 30)]   // 수익 × (1 + 0.3×lv)
        public void Permanent_bonus_multiplies_base_upgrade(StatKind k, int level, double mult, int percent)
        {
            var s = PlayerState.CreateNew(_cfg);
            for (int i = 0; i < level; i++) s.perm.Add(k);
            Assert.AreEqual(mult, Formulas.Multiplier(_cfg, s, k), 1e-9);
            Assert.AreEqual(percent, PermanentUpgradeSystem.BonusPercent(_cfg, s, k));

            s.lv.Add(k);   // 기본 강화와 곱해진다
            double baseOnly = k == StatKind.Power ? 1.14 : k == StatKind.Speed ? 1.05 : 1.08;
            Assert.AreEqual(baseOnly * mult, Formulas.Multiplier(_cfg, s, k), 1e-9);
        }

        [Test]
        public void Permanent_upgrades_survive_rebirth_and_save()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.depth = s.maxDepth = 60;
            s.rebirthStones = 10;
            PermanentUpgradeSystem.TryBuy(_cfg, s, StatKind.Power);
            PermanentUpgradeSystem.TryBuy(_cfg, s, StatKind.Money);
            var session = NewSession(s);
            session.Rebirth();

            Assert.AreEqual(1, s.perm.pow);
            Assert.AreEqual(1, s.perm.mon);
            Assert.AreEqual(0, s.lv.pow, "기본 강화는 초기화");

            var copy = JsonUtility.FromJson<PlayerState>(JsonUtility.ToJson(s));
            Assert.AreEqual(1, copy.perm.pow);
            Assert.AreEqual(1, copy.perm.mon);
        }

        /// 코어 루프의 마지막 고리: 환생석을 영구 강화에 쓰면 다음 회차가 확실히 빠르다
        [Test]
        public void Next_run_is_faster_after_spending_stones()
        {
            float TimeTo40m(StatLevels perm)
            {
                float total = 0f;
                for (int seed = 1; seed <= 3; seed++)
                {
                    var s = PlayerState.CreateNew(_cfg);
                    s.perm = perm;
                    var session = NewSession(s, seed);
                    session.AutoUpgrade = true;
                    float t = 0f;
                    while (s.depth < 40 && t < 1200f) { session.Tick(1f / 30f); t += 1f / 30f; }
                    total += t;
                }
                return total / 3f;
            }

            float before = TimeTo40m(new StatLevels());
            // 첫 환생(약 40m)에서 받는 환생석 3개 = 파워+ 1(2개) … 실제로는 몇 번 환생 뒤의 상태로 비교
            float after = TimeTo40m(new StatLevels { pow = 2, spd = 1, mon = 2 });
            TestContext.WriteLine($"40m까지: 영구 강화 전 {before:F0}초, 후 {after:F0}초");
            Assert.Less(after, before * 0.85f, "영구 강화 뒤 15% 이상 빨라야 체감된다");
        }
    }
}
