using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 商店系统（从 <see cref="MainPlaying"/> 拆出）<br/>
/// <br/>
/// 负责：<br/>
/// · 植物商品上架 / 刷新 / 除草剂买卖<br/>
/// · 商店售价换算（含灾难「涨价」倍率与难度加成）<br/>
/// · 「买了植物还没放下」「选了除草剂还没用」这两个中间状态<br/>
/// · 商店左上角的补货提示、屏幕顶端的「按 ESC 取消」提示<br/>
/// · 遗物商品的可购买状态刷新<br/>
/// <br/>
/// <b>为什么是普通类而不是 MonoBehaviour：</b><br/>
/// 商店的 13 个 Unity 引用（<see cref="MainPlaying.ShopView"/> 等）必须留在 <see cref="MainPlaying"/>
/// 上才能被场景序列化；如果把这些字段搬到另一个组件，场景里 20 多处 Inspector 绑定会全部丢失。
/// 所以这里只搬「运行期状态 + 逻辑」，Unity 引用一律通过 <see cref="mp"/> 读取。<br/>
/// <br/>
/// ⚠ <b>场景里 5 个按钮的 onClick 是持久监听</b>，直接指向 <see cref="MainPlaying"/> 上的
/// <c>ReFreshButtonOnClick</c> / <c>ShopButtonOnClick</c> / <c>CloseShopButtonOnClick</c> /
/// <c>BuyHerbicideButtonOnClick</c> / <c>UseHerbicideButtonOnClick</c>。
/// 那 5 个方法必须留在 MainPlaying 做转调，<b>不能删</b>，否则按钮会静默失效。
/// </summary>
public class ShopSystem
{
    private readonly MainPlaying mp;

    public ShopSystem(MainPlaying owner)
    {
        mp = owner;
    }

    // ==================================================================
    // 运行期状态（不需要序列化，所以可以放在这里）
    // ==================================================================

    /// <summary>
    /// 商店价格倍率：1=正常，灾难「涨价」生效时为 1.25<br/>
    /// 所有"商店售价"（植物/遗物/刷新/除草剂）都要经 <see cref="GetShopPrice(int)"/> 换算，
    /// 直接读 plant.price / relic.price 会渗到回收价等其它系统
    /// </summary>
    public float shopPriceMultiplier = 1f;

    /// <summary>刷新费用的基础价（每次刷新递增），实际价格走 <see cref="GetShopPrice(int)"/></summary>
    public int refreshPrice = 3;

    /// <summary>本局刷新过多少次（用于递增刷新费）</summary>
    public int refreshTimes = 0;

    /// <summary>免费刷新遗物给的免单：<b>每天</b>第一次刷新可用，用过一次就失效，第二天重新开始</summary>
    public bool freeRefreshAvailable;

    /// <summary>除草剂的基础价（每次购买 +10，永不重置），实际价格走 <see cref="GetShopPrice(int)"/></summary>
    public int herbicidePrice = 10;

    /// <summary>玩家手上的除草剂个数</summary>
    public int herbicideCount = 0;

    /// <summary>当前上架的植物商品（4 个）</summary>
    public List<PlantProductUIControl> PlantProductUIs = new();

    /// <summary>买下但还没放到格子上的植物</summary>
    public Plant shopTemPlant;

    /// <summary>正在「选择新植物位置」状态</summary>
    public bool isLooking = false;

    /// <summary>正在「选择除草剂使用对象」状态</summary>
    public bool isHerbicideTime = false;

    /// <summary>
    /// 灾难「缺货」生效时为 true：商店<b>最后一个</b>植物商品格（最右）一直显示「已售出」<br/>
    /// 注意：不会写进商品的 isSold，那个字段代表「真的被买走了」，混用会导致灾难结束后仍不能买。
    /// </summary>
    public bool shopLastSlotSoldOut = false;

    /// <summary>「买了植物但还没放下」时对应的商品（可能因为商店刷新已经被销毁）</summary>
    private PlantProductUIControl pendingPlantProduct;

    /// <summary>买植物时<b>实际付了多少钱</b>（含涨价倍率/灾难加价），取消时按这个数原样退回</summary>
    private int pendingPlantRefund;

