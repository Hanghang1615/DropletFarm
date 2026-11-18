using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 遗物栏系统（从 <see cref="MainPlaying"/> 拆出）<br/>
/// <br/>
/// 负责：<br/>
/// · 遗物格子的生成与重排（栏位容量变化时）<br/>
/// · 遗物的放入 / 唯一性判定 / 回收（含二次确认）<br/>
/// · 商店里遗物商品的上架与换新<br/>
/// <br/>
/// <b>为什么是普通类而不是 MonoBehaviour：</b><br/>
/// 8 个 Unity 引用（<see cref="MainPlaying.RelicCellPrefab"/>、<see cref="MainPlaying.RelicParents"/>、
/// <see cref="MainPlaying.RelicProductUIs"/>、<see cref="MainPlaying.RelicSellConfirm"/>、
/// <see cref="MainPlaying.relicSlotCapacity"/> 等）序列化在 SampleScene 里，
/// 搬到别的组件会让场景绑定全部丢失。所以这里只搬「数据 + 逻辑」，Unity 引用一律通过 <see cref="mp"/> 读写。
/// </summary>
public class RelicShelf
{
    private readonly MainPlaying mp;

    public RelicShelf(MainPlaying owner)
    {
        mp = owner;
    }

    // ==================================================================
    // 数据
    // ==================================================================

    /// <summary>
    /// 遗物格子：下标对应格子，null 代表空格子<br/>
    /// 数组按上限（<see cref="MainPlaying.MaxRelicSlotCount"/>）分配，实际可用数量看
    /// <see cref="MainPlaying.relicSlotCapacity"/>
    /// </summary>
    public Relic[] relics = new Relic[MainPlaying.MaxRelicSlotCount];

    /// <summary>等待确认回收的遗物</summary>
    private Relic pendingSellRelic;

    // ==================================================================
    // 布局缓存
    // ==================================================================

    /// <summary>格子高度（与"使用除草剂"按钮一致）</summary>
    private const float RelicCellHeight = 50f;

    /// <summary>格子行距</summary>
    private const float RelicRowGap = 10f;

    /// <summary>第一个遗物商品的位置（与植物商品第一列对齐，摆在下方一行）</summary>
    private static readonly Vector2 RelicProductFirstPos = new(-350f, -60f);

    /// <summary>遗物商品之间的水平间距（植物商品也是 200）</summary>
    private const float RelicProductGapX = 200f;

    /// <summary>容器在"基础栏位数"下的原始 anchoredPosition，重排时以它作基准</summary>
    private Vector2 relicParentsBaseAnchoredPos;
    private bool relicParentsBaseCached;

    // ==================================================================
    // 格子生成与重排
    // ==================================================================

    /// <summary>
    /// 生成遗物格子（一排一个，竖直排列，中轴线对准上方按钮），初始都是空格子<br/>
    /// 格子按上限生成，实际显示几个由 <see cref="MainPlaying.relicSlotCapacity"/> 决定
    /// </summary>
    public void InitRelicSlots()
    {
        //清空旧格子
        foreach (var ui in mp.RelicUIs)
        {
            if (ui != null) Object.Destroy(ui.gameObject);
        }
        mp.RelicUIs.Clear();

        relics = new Relic[MainPlaying.MaxRelicSlotCount];
        mp.relicSlotCapacity = ComputeSlotCapacity();

        for (int i = 0; i < MainPlaying.MaxRelicSlotCount; i++)
        {
            GameObject cellObj = Object.Instantiate(mp.RelicCellPrefab, mp.RelicParents);

            RelicUIControl ui = cellObj.GetComponent<RelicUIControl>();
            ui.index = i;
            ui.SetRelic(null);  //空格子只显示方格
            mp.RelicUIs.Add(ui);
        }

        LayoutRelicSlots();
    }

    /// <summary>
    /// 按当前容量重排格子：多出来的格子隐藏，第一行位置保持不变，多出的行往下排<br/>
    /// 首行与上方"使用除草剂"按钮的间距由场景里 RelicParents 的 anchoredPosition 决定
    /// （当前 -335）
    /// </summary>
    private void LayoutRelicSlots()
    {
        if (mp.RelicParents == null) return;

        const float step = RelicCellHeight + RelicRowGap;

        if (!relicParentsBaseCached)
        {
            relicParentsBaseAnchoredPos = mp.RelicParents.anchoredPosition;
            relicParentsBaseCached = true;
        }

        float baseTopOffset = (MainPlaying.BaseRelicSlotCount - 1) / 2f * step;   //4格时的首行 y
        float curTopOffset = (mp.relicSlotCapacity - 1) / 2f * step;

        //容器整体下移，保证首行仍在原位置
        mp.RelicParents.anchoredPosition = new Vector2(
            relicParentsBaseAnchoredPos.x,
            relicParentsBaseAnchoredPos.y - (curTopOffset - baseTopOffset));

        for (int i = 0; i < mp.RelicUIs.Count; i++)
        {
            if (mp.RelicUIs[i] == null) continue;

            bool visible = i < mp.relicSlotCapacity;
            mp.RelicUIs[i].gameObject.SetActive(visible);

            if (!visible) continue;

            var rt = (RectTransform)mp.RelicUIs[i].transform;
            rt.anchoredPosition = new Vector2(0f, curTopOffset - i * step);
        }
    }

