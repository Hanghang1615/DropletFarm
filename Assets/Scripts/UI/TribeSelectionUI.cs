using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 本局<b>流派选择</b>面板（运行时用代码搭出来，不依赖任何美术资源）<br/>
/// <br/>
/// <b>什么时候需要玩家选</b>：已解锁流派数 &gt; <see cref="RunTribeSelection.MaxSelectable"/>。
/// 还没解锁够的时候面板照常弹出，但只做<b>展示</b>（已解锁的全部选中、锁着的置灰）。<br/>
/// <br/>
/// <b>为什么自己维护一份 <c>localSelected</c> 而不是每点一下都写盘</b>：
/// 玩家可能想「先取消这个、再选那个」，中途会短暂低于要求数量。
/// 所以点击只改本地集合，<b>点「开始游戏」才真正提交</b>（提交时校验数量）。
/// </summary>
public class TribeSelectionUI : MonoBehaviour
{
    // ==================== 尺寸常量（画布单位） ====================

    private const float PanelWidth = 1020f;
    private const float PanelHeight = 420f;

    /// <summary>流派卡片尺寸 / 间距</summary>
    private const float CardWidth = 176f;
    private const float CardHeight = 150f;
    private const float CardGap = 14f;

    /// <summary>卡片行距面板顶部的距离</summary>
    private const float CardTopY = 112f;

    // ==================== 文案 ====================

    private const string Title = "选择流派";

    /// <summary>副标题：解释「选了会怎样」</summary>
    private const string SubTitle = "本局商店只会刷出所选流派的内容，无类型内容始终可用。";

    /// <summary>未解锁卡片的占位名（不透露是什么流派）</summary>
    private const string LockedName = "？？？";

    /// <summary>底部提示：需要玩家选时的格式</summary>
    private const string HintNeedChoice = "已选 {0} / {1} —— 请{2}";

    /// <summary>底部提示：没得选时的文案</summary>
    private const string HintNoChoice = "已解锁的流派将全部加入本局。";

    /// <summary>锁定卡片的说明（{0} = 还需要通关几次）</summary>
    private const string LockedTip = "通关 {0} 次后解锁";

    // ==================== 颜色 ====================

    private static readonly Color MaskColor = new(0f, 0f, 0f, 0.55f);
    private static readonly Color PanelColor = new(0.94f, 0.94f, 0.94f, 1f);
    private static readonly Color HeadingColor = new(0.09f, 0.09f, 0.09f, 1f);
    private static readonly Color BodyColor = new(0.24f, 0.24f, 0.24f, 1f);

    /// <summary>卡片底色：已选</summary>
    private static readonly Color CardSelectedColor = new(1f, 0.78f, 0.15f, 1f);

    /// <summary>卡片底色：可选但未选</summary>
    private static readonly Color CardNormalColor = new(0.86f, 0.86f, 0.86f, 1f);

    /// <summary>卡片底色：未解锁</summary>
    private static readonly Color CardLockedColor = new(0.66f, 0.66f, 0.68f, 1f);

    // ==================== 运行时状态 ====================

    private RectTransform root;
    private Text hintText;
    private Button confirmButton;

    /// <summary>卡片按钮，下标 = <see cref="Tribes.All"/> 的下标</summary>
    private readonly List<Button> cardButtons = new();
    private readonly List<Image> cardImages = new();
    private readonly List<Text> cardStateLabels = new();

    /// <summary>卡片上的流派名（未解锁时要隐藏真名，换成「？？？」）</summary>
    private readonly List<Text> cardNameLabels = new();

    /// <summary>本地选中的流派（点「开始游戏」才提交到 <see cref="RunTribeSelection"/>）</summary>
    private readonly HashSet<Tribe> localSelected = new();

    /// <summary>确认后要做的事（一般是加载对局场景）</summary>
    private Action onConfirm;

    private bool built;

    /// <summary>界面是否可用（跨场景后 root 会变成 Unity 的「假 null」）</summary>
    private bool IsAlive => built && root != null && this != null;

    /// <summary>界面是否打开</summary>
    public bool IsOpen => root != null && root.gameObject.activeSelf;

    // ==================================================================
    // 对外接口
    // ==================================================================