    /// <summary>商店左上角的补货提示（运行时自动创建）</summary>
    private Text shopRefreshTip;

    /// <summary>屏幕顶端正中的「按 ESC 取消」提示（运行时自动创建）</summary>
    private Text cancelTip;

    // ==================================================================
    // 常量
    // ==================================================================

    /// <summary>商店补货周期：每 2 天补一次货（第 2、4、6…天结束时补）</summary>
    private const int ShopRestockIntervalDays = 2;

    /// <summary>除草剂每次购买后的涨价幅度</summary>
    private const int HerbicidePriceStep = 10;

    private static readonly Color RestockFarColor = new(0.70f, 0.70f, 0.70f, 1f);
    private static readonly Color RestockSoonColor = new(1f, 0.93f, 0.55f, 1f);
    private static readonly Color RestockDoneColor = new(0.55f, 0.92f, 0.55f, 1f);
    private static readonly Color CancelTipColor = new(1f, 0.88f, 0.45f, 1f);

    // ==================================================================
    // 价格
    // ==================================================================

    /// <summary>把基础价格换算成当前实际售价（向上取整）。不限稀有度的版本（划线价、除草剂、刷新费用等）</summary>
    public int GetShopPrice(int basePrice)
    {
        if (basePrice <= 0) return basePrice;
        return Mathf.CeilToInt(basePrice * shopPriceMultiplier);
    }

    /// <summary>把基础价格换算成当前实际售价（向上取整），额外乘上难度对该稀有度的价格加成</summary>
    public int GetShopPrice(int basePrice, Rarity rarity)
    {
        if (basePrice <= 0) return basePrice;
        return Mathf.CeilToInt(basePrice * shopPriceMultiplier * GameSettings.PriceMultiplierFor(rarity));
    }

    /// <summary>当前点一次刷新按钮要花多少钱（免单可用时为 0）</summary>
    public int CurrentRefreshPrice => (freeRefreshAvailable && mp.IsRelicOwned(RelicType.FreeRefresh))
        ? 0
        : GetShopPrice(refreshPrice);

    /// <summary>每天开始时调用：免费刷新重新可用</summary>
    public void ResetFreeRefresh()
    {
        freeRefreshAvailable = true;
    }

    // ==================================================================
    // 开新局
    // ==================================================================

    /// <summary>开新局时把商店状态恢复成初始值（由 <see cref="MainPlaying.Init"/> 调用）</summary>
    public void ResetForNewGame()
    {
        refreshPrice = 2;
        refreshTimes = 0;
        isLooking = false;
        herbicidePrice = 10;
        herbicideCount = 0;
        isHerbicideTime = false;
        shopPriceMultiplier = 1f;
        freeRefreshAvailable = false;
        shopLastSlotSoldOut = false;
        shopTemPlant = null;

        ClearPendingPurchase();
    }

    // ==================================================================
    // 植物商品
    // ==================================================================

    /// <summary>
    /// 某个商品格是否因为灾难「缺货」被锁成已售出
    /// </summary>
    public bool IsProductSlotSoldOut(int productIndex)
    {
        if (!shopLastSlotSoldOut) return false;
        if (PlantProductUIs == null || PlantProductUIs.Count == 0) return false;

        //最后一个格子
        return productIndex == PlantProductUIs.Count - 1;
    }

    /// <summary>刷新商店商品：生成 4 个互不重复随机植物商品预制体</summary>
    public void RefreshShopProducts()
    {
        //清空父物体下旧的商品
        foreach (Transform child in mp.PlantProductParents)
        {
            Object.Destroy(child.gameObject);
        }
        PlantProductUIs.Clear();

        //获取4种互不相同随机植物
        List<Plant> shopPlants = PlantFactory.Instance.GetRandomDifferentPlantList();

        //商品对应的坐标
        Vector2[] productLocalPos =
        {
            new(-350, 150),
            new(-150, 150),
            new(50, 150),
            new(250, 150)
        };

        //实例化商品
        for (int i = 0; i < 4; i++)
        {
            GameObject productObj = Object.Instantiate(mp.PlantProductPrefab, mp.PlantProductParents);
            RectTransform rt = productObj.GetComponent<RectTransform>();
            rt.anchoredPosition = productLocalPos[i];

            // 获取商品UI控制器，绑定植物并刷新面板
            PlantProductUIControl uiCtrl = productObj.GetComponent<PlantProductUIControl>();
            uiCtrl.productIndex = i;
            uiCtrl.SetPlant(shopPlants[i]);
            PlantProductUIs.Add(uiCtrl);
        }

        UpdateShopUI();
    }

