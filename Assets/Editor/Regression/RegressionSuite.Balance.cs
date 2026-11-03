using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace DropletFarm.EditorTools
{
    /// <summary>
    /// 回归测试用例集合（第三部分）<br/>
    /// - F 组：数值/规则回归（改过的地方各留一个哨兵，防止以后回退）
    /// - G 组：长时间真实节奏
    /// </summary>
    internal static partial class RegressionSuite
    {
        // ==================================================================
        // F1 月见花 · 保留永久加成
        // ==================================================================

        private static void MoonbloomKeepsBonuses(Verifier v)
        {
            var mp = RegressionHarness.MP;
            if (mp == null) { v.Check(false, "MainPlaying 为空"); return; }

            // ---- 1) 纯月见花：奇数天 1 / 偶数天 5 ----
            RegressionHarness.ResetArena();
            mp.dayCount = 1;
            Plant moon = RegressionHarness.Spawn(PlantType.Moonbloom, 0, 0);
            v.Eq(moon.coin, 1, "纯月见花 第1天");

            mp.dayCount = 2;
            mp.OneDayStart();
            v.Eq(moon.coin, 5, "纯月见花 第2天");

            mp.dayCount = 3;
            mp.OneDayStart();
            v.Eq(moon.coin, 1, "纯月见花 第3天");

            // ---- 2) 开心小花给它的 +1 必须跨天保留 ----
            RegressionHarness.ResetArena();
            mp.AddRelic(new HappyFlowerRelic());
            mp.dayCount = 1;
            moon = RegressionHarness.Spawn(PlantType.Moonbloom, 0, 0);
            mp.OneDayStart();
            moon.WaterOnce(false);
            v.Eq(moon.coin, 2, "开心小花 第1天成长后（1+1）");

            mp.dayCount = 2;
            mp.OneDayStart();
            v.Eq(moon.coin, 6, "开心小花 第2天（5+1，加成要保留）");

            mp.dayCount = 3;
            mp.OneDayStart();
            v.Eq(moon.coin, 2, "开心小花 第3天（1+1）");

            // ---- 3) 连续 6 天：base + 天数 ----
            RegressionHarness.ResetArena();
            mp.AddRelic(new HappyFlowerRelic());
            moon = RegressionHarness.Spawn(PlantType.Moonbloom, 0, 0);
            var daily = new StringBuilder();
            bool dailyOk = true;

            for (int day = 1; day <= 6; day++)
            {
                mp.dayCount = day;
                mp.OneDayStart();
                moon.WaterOnce(false);

                int baseCoin = (day % 2 == 0) ? 5 : 1;
                int expected = baseCoin + day;
                if (moon.coin != expected)
                {
                    dailyOk = false;
                    daily.Append($"D{day} 期望{expected} 实际{moon.coin}; ");
                }
            }
            v.Check(dailyOk, $"连续6天加成累积: {daily}");

            // ---- 4) 盼金莲翻倍也要保留 ----
            RegressionHarness.ResetArena();
            mp.dayCount = 1;
            Plant other = RegressionHarness.Spawn(PlantType.TallGrass, 3, 3);
            Plant lotus = RegressionHarness.Spawn(PlantType.GoldenLotus, 0, 0, 1);
            lotus.water = 1;
            lotus.Maturing();
            int grassCoinAfterDouble = other.coin;
            v.Check(grassCoinAfterDouble == 6, $"盼金莲翻倍: 高草丛 3 → {grassCoinAfterDouble}（应为 6）");

            RegressionHarness.ResetArena();
            v.Note("奇数/偶数天切换、跨天保留、连续 6 天累积");
        }

        // ==================================================================
        // F2 开心小花 · 每株每天一次
        // ==================================================================

        private static void HappyFlowerOncePerPlantPerDay(Verifier v)
        {
            var mp = RegressionHarness.MP;
            if (mp == null) { v.Check(false, "MainPlaying 为空"); return; }

            // ---- 1) 三株花同时成长：全部 +1（而不是只有第一株） ----
            RegressionHarness.ResetArena();
            mp.AddRelic(new HappyFlowerRelic());

            Plant f1 = RegressionHarness.Spawn(PlantType.TrumpetFlower, 0, 0);
            Plant f2 = RegressionHarness.Spawn(PlantType.Lotus, 1, 0);
            Plant f3 = RegressionHarness.Spawn(PlantType.Epiphyllum, 2, 0);
            Plant grass = RegressionHarness.Spawn(PlantType.TallGrass, 3, 0);

            int c1 = f1.coin, c2 = f2.coin, c3 = f3.coin, cg = grass.coin;

            mp.OneDayStart();
            f1.WaterOnce(false);
            f2.WaterOnce(false);
            f3.WaterOnce(false);
            grass.WaterOnce(false);

            v.Eq(f1.coin, c1 + 1, "花1 首次成长");
            v.Eq(f2.coin, c2 + 1, "花2 首次成长");
            v.Eq(f3.coin, c3 + 1, "花3 首次成长");
            v.Eq(grass.coin, cg, "非花不该加");

            // ---- 2) 同一天再成长，不再加 ----
            f1.WaterOnce(false);
            f1.WaterOnce(false);
            v.Eq(f1.coin, c1 + 1, "花1 当天第 2/3 次成长不该再加");

            // ---- 3) 新的一天，各株重新触发 ----
            mp.OneDayStart();
            f1.WaterOnce(false);
            f2.WaterOnce(false);
            v.Eq(f1.coin, c1 + 2, "花1 第 2 天");
            v.Eq(f2.coin, c2 + 2, "花2 第 2 天");

            // ---- 4) 满场 16 株花全部 +1 ----
            RegressionHarness.ResetArena();
            mp.AddRelic(new HappyFlowerRelic());
            var flowers = RegressionHarness.FillGrid(PlantType.TrumpetFlower);
            var before = new List<int>();
            foreach (Plant p in flowers) before.Add(p.coin);

            mp.OneDayStart();
            foreach (Plant p in flowers) p.WaterOnce(false);

            int gained = 0;
            for (int i = 0; i < flowers.Count; i++)
            {
                if (flowers[i].coin == before[i] + 1) gained++;
            }
            v.Eq(flowers.Count, 16, "满场应有 16 株花");
            v.Eq(gained, 16, "满场 16 株花都该 +1");

            // ---- 5) 花之痴迷：非花也算花 ----
            RegressionHarness.ResetArena();
            mp.AddRelic(new HappyFlowerRelic());
            mp.AddRelic(new FlowerObsessionRelic());
            grass = RegressionHarness.Spawn(PlantType.TallGrass, 0, 0);
            cg = grass.coin;
            mp.OneDayStart();
            grass.WaterOnce(false);
            v.Eq(grass.coin, cg + 1, "花之痴迷下非花也应 +1");

            // ---- 6) 卖掉遗物后不再加，但已加的保留 ----
            RegressionHarness.ResetArena();
            var relic = new HappyFlowerRelic();
            mp.AddRelic(relic);
            f1 = RegressionHarness.Spawn(PlantType.TrumpetFlower, 0, 0);
            c1 = f1.coin;
            mp.OneDayStart();
            f1.WaterOnce(false);
            v.Eq(f1.coin, c1 + 1, "卖前应已 +1");

            mp.SellRelic(relic);
            mp.OneDayStart();
            f1.WaterOnce(false);
            v.Eq(f1.coin, c1 + 1, "卖遗物后不该再加，但已加的要保留");

            RegressionHarness.ResetArena();
            v.Note("三株同时 / 每天一次 / 满场16 / 花之痴迷 / 卖遗物");
        }

        // ==================================================================
        // G1 25 天真实节奏
        // ==================================================================

        private static void FullPlaythrough(Verifier v)
        {
            var mp = RegressionHarness.MP;
            if (mp == null) { v.Check(false, "MainPlaying 为空"); return; }

            RegressionHarness.ResetArena(coin: 300, water: 10);
            DisasterManager.Instance.ResetDisasters();

            var seeds = new[]
            {
                PlantType.LeafUmbrella, PlantType.LeafUmbrella, PlantType.FoxtailGrass,
                PlantType.SpiderLily, PlantType.TallGrass, PlantType.DeathGrass,
                PlantType.GoldenLotus, PlantType.SporeMushroom, PlantType.HayBale,
                PlantType.MysteriousGrass, PlantType.PlasticPlant, PlantType.TrumpetFlower,
            };

            for (int y = 0; y < mp.size; y++)
            {
                for (int x = 0; x < mp.size; x++)
                {
                    RegressionHarness.Spawn(seeds[(y * mp.size + x) % seeds.Length], x, y);
                }
            }

            var random = new System.Random(9090);
            var problems = new List<string>();
            int disasterDays = 0;
            int relicsBought = 0;

            for (int day = 0; day < 25 && problems.Count < 5; day++)
            {
                //补空位，模拟玩家继续种
                for (int y = 0; y < mp.size; y++)
                {
                    for (int x = 0; x < mp.size; x++)
                    {
                        Plant here = mp.plants[y][x];
                        if (here == null || here.UI == null)
                        {
                            RegressionHarness.Spawn(seeds[random.Next(seeds.Length)], x, y);
                        }
                    }
                }

                //玩家浇水
                foreach (Plant plant in RegressionHarness.SnapshotAlivePlants())
                {
                    if (plant.UI == null) continue;

                    int times = random.Next(0, 4);
                    for (int i = 0; i < times; i++)
                    {
                        if (plant.UI == null) break;
                        plant.WaterOnce(true);
                    }
                }

                //偶尔买个遗物
                if (day % 4 == 0)
                {
                    Relic relic = RelicFactory.Instance.GetRandomRelic();
                    if (relic != null && mp.AddRelic(relic)) relicsBought++;
                }

                mp.coin = Mathf.Max(mp.coin, 99999);
                mp.waterCount = 60;
                mp.isGameOver = false;

                mp.EndDayButtonOnClick();

                if (mp.currentDisasters.Count > 0) disasterDays++;

                string issue = RegressionHarness.CheckBoardConsistency();
                if (issue != null)
                {
                    problems.Add($"D{mp.dayCount}: {issue}");
                }
            }

            foreach (string p in problems) v.Check(false, p);

            v.Check(mp.dayCount > 25, $"天数应推进到 25 以上（实际 {mp.dayCount}）");
            v.Check(relicsBought > 0, "应至少买到过 1 个遗物");
            v.Note($"到第 {mp.dayCount} 天，有灾难的 {disasterDays} 天，买到 {relicsBought} 个遗物");

            RegressionHarness.ResetArena();
            DisasterManager.Instance.ResetDisasters();
        }
    }
}
