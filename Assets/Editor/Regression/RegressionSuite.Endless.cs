using System;
using System.Collections.Generic;
using UnityEngine;

namespace DropletFarm.EditorTools
{
    /// <summary>
    /// 无尽模式（M 组）<br/>
    /// 校验：
    /// - 租金表尾之后每期 ×1.5，且难度/遗物加成叠在 1.5 倍之上
    /// - 第 30 天通关后「进入无尽模式」可以继续玩
    /// - 无尽模式里交不起租仍然算通关
    /// - 灾难池抽空后能自动重装（不会永远刷不出灾难）
    /// - 每个灾难日固定 2 个灾难
    /// </summary>
    internal static partial class RegressionSuite
    {
        private static void EndlessModeBehaviour(Verifier v)
        {
            var mp = RegressionHarness.MP;
            if (mp == null) return;

            Difficulty original = GameSettings.Current;
            bool enabledBefore = GameStats.Enabled;

            try
            {
                //回归期间不开统计（避免写报告），这里只看逻辑
                GameStats.Enabled = false;
                GameSettings.Current = Difficulty.Normal;

                // ================= 1) 租金 1.5 倍 =================
                mp.rentMultiplier = 1f;

                int last = mp.GetRentCost(MainPlaying.FinalDay / MainPlaying.RentIntervalDays - 1);  // 第30天
                int next = mp.GetRentCost(MainPlaying.FinalDay / MainPlaying.RentIntervalDays);      // 第33天

                v.Eq(last, 10000, "第30天租金应为 10000");
                v.Eq(next, 15000, "第33天租金应为 10000×1.5 = 15000");

                int third = mp.GetRentCost(MainPlaying.FinalDay / MainPlaying.RentIntervalDays + 1); // 第36天
                v.Eq(third, 22500, "第36天租金应为 15000×1.5 = 22500");

                // ---- 遗物 +20% 要叠在 1.5 倍之上 ----
                //【实现用整数百分比】15000 × 120% = 18000；
                //如果用 float 15000×1.2f 会得到 18000.0007，被 CeilToInt 进位成 18001
                mp.rentMultiplier = 1.2f;
                v.Eq(mp.GetRentCost(MainPlaying.FinalDay / MainPlaying.RentIntervalDays),
                    18000, "带背包（+20%）时第33天应为 15000×1.2 = 18000");
                mp.rentMultiplier = 1f;

                // ---- 难度加成也要叠在 1.5 倍之上（噩梦后5次 +30%）----
                GameSettings.Current = Difficulty.Nightmare;
                float delta = GameSettings.CurrentSettings.RentDeltaFor(10, 10);
                v.Check(Mathf.Approximately(delta, 0.30f), $"噩梦模式后 5 次收租应 +30%，实际 {delta}");
                v.Eq(mp.GetRentCost(MainPlaying.FinalDay / MainPlaying.RentIntervalDays),
                    19500, "噩梦第33天应为 15000×1.3 = 19500");
                GameSettings.Current = Difficulty.Normal;

                // ================= 2) 第30天通关后进入无尽 =================
                RegressionHarness.ResetArena();
                mp.dayCount = 30;
                mp.coin = 20000;
                mp.endlessMode = false;
                mp.isGameOver = false;
                mp.OverView.SetActive(false);

                mp.OneDayEnd();   // 交第30天的租 10000 → 通关

                v.Eq(mp.isGameOver, true, "第30天交完租应进入结算");
                v.Eq(mp.endlessMode, false, "此时还没进无尽模式");
                v.Check(mp.OverText.text.Contains("恭喜通关"), $"结算文案应是通关，实际「{mp.OverText.text}」");
                v.Check(mp.EndlessButton != null && mp.EndlessButton.gameObject.activeSelf,
                    "第30天通关后应显示「进入无尽模式」按钮");

                // ---- 点进入无尽 ----
                mp.EnterEndlessModeButtonOnClick();

                v.Eq(mp.isGameOver, false, "进入无尽模式后应能继续玩");
                v.Eq(mp.endlessMode, true, "endlessMode 应置为 true");
                v.Eq(mp.OverView.activeSelf, false, "结算面板应关掉");
                v.Eq(mp.dayCount, 31, "天数应接着走到第 31 天");

                // ---- 无尽模式里第 31 天再结束一天，不应该又弹通关 ----
                mp.coin = 999999;
                mp.OneDayEnd();
                v.Eq(mp.isGameOver, false, "无尽模式里交了租就应该继续（不能重复判通关）");
                v.Eq(mp.dayCount, 32, "天数应继续推进");

                // ================= 3) 无尽模式里失败仍算通关 =================
                mp.dayCount = 33;          // 第33天租金 15000
                mp.coin = 0;
                mp.OneDayEnd();

                v.Eq(mp.isGameOver, true, "交不起租应该结束");
                v.Eq(mp.endlessMode, true, "仍然处于无尽模式");
                v.Check(mp.OverText.text.Contains("恭喜通关"), $"无尽模式失败文案应是通关，实际「{mp.OverText.text}」");

                //「坚持到第 X 天」在副标题 OverSubText 里（OverText 只有 500×100/字号64，装不下两行）
                v.Check(mp.OverSubText != null && mp.OverSubText.gameObject.activeSelf,
                    "无尽模式结算应显示副标题");
                if (mp.OverSubText != null)
                {
                    v.Check(mp.OverSubText.text.Contains("33"),
                        $"副标题应写坚持到第33天，实际「{mp.OverSubText.text}」");
                }

                // ================= 4) 灾难：无尽里每天 2 个 + 池子抽空自动重刷 =================
                v.Eq(MainPlaying.EndlessDisastersPerDisasterDay, 2, "无尽模式每个灾难日应为 2 个灾难");

                // ⚠ 此时 mp.endlessMode == true（上面刚验证过失败后仍然是无尽模式）
                v.Eq(MainPlaying.GetDisasterCountOfDay(7), 2, "无尽模式第7天应为 2 个灾难");
                v.Eq(MainPlaying.GetDisasterCountOfDay(13), 2, "无尽模式第13天应为 2 个灾难（平时只有 1 个）");

                // ---- 离开无尽模式后必须恢复成「只有第19/25/28天双灾难」----
                mp.endlessMode = false;
                GameSettings.Current = Difficulty.Normal;
                v.Eq(MainPlaying.GetDisasterCountOfDay(19), 2, "普通模式第19天应为 2 个灾难");
                v.Eq(MainPlaying.GetDisasterCountOfDay(25), 2, "普通模式第25天应为 2 个灾难");
                v.Eq(MainPlaying.GetDisasterCountOfDay(28), 2, "普通模式第28天应为 2 个灾难");
                v.Eq(MainPlaying.GetDisasterCountOfDay(7), 1, "普通模式第7天应为 1 个灾难");
                v.Eq(MainPlaying.GetDisasterCountOfDay(13), 1, "普通模式第13天应为 1 个灾难");

                // ---- 宝宝 / 简单模式永远 1 个 ----
                GameSettings.Current = Difficulty.Baby;
                v.Eq(MainPlaying.GetDisasterCountOfDay(19), 1, "宝宝模式第19天应为 1 个灾难");
                v.Eq(MainPlaying.GetDisasterCountOfDay(25), 1, "宝宝模式第25天应为 1 个灾难");

                GameSettings.Current = Difficulty.Easy;
                v.Eq(MainPlaying.GetDisasterCountOfDay(19), 1, "简单模式第19天应为 1 个灾难");
                v.Eq(MainPlaying.GetDisasterCountOfDay(28), 1, "简单模式第28天应为 1 个灾难");

                // ---- 无尽模式不受难度影响 ----
                mp.endlessMode = true;
                v.Eq(MainPlaying.GetDisasterCountOfDay(19), 2, "无尽 + 简单模式仍应为 2 个灾难");
                mp.endlessMode = false;
                GameSettings.Current = Difficulty.Normal;

                //把池子抽空，确认还能继续抽（以前会返回 null）
                int drained = 0;
                DisasterManager.Instance.ResetDisasters();
                while (DisasterManager.Instance.GetRandomDisaster() != null && drained < 200)
                {
                    drained++;
                }

                v.Check(drained >= 19, $"应该能抽出全部 19 个灾难（实际 {drained}）");

                DisasterBase afterDrain = DisasterManager.Instance.GetRandomDisaster();
                v.Check(afterDrain != null, "池子抽空后应能重新刷出灾难（不能返回 null）");

                // ---- 排除正在生效的灾难 ----
                DisasterManager.Instance.ResetDisasters();
                List<string> exclude = new();
                DisasterBase first = DisasterManager.Instance.GetRandomDisaster();
                if (first != null) exclude.Add(first.DisasterName);

                DisasterBase second = DisasterManager.Instance.GetRandomDisaster(exclude);
                v.Check(second != null, "排除一个之后仍应能抽到灾难");
                if (second != null && first != null)
                {
                    v.Check(second.DisasterName != first.DisasterName,
                        $"排除列表应生效（抽到了两个 {first.DisasterName}）");
                }

                v.Note($"租金 10000 → 15000 → 22500；灾难池可连抽 {drained} 个后自动重装");
            }
            finally
            {
                DisasterManager.Instance.ResetDisasters();
                GameSettings.Current = original;
                GameStats.Enabled = enabledBefore;
                RegressionHarness.ResetArena();
                RegressionHarness.MP.OverView?.SetActive(false);
            }
        }
    }
}
