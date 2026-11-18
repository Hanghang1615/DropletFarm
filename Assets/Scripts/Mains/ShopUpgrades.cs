using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 商店里的<b>一次性永久升级</b>（买一次、整局生效、不可退款）<br/>
/// <br/>
/// · <b>额外遗物商品</b>：第 7 天解锁，50¥（噩梦 75¥）→ 商店同时多上架 1 个遗物商品；<br/>
/// · <b>额外遗物栏位</b>：第 15 天解锁，150¥（噩梦 250¥）→ 遗物栏 +1 格。<br/>
/// <br/>
/// <b>按钮已在 SampleScene 里摆好</b>（___ShopView___ 下的 ShopUpgrade_ExtraRelicProduct /
/// ShopUpgrade_ExtraRelicSlot），由 <see cref="MainPlaying"/> 上的四个引用字段直接指过来，
/// 位置 / 尺寸 / 字号都可以在 Inspector 里调。运行时只有在引用为空时才会兜底自己搭一个。<br/>
/// <br/>
/// <b>位置</b>：两个升级按钮排在「遗物商品行下方、刷新按钮上方」这一条空档里，
/// 靠左竖排（常量见下方「布局常量」区，只给兜底创建用）。
/// </summary>
public class ShopUpgrades
{
    /// <summary>升级种类</summary>
    public enum UpgradeKind
    {
        /// <summary>商店额外上架一个遗物商品</summary>
        ExtraRelicProduct,
        /// <summary>遗物栏 +1 格</summary>
        ExtraRelicSlot,
    }

    // ==================================================================
    // 配置
    // ==================================================================

    /// <summary>额外遗物商品：解锁日 / 普通价 / 噩梦价 / 每买一个加几格商品</summary>
    private const int ExtraProductUnlockDay = 7;
    private const int ExtraProductPrice = 50;
    private const int ExtraProductPriceNightmare = 75;

    /// <summary>买了「额外遗物商品」后多上架几个遗物商品</summary>
    public const int ExtraProductCount = 1;

    /// <summary>额外遗物栏位：解锁日 / 普通价 / 噩梦价 / 每买一个加几格</summary>
    private const int ExtraSlotUnlockDay = 15;
    private const int ExtraSlotPrice = 150;
    private const int ExtraSlotPriceNightmare = 250;

    /// <summary>买了「额外遗物栏位」后多几格遗物栏</summary>
    public const int ExtraSlotCount = 1;

    // ==================================================================
    // 布局常量（全部按 SampleScene 里商店面板的实际尺寸换算）
    // ==================================================================
    //
    // 商店面板（RefresButton 的父容器）：anchor (1,0.5)、pivot (1,0.5)、sizeDelta 1000×650
    //   → 面板本地坐标 x ∈ [-1000, 0]，y ∈ [-325, 325]。
    // 遗物商品容器：anchor/pivot (0.5,0.5)、anchoredPosition (0,0)、sizeDelta 1200×750
    //   → 它的本地 (x,y) 等于「面板本地 (x-500, y)」；商品摆在它的 (-350,-60) 起、间距 200
    //   → 第一个商品在面板本地中心 (-850, -60)，尺寸 140×140 → **底边 y = -130**。
    // 刷新按钮：**保持场景原位置不动**（anchor/pivot (0,0)、anchoredPosition (75,50)、150×40
    //   → 面板本地中心 (-850, -255)）。
    //
    // 两个升级按钮摆在「遗物商品行下方、刷新按钮上方」这一条空档里：
    // 中心 y = -160 / -205（上边离遗物底边留 30px，下边离刷新顶边 -235 留 12px），
    // 靠左排布：左边缘贴面板左边（x=-985），300 宽 → 中心 x = -835。

