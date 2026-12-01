using NUnit.Framework;
using UnityEngine;

namespace DigDeep.Tests
{
    /// <summary>필수 ③ 환생과 그 조건이 되는 암반.</summary>
    public class Stage3Tests
    {
        const double Big = 1e15;

        BalanceConfig _cfg;
        ToolData[] _tools;

        [SetUp]
        public void SetUp()
        {
            _cfg = ScriptableObject.CreateInstance<BalanceConfig>();
            _tools = new[]
            {
                Tool(ToolPatternKind.Single, 2.4f, 1f, 1.5f),
                Tool(ToolPatternKind.Wide, 1.6f, 0.8f, 1.0f),
                Tool(ToolPatternKind.Deep, 2.0f, 0.7f, 1.4f),
                Tool(ToolPatternKind.Blast, 0.7f, 1.1f, 2.2f),
            };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_cfg);
            foreach (var t in _tools) Object.DestroyImmediate(t);
        }

        static ToolData Tool(ToolPatternKind kind, float rate, float mult, float boss)
        {
            var t = ScriptableObject.CreateInstance<ToolData>();
            t.pattern = kind; t.rate = rate; t.damageMultiplier = mult; t.bossMultiplier = boss;
            return t;
        }

        GameSession NewSession(PlayerState s = null, int seed = 1)
            => new GameSession(_cfg, s ?? PlayerState.CreateNew(_cfg), _tools, new System.Random(seed));

        /// depth 행 바로 위까지 내려와 있는 상태를 만든다
        GameSession SessionAt(int depth)
        {
            var s = PlayerState.CreateNew(_cfg);
            s.depth = depth;
            s.maxDepth = depth;
            return NewSession(s);
        }

        // ─────────────────────────── 암반 ───────────────────────────

        [Test]
        public void Bedrock_appears_every_25m_as_one_shared_block()
        {
            Assert.IsFalse(_cfg.IsBedrockRow(0));
            Assert.IsTrue(_cfg.IsBedrockRow(25));
            Assert.IsTrue(_cfg.IsBedrockRow(50));
            Assert.IsFalse(_cfg.IsBedrockRow(26));

            var session = SessionAt(25);
            RowData row = session.Strata.GetRow(25);
            Assert.IsTrue(row.bedrock);
            Assert.AreEqual(Formulas.BlockHp(_cfg, 25) * 7 * 3, row.blocks[0].maxHp, 1e-6);

            session.DamageBlock(25, 0, 10);
            session.DamageBlock(25, 6, 10);
            Assert.AreEqual(row.blocks[0].maxHp - 20, row.blocks[0].hp, 1e-6, "어느 칸을 쳐도 같은 체력이 깎인다");
        }

        [Test]
        public void Breaking_bedrock_gives_10_gems_and_20x_gold()
        {
            var session = SessionAt(25);
            int brokenAt = -1;
            session.OnBedrockBroken += (d, g) => brokenAt = d;
            int gems = session.State.gems;

            session.DamageBlock(25, 3, Big);

            Assert.AreEqual(gems + 10, session.State.gems);
            Assert.AreEqual(Formulas.BlockGold(_cfg, 25) * 20, session.State.cash, 1e-6);
            Assert.AreEqual(25, brokenAt);
            Assert.IsFalse(session.Strata.GetRow(25).Alive);
        }

        [Test]
        public void Drill_and_dynamite_do_not_pierce_into_bedrock()
        {
            var session = SessionAt(24);
            double rock = session.Strata.GetRow(25).blocks[0].hp;

            ToolPattern.Get(ToolPatternKind.Deep).Strike(session, 24, 3, 100);
            ToolPattern.Get(ToolPatternKind.Blast).Strike(session, 24, 3, 100);
            Assert.AreEqual(rock, session.Strata.GetRow(25).blocks[0].hp, "암반은 위에서 뚫리지 않는다");

            var s2 = SessionAt(23);
            ToolPattern.Get(ToolPatternKind.Deep).Strike(s2, 23, 3, 100);
            Assert.Less(s2.Strata.GetRow(24).blocks[3].hp, s2.Strata.GetRow(24).blocks[3].maxHp, "암반 바로 위 행까지는 뚫린다");
            Assert.AreEqual(s2.Strata.GetRow(25).blocks[0].maxHp, s2.Strata.GetRow(25).blocks[0].hp);
        }

        [Test]
        public void Miners_hit_bedrock_with_tool_bedrock_multiplier()
        {
            var session = SessionAt(25);
            session.State.equipped[0] = ToolSlot.Of(0, 0);   // D 곡괭이: 4 × 1.5 = 6
            RowData row = session.Strata.GetRow(25);
            double before = row.blocks[0].hp;
            session.Squad.Miners[0].x = 3.5f - 1.6f;          // 이미 제자리
            session.Tick(0.001f);
            Assert.AreEqual(6, before - row.blocks[0].hp, 1e-9);
        }

