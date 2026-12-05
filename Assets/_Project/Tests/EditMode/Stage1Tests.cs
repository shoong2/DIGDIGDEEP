using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace DigDeep.Tests
{
    /// <summary>필수 ① 기본 공격 + 방치 재화 업그레이드의 규칙 검증.</summary>
    public class Stage1Tests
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
            UnityEngine.Object.DestroyImmediate(_cfg);
            UnityEngine.Object.DestroyImmediate(_pickaxe);
            if (_dir != null && Directory.Exists(_dir)) Directory.Delete(_dir, true);
            _dir = null;
        }

        GameSession NewSession(PlayerState state = null, int seed = 1)
            => new GameSession(_cfg, state ?? PlayerState.CreateNew(_cfg), new[] { _pickaxe }, new System.Random(seed));

        // ─────────────────────────── 숫자 표기 ───────────────────────────

        [TestCase(0, "0")]
        [TestCase(999.9, "999")]
        [TestCase(1000, "1.00a")]
        [TestCase(1239, "1.23a")]
        [TestCase(12399, "12.3a")]
        [TestCase(999999, "999a")]
        [TestCase(1e6, "1.00b")]
        [TestCase(1e78, "1.00z")]
        [TestCase(1e81, "1.00aa")]
        [TestCase(1e84, "1.00ab")]
        public void NumberFormat_matches_prototype(double value, string expected)
            => Assert.AreEqual(expected, NumberFormat.Short(value));

        // ─────────────────────────── 지층 ───────────────────────────

        [Test]
        public void Layers_go_in_order_then_stay_on_the_last()
        {
            int n = _cfg.layers.Length, step = _cfg.layerInterval;
            Assert.AreEqual(0, _cfg.LayerIndexAt(0));
            Assert.AreEqual(1, _cfg.LayerIndexAt(step));
            Assert.AreEqual(n - 1, _cfg.LayerIndexAt(step * (n - 1)));
            Assert.AreEqual(n - 1, _cfg.LayerIndexAt(step * n), "마지막 지층 아래에서 처음 지층으로 돌아가면 안 된다");
            Assert.AreEqual(n - 1, _cfg.LayerIndexAt(step * n * 10));
            Assert.IsTrue(_cfg.IsLayerStart(step * (n - 1)));
            Assert.IsFalse(_cfg.IsLayerStart(step * n), "마지막 지층 아래에서는 '진입' 배너가 다시 뜨지 않는다");
        }

        // ─────────────────────────── 시작 상태 ───────────────────────────

        [Test]
        public void New_game_starts_with_one_D_pickaxe_and_100_gems()
        {
            var s = PlayerState.CreateNew(_cfg);
            Assert.AreEqual(0, s.equipped[0].grade);
            Assert.AreEqual(0, s.equipped[0].typeIndex);
            Assert.IsTrue(s.equipped[1].IsEmpty && s.equipped[2].IsEmpty);
            Assert.AreEqual(100, s.gems);
            Assert.AreEqual(0, s.cash);
        }

        // ─────────────────────────── 강화 ───────────────────────────

        [Test]
        public void Buying_power_spends_cost_and_raises_level()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.cash = 100;
            Assert.IsTrue(UpgradeSystem.TryBuy(_cfg, s, StatKind.Power));
            Assert.AreEqual(92, s.cash, 1e-9);                       // 비용 8 × 1.17^0
            Assert.AreEqual(1, s.lv.pow);
            Assert.AreEqual(1.14, Formulas.PowerMultiplier(_cfg, s), 1e-9);
        }

        [Test]
        public void Cannot_buy_without_enough_gold()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.cash = 7.99;
            Assert.IsFalse(UpgradeSystem.TryBuy(_cfg, s, StatKind.Power));
            Assert.AreEqual(0, s.lv.pow);
            Assert.AreEqual(7.99, s.cash, 1e-9);
        }

        [Test]
        public void Speed_stops_at_level_50()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.lv.spd = 50;
            s.cash = 1e30;
            Assert.IsTrue(UpgradeSystem.IsMaxed(_cfg, s, StatKind.Speed));
            Assert.IsFalse(UpgradeSystem.TryBuy(_cfg, s, StatKind.Speed));
            Assert.AreEqual(3.5, Formulas.SpeedMultiplier(_cfg, s), 1e-9);
        }

        [Test]
        public void Money_upgrade_is_linear()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.lv.mon = 10;
            Assert.AreEqual(1.8, Formulas.MoneyMultiplier(_cfg, s), 1e-9);
            s.lv.mon = 20;
            Assert.AreEqual(2.6, Formulas.MoneyMultiplier(_cfg, s), 1e-9);
        }

        [Test]
        public void Auto_upgrade_buys_the_cheapest()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.cash = 13;   // 파워 8, 속도 12, 수익 15
            Assert.IsTrue(UpgradeSystem.TryBuyCheapest(_cfg, s));
            Assert.AreEqual(1, s.lv.pow);
            Assert.AreEqual(0, s.lv.spd);
        }

        // ─────────────────────────── 채굴과 하강 ───────────────────────────

        [Test]
        public void Squad_mines_row_descends_and_earns_gold()
        {
            var session = NewSession();
            int descended = 0;
            session.OnDepthChanged += _ => descended++;

            for (int i = 0; i < 60 * 60 && session.State.depth < 3; i++) session.Tick(1f / 60f);

            Assert.GreaterOrEqual(session.State.depth, 3, "1분 안에 3m는 내려가야 한다");
            Assert.AreEqual(session.State.depth, descended);
            Assert.AreEqual(session.State.depth, session.State.maxDepth);
            Assert.Greater(session.State.cash, 0);
            Assert.IsFalse(session.State.savedRows.Exists(r => r.depth < session.State.depth), "지나간 행은 세이브에서 지워진다");
        }

        [Test]
        public void Power_upgrade_makes_descent_faster()
        {
            float TimeTo(int depth, int powerLevel)
            {
                var s = PlayerState.CreateNew(_cfg);
                s.lv.pow = powerLevel;
                var session = NewSession(s, seed: 7);
                float t = 0f;
                while (s.depth < depth && t < 600f) { session.Tick(1f / 60f); t += 1f / 60f; }
                return t;
            }

            Assert.Less(TimeTo(10, 10), TimeTo(10, 0));
        }

        [Test]
        public void Destroying_gem_ore_gives_one_gem_and_gold_once()
        {
            var session = NewSession();
            RowData row = session.Strata.GetRow(0);
            row.blocks[0].oreIndex = 4;   // 보석
            int gems = session.State.gems;

            session.DamageBlock(0, 0, 1e9);
            double cashAfterFirst = session.State.cash;
            session.DamageBlock(0, 0, 1e9);   // 이미 깨진 칸

            Assert.AreEqual(gems + 1, session.State.gems);
            Assert.AreEqual(cashAfterFirst, session.State.cash);
            Assert.Greater(cashAfterFirst, 0);
        }

        [Test]
        public void Ore_roll_follows_cumulative_chances()
        {
            var strata = NewSession().Strata;
            Assert.AreEqual(1, strata.RollOre(0.0));      // 석탄 0 ~ 0.14
            Assert.AreEqual(2, strata.RollOre(0.15));     // 철 ~ 0.20
            Assert.AreEqual(3, strata.RollOre(0.21));     // 금 ~ 0.22
            Assert.AreEqual(4, strata.RollOre(0.225));    // 보석 ~ 0.232
            Assert.AreEqual(0, strata.RollOre(0.5));      // 흙
        }

        // ─────────────────────────── 오프라인 보상 ───────────────────────────

        [Test]
        public void Offline_reward_pays_half_of_cps_and_only_once()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.cps = 10;
            s.lastSaveUnixMs = 1_000_000;

            var r = OfflineReward.Claim(_cfg, s, 1_000_000 + 100_000);   // 100초
            Assert.IsTrue(r.Paid);
            Assert.AreEqual(500, r.gold, 1e-9);
            Assert.AreEqual(500, s.cash, 1e-9);

            var again = OfflineReward.Claim(_cfg, s, 1_000_000 + 100_500);
            Assert.IsFalse(again.Paid, "같은 부재 시간을 두 번 주면 안 된다");
            Assert.AreEqual(500, s.cash, 1e-9);
        }

        [Test]
        public void Offline_reward_is_capped_at_two_hours()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.cps = 1;
            s.lastSaveUnixMs = 1;
            var r = OfflineReward.Claim(_cfg, s, 1 + 10L * 3600 * 1000);
            Assert.AreEqual(7200, r.awaySeconds, 1e-9);
            Assert.AreEqual(3600, r.gold, 1e-9);
        }

        [TestCase(30_000L, 10.0)]   // 30초는 '초과'가 아니다
        [TestCase(600_000L, 0.0)]   // 수입이 없었다
        public void Offline_reward_not_paid(long awayMs, double cps)
        {
            var s = PlayerState.CreateNew(_cfg);
            s.cps = cps;
            s.lastSaveUnixMs = 5_000;
            Assert.IsFalse(OfflineReward.Claim(_cfg, s, 5_000 + awayMs).Paid);
            Assert.AreEqual(0, s.cash);
        }

        [TestCase(52.9, "52초")]
        [TestCase(720, "12분")]
        [TestCase(3600, "1시간")]
        [TestCase(4800, "1시간 20분")]
        public void Offline_duration_text(double seconds, string expected)
            => Assert.AreEqual(expected, OfflinePopupView.Duration(seconds));

        [Test]
        public void First_launch_pays_nothing()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.cps = 100;
            Assert.IsFalse(OfflineReward.Claim(_cfg, s, 999_999_999).Paid);
            Assert.AreEqual(999_999_999, s.lastSaveUnixMs);
        }

        // ─────────────────────────── 저장 ───────────────────────────

        string _dir;

        string TempSave()
        {
            _dir = Path.Combine(Path.GetTempPath(), "digdeep_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            return Path.Combine(_dir, "save.json");
        }

        [Test]
        public void Save_roundtrip_keeps_empty_slots_empty_and_block_state()
        {
            var session = NewSession();
            session.State.cash = 1234.5;
            session.State.lv.spd = 7;
            session.DamageBlock(0, 3, 2.5);
            double hp = session.Strata.GetRow(0).blocks[3].hp;
            int ore = session.Strata.GetRow(0).blocks[3].oreIndex;

            var save = new SaveSystem(TempSave());
            Assert.IsTrue(save.Save(session.State));
            PlayerState loaded = save.Load();
            loaded.Repair(_cfg, 1);

            Assert.AreEqual(1234.5, loaded.cash, 1e-9);
            Assert.AreEqual(7, loaded.lv.spd);
            Assert.IsTrue(loaded.equipped[1].IsEmpty, "빈 장착 칸이 도구로 되살아나면 안 된다");
            Assert.IsTrue(loaded.inventory[0].IsEmpty);

            var reloaded = new GameSession(_cfg, loaded, new[] { _pickaxe }, new System.Random(999));
            Assert.AreEqual(hp, reloaded.Strata.GetRow(0).blocks[3].hp, 1e-9, "체력이 회복되면 안 된다");
            Assert.AreEqual(ore, reloaded.Strata.GetRow(0).blocks[3].oreIndex, "광석을 다시 뽑으면 안 된다");
        }

        [Test]
        public void Corrupted_save_falls_back_to_backup()
        {
            string path = TempSave();
            var save = new SaveSystem(path);
            var s = PlayerState.CreateNew(_cfg);
            s.cash = 1;
            save.Save(s);
            s.cash = 2;
            save.Save(s);                       // 이 시점에 .bak = cash 1

            File.WriteAllText(path, "{ broken");
            Assert.AreEqual(1, save.Load().cash, 1e-9);
        }

        [Test]
        public void Repair_restores_pickaxe_and_drops_bad_rows()
        {
            var s = PlayerState.CreateNew(_cfg);
            s.equipped[0] = ToolSlot.Empty();
            s.depth = 5;
            s.savedRows.Add(new RowData { depth = 4, blocks = new BlockData[7] });   // 지나간 행
            s.savedRows.Add(new RowData { depth = 6, blocks = new BlockData[3] });   // 열 수가 다름
            s.cash = double.NaN;

            s.Repair(_cfg, 1);

            Assert.AreEqual(0, s.equipped[0].grade);
            Assert.AreEqual(0, s.savedRows.Count);
            Assert.AreEqual(0, s.cash);
        }
    }
}
