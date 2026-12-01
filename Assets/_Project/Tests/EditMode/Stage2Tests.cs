using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace DigDeep.Tests
{
    /// <summary>필수 ② 공격 확장: 도구 4종 타격 모양, 뽑기, 장착, 합성.</summary>
    public class Stage2Tests
    {
        const double Big = 1e12;

        BalanceConfig _cfg;
        ToolData[] _tools;

        [SetUp]
        public void SetUp()
        {
            _cfg = ScriptableObject.CreateInstance<BalanceConfig>();
            _tools = new[]
            {
                // 실제 에셋과 같은 값 (SceneBuilder 기본값)
                MakeTool(ToolPatternKind.Single, 2.4f, 1f,   1.5f),
                MakeTool(ToolPatternKind.Wide,   1.6f, 0.8f, 1.0f),
                MakeTool(ToolPatternKind.Deep,   2.0f, 0.7f, 1.4f),
                MakeTool(ToolPatternKind.Blast,  0.7f, 1.1f, 2.2f),
            };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_cfg);
            foreach (var t in _tools) Object.DestroyImmediate(t);
        }

        static ToolData MakeTool(ToolPatternKind kind, float rate, float mult, float boss)
        {
            var t = ScriptableObject.CreateInstance<ToolData>();
            t.pattern = kind;
            t.rate = rate;
            t.damageMultiplier = mult;
            t.bossMultiplier = boss;
            return t;
        }

        GameSession NewSession(PlayerState s = null, int seed = 1)
            => new GameSession(_cfg, s ?? PlayerState.CreateNew(_cfg), _tools, new System.Random(seed));

        /// 앞쪽 5행의 모든 블록을 아주 단단하게 만들고, 패턴 한 번에 깎인 칸을 (행, 열)로 돌려준다
        HashSet<(int, int)> HitCells(ToolPatternKind kind, int col, out Dictionary<(int, int), double> damage)
        {
            var session = NewSession();
            for (int d = 0; d < 5; d++)
                foreach (var b in session.Strata.GetRow(d).blocks) { b.hp = Big; b.maxHp = Big; }

            ToolPattern.Get(kind).Strike(session, 0, col, 100);

            var hit = new HashSet<(int, int)>();
            damage = new Dictionary<(int, int), double>();
            for (int d = 0; d < 5; d++)
            for (int c = 0; c < _cfg.cols; c++)
            {
                double lost = Big - session.Strata.GetRow(d).blocks[c].hp;
                if (lost > 0) { hit.Add((d, c)); damage[(d, c)] = lost; }
            }
            return hit;
        }

        // ─────────────────────────── 타격 모양 ───────────────────────────

        [Test]
        public void Pickaxe_hits_one_cell()
            => CollectionAssert.AreEquivalent(new[] { (0, 3) }, HitCells(ToolPatternKind.Single, 3, out _));

        [Test]
        public void Shovel_hits_three_across()
            => CollectionAssert.AreEquivalent(new[] { (0, 2), (0, 3), (0, 4) }, HitCells(ToolPatternKind.Wide, 3, out _));

        [Test]
        public void Shovel_at_edge_stays_in_bounds()
            => CollectionAssert.AreEquivalent(new[] { (0, 0), (0, 1) }, HitCells(ToolPatternKind.Wide, 0, out _));

        [Test]
        public void Drill_pierces_three_down_with_falloff()
        {
            var hit = HitCells(ToolPatternKind.Deep, 3, out var dmg);
            CollectionAssert.AreEquivalent(new[] { (0, 3), (1, 3), (2, 3) }, hit);
            Assert.AreEqual(100, dmg[(0, 3)], 1e-6);
            Assert.AreEqual(75, dmg[(1, 3)], 1e-6);
            Assert.AreEqual(50, dmg[(2, 3)], 1e-6);
        }

        [Test]
        public void Dynamite_hits_three_by_two_and_raises_blast()
        {
            var session = NewSession();
            int blasts = 0;
            session.OnBlast += (d, c) => blasts++;
            ToolPattern.Get(ToolPatternKind.Blast).Strike(session, 0, 3, 1);
            Assert.AreEqual(1, blasts);

            var hit = HitCells(ToolPatternKind.Blast, 3, out _);
            CollectionAssert.AreEquivalent(new[] { (0, 2), (0, 3), (0, 4), (1, 2), (1, 3), (1, 4) }, hit);
        }

        [Test]
        public void Breaking_a_lower_row_with_drill_gives_gold_and_does_not_descend_early()
        {
            var session = NewSession();
            foreach (var b in session.Strata.GetRow(0).blocks) { b.hp = Big; b.maxHp = Big; }
            session.DamageBlock(1, 3, Big);
            Assert.Greater(session.State.cash, 0);
            session.Tick(0.1f);
            Assert.AreEqual(0, session.State.depth, "현재 행이 남아 있으면 내려가지 않는다");
        }

        [Test]
        public void Already_cleared_rows_are_skipped_in_one_tick()
        {
            var session = NewSession();
            for (int d = 0; d < 3; d++)
                for (int c = 0; c < _cfg.cols; c++) session.DamageBlock(d, c, Big);

            session.Tick(0.001f);
            Assert.AreEqual(3, session.State.depth, "빈 줄 세 개를 한 번에 내려간다");
        }

        [Test]
        public void Miner_stands_on_first_remaining_block_below()
        {
            var session = NewSession();
            Miner m = session.Squad.Miners[0];
            m.x = 3.5f;
            Assert.AreEqual(0, session.Squad.GroundRow(0));

            session.DamageBlock(0, 3, Big);   // 발밑과
            session.DamageBlock(1, 3, Big);   // 그 아래까지 뚫림 (다이너마이트·드릴)
            Assert.AreEqual(2, session.Squad.GroundRow(0), "구멍 바닥까지 떨어진다");

            m.x = 3.05f;                      // 왼쪽 칸 경계에 걸침 → 높은 쪽 바닥
            Assert.AreEqual(0, session.Squad.GroundRow(0));
        }

        /// 같은 등급(B) 1개만 장착했을 때 20m까지 걸리는 평균 시간(초)
        float AverageTimeTo20m(int type)
        {
            float total = 0f;
            for (int seed = 1; seed <= 5; seed++)
            {
                var s = PlayerState.CreateNew(_cfg);
                s.equipped[0] = ToolSlot.Of(2, type);
                var session = NewSession(s, seed);
                float t = 0f;
                while (s.depth < 20 && t < 600f) { session.Tick(1f / 60f); t += 1f / 60f; }
                total += t;
            }
            return total / 5f;
        }

        [Test]
        public void Area_tools_dig_normal_rows_faster_than_pickaxe()
        {
            float pickaxe = AverageTimeTo20m(0);
            Assert.Less(AverageTimeTo20m(1), pickaxe, "삽은 흙에서 곡괭이보다 빨라야 한다");
            Assert.Less(AverageTimeTo20m(2), pickaxe, "드릴은 곡괭이보다 빨라야 한다");
            Assert.Less(AverageTimeTo20m(3), pickaxe, "다이너마이트는 곡괭이보다 빨라야 한다");
        }

        /// 암반에서는 패턴 대신 배율로 친다: 초당 피해 = 횟수 × 피해 배율 × 암반 배율
        static float BedrockDps(ToolData t) => t.rate * t.damageMultiplier * t.bossMultiplier;

        [Test]
        public void Pickaxe_is_strongest_and_shovel_weakest_on_bedrock()
        {
            float pickaxe = BedrockDps(_tools[0]), shovel = BedrockDps(_tools[1]);
            for (int i = 1; i < 4; i++)
                Assert.Greater(pickaxe, BedrockDps(_tools[i]) * 1.5f, "곡괭이는 암반에서 다른 도구보다 확실히 강해야 한다");
            for (int i = 2; i < 4; i++)
                Assert.Less(shovel, BedrockDps(_tools[i]), "삽은 암반에서 가장 약해야 한다");
        }

        // ─────────────────────────── 뽑기 ───────────────────────────

        [Test]
        public void Pull_one_costs_20_gems_and_fills_first_empty_slot()
        {
            var session = NewSession();
            Assert.AreEqual(1, session.PullTools(1));
            Assert.AreEqual(80, session.State.gems);
            Assert.IsFalse(session.State.inventory[0].IsEmpty);
            Assert.IsTrue(session.State.inventory[1].IsEmpty);
        }

        [Test]
        public void Pull_five_costs_100_and_needs_full_price()
        {
            var session = NewSession();
            Assert.AreEqual(5, session.PullTools(5));
            Assert.AreEqual(0, session.State.gems);
            Assert.AreEqual(0, session.PullTools(1), "보석이 없으면 뽑을 수 없다");

            var poor = PlayerState.CreateNew(_cfg);
            poor.gems = 99;
            Assert.AreEqual(0, NewSession(poor).PullTools(5));
            Assert.AreEqual(99, poor.gems);
        }

        [Test]
        public void Pull_when_bag_almost_full_charges_only_for_what_fits()
        {
            var s = PlayerState.CreateNew(_cfg);
            for (int i = 0; i < 13; i++) s.inventory[i] = ToolSlot.Of(0, 0);
            var session = NewSession(s);
            Assert.AreEqual(2, session.PullTools(5));
            Assert.AreEqual(100 - 40, s.gems);
            Assert.AreEqual(0, session.PullTools(1), "가방이 가득 찼다");
            Assert.AreEqual(60, s.gems);
        }

        [TestCase(0.00, 0)]
        [TestCase(0.59, 0)]
        [TestCase(0.61, 1)]
        [TestCase(0.89, 1)]
        [TestCase(0.91, 2)]
        [TestCase(0.985, 2)]    // 누적: D 0.6 / C 0.9 / B 0.99 / A 1.0
        [TestCase(0.995, 3)]
        public void Grade_roll_follows_table(double roll, int grade)
            => Assert.AreEqual(grade, ToolInventory.RollGrade(_cfg, roll));

        [Test]
        public void Pulled_types_cover_all_four_tools()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.gems = 100000;
            var session = NewSession(s, seed: 42);
            var seen = new HashSet<int>();
            for (int k = 0; k < 40; k++)
            {
                for (int i = 0; i < s.inventory.Length; i++) s.inventory[i] = ToolSlot.Empty();
                session.PullTools(5);
                foreach (var t in s.inventory) if (!t.IsEmpty) seen.Add(t.typeIndex);
            }
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3 }, seen);
        }

        // ─────────────────────────── 장착 ───────────────────────────

        [Test]
        public void Equip_swaps_with_inventory_slot()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.inventory[4] = ToolSlot.Of(2, 3);
            Assert.IsTrue(ToolInventory.Equip(s, 4, 0));
            Assert.AreEqual(2, s.equipped[0].grade);
            Assert.AreEqual(3, s.equipped[0].typeIndex);
            Assert.AreEqual(0, s.inventory[4].grade, "원래 곡괭이는 그 칸으로 돌아온다");
            Assert.AreEqual(0, s.inventory[4].typeIndex);
        }

        [Test]
        public void Equip_into_empty_slot_adds_a_miner()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.inventory[0] = ToolSlot.Of(1, 1);
            Assert.IsTrue(ToolInventory.Equip(s, 0, 2));
            Assert.AreEqual(2, ToolInventory.EquippedCount(s));
            Assert.IsTrue(s.inventory[0].IsEmpty);
        }

        [Test]
        public void Cannot_unequip_the_last_tool()
        {
            var s = PlayerState.CreateNew(_cfg);
            Assert.IsFalse(ToolInventory.Unequip(s, 0));
            Assert.AreEqual(1, ToolInventory.EquippedCount(s));
        }

        [Test]
        public void Unequip_moves_tool_to_first_empty_slot()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.equipped[1] = ToolSlot.Of(3, 2);
            s.inventory[0] = ToolSlot.Of(0, 0);
            Assert.IsTrue(ToolInventory.Unequip(s, 1));
            Assert.IsTrue(s.equipped[1].IsEmpty);
            Assert.AreEqual(3, s.inventory[1].grade);
        }

        [Test]
        public void New_miner_starts_mining_after_equip()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.equipped[1] = ToolSlot.Of(0, 0);
            var session = NewSession(s);
            for (int i = 0; i < 60; i++) session.Tick(1f / 60f);
            Assert.GreaterOrEqual(session.Squad.Miners[1].targetCol, 0);
            Assert.AreNotEqual(session.Squad.Miners[0].targetCol, session.Squad.Miners[1].targetCol, "광부들은 다른 칸을 노린다");
        }

        // ─────────────────────────── 합성 ───────────────────────────

        [Test]
        public void Merge_same_grade_makes_next_grade_with_first_tools_type()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.inventory[0] = ToolSlot.Of(1, 3);   // A: C등급 다이너마이트
            s.inventory[5] = ToolSlot.Of(1, 0);   // B: C등급 곡괭이
            Assert.AreEqual(2, ToolInventory.Merge(s, 0, 5));
            Assert.IsTrue(s.inventory[0].IsEmpty);
            Assert.AreEqual(2, s.inventory[5].grade);
            Assert.AreEqual(3, s.inventory[5].typeIndex, "종류는 먼저 고른 도구를 따른다");
        }

        [Test]
        public void Cannot_merge_different_grades_or_with_itself()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.inventory[0] = ToolSlot.Of(1, 0);
            s.inventory[1] = ToolSlot.Of(2, 0);
            Assert.IsFalse(ToolInventory.CanMerge(s, 0, 1));
            Assert.IsFalse(ToolInventory.CanMerge(s, 0, 0));
            Assert.IsFalse(ToolInventory.CanMerge(s, 0, 2), "빈 칸과는 합성할 수 없다");
            Assert.AreEqual(-1, ToolInventory.Merge(s, 0, 1));
            Assert.AreEqual(1, s.inventory[0].grade);
        }

        [Test]
        public void Top_grade_X_cannot_merge()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.inventory[0] = ToolSlot.Of(Grades.Max, 0);
            s.inventory[1] = ToolSlot.Of(Grades.Max, 1);
            Assert.AreEqual("X", Grades.Name(Grades.Max));
            Assert.IsFalse(ToolInventory.CanMerge(s, 0, 1));
        }

        [Test]
        public void Higher_grade_hits_harder()
        {
            var s = PlayerState.CreateNew(_cfg);
            double d = Formulas.ToolDamage(_cfg, s, ToolSlot.Of(0, 0), _tools[0]);
            double c = Formulas.ToolDamage(_cfg, s, ToolSlot.Of(1, 0), _tools[0]);
            Assert.AreEqual(4, d, 1e-9);
            Assert.AreEqual(9.6, c, 1e-9);
        }
    }
}