        [Test]
        public void Miners_spread_around_center_at_bedrock()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.depth = s.maxDepth = 25;
            s.equipped[1] = ToolSlot.Of(0, 0);
            s.equipped[2] = ToolSlot.Of(0, 0);
            var session = NewSession(s);
            for (int i = 0; i < 120; i++) session.Tick(1f / 60f);
            Assert.AreEqual(1.9f, session.Squad.Miners[0].x, 0.01f);
            Assert.AreEqual(3.5f, session.Squad.Miners[1].x, 0.01f);
            Assert.AreEqual(5.1f, session.Squad.Miners[2].x, 0.01f);
        }

        [Test]
        public void Bedrock_row_from_old_save_is_regenerated()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.depth = 24;
            var plain = new RowData { depth = 25, blocks = new BlockData[7] };
            for (int c = 0; c < 7; c++) plain.blocks[c] = new BlockData { hp = 1, maxHp = 1 };
            s.savedRows.Add(plain);
            s.Repair(_cfg, 4);
            Assert.AreEqual(0, s.savedRows.Count, "암반 자리에 저장된 일반 행은 버린다");
        }

        // ─────────────────────────── 환생 ───────────────────────────

        [TestCase(0, 0)]
        [TestCase(25, 0)]    // 암반 앞에 도착만 한 상태
        [TestCase(26, 1)]    // 첫 암반 돌파
        [TestCase(40, 3)]
        [TestCase(100, 17)]
        public void Rebirth_stones_by_max_depth(int maxDepth, int stones)
            => Assert.AreEqual(stones, Formulas.RebirthStones(_cfg, maxDepth));

        [Test]
        public void Cannot_rebirth_before_breaking_first_bedrock()
        {
            var session = SessionAt(25);
            Assert.IsFalse(session.CanRebirth);
            Assert.AreEqual(0, session.Rebirth());
            Assert.AreEqual(25, session.State.depth, "조건 미달이면 아무것도 바뀌지 않는다");
        }

        [Test]
        public void Rebirth_resets_run_and_keeps_meta()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.depth = 41; s.maxDepth = 41;
            s.cash = 12345; s.cps = 99;
            s.lv.pow = 10; s.lv.spd = 5; s.lv.mon = 7;
            s.gems = 77; s.rebirthStones = 2;
            s.perm.pow = 3;
            s.equipped[1] = ToolSlot.Of(4, 2);
            s.inventory[3] = ToolSlot.Of(5, 3);
            var session = NewSession(s);
            session.Strata.GetRow(41);
            int got = -1;
            session.OnRebirth += g => got = g;

            int gain = session.Rebirth();

            Assert.AreEqual(3, gain);
            Assert.AreEqual(3, got);
            // 초기화
            Assert.AreEqual(0, s.depth);
            Assert.AreEqual(0, s.maxDepth);
            Assert.AreEqual(0, s.cash);
            Assert.AreEqual(0, s.cps, "cps가 남으면 환생 직후 이전 회차 기준 오프라인 보상이 나간다");
            Assert.AreEqual(0, s.lv.pow + s.lv.spd + s.lv.mon);
            Assert.AreEqual(0, s.savedRows.Count);
            // 유지
            Assert.AreEqual(5, s.rebirthStones);
            Assert.AreEqual(77, s.gems);
            Assert.AreEqual(3, s.perm.pow);
            Assert.AreEqual(4, s.equipped[1].grade);
            Assert.AreEqual(5, s.inventory[3].grade);
        }

        [Test]
        public void No_offline_reward_right_after_rebirth()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.maxDepth = s.depth = 60;
            s.cps = 1000;
            var session = NewSession(s);
            session.Rebirth();
            s.lastSaveUnixMs = 1_000;
            Assert.IsFalse(OfflineReward.Claim(_cfg, s, 1_000 + 3_600_000).Paid);
        }

        [Test]
        public void After_rebirth_mining_restarts_from_surface()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.maxDepth = s.depth = 30;
            var session = NewSession(s);
            session.Rebirth();
            for (int i = 0; i < 60 * 30 && s.depth < 1; i++) session.Tick(1f / 60f);
            Assert.GreaterOrEqual(s.depth, 1, "지상부터 다시 파 내려간다");
            Assert.IsTrue(s.savedRows.TrueForAll(r => r.depth < 25), "이전 회차의 깊은 행이 남아 있으면 안 된다");
            Assert.AreEqual(s.depth, s.maxDepth, "최고 깊이도 새로 센다");
        }

        /// 합의한 목표: 강화를 꾸준히 사면 곡괭이 하나로도 첫 환생까지 2~3분
        [Test]
        public void First_rebirth_reachable_in_about_three_minutes_with_upgrades()
        {
            float total = 0;
            for (int seed = 1; seed <= 3; seed++)
            {
                var s = PlayerState.CreateNew(_cfg);
                var session = NewSession(s, seed);
                session.AutoUpgrade = true;
                float t = 0f;
                while (!session.CanRebirth && t < 900f) { session.Tick(1f / 30f); t += 1f / 30f; }
                Assert.IsTrue(session.CanRebirth, "15분 안에 첫 환생 조건에 닿아야 한다");
                total += t;
            }
            float avg = total / 3f;
            TestContext.WriteLine($"첫 환생까지 평균 {avg:F0}초");
            Assert.Less(avg, 200f);
        }
    }
}
