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
        mp.relicSlotCapacity = MainPlaying.DifficultyBaseRelicSlotCount;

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
    /// 设置遗物栏位数量（背包遗物用）<br/>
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

    /// <summary>能否回收该遗物：目前只有「背包」有约束——额外栏位里还有遗物时不能回收</summary>
    public bool CanSellRelic(Relic relic)
    {
        if (relic == null) return false;

        if (relic.type != RelicType.Backpack) return true;

        for (int i = MainPlaying.BaseRelicSlotCount; i < relics.Length; i++)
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
    /// （每 2 天，与植物同步）、回归测试收尾<br/>
    /// 共 <see cref="MainPlaying.RelicProductSlotCount"/> 个，同屏保证不会出现相同的遗物
    /// </summary>
    public void RefreshRelicProductOnNewDay()
    {
        ClearRelicProducts();

        //这一批已经用掉的类型：保证同屏不重复
        HashSet<RelicType> usedThisBatch = new();

        for (int i = 0; i < MainPlaying.RelicProductSlotCount; i++)
        {
            GameObject productObj = Object.Instantiate(mp.RelicProductPrefab, mp.RelicProductParents);
            RectTransform rt = productObj.GetComponent<RectTransform>();
            //和植物商品一样横排，间距 200
            rt.anchoredPosition = new Vector2(
                RelicProductFirstPos.x + RelicProductGapX * i,
                RelicProductFirstPos.y);

            RelicProductUIControl uiCtrl = productObj.GetComponent<RelicProductUIControl>();

            //唯一遗物已拥有则不再刷出；同屏也不能重复
            Relic relic = RollRelicAvoidingDuplicates(usedThisBatch);
            usedThisBatch.Add(relic.type);

            uiCtrl.SetRelic(relic);
            mp.RelicProductUIs.Add(uiCtrl);
        }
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
