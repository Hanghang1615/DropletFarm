using System;
using System.Collections.Generic;
using UnityEngine;

namespace DropletFarm.EditorTools
{
    /// <summary>
    /// 灾难剩余天数专项（J 组）<br/>
    /// 保证两件事：
    /// <list type="number">
    /// <item>描述里写的是「灾难剩余N天」（不再用「灾难持续N天」）</item>
    /// <item>N 每天正好少 1、不会出现 0、且归零那天灾难也已经消失</item>
    /// </list>
    /// </summary>
    internal static partial class RegressionSuite
    {
        /// <summary>所有非即时灾难都应该持续 3 天，只有「夺舍」是 2 天</summary>
        private const int DefaultPersistentDays = 3;

        private static void DisasterDurationMatchesDescription(Verifier v)
        {
            var mp = RegressionHarness.MP;
            if (mp == null) return;

            var types = new List<Type>();
            foreach (Type t in typeof(DisasterBase).Assembly.GetTypes())
            {
                if (typeof(DisasterBase).IsAssignableFrom(t) && !t.IsAbstract) types.Add(t);
            }
            types.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));

            int instantCount = 0;
            int persistentCount = 0;

            try
            {
                foreach (Type t in types)
                {
                    RegressionHarness.ResetArena();
                    RegressionHarness.ClearBoard();
                    ClearAllDisasters(mp);

                    var disaster = (DisasterBase)Activator.CreateInstance(t);

                    // ---- 即时灾难：不该写「持续N天」，也不该显示天数 ----
                    if (disaster.IsInstant)
                    {
                        instantCount++;
                        v.Eq(disaster.DurationDays, 0, $"{disaster.DisasterName} 是即时灾难，DurationDays 应为 0");
                        v.Check(disaster.Description.Contains("立即"),
                            $"{disaster.DisasterName} 是即时灾难，描述应用「立即」而不是持续天数（当前：{disaster.Description}）");
                        continue;
                    }

                    persistentCount++;

                    // ---- 描述改用「灾难剩余N天」，刚刷出来时等于 DurationDays ----
                    v.Check(disaster.DurationDays > 0,
                        $"{disaster.DisasterName} 是多日灾难，DurationDays 应大于 0");

                    v.Eq(disaster.DisplayRemainDays, disaster.DurationDays,
                        $"{disaster.DisasterName} 刚刷出来时的剩余天数应为 DurationDays({disaster.DurationDays})，实际 {disaster.DisplayRemainDays}");

                    v.Check(disaster.Description.Contains($"灾难剩余{disaster.DurationDays}天"),
                        $"{disaster.DisasterName} 描述里的天数与 DurationDays({disaster.DurationDays}) 不一致（当前：{disaster.Description}）");

                    v.Check(!disaster.Description.Contains("灾难持续"),
                        $"{disaster.DisasterName} 描述里还在用「灾难持续N天」，应改成「灾难剩余N天」：{disaster.Description}");

                    // ---- 实际可见天数 = DurationDays，且剩余天数每天正好少 1 ----
                    // 模拟真实节奏：灾难在第 6 天结束时刷出（此时 dayCount 已变 7），紧接着就是第 7 天开局
                    mp.dayCount = 7;
                    mp.coin = 999999;
                    mp.isGameOver = false;
                    mp.currentDisasters.Add(disaster);
                    disaster.Activate();
                    mp.OneDayStart();

                    int visibleDays = 0;
                    List<int> shownDays = new();

                    for (int step = 0; step <= DefaultPersistentDays + 2; step++)
                    {
                        if (mp.currentDisasters.Contains(disaster))
                        {
                            visibleDays++;
                            shownDays.Add(disaster.DisplayRemainDays);

                            //描述文字必须和 DisplayRemainDays 同步（玩家看到的就是这个）
                            v.Check(disaster.Description.Contains($"灾难剩余{disaster.DisplayRemainDays}天"),
                                $"{disaster.DisasterName} 第 {visibleDays} 天描述与 DisplayRemainDays({disaster.DisplayRemainDays}) 不同步（当前：{disaster.Description}）");
                        }

                        mp.coin = 999999;
                        mp.waterCount = 999;
                        mp.isGameOver = false;
                        mp.DoEndDay();
                    }

                    v.Eq(visibleDays, disaster.DurationDays,
                        $"{disaster.DisasterName} 实际可见 {visibleDays} 天，与描述的 {disaster.DurationDays} 天不符");

                    //倒计时序列必须是 DurationDays, DurationDays-1, …, 1（不能跳号、不能出现 0）
                    v.Eq(shownDays.Count, disaster.DurationDays,
                        $"{disaster.DisasterName} 可见天数记录到 {shownDays.Count} 条，应等于 {disaster.DurationDays}");

                    for (int i = 0; i < shownDays.Count; i++)
                    {
                        v.Eq(shownDays[i], disaster.DurationDays - i,
                            $"{disaster.DisasterName} 第 {i + 1} 天应显示剩余 {disaster.DurationDays - i} 天，实际 {shownDays[i]}");
                    }

                    if (mp.currentDisasters.Contains(disaster))
                    {
                        disaster.End();
                        mp.currentDisasters.Remove(disaster);
                    }
                }
            }
            finally
            {
                RegressionHarness.ResetArena();
                ClearAllDisasters(mp);
                DisasterManager.Instance.ResetDisasters();
            }

            v.Check(instantCount == 4, $"即时灾难应有 4 个，实际 {instantCount}");
            v.Note($"即时 {instantCount} 个（不显示天数）；多日 {persistentCount} 个（倒计时 {DefaultPersistentDays}→1，夺舍 2→1）");
        }

        /// <summary>把场上正在生效的灾难全部正常结束掉</summary>
        private static void ClearAllDisasters(MainPlaying mp)
        {
            foreach (var disaster in new List<DisasterBase>(mp.currentDisasters))
            {
                if (disaster != null) disaster.End();
            }
            mp.currentDisasters.Clear();
        }
    }
}
