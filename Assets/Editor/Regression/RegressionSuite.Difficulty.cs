using System;
using System.Reflection;
using UnityEngine;

namespace DropletFarm.EditorTools
{
    /// <summary>
    /// 难度系统专项回归（H 组）<br/>
    /// 校验每档难度的收租 / 水量 / 遗物栏 / 价格 / 稀有度权重 / 灾难数量
    /// </summary>
    internal static partial class RegressionSuite
    {
        /// <summary>各档 10 次收租的期望值（下标 = 第几次收租，0 基）</summary>
        private static readonly int[] ExpectBabyRent = { 4, 8, 16, 48, 144, 300, 900, 2250, 3300, 6000 };
        private static readonly int[] ExpectEasyRent = { 5, 10, 20, 60, 180, 350, 1050, 2625, 3850, 7000 };
        private static readonly int[] ExpectNormalRent = { 5, 10, 20, 60, 180, 500, 1500, 3750, 5500, 10000 };
        private static readonly int[] ExpectHardRent = { 5, 10, 20, 60, 180, 600, 1800, 4500, 6600, 12000 };
        private static readonly int[] ExpectNightmareRent = { 5, 10, 20, 60, 180, 650, 1950, 4875, 7150, 13000 };

        // ==================================================================
        // H 组：难度系统
        // ==================================================================

        /// <summary>按整数百分比向上取整（与 MainPlaying.GetRentCost 的算法一致）</summary>
        private static int ceilPercent(int baseCost, int percent)
        {
            return Mathf.CeilToInt(baseCost * ((100 + percent) / 100f));
        }

