using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace DropletFarm.EditorTools
{
    /// <summary>
    /// 回归测试用例集合（第二部分）<br/>
    /// - D 组：网格 ↔ UI ↔ 坐标 双向一致性
    /// - E 组：叶子伞专项（这是全项目最容易出链式 bug 的地方）
    /// </summary>
    internal static partial class RegressionSuite
    {
        // ==================================================================
        // D 组：网格一致性
        // ==================================================================

        private static void RandomOperationsConsistency(Verifier v)
        {
            var mp = RegressionHarness.MP;
            if (mp == null) { v.Check(false, "MainPlaying 为空"); return; }

            RegressionHarness.ResetArena();

            var allTypes = new List<PlantType>();
            foreach (PlantType t in Enum.GetValues(typeof(PlantType))) allTypes.Add(t);

            //起手摆一套「全是麻烦角色」的场地
            var seeds = new[]
            {
                PlantType.LeafUmbrella, PlantType.LeafUmbrella, PlantType.FoxtailGrass,
                PlantType.SpiderLily, PlantType.MysteriousGrass, PlantType.SporeMushroom,
                PlantType.GoldenLotus, PlantType.DeathGrass, PlantType.TallGrass,
                PlantType.PlasticPlant, PlantType.GhostSweetBerry, PlantType.HayBale,
            };
            for (int y = 0; y < mp.size; y++)
            {
                for (int x = 0; x < mp.size; x++)
                {
                    RegressionHarness.Spawn(seeds[(y * mp.size + x) % seeds.Length], x, y);
                }
            }

            var random = new System.Random(4242);
            var problems = new List<string>();

            for (int step = 0; step < 200 && problems.Count < 5; step++)
            {
                int x = random.Next(mp.size);
                int y = random.Next(mp.size);
                Plant here = mp.plants[y][x];

                switch (random.Next(7))
                {
                    case 0:
                        if (here != null) mp.RemovePlant(here);
                        break;

                    case 1:
                        if (here != null)
                        {
                            Plant replacement = PlantFactory.Instance.GetPlant(allTypes[random.Next(allTypes.Count)]);
                            mp.ChangePlant(here, replacement);
                        }
                        break;

                    case 2:
                        if (here != null && here.UI != null)
                        {
                            here.MatureCount = 0;
                            here.growthTime = 1;
                            here.water = 1;
                            here.Maturing();
                        }
                        break;

                    case 3:
                        if (here == null)
                        {
                            mp.PlantAt(PlantFactory.Instance.GetPlant(allTypes[random.Next(allTypes.Count)]), x, y);
                        }
                        break;

                    case 4:
                        mp.OneDayStart();
                        break;

                    case 5:
                        mp.isGameOver = false;
                        mp.coin = 999999;
                        RegressionHarness.PublishDayCycle(full: false);
                        break;

                    default:
                        if (here == null) RegressionHarness.Spawn(PlantType.LeafUmbrella, x, y);
                        break;
                }

                string issue = RegressionHarness.CheckBoardConsistency();
                if (issue != null) problems.Add($"第{step}步: {issue}");
            }

            foreach (string p in problems) v.Check(false, p);
            v.Note("混合 移除/替换/成熟/种植/日结 共 200 步");
        }

        // ==================================================================
        // E1 叶子伞 · 基础替死规则
        // ==================================================================

        private static void LeafUmbrellaBasics(Verifier v)
        {
            var mp = RegressionHarness.MP;
            if (mp == null) { v.Check(false, "MainPlaying 为空"); return; }

            // ---- 1) 四邻替死 ----
            RegressionHarness.ResetArena();
            Plant umbrella = RegressionHarness.Spawn(PlantType.LeafUmbrella, 0, 0);
            Plant grass = RegressionHarness.Spawn(PlantType.TallGrass, 1, 0);
            bool removed = mp.RemovePlant(grass);
            v.Eq(removed, false, "四邻：RemovePlant 应返回 false（被挡下）");
            v.Check(grass.UI != null, "四邻：被救植物应存活");
            v.Check(umbrella.UI == null, "四邻：叶子伞应替死");
            v.Check(mp.plants[0][0] == null, "四邻：叶子伞原来的格子应变空地");

            // ---- 2) 斜角也算 ----
            RegressionHarness.ResetArena();
            umbrella = RegressionHarness.Spawn(PlantType.LeafUmbrella, 0, 0);
            grass = RegressionHarness.Spawn(PlantType.TallGrass, 1, 1);
            removed = mp.RemovePlant(grass);
            v.Eq(removed, false, "斜角：RemovePlant 应返回 false");
            v.Check(grass.UI != null && umbrella.UI == null, "斜角：应替死");

            // ---- 3) 距离 2 不生效 ----
            RegressionHarness.ResetArena();
            umbrella = RegressionHarness.Spawn(PlantType.LeafUmbrella, 0, 0);
            grass = RegressionHarness.Spawn(PlantType.TallGrass, 2, 0);
            removed = mp.RemovePlant(grass);
            v.Eq(removed, true, "距离2：RemovePlant 应返回 true");
            v.Check(grass.UI == null && umbrella.UI != null, "距离2：不该替死");

            // ---- 4) 多株伞只死一个 ----
            RegressionHarness.ResetArena();
            Plant u1 = RegressionHarness.Spawn(PlantType.LeafUmbrella, 0, 0);
            Plant u2 = RegressionHarness.Spawn(PlantType.LeafUmbrella, 2, 2);
            grass = RegressionHarness.Spawn(PlantType.TallGrass, 1, 1);
            mp.RemovePlant(grass);
            int umbrellasAlive = (u1.UI != null ? 1 : 0) + (u2.UI != null ? 1 : 0);
            v.Check(grass.UI != null, "多伞：被救植物应存活");
            v.Eq(umbrellasAlive, 1, "多伞：应恰好死一株");

            // ---- 5) 叶子伞先于塑料植物的免死 ----
            RegressionHarness.ResetArena();
            Plant plastic = RegressionHarness.Spawn(PlantType.PlasticPlant, 0, 0);
            umbrella = RegressionHarness.Spawn(PlantType.LeafUmbrella, 1, 0);
            mp.RemovePlant(plastic);
            v.Check(plastic.UI != null, "塑料+伞：塑料应存活");
            v.Check(umbrella.UI == null, "塑料+伞：应让叶子伞先顶");

            //塑料植物自己的免死必须还在
            mp.RemovePlant(plastic);
            v.Check(plastic.UI != null, "塑料+伞：塑料自己的免死应被保留（第二次仍被挡）");
            mp.RemovePlant(plastic);
            v.Check(plastic.UI == null, "塑料+伞：第三次应真的死掉");

            // ---- 6) ChangePlant 替身：新植物落到叶子伞的格子 ----
            RegressionHarness.ResetArena();
            Plant target = RegressionHarness.Spawn(PlantType.TallGrass, 3, 0);
            umbrella = RegressionHarness.Spawn(PlantType.LeafUmbrella, 2, 0);
            Plant replacementPlant = PlantFactory.Instance.GetPlant(PlantType.Lotus);
            replacementPlant.growthTime = 1000;
            bool changed = mp.ChangePlant(target, replacementPlant);
            v.Eq(changed, true, "替换替身：ChangePlant 应返回 true");
            v.Check(target.UI != null, "替换替身：被救植物应原地保留");
            v.Check(mp.plants[0][2]?.type == PlantType.Lotus, "替换替身：新植物应落在叶子伞的格子");
            v.Check(mp.plants[0][3]?.type == PlantType.TallGrass, "替换替身：原格仍是原植物");

            // ---- 7) 假死（干草捆）不触发替死 ----
            RegressionHarness.ResetArena();
            Plant hay = RegressionHarness.Spawn(PlantType.HayBale, 0, 0, 1);
            umbrella = RegressionHarness.Spawn(PlantType.LeafUmbrella, 1, 0);
            hay.water = 1;
            hay.Maturing();
            v.Check(hay.UI != null, "假死：干草捆应存活");
            v.Check(umbrella.UI != null, "假死：叶子伞不该被假死触发");

            // ---- 8) 替死不发放死亡事件（小草回收站不给钱） ----
            RegressionHarness.ResetArena(coin: 0);
            mp.AddRelic(new GrassRecyclingRelic());
            grass = RegressionHarness.Spawn(PlantType.TallGrass, 0, 0);
            RegressionHarness.Spawn(PlantType.LeafUmbrella, 1, 0);
            int coinBefore = mp.coin;
            mp.RemovePlant(grass);
            v.Check(grass.UI != null, "回收站：草应被救");
            v.Eq(mp.coin, coinBefore, "回收站：被救的草不该给钱");

            // ---- 9) 季风换位后按新坐标生效 ----
            RegressionHarness.ResetArena();
            umbrella = RegressionHarness.Spawn(PlantType.LeafUmbrella, 0, 0);
            grass = RegressionHarness.Spawn(PlantType.TallGrass, 3, 3);
            var moves = new List<(Plant, int, int)> { (umbrella, 3, 2) };
            bool moved = mp.MovePlants(moves);
            v.Eq(moved, true, "移动：MovePlants 应成功");
            v.Eq(umbrella.x, 3, "移动：叶子伞 x 应更新");
            v.Eq(umbrella.y, 2, "移动：叶子伞 y 应更新");
            removed = mp.RemovePlant(grass);
            v.Eq(removed, false, "移动后：新位置相邻应替死");
            v.Check(grass.UI != null && umbrella.UI == null, "移动后：应替死生效");

            // ---- 10) 除草剂路径：RemovePlant 返回 false 时调用方不再退还 ----
            RegressionHarness.ResetArena();
            grass = RegressionHarness.Spawn(PlantType.TallGrass, 1, 0);
            RegressionHarness.Spawn(PlantType.LeafUmbrella, 0, 0);
            mp.Shop.herbicideCount = 1;
            v.Check(mp.Shop.ConsumeHerbicide(), "除草剂：Consume 应成功");
            removed = mp.RemovePlant(grass);
            v.Eq(removed, false, "除草剂：被挡下应返回 false");
            v.Eq(mp.Shop.herbicideCount, 0, "除草剂：被挡下也不退还");

            v.Note("10 项基础规则");
        }

        // ==================================================================
        // E2 叶子伞 · 与死亡类植物联动
        // ==================================================================

        private static void LeafUmbrellaVsDeathPlants(Verifier v)
        {
            var mp = RegressionHarness.MP;
            if (mp == null) { v.Check(false, "MainPlaying 为空"); return; }

            // ---- 彼岸花：不死，本行本列花类 +2 且成熟 ----
            RegressionHarness.ResetArena();
            Plant lily = RegressionHarness.Spawn(PlantType.SpiderLily, 0, 0, 1);
            Plant umbrella = RegressionHarness.Spawn(PlantType.LeafUmbrella, 1, 0);
            Plant flower = RegressionHarness.Spawn(PlantType.TrumpetFlower, 3, 0);
            int flowerCoinBefore = flower.coin;
            lily.water = 1;
            lily.Maturing();
            v.Check(lily.UI != null, "彼岸花：应被救下（不自杀）");
            v.Check(umbrella.UI == null, "彼岸花：叶子伞应替死");
            v.Eq(flower.coin, flowerCoinBefore + 2, "彼岸花：同行花类应 +2 金币");
            v.Eq(flower.MatureCount, 1, "彼岸花：同行花类应成熟 1 次");

            // ---- 神秘草：不消失，新草落到叶子伞的格子 ----
            RegressionHarness.ResetArena();
            Plant mystery = RegressionHarness.Spawn(PlantType.MysteriousGrass, 0, 0, 1);
            umbrella = RegressionHarness.Spawn(PlantType.LeafUmbrella, 1, 0);
            mystery.water = 1;
            mystery.Maturing();
            v.Check(mystery.UI != null, "神秘草：应被救下");
            v.Check(mp.plants[0][0]?.type == PlantType.MysteriousGrass, "神秘草：原格应还是神秘草");
            v.Check(mp.plants[0][1] != null && mp.plants[0][1].type != PlantType.LeafUmbrella,
                "神秘草：随机草应落在叶子伞原来的格子");

            // ---- 狗尾草：归零被救后回补 1 金币，不出现 0 金币僵尸 ----
            RegressionHarness.ResetArena();
            Plant foxtail = RegressionHarness.Spawn(PlantType.FoxtailGrass, 0, 0, 1);
            for (int i = 0; i < 5 && foxtail.UI != null; i++)
            {
                foxtail.water = 1;
                foxtail.Maturing();
            }
            v.Eq(foxtail.coin, 1, "狗尾草：5 次成熟后基础金币应为 1");
            umbrella = RegressionHarness.Spawn(PlantType.LeafUmbrella, 1, 0);
            foxtail.water = 1;
            foxtail.Maturing();
            v.Check(foxtail.UI != null, "狗尾草：第 6 次应被救下");
            v.Check(foxtail.Coin > 0, $"狗尾草：被救后不该是 0 金币僵尸（实际 {foxtail.Coin}）");
            v.Eq(foxtail.coin, 1, "狗尾草：被救后应回补到 1 金币");

            // ---- 孢子：被救下但仍在场上 ----
            RegressionHarness.ResetArena();
            Plant spore = RegressionHarness.Spawn(PlantType.SporeMushroom, 0, 0, 1);
            umbrella = RegressionHarness.Spawn(PlantType.LeafUmbrella, 1, 0);
            spore.water = 1;
            spore.Maturing();
            v.Check(spore.UI != null && umbrella.UI == null, "孢子：应被救下");
            spore.water = 1;
            spore.Maturing();
            v.Check(spore.UI == null, "孢子：没有伞了应真的死");

            // ---- 幽灵甜莓：第 3 天自杀被救 ----
            RegressionHarness.ResetArena();
            Plant berry = RegressionHarness.Spawn(PlantType.GhostSweetBerry, 0, 0);
            umbrella = RegressionHarness.Spawn(PlantType.LeafUmbrella, 1, 0);
            for (int day = 0; day < 3; day++) mp.OneDayStart();
            v.Check(berry.UI != null, "幽灵甜莓：第 3 天应被救");
            v.Check(umbrella.UI == null, "幽灵甜莓：叶子伞应替死");

            // ---- 盼金莲：当天没成熟，日结时被救 ----
            RegressionHarness.ResetArena();
            Plant lotus = RegressionHarness.Spawn(PlantType.GoldenLotus, 0, 0);
            umbrella = RegressionHarness.Spawn(PlantType.LeafUmbrella, 1, 0);
            mp.OneDayStart();
            RegressionHarness.Publish(BeforeOneDayEndEventArgs.Shared);
            v.Check(lotus.UI != null, "盼金莲：日结未成熟应被救");
            v.Check(umbrella.UI == null, "盼金莲：叶子伞应替死");

            // ---- 火焰花：烧到被救目标时不该偷到金币 ----
            RegressionHarness.ResetArena();
            Plant flame = RegressionHarness.Spawn(PlantType.FlameFlower, 1, 1, 1);
            Plant victim = RegressionHarness.Spawn(PlantType.TrumpetFlower, 2, 1);
            RegressionHarness.Spawn(PlantType.LeafUmbrella, 2, 2);
            int flameCoinBefore = flame.coin;
            flame.water = 1;
            flame.Maturing();
            v.Check(victim.UI != null, "火焰花：目标应被救下");
            v.Eq(flame.coin, flameCoinBefore, "火焰花：没烧掉就不该偷金币");

            // ---- 死亡草：周围草被救 ----
            RegressionHarness.ResetArena();
            Plant deathGrass = RegressionHarness.Spawn(PlantType.DeathGrass, 1, 1, 1);
            Plant victimGrass = RegressionHarness.Spawn(PlantType.TallGrass, 0, 0);
            RegressionHarness.Spawn(PlantType.LeafUmbrella, 0, 1);
            deathGrass.water = 1;
            deathGrass.Maturing();
            v.Check(victimGrass.UI != null, "死亡草：被救的草应存活");

            // ---- 干草捆：假死不触发替死（再确认一次） ----
            RegressionHarness.ResetArena();
            Plant hay = RegressionHarness.Spawn(PlantType.HayBale, 0, 0, 1);
            umbrella = RegressionHarness.Spawn(PlantType.LeafUmbrella, 1, 0);
            hay.water = 1;
            hay.Maturing();
            v.Check(hay.UI != null && umbrella.UI != null, "干草捆：假死不该消耗叶子伞");

            RegressionHarness.ResetArena();
            v.Note("彼岸花 / 神秘草 / 狗尾草 / 孢子 / 幽灵甜莓 / 盼金莲 / 火焰花 / 死亡草 / 干草捆");
        }

        // ==================================================================
        // E3 叶子伞 · 与灾难联动
        // ==================================================================

        private static void LeafUmbrellaVsDisasters(Verifier v)
        {
            var mp = RegressionHarness.MP;
            if (mp == null) { v.Check(false, "MainPlaying 为空"); return; }

            // ---- 瘟疫：2 株非白各配 2 把伞 ----
            //⚠ 瘟疫是「随机挑 2 个非白」，而叶子伞本身也是绿色非白，可能被挑中。
            //  每株花配 2 把伞才能得到确定结论：杀 2 个名额里最多杀掉某株花的 1 把伞，
            //  另一把必然还活着 → 花一定能被救下。
            RegressionHarness.ResetArena();
            Plant a = RegressionHarness.Spawn(PlantType.TrumpetFlower, 0, 0);
            RegressionHarness.Spawn(PlantType.LeafUmbrella, 1, 0);
            RegressionHarness.Spawn(PlantType.LeafUmbrella, 0, 1);
            Plant b = RegressionHarness.Spawn(PlantType.Lotus, 3, 3);
            RegressionHarness.Spawn(PlantType.LeafUmbrella, 3, 2);
            RegressionHarness.Spawn(PlantType.LeafUmbrella, 2, 3);
            var plague = new Plague_Disaster();
            mp.currentDisasters.Add(plague);
            plague.Activate();
            RegressionHarness.Publish(AfterOneDayStartEventArgs.Shared);
            RegressionHarness.Publish(AfterOneDayEndEventArgs.Shared);
            v.Check(a.UI != null, "瘟疫：喇叭花应活下来（身边有 2 把伞）");
            v.Check(b.UI != null, "瘟疫：莲花应活下来（身边有 2 把伞）");

            // ---- 熟过头：当天第一株成熟者被救 ----
            //⚠ 这里用喇叭花而不是彼岸花：彼岸花成熟时会「自己再死一次」
            //  （Overripe 先杀 → 伞挡下 → 彼岸花随后 RemovePlant(this) 又杀一次），
            //  需要 2 把伞才能活下来。用喇叭花才能干净地验证「1 次死亡 = 1 把伞」。
            RegressionHarness.ResetArena();
            var overripe = new Overripe_Disaster();
            mp.currentDisasters.Add(overripe);
            overripe.Activate();
            RegressionHarness.Publish(BeforeOneDayStartEventArgs.Shared);
            Plant victim = RegressionHarness.Spawn(PlantType.TrumpetFlower, 0, 0, 1);
            Plant guard = RegressionHarness.Spawn(PlantType.LeafUmbrella, 1, 0);
            victim.water = 1;
            victim.Maturing();
            v.Check(victim.UI != null, "熟过头：喇叭花应被救下");
            v.Check(guard.UI == null, "熟过头：叶子伞应替死");

            //当天名额已经被用掉了，再成熟一次不该再被杀
            victim.water = 1;
            victim.Maturing();
            v.Check(victim.UI != null, "熟过头：当天名额已用，第二次成熟不该再死");

            // ---- 变异 / 塑料化 / 争抢：新植物落到叶子伞的格子 ----
            //这三个是随机挑目标，可能挑到叶子伞自己（绿色、非白），所以最多重试 30 次
            CheckChangePlantSubstitution(v, "变异", () => new Mutation_Disaster());
            CheckChangePlantSubstitution(v, "塑料化", () => new Plasticize_Disaster());
            CheckChangePlantSubstitution(v, "争抢", () => new Scramble_Disaster());

            // ---- 夺舍：明确针对「被玩家浇水的那株」，不用重试 ----
            RegressionHarness.ResetArena();
            Plant watered = RegressionHarness.Spawn(PlantType.TrumpetFlower, 0, 0);
            Plant guard2 = RegressionHarness.Spawn(PlantType.LeafUmbrella, 1, 0);
            var possession = new Possession_Disaster();
            mp.currentDisasters.Add(possession);
            possession.Activate();
            RegressionHarness.Publish(BeforeOneDayStartEventArgs.Shared);
            mp.waterCount = 99;
            mp.PlayerWaterPlant(watered);
            v.Check(watered.UI != null, "夺舍：被浇水的植物应被救下");
            v.Check(mp.plants[0][0]?.type == PlantType.TrumpetFlower, "夺舍：原格应还是喇叭花");
            v.Check(mp.plants[0][1] != null && mp.plants[0][1].type == PlantType.CoinDevourVine,
                "夺舍：吞金蔓应落在叶子伞的格子");

            RegressionHarness.ResetArena();
            v.Note("瘟疫 / 熟过头 / 变异 / 塑料化 / 争抢 / 夺舍");
        }

        /// <summary>
        /// 通用：验证「灾难把植物变成别的东西时，叶子伞代替它被替换」
        /// 灾难是随机挑目标的，可能挑中叶子伞本身，所以最多重试 30 次，只要有一次表现出替身就算通过
        /// </summary>
        private static void CheckChangePlantSubstitution(
            Verifier v, string label, Func<DisasterBase> factory)
        {
            var mp = RegressionHarness.MP;
            bool seen = false;
            string lastShape = "";

            for (int attempt = 0; attempt < 30 && !seen; attempt++)
            {
                RegressionHarness.ResetArena();
                Plant origin = RegressionHarness.Spawn(PlantType.TrumpetFlower, 0, 0);
                RegressionHarness.Spawn(PlantType.LeafUmbrella, 1, 0);

                DisasterBase disaster = factory();
                mp.currentDisasters.Add(disaster);
                disaster.Activate();

                RegressionHarness.Publish(AfterOneDayStartEventArgs.Shared);

                Plant atOrigin = mp.plants[0][0];
                Plant atGuard = mp.plants[0][1];

                lastShape = $"原格={atOrigin?.type.ToString() ?? "空"} 伞格={atGuard?.type.ToString() ?? "空"}";

                //替身成功的特征：原格还是喇叭花，伞格变成了别的东西（且不是叶子伞）
                bool substituted = atOrigin != null
                                   && atOrigin.type == PlantType.TrumpetFlower
                                   && atOrigin.UI != null
                                   && atGuard != null
                                   && atGuard.type != PlantType.LeafUmbrella;

                if (substituted) seen = true;

                string issue = RegressionHarness.CheckBoardConsistency();
                if (issue != null) { v.Check(false, $"{label}：{issue}"); return; }
            }

            v.Check(seen, $"{label}：30 次都没出现「新植物落到叶子伞格子」（最后一次 {lastShape}）");
        }

        // ==================================================================
        // E4 叶子伞 · 高压连锁
        // ==================================================================

        private static void LeafUmbrellaStress(Verifier v)
        {
            var mp = RegressionHarness.MP;
            if (mp == null) { v.Check(false, "MainPlaying 为空"); return; }

            // ---- 1) 先种草，再用伞围满 → 连续铲，草在第 9 次才死 ----
            RegressionHarness.ResetArena();
            Plant grass = RegressionHarness.Spawn(PlantType.TallGrass, 1, 1);
            int umbrellaCount = 0;
            for (int y = 0; y < mp.size; y++)
            {
                for (int x = 0; x < mp.size; x++)
                {
                    if (x == 1 && y == 1) continue;
                    if (RegressionHarness.Spawn(PlantType.LeafUmbrella, x, y) != null) umbrellaCount++;
                }
            }

            int kills = 0;
            for (int i = 0; i < 40; i++)
            {
                Plant current = mp.plants[1][1];
                if (current == null || current.UI == null) break;

                mp.RemovePlant(current);
                kills++;
            }
            v.Eq(umbrellaCount, 15, "满场伞：应摆下 15 把伞");
            v.Check(mp.plants[1][1]?.type != PlantType.TallGrass, "满场伞：草最终应被铲掉");

            string issue = RegressionHarness.CheckBoardConsistency();
            v.Check(issue == null, $"满场伞：{issue}");

            // ---- 2) 满场伞互相铲：只死一层，不会递归 ----
            RegressionHarness.ResetArena();
            RegressionHarness.FillGrid(PlantType.LeafUmbrella);
            Plant targetUmbrella = mp.plants[1][1];
            mp.RemovePlant(targetUmbrella);
            v.Check(targetUmbrella.UI != null, "互铲：目标伞应被邻居救下");

            int stillAlive = 0;
            for (int y = 0; y < mp.size; y++)
            {
                for (int x = 0; x < mp.size; x++)
                {
                    if (mp.plants[y][x] != null) stillAlive++;
                }
            }
            v.Eq(stillAlive, 15, "互铲：应只死 1 把（16 → 15）");

            // ---- 3) 棋盘 8 彼岸花 + 8 伞，单次成熟的高危连锁 ----
            RegressionHarness.ResetArena();
            for (int y = 0; y < mp.size; y++)
            {
                for (int x = 0; x < mp.size; x++)
                {
                    PlantType type = ((x + y) % 2 == 0) ? PlantType.SpiderLily : PlantType.LeafUmbrella;
                    RegressionHarness.Spawn(type, x, y);
                }
            }

            Plant first = mp.plants[0][0];
            var watch = Stopwatch.StartNew();
            first.MatureCount = 0;
            first.growthTime = 1;
            first.water = 1;
            first.Maturing();
            watch.Stop();

            v.Check(watch.ElapsedMilliseconds < 8000, $"棋盘彼岸花：耗时 {watch.ElapsedMilliseconds}ms 过长（可能失控）");
            issue = RegressionHarness.CheckBoardConsistency();
            v.Check(issue == null, $"棋盘彼岸花：{issue}");

            // ---- 4) 再叠 4 个连锁遗物，确认仍然有界 ----
            RegressionHarness.ResetArena();
            mp.AddRelic(new HarvestHourglassRelic());
            mp.AddRelic(new HumusRelic());
            mp.AddRelic(new BirthCertificateRelic());
            mp.AddRelic(new DeathCertificateRelic());

            for (int y = 0; y < mp.size; y++)
            {
                for (int x = 0; x < mp.size; x++)
                {
                    PlantType type = ((x + y) % 2 == 0) ? PlantType.SpiderLily : PlantType.LeafUmbrella;
                    if (x == 3 && y == 3) type = PlantType.SoulGrass;
                    RegressionHarness.Spawn(type, x, y);
                }
            }

            first = mp.plants[0][0];
            watch.Restart();
            first.MatureCount = 0;
            first.growthTime = 1;
            first.water = 1;
            first.Maturing();
            watch.Stop();

            v.Check(watch.ElapsedMilliseconds < 8000, $"叠遗物连锁：耗时 {watch.ElapsedMilliseconds}ms 过长");
            issue = RegressionHarness.CheckBoardConsistency();
            v.Check(issue == null, $"叠遗物连锁：{issue}");

            RegressionHarness.ResetArena();
            v.Note("满场伞 / 互铲 / 棋盘彼岸花 / 叠 4 遗物");
        }
    }
}