    /// <summary>点刷新按钮：扣钱 → 换一批植物 → 未售出的遗物也换新</summary>
    public void ReFreshButtonOnClick()
    {
        int cost = CurrentRefreshPrice;

        if (mp.coin < cost) return;

        mp.coin -= cost;

        //对局报告：刷新商店消费（免费刷新传 0，只计次数）
        GameStats.AddRefreshSpend(cost);

        //免费刷新不参与涨价，用掉后恢复递增价
        bool isFree = cost == 0 && freeRefreshAvailable;
        if (!isFree)
        {
            refreshTimes++;
            refreshPrice += refreshTimes;
        }
        freeRefreshAvailable = false;

        RefreshShopProducts();
        mp.RefreshRelicProductIfUnsold();   //遗物没被买走，也跟着刷新
        mp.UpdateUIs();
    }

    /// <summary>打开商店</summary>
    public void ShopButtonOnClick()
    {
        UpdateAllProducts();
        UpdateShopUI();
        mp.ShopView.SetActive(true);
    }

    /// <summary>关闭商店</summary>
    public void CloseShopButtonOnClick()
    {
        mp.ShopView.SetActive(false);
    }

    /// <summary>刷新所有植物商品的可购买/已售出状态</summary>
    public void UpdateAllProducts()
    {
        foreach (var item in PlantProductUIs)
        {
            item.UpdateInfos();
        }
    }

    /// <summary>刷新所有遗物商品的可购买状态</summary>
    public void UpdateRelicProducts()
    {
        foreach (var relicProduct in mp.RelicProductUIs)
        {
            if (relicProduct != null) relicProduct.UpdateInfos();
        }
    }

    // ==================================================================
    // 除草剂
    // ==================================================================

    /// <summary>买一个除草剂：扣钱 → 数量 +1 → 基础价 +10（永不重置）</summary>
    public void BuyHerbicideButtonOnClick()
    {
        int cost = GetShopPrice(herbicidePrice);
        if (mp.coin < cost) return;

        mp.coin -= cost;
        herbicideCount++;
        herbicidePrice += HerbicidePriceStep;

        //对局报告：除草剂消费
        GameStats.AddHerbicideSpend(cost);

        UpdateShopUI();
        mp.UpdateUIs();
    }

    /// <summary>
    /// 进入「选择除草剂使用对象」模式<br/>
    /// ⚠ 这里<b>不扣次数</b>，真正铲掉一株植物时才扣（<see cref="ConsumeHerbicide"/>）。
    /// 否则玩家进入选择模式后误点空地/切走，除草剂就白白浪费了
    /// </summary>
    public void UseHerbicideButtonOnClick()
    {
        if (herbicideCount <= 0) return;

        isHerbicideTime = true;
        mp.TipsText.text = "请选择除草剂使用对象";
        mp.UpdateUIs();
    }

    /// <summary>
    /// 取消「选择除草剂使用对象」状态（不消耗除草剂）<br/>
    /// 用于玩家在选择模式下点了空地等情况，避免状态残留把按钮组一直藏起来
    /// </summary>
    public void CancelHerbicideSelection()
    {
        if (!isHerbicideTime) return;

        isHerbicideTime = false;
        mp.TipsText.text = "";
        mp.UpdateUIs();
    }

    /// <summary>
    /// 真正铲掉一株植物：扣掉 1 个除草剂<br/>
    /// 返回 false 表示没有除草剂可用（调用方应放弃这次铲除）
    /// </summary>
    public bool ConsumeHerbicide()
    {
        if (herbicideCount <= 0)
        {
            //没有除草剂就不该进入这个分支，顺手把状态清干净
            CancelHerbicideSelection();
            return false;
        }

        herbicideCount--;
        return true;
    }

    // ==================================================================
    // 「买下植物待放置」的退款
    // ==================================================================