        private static void DifficultyNumbers(Verifier v)
        {
            var mp = RegressionHarness.MP;
            if (mp == null) return;

            Difficulty original = GameSettings.Current;
            RegressionHarness.ResetArena();

            MethodInfo isDisasterDay = typeof(MainPlaying).GetMethod(
                "IsDisasterDay",
                BindingFlags.NonPublic | BindingFlags.Static);

            try
            {
                foreach (Difficulty difficulty in GameSettings.AllDifficulties)
                {
                    GameSettings.Current = difficulty;

                    DifficultySettings settings = GameSettings.Get(difficulty);
                    string label = settings.displayName;

                    // ---- 水量 ----
                    v.Eq(MainPlaying.WaterPerDay, 10 + settings.extraWaterPerDay, $"{label} 每日水量");

                    // ---- 遗物栏 ----
                    mp.InitRelicSlots();
                    v.Eq(mp.relicSlotCapacity, MainPlaying.BaseRelicSlotCount + settings.extraRelicSlots,
                        $"{label} 基础遗物栏");

                    // 背包 +2 格（上限 MaxRelicSlotCount）
                    mp.SetRelicSlotCapacity(MainPlaying.DifficultyBaseRelicSlotCount + 2);
                    v.Eq(mp.relicSlotCapacity,
                        Math.Min(MainPlaying.BaseRelicSlotCount + settings.extraRelicSlots + 2, MainPlaying.MaxRelicSlotCount),
                        $"{label} 背包后遗物栏");
                    mp.SetRelicSlotCapacity(MainPlaying.DifficultyBaseRelicSlotCount);

                    // ---- 收租表 ----
                    int[] expect;
                    switch (difficulty)
                    {
                        case Difficulty.Baby: expect = ExpectBabyRent; break;
                        case Difficulty.Easy: expect = ExpectEasyRent; break;
                        case Difficulty.Hard: expect = ExpectHardRent; break;
                        case Difficulty.Nightmare: expect = ExpectNightmareRent; break;
                        default: expect = ExpectNormalRent; break;
                    }
                    for (int i = 0; i < expect.Length; i++)
                    {
                        v.Eq(mp.GetRentCost(i), expect[i], $"{label} 第{i + 1}次收租");
                    }

                    // ---- 背包 +20% 与难度增减「加法叠加」 ----
                    // 背包 +20% 与难度增减相加：宝宝前5次 -20% → 抵消成 +0%，后5次 -40% → 合计 -20%
                    int expectPackFirst;
                    int expectPackLast;
                    switch (difficulty)
                    {
                        case Difficulty.Baby:
                            expectPackFirst = ceilPercent(5, 0);
                            expectPackLast = ceilPercent(10000, -20);
                            break;
                        case Difficulty.Easy:
                            expectPackFirst = ceilPercent(5, 20);
                            expectPackLast = ceilPercent(10000, -10);
                            break;
                        case Difficulty.Hard:
                            expectPackFirst = ceilPercent(5, 20);
                            expectPackLast = ceilPercent(10000, 40);
                            break;
                        case Difficulty.Nightmare:
                            expectPackFirst = ceilPercent(5, 20);
                            expectPackLast = ceilPercent(10000, 50);
                            break;
                        default:
                            expectPackFirst = ceilPercent(5, 20);
                            expectPackLast = ceilPercent(10000, 20);
                            break;
                    }

                    mp.rentMultiplier = 1.2f;
                    v.Eq(mp.GetRentCost(0), expectPackFirst, $"{label} 带背包第1次收租");
                    v.Eq(mp.GetRentCost(expect.Length - 1), expectPackLast, $"{label} 带背包第10次收租");
                    mp.rentMultiplier = 1f;

                    // ---- 稀有度价格（商店售价 1000 基准）----
                    v.Eq(mp.Shop.GetShopPrice(1000, Rarity.Green), 1000, $"{label} 绿色售价");
                    v.Eq(mp.Shop.GetShopPrice(1000, Rarity.Blue), Mathf.CeilToInt(1000 * settings.bluePriceMultiplier),
                        $"{label} 蓝色售价");
                    v.Eq(mp.Shop.GetShopPrice(1000, Rarity.Golden), Mathf.CeilToInt(1000 * settings.goldenPriceMultiplier),
                        $"{label} 金色售价");

                    // ---- 稀有度权重 ----
                    GameSettings.GetRarityWeights(out float wg, out float wb, out float wgd);
                    float eg = settings.hasCustomRarityWeights ? settings.greenWeight : GameSettings.DefaultGreenWeight;
                    float eb = settings.hasCustomRarityWeights ? settings.blueWeight : GameSettings.DefaultBlueWeight;
                    float egd = settings.hasCustomRarityWeights ? settings.goldenWeight : GameSettings.DefaultGoldenWeight;
                    v.Check(Mathf.Approximately(wg, eg) && Mathf.Approximately(wb, eb) && Mathf.Approximately(wgd, egd),
                        $"{label} 权重应为 {eg}:{eb}:{egd}，实际 {wg}:{wb}:{wgd}");

                    // ---- 灾难 ----
                    //宝宝 / 简单模式：每个灾难日只来 1 个（singleDisasterOnly）
                    //其余难度：第 19/25/28 天 2 个，其他灾难日 1 个
                    int expectDouble = settings.singleDisasterOnly ? 1 : 2;
                    int expectSingle = 1;

                    v.Eq(MainPlaying.GetDisasterCountOfDay(19), expectDouble, $"{label} 第19天灾难数");
                    v.Eq(MainPlaying.GetDisasterCountOfDay(25), expectDouble, $"{label} 第25天灾难数");
                    v.Eq(MainPlaying.GetDisasterCountOfDay(28), expectDouble, $"{label} 第28天灾难数");
                    v.Eq(MainPlaying.GetDisasterCountOfDay(7), expectSingle, $"{label} 第7天（非双灾难日）灾难数");
                    v.Eq(MainPlaying.GetDisasterCountOfDay(13), expectSingle, $"{label} 第13天（非双灾难日）灾难数");

                    if (isDisasterDay != null)
                    {
                        bool day28 = (bool)isDisasterDay.Invoke(null, new object[] { 28 });
                        v.Eq(day28, !settings.cancelLateExtraDisaster, $"{label} 第28天是否有灾难");
                    }
                }
            }
            finally
            {
                GameSettings.Current = original;
                mp.rentMultiplier = 1f;
                mp.InitRelicSlots();
                RegressionHarness.ResetArena();
            }
        }
    }
}
