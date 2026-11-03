using System;
using System.Collections.Generic;
using UnityEngine;

namespace DropletFarm.EditorTools
{
    /// <summary>
    /// 回归测试用例集合（第一部分）<br/>
    /// - A 组：静态自检（所有类型都能正常造出来）
    /// - B 组：全部遗物 × 完整日循环
    /// - C 组：全部灾难 × 完整日循环 + 事件订阅回收
    /// </summary>
    internal static partial class RegressionSuite
    {
        /// <summary>
        /// 全部用例（按执行顺序）。新增测试请往这里加。
        /// </summary>
        public static List<CaseDefinition> AllCases()
        {
            return new List<CaseDefinition>
            {
                // ---- A 静态自检 ----
                new("A1 植物类型全量实例化", PlantTypesCreatable),
                new("A2 遗物类型全量实例化", RelicTypesCreatable),

                // ---- B/C 冒烟 ----
                new("B1 全部遗物 × 日循环", AllRelicsSmoke),
                new("C1 全部灾难 × 日循环 + 订阅回收", AllDisastersSmoke),

                // ---- D 网格一致性 ----
                new("D1 随机操作 200 步 · 网格一致性", RandomOperationsConsistency),

                // ---- E 叶子伞专项 ----
                new("E1 叶子伞 · 基础替死规则", LeafUmbrellaBasics),
                new("E2 叶子伞 · 与死亡植物联动", LeafUmbrellaVsDeathPlants),
                new("E3 叶子伞 · 与灾难联动", LeafUmbrellaVsDisasters),
                new("E4 叶子伞 · 高压连锁不崩", LeafUmbrellaStress),

                // ---- F 数值回归 ----
                new("F1 月见花 · 保留永久加成", MoonbloomKeepsBonuses),
                new("F2 开心小花 · 每株每天一次", HappyFlowerOncePerPlantPerDay),

                // ---- G 长时间 ----
                new("G1 25 天真实节奏", FullPlaythrough),

                // ---- H 难度系统 ----
                new("H1 五档难度数值自检", DifficultyNumbers),

                // ---- I 结束今天确认 ----
                new("I1 结束今天 · 租金不足弹窗", EndDayConfirmBehaviour),

                // ---- J 灾难持续天数 ----
                new("J1 灾难剩余天数倒计时 × 描述一致", DisasterDurationMatchesDescription),

                // ---- K Ctrl 长按一键浇水 ----
                new("K1 Ctrl 长按 · 一键浇水节流与停止", AutoWaterHoldBehaviour),

                // ---- L 对局报告 ----
                new("L1 对局报告 · 合并/截断/文案", ReportAggregation),

                // ---- M 无尽模式 ----
                new("M1 无尽模式 · 租金1.5倍/失败算通关/灾难池重装", EndlessModeBehaviour),
            };
        }

        // ==================================================================
        // A 组：静态自检
        // ==================================================================

        private static void PlantTypesCreatable(Verifier v)
        {
            int count = 0;

            foreach (PlantType type in Enum.GetValues(typeof(PlantType)))
            {
                Plant plant = null;
                try
                {
                    plant = PlantFactory.Instance.GetPlant(type);
                }
                catch (Exception ex)
                {
                    v.Check(false, $"{type} 实例化抛 {ex.GetType().Name}");
                    continue;
                }

                v.Check(plant != null, $"{type} 实例化返回 null");
                if (plant == null) continue;

                v.Check(plant.type == type, $"{type} 的 type 字段是 {plant.type}");
                v.Check(!string.IsNullOrEmpty(plant.name), $"{type} 名字为空");
                v.Check(!string.IsNullOrEmpty(plant.Description), $"{type} 描述为空");
                v.Check(plant.growthTime >= 1, $"{type} 成长值 {plant.growthTime} < 1");
                v.Check(plant.coin >= 0, $"{type} 金币为负");
                v.Check(plant.price >= 0, $"{type} 售价为负");
                count++;
            }

            v.Note($"共 {count} 种植物");
        }