    /// <summary>记下「这笔购买还没完成」，等玩家放下植物或按 ESC 取消</summary>
    public void RegisterPendingPurchase(PlantProductUIControl product, int paidCoin)
    {
        pendingPlantProduct = product;
        pendingPlantRefund = Mathf.Max(paidCoin, 0);
    }

    /// <summary>
    /// 买下的植物已经放好了：清掉退款记录（钱不退，商品保持已售出）<br/>
    /// 由 <see cref="Field.FieldButtonOnClick"/> 种植成功后调用
    /// </summary>
    public void ClearPendingPurchase()
    {
        pendingPlantProduct = null;
        pendingPlantRefund = 0;
    }

    /// <summary>
    /// 取消「买了植物还没放下」：退回金币、商品恢复可购买、重新打开商店<br/>
    /// 退款金额用购买时<b>实际支付</b>的钱，不受之后涨价/灾难倍率变化影响
    /// </summary>
    public void CancelPlantPurchase()
    {
        if (!isLooking) return;

        int refund = pendingPlantRefund;

        //商品对象可能已经因为商店刷新被销毁了（Unity 里已销毁的引用 == null）
        if (pendingPlantProduct != null && pendingPlantProduct.isSold)
        {
            pendingPlantProduct.isSold = false;
        }

        ClearPendingPurchase();

        mp.coin += refund;

        //对局报告：这次没买成，把刚记的那笔植物消费撤销
        GameStats.CancelPlantSpend(refund);

        shopTemPlant = null;
        isLooking = false;
        mp.TipsText.text = "";

        mp.UpdateUIs();
        UpdateAllProducts();

        //回到商店，方便玩家直接换一个买
        ShopButtonOnClick();
    }

    // ==================================================================
    // 商店 UI 刷新
    // ==================================================================

    /// <summary>刷新商店面板：刷新价 / 除草剂价 / 按钮可点状态 / 补货提示 / 商品状态</summary>
    public void UpdateShopUI()
    {
        int curRefreshPrice = CurrentRefreshPrice;
        int curHerbicidePrice = GetShopPrice(herbicidePrice);

        mp.RefreshButtonText.text = $"刷新({curRefreshPrice}¥)";
        mp.RefresButton.interactable = mp.coin >= curRefreshPrice;
        mp.BuyHerbicideText.text = $"购买除草剂({curHerbicidePrice}¥)";
        mp.BuyHerbicideButton.interactable = mp.coin >= curHerbicidePrice;

        if (mp.NoEmptyTips != null) mp.NoEmptyTips.SetActive(mp.GetEmptyCellCount() <= 0);

        //柜台左上角的「商店已刷新 / 明天刷新 / 两天后刷新」
        UpdateShopRefreshTip();

        //价格倍率/免费刷新可能随灾难或遗物变化，植物商品也要跟着刷
        UpdateAllProducts();

        //打开商店/金币变化后，遗物商品也要刷新能否购买
        UpdateRelicProducts();

        //一次性升级按钮：天数解锁 / 金币够不够 / 是否已购买，都跟在这里刷
        mp.Upgrades?.RefreshAll();
    }

    /// <summary>
    /// 刷新「商店两天后刷新 / 商店将在明天刷新 / 商店已刷新(在两天后再次刷新)」提示<br/>
    /// 补货发生在第 2、4、6…天结束时，所以：<br/>
    /// · 第1天（还没补过货）→ 两天后刷新<br/>
    /// · 偶数天 → 商店将在明天刷新<br/>
    /// · 奇数天（≥3，昨天刚补完货）→ 已刷新，并提醒下次是两天后
    /// </summary>
    public void UpdateShopRefreshTip()
    {
        Text tip = EnsureShopRefreshTip();
        if (tip == null) return;

        if (mp.dayCount <= 1)
        {
            tip.text = "商店两天后刷新";
            tip.color = RestockFarColor;
        }
        else if (mp.dayCount % ShopRestockIntervalDays == 0)
        {
            tip.text = "商店将在明天刷新";
            tip.color = RestockSoonColor;
        }
        else
        {
            tip.text = "商店已刷新(在两天后再次刷新)";
            tip.color = RestockDoneColor;
        }
    }

