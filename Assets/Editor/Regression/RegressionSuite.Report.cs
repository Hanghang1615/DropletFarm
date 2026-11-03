using System;
using System.Collections.Generic;
using UnityEngine;

namespace DropletFarm.EditorTools
{
    /// <summary>
    /// 对局报告（L 组）<br/>
    /// 校验内容<b>纯逻辑</b>，不真的写文件（避免污染报告目录）
    /// </summary>
    internal static partial class RegressionSuite
    {
        /// <summary>
        /// 校验对局报告：
        /// - 文件名格式 <c>dropletFarm年_月_日_时_分_秒</c>
        /// - 同类型合并统计（两株金银花算一个）
        /// - 植物前 10 / 遗物前 5 / 赚水不截断
        /// - 「最赚钱」在植物与遗物之间取大
        /// - 消费统计、交租记录、事件文案
        /// - txt 的段落齐全
        /// </summary>
        private static void ReportAggregation(Verifier v)
        {
            var mp = RegressionHarness.MP;
            if (mp == null) return;

            //这个用例必须开着统计；跑完还原成关闭（回归期间不写报告）
            bool enabledBefore = GameStats.Enabled;

            try
            {
                GameStats.Enabled = true;
                GameStats.Reset();

                // ---- 1) 文件名格式 ----
                DateTime sample = new(2026, 11, 1, 13, 26, 31);
                v.Eq(GameReportWriter.BuildBaseName(sample), "dropletFarm2026_11_1_13_26_31",
                    "文件名应为 dropletFarm2026_11_1_13_26_31");

                // ---- 2) 同类型合并（金额给高，保证不会被后面注入的挤掉） ----
                GameStats.AddPlantCoin(PlantType.Honeysuckle, 300);
                GameStats.AddPlantCoin(PlantType.Honeysuckle, 200);
                GameStats.AddPlantCoin(PlantType.FumeShroom, 9);

                // ---- 3) 植物前 10 截断（塞 12 种） ----
                int injected = 0;
                foreach (PlantType t in Enum.GetValues(typeof(PlantType)))
                {
                    if (t == PlantType.Honeysuckle || t == PlantType.FumeShroom) continue;
                    if (injected >= 12) break;

                    GameStats.AddPlantCoin(t, 100 + injected);
                    injected++;
                }

                // ---- 4) 遗物前 5 截断（塞 7 种） ----
                int relicInjected = 0;
                foreach (RelicType t in Enum.GetValues(typeof(RelicType)))
                {
                    if (relicInjected >= 7) break;
                    GameStats.AddRelicCoin(t, 200 + relicInjected);
                    relicInjected++;
                }

                // ---- 5) 赚水不截断（塞 6 种） ----
                int waterInjected = 0;
                foreach (RelicType t in Enum.GetValues(typeof(RelicType)))
                {
                    if (waterInjected >= 6) break;
                    GameStats.AddRelicWater(t, 3 + waterInjected);
                    waterInjected++;
                }

                // ---- 6) 生长 / 成熟归属 ----
                Plant fakePlant = PlantFactory.Instance.GetPlant(PlantType.RainShroom);
                Plant fakeTarget = PlantFactory.Instance.GetPlant(PlantType.FumeShroom);
                for (int i = 0; i < 4; i++) GameStats.AddGrowth(fakePlant, fakeTarget);
                for (int i = 0; i < 2; i++) GameStats.AddMaturity(fakePlant, fakeTarget);

                Relic fakeRelic = RelicFactory.Instance.GetRelic(RelicType.FruitBasket);
                for (int i = 0; i < 3; i++) GameStats.AddGrowth(fakeRelic, fakeTarget);

                // ---- 7) 消费 / 交租 / 事件 ----
                GameStats.AddPlantSpend(12);
                GameStats.AddPlantSpend(20);
                GameStats.CancelPlantSpend(20);      //买了又取消，应该被撤销
                GameStats.AddRefreshSpend(2);
                GameStats.AddHerbicideSpend(10);
                GameStats.AddRelicSpend(15);
                GameStats.AddRelicRefund(3);
                GameStats.LogRent(6, 500, 10, 490);
                GameStats.LogRent(9, 400, 20, 380);
                GameStats.LogDisaster("干旱");

                // ---- 8) 汇总 ----
                RunReport report = GameStats.BuildReport(victory: false, endDay: 12, coinAtEnd: 5, shortfall: 55);

                //同类型合并后应该是 500，而不是两笔分开
                StatRecord honey = report.plantCoinTop.Find(s => s.id == PlantType.Honeysuckle.ToString());
                v.Check(honey != null, "金银花应该出现在植物收益排行里");
                if (honey != null) v.Eq(honey.amount, 500, "两株金银花的收益应合并成 500");

                //同一类型不能重复出现两条
                int honeyCount = report.plantCoinTop.FindAll(s => s.id == PlantType.Honeysuckle.ToString()).Count;
                v.Eq(honeyCount, 1, "同一类植物在排行里只能出现一次");

                v.Eq(report.plantCoinTop.Count, 10, "植物收益排行应截断到前 10");
                v.Eq(report.relicCoinTop.Count, 5, "遗物收益排行应截断到前 5");
                v.Eq(report.relicWaterRank.Count, 6, "遗物赚水排行不应截断（6 种就写 6 种）");

                //排序：降序
                bool descending = true;
                for (int i = 1; i < report.plantCoinTop.Count; i++)
                {
                    if (report.plantCoinTop[i].amount > report.plantCoinTop[i - 1].amount) descending = false;
                }
                v.Check(descending, "植物收益排行应按收益降序");

                //最赚钱：植物最高 500 > 遗物最高 206，应该选植物
                v.Eq(report.topEarnerKind, ReportKinds.StatPlant, "植物收益更高时应选植物作为「最赚钱」");
                v.Eq(report.topEarnerAmount, 500, "最赚钱金额应为 500");

                //消费
                v.Eq(report.spend.plantCount, 1, "买了又取消的那笔应被撤销（只剩 1 笔）");
                v.Eq(report.spend.plantCoin, 12, "植物消费应为 12");
                v.Eq(report.spend.refreshCount, 1, "刷新次数应为 1");
                v.Eq(report.spend.herbicideCount, 1, "除草剂次数应为 1");
                v.Eq(report.spend.relicRefundCoin, 3, "遗物回收返还应为 3");

                //交租
                v.Eq(report.rents.Count, 2, "应该记录 2 次交租");
                if (report.rents.Count == 2)
                {
                    v.Eq(report.rents[0].day, 6, "第 1 条交租应是第 6 天");
                    v.Eq(report.rents[0].coinBefore, 500, "交租前金币应记录");
                    v.Eq(report.rents[0].rent, 10, "租金应记录");
                    v.Eq(report.rents[0].coinAfter, 490, "交租后金币应记录");
                }
                v.Eq(report.spend.rentCoin, 30, "总租金应为 10 + 20 = 30");

                //事件
                v.Check(report.events.Count > 0, "应该有灾难事件");
                if (report.events.Count > 0)
                {
                    v.Check(report.events[report.events.Count - 1].text.Contains("干旱"),
                        "事件文案应含灾难名");
                }

                //生长/成熟
                StatRecord growthTop = report.plantGrowthTop.Count > 0 ? report.plantGrowthTop[0] : null;
                v.Check(growthTop != null && growthTop.amount == 4, "雨菇的生长归属应为 4 次");

                StatRecord matureTop = report.plantMatureTop.Count > 0 ? report.plantMatureTop[0] : null;
                v.Check(matureTop != null && matureTop.amount == 2, "雨菇的成熟归属应为 2 次");

                StatRecord relicGrowth = report.relicGrowthTop.Count > 0 ? report.relicGrowthTop[0] : null;
                v.Check(relicGrowth != null && relicGrowth.amount == 3, "果篮的遗物生长归属应为 3 次");

                // ---- 9) txt 段落齐全 ----
                string txt = GameReportText.Build(report);

                v.Check(txt.Contains("Droplet Farm 对局报告"), "txt 应含标题");
                v.Check(txt.Contains("结果：失败"), "txt 应含失败结论");
                v.Check(txt.Contains("失败于第 12 天"), "txt 应含失败天数");
                v.Check(txt.Contains("还差 55¥"), "txt 应含还差多少钱");
                v.Check(txt.Contains("收益总结"), "txt 应含收益总结");
                v.Check(txt.Contains("植物收益排行"), "txt 应含植物收益排行");
                v.Check(txt.Contains("遗物收益排行"), "txt 应含遗物收益排行");
                v.Check(txt.Contains("遗物赚水排行"), "txt 应含遗物赚水排行");
                v.Check(txt.Contains("生长排行（植物"), "txt 应含植物生长排行");
                v.Check(txt.Contains("成熟排行（植物"), "txt 应含植物成熟排行");
                v.Check(txt.Contains("生长排行（遗物"), "txt 应含遗物生长排行");
                v.Check(txt.Contains("交租记录"), "txt 应含交租记录");
                v.Check(txt.Contains("消费统计"), "txt 应含消费统计");
                v.Check(txt.Contains("事件记录"), "txt 应含事件记录");

                // ---- 10) 胜利版本 ----
                RunReport win = GameStats.BuildReport(victory: true, endDay: 30, coinAtEnd: 1200, surplus: 1200);
                string winTxt = GameReportText.Build(win);
                v.Check(winTxt.Contains("结果：胜利"), "胜利报告应写「结果：胜利」");
                v.Check(winTxt.Contains("通关天数：第 30 天"), "胜利报告应写通关天数");
                v.Check(winTxt.Contains("1200"), "胜利报告应写多出来的钱");
                v.Eq(win.shortfall, 0, "胜利时 shortfall 应为 0");

                // ---- 11) 遗物比植物赚得多时，最赚钱应选遗物 ----
                GameStats.Reset();
                GameStats.AddPlantCoin(PlantType.FumeShroom, 10);
                GameStats.AddRelicCoin(RelicType.CoinMagnet, 99);

                RunReport relicWin = GameStats.BuildReport(victory: false, endDay: 6, coinAtEnd: 0, shortfall: 10);
                v.Eq(relicWin.topEarnerKind, ReportKinds.StatRelic, "遗物收益更高时应选遗物作为「最赚钱」");
                v.Eq(relicWin.topEarnerAmount, 99, "最赚钱金额应为 99");

                // ---- 12) 交不起的那次租也要进记录，但不计入总租金 ----
                GameStats.Reset();
                GameStats.LogRent(12, 5, 60, 5, paid: false);

                RunReport unpaid = GameStats.BuildReport(victory: false, endDay: 12, coinAtEnd: 5, shortfall: 55);
                v.Eq(unpaid.rents.Count, 1, "交不起的那次租也应该被记录");
                v.Eq(unpaid.spend.rentCoin, 0, "没交上的租不应该算进总租金支出");
                v.Check(GameReportText.Build(unpaid).Contains("没交上"), "txt 应标明这笔租没交上");

                // ---- 13) 无尽模式报告 ----
                v.Eq(report.endless, false, "普通模式报告 endless 应为 false");
                v.Check(txt.Contains("无尽模式：否"), "普通模式 txt 应写「无尽模式：否」");

                RunReport endlessReport = GameStats.BuildReport(
                    victory: true, endDay: 45, coinAtEnd: 120, shortfall: 0, surplus: 120, endless: true);
                string endlessTxt = GameReportText.Build(endlessReport);

                v.Eq(endlessReport.endless, true, "无尽模式报告 endless 应为 true");
                v.Check(endlessTxt.Contains("无尽模式：是"), "无尽 txt 应写「无尽模式：是」");
                v.Check(endlessTxt.Contains("结果：通关（无尽模式）"), "无尽 txt 应写「结果：通关（无尽模式）」");
                v.Check(endlessTxt.Contains("坚持到第 45 天"), "无尽 txt 应写坚持到第 45 天");

                v.Note($"植物 {report.plantCoinTop.Count} 条 / 遗物 {report.relicCoinTop.Count} 条" +
                       $" / 赚水 {report.relicWaterRank.Count} 条 / 事件 {report.events.Count} 条");
            }
            finally
            {
                GameStats.Reset();
                GameStats.Enabled = enabledBefore;
            }
        }
    }
}