    /// <summary>
    /// 第一个升级按钮的 anchoredPosition（anchor (0,0) + pivot (0.5,0.5)，尺寸 300×36）<br/>
    /// ⚠ <b>仅兜底创建时使用</b>：正常情况按钮摆在本场景里，位置由场景决定。<br/>
    /// → 写的是「按钮中心相对面板左下角的偏移」：<br/>
    /// x=165 → 中心落在面板本地 x=-835（左边缘 -985，贴左边）；<br/>
    /// y=165 → 中心落在面板本地 y=-160，紧接在遗物商品下方。
    /// </summary>
    private static readonly Vector2 UpgradeButtonBasePos = new(165f, 165f);

    /// <summary>升级按钮之间的行距（含间隙）</summary>
    private const float UpgradeRowStep = 45f;

    /// <summary>
    /// 升级按钮宽度：原本 200 装不下「额外遗物栏位 第15天解锁」这种长文案（字会跑出按钮）。<br/>
    /// 字号沿用刷新按钮的 22，最长文案约 272px → 给 300 宽留余量。
    /// </summary>
    private const float UpgradeButtonWidth = 300f;
    private const float UpgradeButtonHeight = 36f;

    /// <summary>未解锁：黑色（用户 2026-11-17 指定，不再用灰色）</summary>
    private static readonly Color LockedColor = new(0f, 0f, 0f, 1f);

    /// <summary>可点击但还没买：黑色（用户 2026-11-17 指定，原为白色）</summary>
    private static readonly Color AffordableColor = new(0f, 0f, 0f, 1f);

    private static readonly Color BoughtColor = new(0.55f, 0.92f, 0.55f, 1f);

    // ==================================================================
    // 运行期状态
    // ==================================================================

    private readonly MainPlaying mp;

    /// <summary>每个升级是否已购买</summary>
    private readonly Dictionary<UpgradeKind, bool> purchased = new();

    /// <summary>每个升级的按钮与文本（运行时创建）</summary>
    private readonly Dictionary<UpgradeKind, Button> buttons = new();

    private readonly Dictionary<UpgradeKind, Text> texts = new();

    public ShopUpgrades(MainPlaying owner)
    {
        mp = owner;
    }

    // ==================================================================
    // 对外查询
    // ==================================================================

    /// <summary>是否买了「额外遗物商品」→ 商店遗物商品数 +1</summary>
    public bool HasExtraRelicProduct => IsPurchased(UpgradeKind.ExtraRelicProduct);

    /// <summary>是否买了「额外遗物栏位」→ 遗物栏 +1</summary>
    public bool HasExtraRelicSlot => IsPurchased(UpgradeKind.ExtraRelicSlot);

    private bool IsPurchased(UpgradeKind kind) => purchased.TryGetValue(kind, out bool v) && v;

    // ==================================================================
    // 生命周期
    // ==================================================================

    /// <summary>开新局：清空购买状态（按钮是场景对象生命期，不用重建）</summary>
    public void ResetForNewGame()
    {
        purchased.Clear();
    }

    /// <summary>
    /// 绑定（或用兜底方式创建）两个升级按钮，并刷新一次显示状态<br/>
    /// 由 <see cref="MainPlaying.Init"/> 在遗物格子生成之后调一次。<br/>
    /// ⚠ 刷新按钮和两个升级按钮的位置都由场景决定，代码不再覆盖（兜底创建时才会用下面的常量定位）。
    /// </summary>
    public void LayoutButtons()
    {
        //两个升级按钮（手动搭建，样式对齐刷新按钮）
        EnsureUpgradeButton(UpgradeKind.ExtraRelicProduct);
        EnsureUpgradeButton(UpgradeKind.ExtraRelicSlot);

        RefreshAll();
    }

    /// <summary>刷新两个升级按钮的文案与可点状态（金币/天数/购买状态变化时都要调）</summary>
    public void RefreshAll()
    {
        foreach (UpgradeKind kind in System.Enum.GetValues(typeof(UpgradeKind)))
        {
            RefreshOne(kind);
        }
    }

    // ==================================================================
    // 按钮创建与刷新
    // ==================================================================

