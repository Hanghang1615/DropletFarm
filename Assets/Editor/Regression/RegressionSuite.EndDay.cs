using UnityEngine;

namespace DropletFarm.EditorTools
{
    /// <summary>
    /// 「结束今天」租金不足确认框（I 组）
    /// </summary>
    internal static partial class RegressionSuite
    {
        /// <summary>
        /// 校验 <see cref="MainPlaying.EndDayButtonOnClick"/> 的二次确认：
        /// - 不是收租日 / 金币足够 → 不弹窗，直接结束
        /// - 收租日且金币不足 → 弹窗，且不推进天数
        /// - 取消 → 留在今天；确定 → 真的结束（并因交不起租失败）
        /// </summary>
        private static void EndDayConfirmBehaviour(Verifier v)
        {
            var mp = RegressionHarness.MP;
            if (mp == null) return;

            v.Check(mp.EndDayConfirm != null, "场景里没绑定 EndDayConfirm 面板");
            if (mp.EndDayConfirm == null) return;

            Difficulty original = GameSettings.Current;
            GameSettings.Current = Difficulty.Normal;

            try
            {
                // ---- 不是收租日：钱再少也不该弹 ----
                PrepareDay(mp, day: 1, coin: 0);
                int rent1 = mp.GetRentCostOfDay(1);
                v.Eq(rent1, 0, "第1天不应该有租金（GetRentCostOfDay）");

                mp.EndDayButtonOnClick();
                v.Eq(mp.EndDayConfirm.gameObject.activeSelf, false, "第1天金币不足不该弹窗");
                v.Eq(mp.dayCount, 2, "第1天应正常结束");
                v.Eq(mp.isGameOver, false, "第1天不该游戏结束");

                // ---- 收租日 + 钱足够：不该弹，正常扣租 ----
                PrepareDay(mp, day: 6, coin: 99999);
                int rent6 = mp.GetRentCostOfDay(6);
                v.Check(rent6 > 0, $"第6天应该有租金（实际 {rent6}）");

                int coinBefore = mp.coin;
                mp.EndDayButtonOnClick();
                v.Eq(mp.EndDayConfirm.gameObject.activeSelf, false, "金币足够时不该弹窗");
                v.Eq(mp.dayCount, 7, "金币足够时应正常结束");
                v.Eq(coinBefore - mp.coin, rent6, "扣掉的租金应与 GetRentCostOfDay 一致");

                // ---- 收租日 + 钱不够：弹窗，且天数不推进 ----
                PrepareDay(mp, day: 9, coin: rent6 - 1);
                mp.EndDayButtonOnClick();
                v.Eq(mp.EndDayConfirm.gameObject.activeSelf, true, "金币不足时应弹窗");
                v.Eq(mp.dayCount, 9, "弹窗时不该推进天数");
                v.Eq(mp.isGameOver, false, "弹窗时不该直接判负");
                v.Check(mp.EndDayConfirm.TipText != null && mp.EndDayConfirm.TipText.text.Contains("不够缴纳租金"),
                    "弹窗文案应包含「不够缴纳租金」");

                // ---- 取消：留在今天 ----
                mp.EndDayConfirm.CancelOnClick();
                v.Eq(mp.EndDayConfirm.gameObject.activeSelf, false, "取消后应关闭弹窗");
                v.Eq(mp.dayCount, 9, "取消后应留在今天");
                v.Eq(mp.isGameOver, false, "取消后不该游戏结束");

                // ---- ESC 也能取消 ----
                mp.EndDayButtonOnClick();
                v.Eq(mp.EndDayConfirm.gameObject.activeSelf, true, "再次点击应再次弹窗");
                mp.CancelPendingAction();
                v.Eq(mp.EndDayConfirm.gameObject.activeSelf, false, "ESC 应关闭弹窗");
                v.Eq(mp.dayCount, 9, "ESC 后应留在今天");

                // ---- 确认：真的结束今天，并因交不起租失败 ----
                mp.EndDayButtonOnClick();
                mp.EndDayConfirm.ConfirmOnClick();
                v.Eq(mp.EndDayConfirm.gameObject.activeSelf, false, "确定后应关闭弹窗");
                v.Eq(mp.dayCount, 10, "确定后应结束今天");
                v.Eq(mp.isGameOver, true, "交不起租应判定游戏失败");
                v.Eq(mp.OverText.text, "游戏失败!", "结束画面上应显示游戏失败");
            }
            finally
            {
                mp.EndDayConfirm?.Hide();
                mp.OverView?.SetActive(false);
                GameSettings.Current = original;
                RegressionHarness.ResetArena();
            }
        }

        /// <summary>把场地摆到指定的天数/金币，并清掉可能残留的状态</summary>
        private static void PrepareDay(MainPlaying mp, int day, int coin)
        {
            RegressionHarness.ResetArena(coin: coin);
            mp.dayCount = day;
            mp.isGameOver = false;
            mp.OverView.SetActive(false);
            mp.EndDayConfirm.Hide();
        }
    }
}