    /// <summary>
    /// 当前应有的栏位数 = 难度基础（4 + 难度额外）+ 背包加成 + 「额外遗物栏位」升级加成<br/>
    /// ⚠ 所有重算栏位的地方都必须走这里，否则背包 / 升级会互相覆盖。
    /// </summary>
    public int ComputeSlotCapacity()
    {
        int capacity = MainPlaying.DifficultyBaseRelicSlotCount;

        if (IsRelicOwned(RelicType.Backpack)) capacity += BackpackRelic.ExtraSlots;
        if (mp.Upgrades != null && mp.Upgrades.HasExtraRelicSlot) capacity += ShopUpgrades.ExtraSlotCount;

        return Mathf.Min(capacity, MainPlaying.MaxRelicSlotCount);
    }

    /// <summary>
    /// 按 <see cref="ComputeSlotCapacity"/> 重算栏位数（背包生效/失效、「额外遗物栏位」购买后调）<br/>
    /// 缩容时如果多出来的格子里还有遗物，会被 <see cref="SetRelicSlotCapacity"/> 拒绝
    /// </summary>
    public void RecomputeSlotCapacity()
    {
        SetRelicSlotCapacity(ComputeSlotCapacity());
    }

    /// <summary>
    /// 设置遗物栏位数量（背包遗物 / 商店升级用）<br/>
    /// 缩容时如果多出来的格子里还有遗物，拒绝缩容并返回 false
    /// </summary>
    public bool SetRelicSlotCapacity(int capacity)
    {
        capacity = Mathf.Clamp(capacity, MainPlaying.BaseRelicSlotCount, MainPlaying.MaxRelicSlotCount);

        if (capacity < mp.relicSlotCapacity && relics != null)
        {
            for (int i = capacity; i < relics.Length; i++)
            {
                if (relics[i] != null) return false;
            }
        }

        mp.relicSlotCapacity = capacity;
        LayoutRelicSlots();
        mp.Shop.UpdateShopUI();
        return true;
    }

    // ==================================================================
    // 放入 / 查询
    // ==================================================================

    /// <summary>是否还有空遗物格子</summary>
    public bool HasEmptyRelicSlot()
    {
        if (relics == null) return false;

        for (int i = 0; i < mp.relicSlotCapacity && i < relics.Length; i++)
        {
            if (relics[i] == null) return true;
        }

        return false;
    }

    /// <summary>把遗物放进第一个空格子，成功返回 true</summary>
    public bool AddRelic(Relic relic)
    {
        if (relic == null || relics == null) return false;

        //唯一遗物只能拥有一份
        if (relic.isUnique && IsRelicOwned(relic.type)) return false;

        for (int i = 0; i < mp.relicSlotCapacity && i < relics.Length; i++)
        {
            if (relics[i] != null) continue;

            relics[i] = relic;
            mp.RelicUIs[i].SetRelic(relic);
            relic.Activate();   //订阅事件，开始生效

            //图鉴：遗物被买下即解锁
            CodexManager.Instance.UnlockRelic(relic.type);

            //对局报告：「第x天 xx遗物被购买」
            GameStats.LogRelicBought(relic);

            mp.Shop.UpdateShopUI();
            return true;
        }

        return false;
    }