    /// <summary>取出（必要时创建）商店左上角的补货提示文本</summary>
    private Text EnsureShopRefreshTip()
    {
        //场景里手动指定的优先
        if (mp.ShopRefreshTipText != null)
        {
            shopRefreshTip = mp.ShopRefreshTipText;
            return shopRefreshTip;
        }

        if (shopRefreshTip != null) return shopRefreshTip;
        if (mp.ShopView == null) return null;

        //放在商店左上角：锚点左上、轴心左上，往里缩 12/8
        GameObject go = new GameObject("ShopRefreshTip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(mp.ShopView.transform, false);

        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(12f, -8f);
        rt.sizeDelta = new Vector2(420f, 40f);
        rt.localScale = Vector3.one;

        Text text = go.GetComponent<Text>();
        text.font = ResolveShopTipFont();
        text.fontSize = 24;
        text.fontStyle = FontStyle.Normal;
        text.alignment = TextAnchor.MiddleLeft;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.color = RestockFarColor;
        text.text = "";

        shopRefreshTip = text;
        return shopRefreshTip;
    }

    /// <summary>找一个可用字体：优先沿用场景里已有的 Tips 文本，其次内置 Arial</summary>
    private Font ResolveShopTipFont()
    {
        if (mp.TipsText != null && mp.TipsText.font != null) return mp.TipsText.font;

        Font builtin = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (builtin != null) return builtin;

        Text anyText = Object.FindObjectOfType<Text>();
        return anyText != null ? anyText.font : null;
    }

    // ==================================================================
    // 顶部「按 ESC 取消」提示
    // ==================================================================

    /// <summary>按当前状态刷新顶部取消提示（由 <see cref="MainPlaying.UpdateUIs"/> 统一调用）</summary>
    public void RefreshCancelTip()
    {
        Text tip = EnsureCancelTip();
        if (tip == null) return;

        string content = null;

        if (isHerbicideTime)
        {
            content = "选择要铲除的植物 · 按 ESC 取消（除草剂不消耗）";
        }
        else if (isLooking && shopTemPlant != null)
        {
            content = $"选择新植物的位置 · 按 ESC 取消（退还{pendingPlantRefund}¥）";
        }

        bool show = !string.IsNullOrEmpty(content);
        if (tip.gameObject.activeSelf != show) tip.gameObject.SetActive(show);

        if (show) tip.text = content;
    }

    /// <summary>取出（必要时创建）屏幕顶端的取消提示文本</summary>
    private Text EnsureCancelTip()
    {
        if (cancelTip != null) return cancelTip;
        if (mp.TipsText == null) return null;

        Canvas canvas = mp.TipsText.GetComponentInParent<Canvas>();
        if (canvas == null) return null;

        GameObject go = new GameObject("CancelTip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(canvas.transform, false);

        //顶部正中：锚点顶部居中、轴心顶部居中。
        //注意竖直空间只有画布顶到植物网格顶那一小条（16:9 下约 27px），
        //所以高度给 28、字号 23，刚好落在网格上方不压住格子。
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -1f);
        rt.sizeDelta = new Vector2(760f, 28f);
        rt.localScale = Vector3.one;

        Text text = go.GetComponent<Text>();
        text.font = ResolveShopTipFont();
        text.fontSize = 23;
        text.fontStyle = FontStyle.Normal;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.color = CancelTipColor;
        text.text = "";

        cancelTip = text;
        return cancelTip;
    }

    // ==================================================================
    // 「按 ESC 取消」的总入口（跨系统，由 MainPlaying 保留并转发到这里）
    // ==================================================================

    /// <summary>
    /// 商店这一侧能否处理这次 ESC：<br/>
    /// 除草剂选择模式 → 取消选择；买下植物待放置 → 退款。<br/>
    /// 返回 true 表示已处理（调用方不要再做别的）
    /// </summary>
    public bool TryCancelPendingShopAction()
    {
        //除草剂选择模式：取消选择（UseHerbicideButtonOnClick 本来就不扣次数）
        if (isHerbicideTime)
        {
            CancelHerbicideSelection();
            return true;
        }

        //买下植物待放置：退钱 + 商品恢复可购买
        if (isLooking)
        {
            CancelPlantPurchase();
            return true;
        }

        return false;
    }
}