    /// <summary>取某个升级在场景里摆好的按钮 / 文本（没有配则返回 false）</summary>
    private bool TryGetSceneRefs(UpgradeKind kind, out Button button, out Text text)
    {
        switch (kind)
        {
            case UpgradeKind.ExtraRelicProduct:
                button = mp.ShopUpgradeProductButton;
                text = mp.ShopUpgradeProductText;
                break;

            case UpgradeKind.ExtraRelicSlot:
                button = mp.ShopUpgradeSlotButton;
                text = mp.ShopUpgradeSlotText;
                break;

            default:
                button = null;
                text = null;
                break;
        }

        return button != null;
    }

    /// <summary>
    /// 取出（必要时创建）某个升级的按钮<br/>
    /// <br/>
    /// · <b>场景里已经摆好</b>（SampleScene → ___ShopView___ 下的 ShopUpgrade_* 对象）时直接用场景引用，
    ///   位置 / 尺寸 / 字号全部由场景决定，可以在 Inspector 里随便调；<br/>
    /// · 场景没配（四个引用都为空）时才运行时搭一个兜底。<br/>
    /// <br/>
    /// ⚠ <b>不能直接 <c>Instantiate(刷新按钮)</c></b>：克隆会连带复制 Button 上
    /// <b>场景里绑定的持久 onClick 监听</b>（<c>ReFreshButtonOnClick</c>），
    /// 而 <c>RemoveAllListeners()</c> 只清运行时监听、清不掉持久监听，
    /// 结果点升级按钮会顺便把商店刷新一遍。所以兜底时是手动搭一个同样式的按钮。
    /// </summary>
    private void EnsureUpgradeButton(UpgradeKind kind)
    {
        if (buttons.TryGetValue(kind, out Button existing) && existing != null) return;

        //1) 场景引用优先
        if (TryGetSceneRefs(kind, out Button sceneButton, out Text sceneText))
        {
            //场景按钮上没有持久监听（onClick 是空的），清一下防止反复开新局累积运行时监听
            sceneButton.onClick.RemoveAllListeners();

            UpgradeKind sceneCaptured = kind;
            sceneButton.onClick.AddListener(() => OnUpgradeClicked(sceneCaptured));

            buttons[kind] = sceneButton;
            texts[kind] = sceneText;
            return;
        }

        //2) 兜底：运行时创建
        var refresh = mp.RefresButton;
        if (refresh == null) return;

        Image refreshImage = refresh.GetComponent<Image>();
        Text refreshText = refresh.GetComponentInChildren<Text>();

        //1) 底板：Image + Button（挂在商店面板里，和刷新按钮同父，所以随商店一起显示/隐藏）
        GameObject go = new GameObject("ShopUpgrade_" + kind,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));

        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(refresh.transform.parent, false);
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(UpgradeButtonWidth, UpgradeButtonHeight);
        //兜底创建时才由代码定位；场景里摆好的按钮位置由场景控制，代码不再覆盖
        rt.anchoredPosition = new Vector2(
            UpgradeButtonBasePos.x,
            UpgradeButtonBasePos.y - (int)kind * UpgradeRowStep);
        rt.localScale = Vector3.one;

        Image bg = go.GetComponent<Image>();
        if (refreshImage != null)
        {
            bg.sprite = refreshImage.sprite;
            bg.type = refreshImage.type;
            bg.color = refreshImage.color;
        }
        else
        {
            bg.color = new Color(0.85f, 0.75f, 0.55f, 1f);
        }

        Button button = go.GetComponent<Button>();
        button.targetGraphic = bg;

        UpgradeKind captured = kind;
        button.onClick.AddListener(() => OnUpgradeClicked(captured));