    /// <summary>
    /// 拖拽换位：把 <paramref name="from"/> 格子的遗物挪到 <paramref name="to"/> 格子<br/>
    /// · 目标格空着 → 直接挪过去；<br/>
    /// · 目标格有遗物 → 那一件（以及它后面的全部遗物）整体往后顺延一格，被拖的遗物占据它的位置。<br/>
    /// <br/>
    /// <b>实现方式</b>：把「有效格子里已有的遗物」看成一个<b>有序列表</b>，
    /// 先从列表里摘掉要拖的那件，再插到「目标格子原来那件遗物在列表里的位置」，
    /// 最后从 0 号格子开始紧凑写回。<br/>
    /// 紧凑写回会把空格子全部压到末尾 —— 这正是背包玩法想要的「把好遗物都挤到前面的格子」，
    /// 让玩家卖掉烂遗物之后能把背包也卖掉。
    /// </summary>
    /// <returns>真的挪动了返回 true</returns>
    public bool MoveRelic(int from, int to)
    {
        if (relics == null) return false;

        int capacity = Mathf.Clamp(mp.relicSlotCapacity, 0, relics.Length);

        if (from < 0 || from >= capacity) return false;
        if (to < 0 || to >= capacity) return false;
        if (from == to) return false;

        Relic moving = relics[from];
        if (moving == null) return false;

        //1) 目标位置 = to 之前有几件遗物（含 from 自己那份，因为它在「放之前」还占着位）
        int insertAt = 0;
        for (int i = 0; i < to; i++)
        {
            if (relics[i] != null) insertAt++;
        }

        //2) 收集当前顺序（跳过空格），把要拖的那件摘出来
        //⚠ 遍历整个数组而不是 capacity：极端情况下（容量收缩被拒绝的中间态）
        //   容量外面的格子里也可能有遗物，直接跳过会让它们被写回时丢掉
        List<Relic> order = new(relics.Length);
        for (int i = 0; i < relics.Length; i++)
        {
            if (i == from) continue;
            if (relics[i] == null) continue;

            order.Add(relics[i]);
        }

        order.Insert(Mathf.Clamp(insertAt, 0, order.Count), moving);

        //3) 紧凑写回（顺带把空格子压到末尾）
        for (int i = 0; i < relics.Length; i++) relics[i] = null;
        for (int i = 0; i < order.Count; i++) relics[i] = order[i];

        RefreshAllSlots();
        return true;
    }

    /// <summary>
    /// 把已有的遗物紧凑排到前面的格子，空格子全部压到末尾<br/>
    /// · 卖掉遗物后自动调用；<br/>
    /// · 拖拽换位（<see cref="MoveRelic"/>）也走同一套写回逻辑。<br/>
    /// 已经紧凑时直接返回，不做无谓的 UI 刷新。
    /// </summary>
    public void CompactRelics()
    {
        if (relics == null) return;

        List<Relic> order = new(relics.Length);

        for (int i = 0; i < relics.Length; i++)
        {
            if (relics[i] != null) order.Add(relics[i]);
        }

        //已经紧凑（前面没有空洞）就不用动
        bool changed = false;
        for (int i = 0; i < order.Count; i++)
        {
            if (relics[i] != order[i]) { changed = true; break; }
        }

        if (!changed) return;

        for (int i = 0; i < relics.Length; i++) relics[i] = null;
        for (int i = 0; i < order.Count; i++) relics[i] = order[i];

        RefreshAllSlots();
    }

    /// <summary>按 <see cref="relics"/> 重新刷一遍所有格子的显示（拖拽换位 / 紧凑后用）</summary>
    private void RefreshAllSlots()
    {
        for (int i = 0; i < mp.RelicUIs.Count && i < relics.Length; i++)
        {
            RelicUIControl ui = mp.RelicUIs[i];
            if (ui == null) continue;

            //SetRelic 内部会把 relic.index 同步成当前格子下标
            ui.SetRelic(relics[i]);
        }
    }

    /// <summary>是否已经拥有某类型的遗物</summary>
    public bool IsRelicOwned(RelicType type)
    {
        if (relics == null) return false;

        foreach (var r in relics)
        {
            if (r != null && r.type == type) return true;
        }

        return false;
    }
    /// <summary>当前已拥有的唯一遗物类型（商店不再刷出这些）</summary>
    public HashSet<RelicType> GetOwnedUniqueRelicTypes()
    {
        HashSet<RelicType> owned = new();
        if (relics == null) return owned;

        foreach (var r in relics)
        {
            if (r != null && r.isUnique) owned.Add(r.type);
        }

        return owned;
    }

    // ==================================================================
    // 回收
    // ==================================================================

    /// <summary>点击遗物：只记录待回收目标并弹出确认面板，不立刻回收</summary>
    public void RequestSellRelic(Relic relic)
    {
        if (relic == null) return;

        //背包会把栏位缩回4格，多出来的格子里有遗物时先不允许回收
        if (!CanSellRelic(relic))
        {
            mp.TipsText.text = "请先回收额外栏位中的遗物";
            return;
        }

        pendingSellRelic = relic;
        mp.RelicSellConfirm?.Show(relic);
    }

