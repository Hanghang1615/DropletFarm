using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// <b>本局</b>选中的流派 —— 决定这一局商店只刷哪些流派的内容<br/>
/// <br/>
/// <b>规则</b>：<br/>
/// · 已解锁流派数 ≤ <see cref="MaxSelectable"/> → <b>必须全选</b>（没得挑）；<br/>
/// · 已解锁流派数 &gt; <see cref="MaxSelectable"/> → <b>必须正好选 <see cref="MaxSelectable"/> 个</b>。<br/>
/// <br/>
/// <b>无类型永远通过</b>（<see cref="Tribe.None"/> 不受筛选影响），所以玩家不会因为
/// 「选的流派太少」而完全刷不出东西 —— 无流派植物 / 遗物一直在池子里。<br/>
/// <br/>
/// 选择会写进存档（<see cref="CodexManager.SetSelectedTribes"/>），下次开局沿用。
/// </summary>
public static class RunTribeSelection
{
    /// <summary>
    /// 最多同时选几个流派（后续看情况调整，改这一个常量即可）<br/>
    /// <b>3 个而不是 4 个</b>：池子窄一点，有用的内容才刷得出来（用户 2026-11-05 定）
    /// </summary>
    public const int MaxSelectable = 3;

    /// <summary>本局选中的流派（不含 <see cref="Tribe.None"/>）</summary>
    private static readonly List<Tribe> selected = new();

    /// <summary>是否已经为本局算过（避免每次查询都读档）</summary>
    private static bool ready;

    /// <summary>本局选中的流派（只读）</summary>
    public static IReadOnlyList<Tribe> Selected
    {
        get
        {
            EnsureReady();
            return selected;
        }
    }

    /// <summary>本局必须选几个（= min(已解锁流派数, <see cref="MaxSelectable"/>)）</summary>
    public static int RequiredCount =>
        Mathf.Min(PlayerProgress.UnlockedTribeCount, MaxSelectable);

    /// <summary>
    /// 玩家是否真的有得选<br/>
    /// false = 已解锁流派数 ≤ <see cref="MaxSelectable"/>，选择器应该只做展示
    /// </summary>
    public static bool NeedsPlayerChoice =>
        PlayerProgress.UnlockedTribeCount > MaxSelectable;

    // ==================================================================
    // 生命周期
    // ==================================================================

    /// <summary>
    /// 开新局时调用一次：按存档 / 默认规则算出本局流派
    /// </summary>
    public static void BeginRun()
    {
        ready = false;
        EnsureReady();
    }

    /// <summary>
    /// 让缓存失效：下次查询时按最新的解锁进度重算<br/>
    /// <b>解锁新流派后必须调</b>（<see cref="PlayerProgress.ReportVictory"/> 已经代调）。
    /// </summary>
    public static void Invalidate()
    {
        ready = false;
    }

    /// <summary>
    /// 惰性初始化：任何查询之前都保证 <see cref="selected"/> 已经算好<br/>
    /// <br/>
    /// <b>不只看 <see cref="ready"/>，还要校验数量</b>：解锁进度可能在两次开局之间变了
    /// （通关一次 → 多解锁一个流派），那时缓存里的选择就该作废。
    /// 只校验数量是安全的：<see cref="SetSelected"/> 提交后数量必定等于要求数，不会被误清。
    /// </summary>
    private static void EnsureReady()
    {
        int need = RequiredCount;

        if (ready && selected.Count == need) return;

        ready = true;

        selected.Clear();

        List<Tribe> unlocked = PlayerProgress.UnlockedTribes;

        //1) 优先沿用存档里的选择（必须是已解锁的，且数量正好）
        foreach (string name in CodexManager.Instance.GetSelectedTribes())
        {
            if (!System.Enum.TryParse(name, out Tribe t)) continue;
            if (t == Tribe.None) continue;
            if (!unlocked.Contains(t)) continue;      // 存档里是上次的、这次还没解锁（不会发生，但防一下）
            if (selected.Contains(t)) continue;

            selected.Add(t);
        }

        //2) 存档不合法 → 用默认（全部已解锁里的前 need 个）
        if (selected.Count != need)
        {
            selected.Clear();
            for (int i = 0; i < unlocked.Count && selected.Count < need; i++)
            {
                selected.Add(unlocked[i]);
            }
        }

        //3) 需要玩家选的时候，把「默认选择」也算合法，不主动写盘
    }

    // ==================================================================
    // 查询 / 修改
    // ==================================================================

    /// <summary>
    /// 某个流派在本局是否生效<br/>
    /// <see cref="Tribe.None"/> 永远生效
    /// </summary>
    public static bool IsActive(Tribe tribe)
    {
        if (tribe == Tribe.None) return true;

        EnsureReady();
        return selected.Contains(tribe);
    }

    /// <summary>
    /// 设置本局流派（会校验数量并写盘）<br/>
    /// 校验失败时什么都不改，返回 false
    /// </summary>
    public static bool SetSelected(IEnumerable<Tribe> tribes)
    {
        if (tribes == null) return false;

        List<Tribe> incoming = new();
        List<Tribe> unlocked = PlayerProgress.UnlockedTribes;

        foreach (Tribe t in tribes)
        {
            if (t == Tribe.None) continue;
            if (!unlocked.Contains(t)) return false;    // 没解锁的不能选
            if (incoming.Contains(t)) continue;

            incoming.Add(t);
        }

        if (incoming.Count != RequiredCount) return false;

        //按枚举清单的顺序存，保证「同样一组流派」存出来的顺序一致
        incoming.Sort((a, b) => Tribes.IndexOf(a).CompareTo(Tribes.IndexOf(b)));

        selected.Clear();
        selected.AddRange(incoming);
        ready = true;

        //写进存档，下次开局沿用
        List<string> names = new();
        foreach (Tribe t in selected) names.Add(t.ToString());
        CodexManager.Instance.SetSelectedTribes(names);

        return true;
    }

    /// <summary>
    /// 勾选 / 取消勾选一个流派（界面用）<br/>
    /// 取消到不足 <see cref="RequiredCount"/> 个时会被拒绝，返回 false
    /// </summary>
    public static bool Toggle(Tribe tribe)
    {
        if (tribe == Tribe.None) return false;
        if (!PlayerProgress.IsTribeUnlocked(tribe)) return false;

        EnsureReady();

        List<Tribe> next = new(selected);

        if (next.Contains(tribe))
        {
            if (next.Count <= RequiredCount) return false;   // 不能少于要求数量
            next.Remove(tribe);
        }
        else
        {
            if (next.Count >= RequiredCount) return false;   // 已满，要先取消别的
            next.Add(tribe);
        }

        return SetSelected(next);
    }
}