        //2) 文字子物体：满铺按钮、居中
        GameObject textGo = new GameObject("Text",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));

        RectTransform trt = (RectTransform)textGo.transform;
        trt.SetParent(go.transform, false);
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        Text text = textGo.GetComponent<Text>();
        text.font = refreshText != null && refreshText.font != null
            ? refreshText.font
            : Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = refreshText != null && refreshText.fontSize > 0 ? refreshText.fontSize : 20;
        text.fontStyle = refreshText != null ? refreshText.fontStyle : FontStyle.Normal;
        text.alignment = TextAnchor.MiddleCenter;
        //升级文字比「刷新(3¥)」长，允许溢出按钮宽度，避免被裁
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.color = Color.white;
        text.raycastTarget = false;   //点击穿透到按钮本体
        text.text = "";

        buttons[kind] = button;
        texts[kind] = text;
    }

    /// <summary>某个升级的当前售价（噩梦模式上调）</summary>
    private int PriceOf(UpgradeKind kind)
    {
        bool nightmare = GameSettings.Current == Difficulty.Nightmare;

        return kind switch
        {
            UpgradeKind.ExtraRelicProduct => nightmare ? ExtraProductPriceNightmare : ExtraProductPrice,
            UpgradeKind.ExtraRelicSlot => nightmare ? ExtraSlotPriceNightmare : ExtraSlotPrice,
            _ => 0,
        };
    }

    /// <summary>某个升级的解锁日</summary>
    private int UnlockDayOf(UpgradeKind kind)
    {
        return kind switch
        {
            UpgradeKind.ExtraRelicProduct => ExtraProductUnlockDay,
            UpgradeKind.ExtraRelicSlot => ExtraSlotUnlockDay,
            _ => 0,
        };
    }

    private static string NameOf(UpgradeKind kind)
    {
        return kind switch
        {
            UpgradeKind.ExtraRelicProduct => "额外遗物商品",
            UpgradeKind.ExtraRelicSlot => "额外遗物栏位",
            _ => "",
        };
    }

    /// <summary>刷新单个升级按钮的文字 / 可点状态</summary>
    private void RefreshOne(UpgradeKind kind)
    {
        if (!buttons.TryGetValue(kind, out Button button) || button == null) return;

        Text text = texts.TryGetValue(kind, out Text t) ? t : null;

        int unlockDay = UnlockDayOf(kind);
        int price = PriceOf(kind);

        bool bought = IsPurchased(kind);
        bool unlocked = mp.dayCount >= unlockDay;

        if (bought)
        {
            if (text != null)
            {
                text.text = $"{NameOf(kind)} 已购买";
                text.color = BoughtColor;
            }
        }
        else if (!unlocked)
        {
            if (text != null)
            {
                text.text = $"{NameOf(kind)} 第{unlockDay}天解锁";
                text.color = LockedColor;
            }
        }
        else
        {
            if (text != null)
            {
                text.text = $"{NameOf(kind)}({price}¥)";
                text.color = AffordableColor;
            }
        }

        button.interactable = !bought && unlocked && mp.coin >= price;
    }

    /// <summary>点升级按钮：扣钱 → 标记已购买 → 让对应系统重算</summary>
    private void OnUpgradeClicked(UpgradeKind kind)
    {
        if (IsPurchased(kind)) return;
        if (mp.dayCount < UnlockDayOf(kind)) return;

        int price = PriceOf(kind);
        if (mp.coin < price) return;

        mp.coin -= price;
        purchased[kind] = true;

        //对局报告：升级消费单独记账（不算「购买遗物」，那个只统计真正的遗物）
        GameStats.AddUpgradeSpend(price);

        switch (kind)
        {
            case UpgradeKind.ExtraRelicProduct:
                //立刻多摆一个遗物商品（不等到补货日）
                mp.Relics.AddOneRelicProduct();
                break;

            case UpgradeKind.ExtraRelicSlot:
                //重算栏位容量（= 难度基础 + 背包加成 + 本升级）
                mp.Relics.RecomputeSlotCapacity();
                break;
        }

        mp.UpdateUIs();
    }
}