    /// <summary>
    /// 能否回收该遗物：目前只有「背包」有约束——<br/>
    /// 回收后栏位会缩回 <c>ComputeSlotCapacity() - ExtraSlots</c>，
    /// 只要那个数量以外的格子里还塞着遗物就不能回收（否则遗物会连同格子一起消失）。
    /// </summary>
    public bool CanSellRelic(Relic relic)
    {
        if (relic == null) return false;

        if (relic.type != RelicType.Backpack) return true;

        //回收背包后还能容下几格（注意背包自己仍占着一格，所以用当前容量减背包加成）
        int capacityAfterSell = Mathf.Max(
            MainPlaying.BaseRelicSlotCount,
            ComputeSlotCapacity() - BackpackRelic.ExtraSlots);

        for (int i = capacityAfterSell; i < relics.Length; i++)
        {
            if (relics[i] != null) return false;
        }

        return true;
    }

    /// <summary>确认回收：真正执行</summary>
    public void ConfirmSellRelic()
    {
        Relic target = pendingSellRelic;
        pendingSellRelic = null;

        if (target != null) SellRelic(target);
    }

    /// <summary>取消回收</summary>
    public void CancelSellRelic()
    {
        pendingSellRelic = null;
    }

    /// <summary>卖掉遗物，只返还 20% 金币</summary>
    public void SellRelic(Relic target)
    {
        if (target == null || relics == null) return;

        int i = target.index;
        if (i < 0 || i >= relics.Length || relics[i] != target) return;

        //兜底：确认面板可能已经开着（如快捷键），这里再检查一次
        if (!CanSellRelic(target)) return;

        int refund = target.SellPrice;
        mp.coin += refund;

        //对局报告：回收返还单独统计（**不计入遗物收益**）
        GameStats.AddRelicRefund(refund);
        GameStats.LogRelicSold(target);

        target.Deactivate();        //取消订阅，效果立即失效
        mp.Tooltip?.HideIfOwner(target);
        relics[i] = null;
        target.UI?.SetRelic(null);
        target.UI = null;
        target.index = -1;

        //卖掉后自动紧凑：把后面的遗物往前顶，空格子压到末尾
        //（否则卖完第 2 格，第 5 格的遗物仍卡在「背包额外栏位」里，背包永远卖不掉）
        CompactRelics();

        //⚠ 不再在屏幕左侧提示「卖掉XX，返还Y¥」：
        //那条文字在左中位置，一旦出现就会一直卡在那里没人清，玩家反馈很丑很没用。
        //这里主动清空，避免上一次操作留下的旧提示继续挂着；返还结果看左上角金币数就行。
        mp.TipsText.text = "";

        mp.UpdateUIs();
        mp.Shop.UpdateShopUI();
    }

    // ==================================================================
    // 商店里的遗物商品
    // ==================================================================

    /// <summary>抽遗物时要排除的类型 = 已拥有的唯一遗物 + 同屏已经占用的类型</summary>
    private HashSet<RelicType> BuildRelicExcludeSet(HashSet<RelicType> occupied)
    {
        HashSet<RelicType> exclude = GetOwnedUniqueRelicTypes();

        if (occupied != null)
        {
            foreach (var t in occupied) exclude.Add(t);
        }

        return exclude;
    }

    /// <summary>
    /// 抽一个不与 <paramref name="occupied"/> 重复的遗物（唯一遗物也会被避开）<br/>
    /// 极端情况下（可选遗物被排干净了）可能抽不出来，这里重试几次后兜底返回最后一次结果，<b>绝不返回 null</b>
    /// </summary>
    private Relic RollRelicAvoidingDuplicates(HashSet<RelicType> occupied)
    {
        Relic relic = null;

        for (int i = 0; i < 10; i++)
        {
            relic = RelicFactory.Instance.GetRandomRelic(BuildRelicExcludeSet(occupied));
            if (relic == null) continue;

            if (!occupied.Contains(relic.type)) return relic;
        }

        return relic ?? RelicFactory.Instance.GetRelic(RelicType.SmallDroplet);
    }

    /// <summary>清掉现有的全部遗物商品预制体</summary>
    private void ClearRelicProducts()
    {
        foreach (var ui in mp.RelicProductUIs)
        {
            if (ui != null) Object.Destroy(ui.gameObject);
        }

        mp.RelicProductUIs.Clear();
    }

