using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 玩家的<b>内容解锁进度</b><br/>
/// <br/>
/// <b>进度 = 已通关次数</b>（打完第 30 天、真正通关一次 +1）：<br/>
/// · 0：草类 / 花类 / 蘑菇类（初始三个流派）<br/>
/// · 1：+ 果类<br/>
/// · 2：+ 兰类<br/>
/// · 3、4…：以后每加一个流派就多一级（<see cref="Tribes.All"/> 追加即可，这里不用改）<br/>
/// <br/>
/// <b>为什么存「次数」而不是「每个植物是否解锁」</b>：
/// 解锁规则是代码逻辑，不是玩家状态。存一个整数，加新流派只要往
/// <see cref="Tribes.All"/> 末尾追加；存布尔表则每次加内容都要写迁移。
/// </summary>
public static class PlayerProgress
{
    /// <summary>全新玩家默认解锁几个流派（<see cref="Tribes.All"/> 的前 N 个）</summary>
    public const int InitialTribeCount = 3;

    /// <summary>进度上限 = 全部流派解锁完所需的通关次数</summary>
    public static int MaxProgress => Mathf.Max(0, Tribes.All.Count - InitialTribeCount);

    /// <summary>当前进度（已通关次数，已夹到 [0, MaxProgress]）</summary>
    public static int Progress
    {
        get
        {
            int raw = CodexManager.Instance.GetProgress();
            return Mathf.Clamp(raw, 0, MaxProgress);
        }
    }

    /// <summary>是否已经解锁全部流派</summary>
    public static bool IsMaxed => Progress >= MaxProgress;

    /// <summary>
    /// 已解锁流派的数量（<b>不分配 List</b>，给高频校验用）<br/>
    /// 等价于 <c>UnlockedTribes.Count</c>，但不建中间列表
    /// </summary>
    public static int UnlockedTribeCount
    {
        get
        {
            int limit = InitialTribeCount + Progress;
            return Mathf.Clamp(limit, 0, Tribes.All.Count);
        }
    }

    // ==================================================================
    // 流派解锁查询
    // ==================================================================

    /// <summary>
    /// 某个流派是否已解锁<br/>
    /// <see cref="Tribe.None"/> 永远为 true；未登记的流派也不拦（返回 true）
    /// </summary>
    public static bool IsTribeUnlocked(Tribe tribe)
    {
        if (tribe == Tribe.None) return true;

        int index = Tribes.IndexOf(tribe);
        if (index < 0) return true;   // 未登记的流派：不拦，避免以后加了流派忘了登记就玩不了

        return index < InitialTribeCount + Progress;
    }

    /// <summary>当前已解锁的流派（按 <see cref="Tribes.All"/> 的顺序，不含 <see cref="Tribe.None"/>）</summary>
    public static List<Tribe> UnlockedTribes
    {
        get
        {
            List<Tribe> result = new();
            int limit = InitialTribeCount + Progress;

            for (int i = 0; i < Tribes.All.Count && i < limit; i++)
            {
                result.Add(Tribes.All[i]);
            }
            return result;
        }
    }

    // ==================================================================
    // 进度推进
    // ==================================================================

    /// <summary>
    /// 本局真正通关（打完第 30 天）时调用，进度 +1（已满则不动）<br/>
    /// <br/>
    /// ⚠ <b>只能挂在 <c>reachedFinalDay</c> 上</b>，不能挂在「victory」上：
    /// 无尽模式里失败也会置 victory = true，那样会白送一级。
    /// </summary>
    /// <returns>是否真的提升了一级</returns>
    public static bool ReportVictory()
    {
        if (IsMaxed) return false;

        int next = Progress + 1;
        CodexManager.Instance.SetProgress(next);

        //解锁了新流派：上一个开局算好的流派选择已经过期，必须丢缓存重算。
        //否则回到主界面时 RequiredCount 变成 4、而缓存里还是上次的 3 个，
        //选择器会卡在「永远选不够」进不了游戏（用户 2026-11-05 报的 bug）。
        RunTribeSelection.Invalidate();

        return true;
    }

    /// <summary>
    /// 测试 / 调试用：把进度直接拉到最新（图鉴页面 Ctrl+Shift+U 会调）
    /// </summary>
    public static void UnlockEverything()
    {
        CodexManager.Instance.SetProgress(MaxProgress);
        RunTribeSelection.Invalidate();
    }
}