    /// <summary>确保界面已经搭好（幂等）</summary>
    public void EnsureBuilt(RectTransform canvasRoot)
    {
        if (built || canvasRoot == null) return;

        built = true;
        BuildUI(canvasRoot);

        root.gameObject.SetActive(false);
    }

    /// <summary>
    /// 打开面板<br/>
    /// <paramref name="confirmAction"/> 在选择合法、玩家点「开始游戏」后调用
    /// </summary>
    public void Open(Action confirmAction)
    {
        if (!IsAlive) return;

        onConfirm = confirmAction;

        //每次打开都从「当前已提交的选择」重新开始，避免上次半途取消的残留
        localSelected.Clear();
        foreach (Tribe t in RunTribeSelection.Selected) localSelected.Add(t);

        Refresh();

        root.gameObject.SetActive(true);
        root.SetAsLastSibling();
    }

    /// <summary>关闭面板（不提交任何改动）</summary>
    public void Close()
    {
        if (!IsAlive) return;

        root.gameObject.SetActive(false);
        onConfirm = null;
    }

    private void Update()
    {
        if (!IsAlive || !root.gameObject.activeSelf) return;

        if (Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    // ==================================================================
    // 交互
    // ==================================================================

    /// <summary>点一张卡片：已解锁的切换选中状态，未解锁的什么都不做</summary>
    private void OnCardClicked(int index)
    {
        if (index < 0 || index >= Tribes.All.Count) return;

        Tribe tribe = Tribes.All[index];
        if (!PlayerProgress.IsTribeUnlocked(tribe)) return;

        //没得选的时候面板只做展示，点了不改状态
        if (!RunTribeSelection.NeedsPlayerChoice) return;

        int required = RunTribeSelection.RequiredCount;

        if (localSelected.Contains(tribe))
        {
            localSelected.Remove(tribe);
        }
        else
        {
            //已满：先让玩家取消别的，不静默顶掉（避免误操作）
            if (localSelected.Count >= required) return;
            localSelected.Add(tribe);
        }

        Refresh();
    }

    /// <summary>点「开始游戏」：提交选择并进入对局</summary>
    private void OnConfirmClicked()
    {
        if (!IsAlive) return;

        //数量不合法时按钮本来就不可点，这里再兜一层
        if (localSelected.Count != RunTribeSelection.RequiredCount) return;

        if (!RunTribeSelection.SetSelected(localSelected)) return;

        Action action = onConfirm;
        root.gameObject.SetActive(false);
        onConfirm = null;

        action?.Invoke();
    }

    // ==================================================================
    // 刷新
    // ==================================================================

    /// <summary>按当前状态刷新所有卡片 + 提示文字 + 按钮可用性</summary>
    private void Refresh()
    {
        int required = RunTribeSelection.RequiredCount;
        bool needChoice = RunTribeSelection.NeedsPlayerChoice;

        for (int i = 0; i < cardButtons.Count && i < Tribes.All.Count; i++)
        {
            Tribe tribe = Tribes.All[i];
            bool unlocked = PlayerProgress.IsTribeUnlocked(tribe);
            bool selected = unlocked && localSelected.Contains(tribe);

            //底色：锁定 > 已选 > 普通
            if (cardImages[i] != null)
            {
                cardImages[i].color = !unlocked
                    ? CardLockedColor
                    : (selected ? CardSelectedColor : CardNormalColor);
            }

            //可点性：锁定的不能点；没得选的时候整块面板只展示，也不可点
            if (cardButtons[i] != null)
            {
                cardButtons[i].interactable = unlocked && needChoice;
            }

            //未解锁：不透露这是什么流派（真名打码成「？？？」）
            if (cardNameLabels[i] != null)
            {
                cardNameLabels[i].text = unlocked ? Tribes.DisplayName(tribe) : LockedName;
                cardNameLabels[i].color = unlocked
                    ? HeadingColor
                    : new Color(0.45f, 0.45f, 0.45f, 1f);
            }

            //卡片底部的状态文字
            if (cardStateLabels[i] != null)
            {
                if (!unlocked)
                {
                    int need = Mathf.Max(1, Tribes.IndexOf(tribe) - PlayerProgress.InitialTribeCount - PlayerProgress.Progress + 1);
                    cardStateLabels[i].text = string.Format(LockedTip, need);
                    cardStateLabels[i].color = new Color(0.35f, 0.35f, 0.35f, 1f);
                }
                else if (selected)
                {
                    cardStateLabels[i].text = "已加入";
                    cardStateLabels[i].color = new Color(0.12f, 0.12f, 0.12f, 1f);
                }
                else
                {
                    cardStateLabels[i].text = "未选择";
                    cardStateLabels[i].color = new Color(0.35f, 0.35f, 0.35f, 1f);
                }

                cardStateLabels[i].fontStyle = selected ? FontStyle.Bold : FontStyle.Normal;
            }
        }

        //提示文字
        if (hintText != null)
        {
            if (!needChoice)
            {
                hintText.text = HintNoChoice;
                hintText.color = BodyColor;
            }
            else
            {
                int missing = required - localSelected.Count;
                string action = missing > 0
                    ? $"再选 {missing} 个"
                    : (missing == 0 ? "开始游戏" : "请取消多余的流派");

                hintText.text = string.Format(HintNeedChoice, localSelected.Count, required, action);
                hintText.color = missing == 0
                    ? new Color(0.13f, 0.55f, 0.13f, 1f)
                    : new Color(0.72f, 0.22f, 0.18f, 1f);
            }
        }

        //开始按钮：正好选够才能点
        if (confirmButton != null)
        {
            confirmButton.interactable = localSelected.Count == required;
        }
    }

    // ==================================================================
    // 搭界面
    // ==================================================================

    private void BuildUI(RectTransform canvasRoot)
    {
        // ---- 遮罩（铺满画布，挡住后面的点击） ----
        root = NewRect("TribeSelectionPanel", canvasRoot);
        Stretch(root);
        Image maskImg = root.gameObject.AddComponent<Image>();
        maskImg.color = MaskColor;
        maskImg.raycastTarget = true;

        // ---- 主面板 ----
        RectTransform panel = NewRect("Panel", root);
        Center(panel, PanelWidth, PanelHeight);
        Image panelImg = panel.gameObject.AddComponent<Image>();
        panelImg.color = PanelColor;
        panelImg.raycastTarget = true;

        // 标题
        Text title = NewText("Title", panel, Title, 42, HeadingColor, TextAnchor.MiddleCenter);
        SetRect(title.rectTransform, AnchorTopCenter, AnchorTopCenter,
            new Vector2(0f, -14f), new Vector2(600f, 54f));
        title.fontStyle = FontStyle.Bold;

        // 副标题
        Text sub = NewText("SubTitle", panel, SubTitle, 20, BodyColor, TextAnchor.MiddleCenter);
        SetRect(sub.rectTransform, AnchorTopCenter, AnchorTopCenter,
            new Vector2(0f, -70f), new Vector2(PanelWidth - 120f, 30f));

        // ---- 流派卡片行 ----
        BuildCards(panel);

        // ---- 底部提示 ----
        hintText = NewText("Hint", panel, "", 22, BodyColor, TextAnchor.MiddleCenter);
        SetRect(hintText.rectTransform, AnchorTopCenter, AnchorTopCenter,
            new Vector2(0f, -(CardTopY + CardHeight + 20f)), new Vector2(PanelWidth - 120f, 32f));

        // ---- 底部按钮 ----
        float buttonY = -(CardTopY + CardHeight + 68f);

        RectTransform cancelRt = NewRect("CancelButton", panel);
        SetRect(cancelRt, AnchorTopCenter, AnchorTopCenter,
            new Vector2(-110f, buttonY), new Vector2(180f, 54f));

        Image cancelImg = cancelRt.gameObject.AddComponent<Image>();
        cancelImg.color = new Color(0.78f, 0.78f, 0.80f, 1f);

        Button cancelBtn = cancelRt.gameObject.AddComponent<Button>();
        cancelBtn.targetGraphic = cancelImg;
        cancelBtn.onClick.AddListener(Close);

        Text cancelLabel = NewText("Label", cancelRt, "取消", 26, HeadingColor, TextAnchor.MiddleCenter);
        Stretch(cancelLabel.rectTransform);

        RectTransform confirmRt = NewRect("ConfirmButton", panel);
        SetRect(confirmRt, AnchorTopCenter, AnchorTopCenter,
            new Vector2(110f, buttonY), new Vector2(180f, 54f));

        Image confirmImg = confirmRt.gameObject.AddComponent<Image>();
        confirmImg.color = new Color(0.35f, 0.72f, 0.42f, 1f);

        confirmButton = confirmRt.gameObject.AddComponent<Button>();
        confirmButton.targetGraphic = confirmImg;
        confirmButton.onClick.AddListener(OnConfirmClicked);

        Text confirmLabel = NewText("Label", confirmRt, "开始游戏", 26, Color.white, TextAnchor.MiddleCenter);
        Stretch(confirmLabel.rectTransform);

        // ---- 右上角关闭 ----
        RectTransform closeRt = NewRect("CloseButton", panel);
        SetRect(closeRt, AnchorTopRight, AnchorTopRight,
            new Vector2(-30f, -14f), new Vector2(52f, 46f));

        Image closeImg = closeRt.gameObject.AddComponent<Image>();
        closeImg.color = new Color(0.85f, 0.36f, 0.36f, 1f);

        Button closeBtn = closeRt.gameObject.AddComponent<Button>();
        closeBtn.targetGraphic = closeImg;
        closeBtn.onClick.AddListener(Close);

        Text closeText = NewText("Label", closeRt, "×", 34, Color.white, TextAnchor.MiddleCenter);
        Stretch(closeText.rectTransform);
    }

    /// <summary>
    /// 一排流派卡片（数量 = <see cref="Tribes.All"/>.Count，加流派自动跟着变宽/变窄）
    /// </summary>
    private void BuildCards(RectTransform panel)
    {
        int count = Tribes.All.Count;
        if (count == 0) return;

        float rowWidth = count * CardWidth + (count - 1) * CardGap;
        float startX = -rowWidth / 2f + CardWidth / 2f;

        for (int i = 0; i < count; i++)
        {
            Tribe tribe = Tribes.All[i];

            RectTransform card = NewRect("Card_" + tribe, panel);
            SetRect(card, AnchorTopCenter, AnchorTopCenter,
                new Vector2(startX + i * (CardWidth + CardGap), -CardTopY),
                new Vector2(CardWidth, CardHeight));

            Image bg = card.gameObject.AddComponent<Image>();
            bg.color = CardNormalColor;
            bg.raycastTarget = true;

            Button btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;

            int captured = i;   //闭包捕获下标（不要捕获循环变量）
            btn.onClick.AddListener(delegate { OnCardClicked(captured); });

            cardButtons.Add(btn);
            cardImages.Add(bg);

            // 流派名（未解锁时由 Refresh 换成「？？？」）
            Text name = NewText("Name", card, Tribes.DisplayName(tribe), 32, HeadingColor, TextAnchor.MiddleCenter);
            SetRect(name.rectTransform, AnchorTopCenter, AnchorTopCenter,
                new Vector2(0f, -40f), new Vector2(CardWidth - 20f, 46f));
            name.fontStyle = FontStyle.Bold;
            cardNameLabels.Add(name);

            // 状态文字（已加入 / 未选择 / 通关 N 次后解锁）
            Text state = NewText("State", card, "", 20, BodyColor, TextAnchor.MiddleCenter);
            SetRect(state.rectTransform, AnchorBottomCenter, AnchorBottomCenter,
                new Vector2(0f, 26f), new Vector2(CardWidth - 20f, 32f));

            cardStateLabels.Add(state);
        }
    }

    // ==================================================================
    // 通用小工具（和 TutorialUI / CodexUI 保持一致）
    // ==================================================================

    private static readonly Vector2 AnchorTopCenter = new(0.5f, 1f);
    private static readonly Vector2 AnchorTopRight = new(1f, 1f);
    private static readonly Vector2 AnchorBottomCenter = new(0.5f, 0f);

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.localScale = Vector3.one;
        return rt;
    }

    private static Text NewText(string name, Transform parent, string content, int size,
        Color color, TextAnchor anchor)
    {
        RectTransform rt = NewRect(name, parent);

        Text text = rt.gameObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = anchor;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;

        return text;
    }

    private static void Stretch(RectTransform rt, float padding = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(padding, padding);
        rt.offsetMax = new Vector2(-padding, -padding);
    }

    private static void Center(RectTransform rt, float width, float height)
    {
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(width, height);
    }

    private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 anchoredPos, Vector2 size)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(anchorMin.x == anchorMax.x ? anchorMin.x : 0.5f,
                               anchorMin.y == anchorMax.y ? anchorMin.y : 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
    }
}