    /// <summary>
    /// 重新上架遗物（没买走的也换新的）<br/>
    /// 调用时机：<see cref="MainPlaying.Init"/>（开局）、<see cref="MainPlaying.OneDayEnd"/> 的补货节点
    /// （每 2 天，与植物同步）<br/>
    /// 共 <see cref="MainPlaying.RelicProductSlotCount"/> 个，同屏保证不会出现相同的遗物
    /// </summary>
    public void RefreshRelicProductOnNewDay()
    {
        ClearRelicProducts();

        //这一批已经用掉的类型：保证同屏不重复
        HashSet<RelicType> usedThisBatch = new();

        for (int i = 0; i < RelicProductCount; i++)
        {
            RelicProductUIControl uiCtrl = SpawnRelicProduct(i, usedThisBatch);
            mp.RelicProductUIs.Add(uiCtrl);

            //⚠ 必须把刚抽到的类型记进「本批已用」，否则每个槽位都是独立摇的，
            //同屏可能出现两个完全一样的遗物（玩家反馈 2026-11-17：同时刷出两个背包）
            if (uiCtrl != null && uiCtrl.relic != null)
            {
                usedThisBatch.Add(uiCtrl.relic.type);
            }
        }
    }

    /// <summary>
    /// 当前应该上架几个遗物商品 = 基础 <see cref="MainPlaying.RelicProductSlotCount"/> 格
    /// + 「额外遗物商品」升级的加成
    /// </summary>
    public int RelicProductCount =>
        MainPlaying.RelicProductSlotCount
        + (mp.Upgrades != null && mp.Upgrades.HasExtraRelicProduct ? ShopUpgrades.ExtraProductCount : 0);

    /// <summary>
    /// 买了「额外遗物商品」升级后立刻补摆一个（不等补货日）<br/>
    /// 抽遗物时避开：已拥有的唯一遗物 + 当前屏上全部商品
    /// </summary>
    public void AddOneRelicProduct()
    {
        var products = mp.RelicProductUIs;
        if (products == null) return;

        //把现有商品（含已售出的）的类型全部避开
        HashSet<RelicType> occupied = new();
        for (int i = 0; i < products.Count; i++)
        {
            RelicProductUIControl ui = products[i];
            if (ui == null || ui.relic == null) continue;

            occupied.Add(ui.relic.type);
        }

        RelicProductUIControl added = SpawnRelicProduct(products.Count, occupied);
        products.Add(added);
    }

    /// <summary>在第 <paramref name="index"/> 个商品位实例化一个遗物商品（避开 <paramref name="occupied"/> 里的类型）</summary>
    private RelicProductUIControl SpawnRelicProduct(int index, HashSet<RelicType> occupied)
    {
        GameObject productObj = Object.Instantiate(mp.RelicProductPrefab, mp.RelicProductParents);
        RectTransform rt = productObj.GetComponent<RectTransform>();
        //和植物商品一样横排，间距 200
        rt.anchoredPosition = new Vector2(
            RelicProductFirstPos.x + RelicProductGapX * index,
            RelicProductFirstPos.y);

        RelicProductUIControl uiCtrl = productObj.GetComponent<RelicProductUIControl>();

        //唯一遗物已拥有则不再刷出；同屏也不能重复
        Relic relic = RollRelicAvoidingDuplicates(occupied);
        uiCtrl.SetRelic(relic);

        return uiCtrl;
    }

    /// <summary>
    /// 商店刷新时调用：<b>已经买走的保持"已售出"</b>（等补货日再补），<b>没买走的逐个换新</b><br/>
    /// 换新时会避开：已拥有的唯一遗物、已售出的商品、当前其他未售出商品 → 同屏永远不会重复
    /// </summary>
    public void RefreshRelicProductIfUnsold()
    {
        var products = mp.RelicProductUIs;

        //1) 已售出的商品原样保留，它们的类型也不能再被别的槽位抽到
        HashSet<RelicType> occupied = new();

        for (int i = 0; i < products.Count; i++)
        {
            RelicProductUIControl ui = products[i];
            if (ui == null) continue;
            if (!ui.isSold) continue;
            if (ui.relic == null) continue;

            occupied.Add(ui.relic.type);
        }

        //2) 未售出的槽位的旧类型也一起避开，保证换新后看得出变化
        for (int i = 0; i < products.Count; i++)
        {
            RelicProductUIControl ui = products[i];
            if (ui == null || ui.isSold || ui.relic == null) continue;

            occupied.Add(ui.relic.type);
        }

        //3) 逐个换新：每换一个就把新类型也记入 occupied，避免两个槽位换成同一个
        for (int i = 0; i < products.Count; i++)
        {
            RelicProductUIControl ui = products[i];
            if (ui == null || ui.isSold) continue;

            Relic relic = RollRelicAvoidingDuplicates(occupied);
            occupied.Add(relic.type);

            ui.SetRelic(relic);
        }
    }
}