        private static void RelicTypesCreatable(Verifier v)
        {
            int count = 0;

            foreach (RelicType type in Enum.GetValues(typeof(RelicType)))
            {
                Relic relic = null;
                try
                {
                    relic = RelicFactory.Instance.GetRelic(type);
                }
                catch (Exception ex)
                {
                    v.Check(false, $"{type} 实例化抛 {ex.GetType().Name}");
                    continue;
                }

                v.Check(relic != null, $"{type} 实例化返回 null");
                if (relic == null) continue;

                v.Check(relic.type == type, $"{type} 的 type 字段是 {relic.type}");
                v.Check(!string.IsNullOrEmpty(relic.name), $"{type} 名字为空");
                v.Check(!string.IsNullOrEmpty(relic.Description), $"{type} 描述为空");
                v.Check(!string.IsNullOrEmpty(relic.DisplayDescription), $"{type} DisplayDescription 为空");
                v.Check(relic.price >= 0, $"{type} 售价为负");
                v.Check(relic.SellPrice >= 0, $"{type} 回收价为负");
                v.Check(!string.IsNullOrEmpty(relic.SellRewardText), $"{type} SellRewardText 为空");

                //唯一遗物必须靠 DisplayDescription 自动加 [唯一]，不该自己手写
                if (relic.isUnique)
                {
                    v.Check(relic.DisplayDescription.StartsWith("[唯一]"), $"{type} 唯一但描述没有 [唯一] 前缀");
                    v.Check(!relic.Description.StartsWith("[唯一]"), $"{type} 自己手写了 [唯一]（会显示两次）");
                }
                count++;
            }

            v.Note($"共 {count} 个遗物");
        }

        // ==================================================================
        // B 组：全部遗物 × 日循环
        // ==================================================================

        private static void AllRelicsSmoke(Verifier v)
        {
            var mp = RegressionHarness.MP;
            if (mp == null) { v.Check(false, "MainPlaying 为空"); return; }

            int count = 0;

            foreach (RelicType type in Enum.GetValues(typeof(RelicType)))
            {
                RegressionHarness.ResetArena();
                RegressionHarness.BuildBaselineBoard();

                Relic relic = RelicFactory.Instance.GetRelic(type);
                if (relic == null) { v.Check(false, $"{type} 造不出来"); continue; }

                if (!mp.AddRelic(relic))
                {
                    v.Check(false, $"{type} 加不到遗物栏");
                    continue;
                }

                //完整走一天：日活动 + 逐株成熟 + 死一株 + 再走一天
                RegressionHarness.PublishDayCycle();
                RegressionHarness.MatureAllOnce();
                RegressionHarness.KillOnePlant();
                RegressionHarness.PublishDayCycle();

                //回收：Deactivate 必须把所有订阅清掉
                mp.SellRelic(relic);
                v.Check(!mp.IsRelicOwned(type), $"{type} 回收后仍被视为拥有");
                v.Check(relic.UI == null, $"{type} 回收后 UI 未解绑");

                count++;
            }

            v.Note($"共 {count} 个遗物");
        }

        // ==================================================================
        // C 组：全部灾难 × 日循环 + 订阅回收
        // ==================================================================

        private static void AllDisastersSmoke(Verifier v)
        {
            var mp = RegressionHarness.MP;
            if (mp == null) { v.Check(false, "MainPlaying 为空"); return; }

            //灾难池是「抽一个少一个」，先装满再逐个测
            DisasterManager.Instance.ResetDisasters();
            var allDisasters = new List<DisasterBase>(DisasterManager.Instance.disasterList);

            RegressionHarness.ResetArena();
            v.Check(RegressionHarness.FindLeakedDisasters().Count == 0, "测试开始前就有灾难残留订阅");

            foreach (DisasterBase disaster in allDisasters)
            {
                RegressionHarness.ResetArena();
                RegressionHarness.BuildBaselineBoard();

                mp.currentDisasters.Add(disaster);
                disaster.Activate();

                //多日灾难需要跨过 3 天才会自然结束，这里走 5 轮
                for (int day = 0; day < 5; day++)
                {
                    RegressionHarness.PublishDayCycle();
                    RegressionHarness.MatureAllOnce();
                }

                //兜底：还没自己结束就手动收尾
                if (mp.currentDisasters.Contains(disaster)) disaster.End();

                //⚠ 这里不能用「订阅总数」判断泄漏：场上的植物自己也会订阅事件，
                //  只能检查「还有没有 DisasterBase 实例挂着」（见 FindLeakedDisasters）
                var leaked = RegressionHarness.FindLeakedDisasters();
                v.Check(leaked.Count == 0,
                    $"{disaster.DisasterName} 结束后仍有订阅: {string.Join(", ", leaked)}");

                RegressionHarness.ClearBoard();
            }

            mp.currentDisasters.Clear();
            DisasterManager.Instance.ResetDisasters();

            v.Note($"共 {allDisasters.Count} 个灾难");
        }
    }
}
