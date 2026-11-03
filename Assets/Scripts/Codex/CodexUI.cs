using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 图鉴界面（运行时用代码搭出来，不依赖任何美术资源）<br/>
/// <br/>
/// 结构：<br/>
/// · 顶部 3 个页签：植物 / 遗物 / 灾难<br/>
/// · 中间一个可滚动的网格，按稀有度（灾难按「即时 / 持续」）分组，组内植物再按流派聚在一起<br/>
/// · 未解锁的条目显示灰色的「？？？」<br/>
/// · 底部显示选中条目的名字 / 稀有度 / 描述<br/>
/// · 快捷键 <b>Ctrl+Shift+U</b>：一键解锁全部图鉴（测试用，免得每次打包都要重新玩一遍）
/// </summary>
public class CodexUI : MonoBehaviour
{
    // ==================== 尺寸常量（画布单位，参考分辨率 1200x750） ====================

    private const float PanelWidth = 1020f;
    private const float PanelHeight = 660f;

    private const float CellSize = 108f;
    private const float CellSpacing = 8f;
    private const int ColumnCount = 8;

    private const float GridWidth = ColumnCount * CellSize + (ColumnCount - 1) * CellSpacing;  // 920

    private const float ScrollHeight = 380f;
    private const float ScrollWidth = 960f;
    private const float ScrollbarWidth = 12f;
    private const float HeaderHeight = 34f;

    /// <summary>内容顶部内边距</summary>
    private const float ContentPaddingTop = 6f;

    /// <summary>内容底部内边距</summary>
    private const float ContentPaddingBottom = 10f;

    /// <summary>分组标题与上方的间距</summary>
    private const float GroupGap = 14f;

    // ==================== 颜色 ====================

    private static readonly Color MaskColor = new(0f, 0f, 0f, 0.55f);
    private static readonly Color PanelColor = new(0.94f, 0.94f, 0.94f, 1f);
    private static readonly Color CellBgColor = new(1f, 1f, 1f, 1f);
    private static readonly Color LockedBorderColor = new(0.52f, 0.52f, 0.52f, 1f);
    private static readonly Color LockedCellBgColor = new(0.78f, 0.78f, 0.78f, 1f);
    private static readonly Color TextColor = new(0.16f, 0.16f, 0.16f, 1f);
    private static readonly Color LockedTextColor = new(0.35f, 0.35f, 0.35f, 1f);

    /// <summary>格子里「成长 / 金币」小字的颜色（比名字浅一档，不抢眼）</summary>
    private static readonly Color StatsColor = new(0.34f, 0.34f, 0.34f, 1f);
    private static readonly Color TabNormalColor = new(0.82f, 0.82f, 0.82f, 1f);
    private static readonly Color TabSelectedColor = new(1f, 0.78f, 0.15f, 1f);

    /// <summary>「即时灾难」分组用的颜色（橙）</summary>
    private static readonly Color InstantDisasterColor = new(0.92f, 0.48f, 0.20f, 1f);

    /// <summary>「持续灾难」分组用的颜色（紫蓝）</summary>
    private static readonly Color LastingDisasterColor = new(0.45f, 0.38f, 0.82f, 1f);

    // ==================== 运行时状态 ====================

    private enum Page
    {
        Plant,
        Relic,
        Disaster,
    }

    /// <summary>图鉴里的一个条目</summary>
    private class Entry
    {
        public string id;
        public string name;
        public string description;
        public Color borderColor;
        public bool unlocked;
        public PlantType plantType;
        public RelicType relicType;

        /// <summary>植物成长值；-1 表示不是植物（遗物 / 灾难），格子里不显示</summary>
        public int growth = -1;

        /// <summary>植物基础获取金币数（只对植物有意义）</summary>
        public int coin;
    }

    /// <summary>一个分组（稀有度 / 灾难类型）</summary>
    private class Group
    {
        public string title;
        public List<Entry> entries = new();
    }

    private readonly List<Group> plantGroups = new();
    private readonly List<Group> relicGroups = new();
    private readonly List<Group> disasterGroups = new();

    private RectTransform root;          //整块遮罩
    private RectTransform contentRoot;   //滚动区域里的 Content
    private Text progressText;
    private Text detailNameText;
    private Text detailDescText;

    private readonly List<Button> tabButtons = new();
    private readonly List<Text> tabLabels = new();

    private Page currentPage = Page.Plant;
    private Entry selectedEntry;

    /// <summary>是否已经搭好界面</summary>
    private bool built;

    /// <summary>界面是否打开</summary>
    public bool IsOpen => root != null && root.gameObject.activeSelf;

    /// <summary>
    /// 界面是否可用（已搭好、且对象还没被销毁）<br/>
    /// 跨场景后 <see cref="root"/> 会变成 Unity 的「假 null」，所有回调前都要先判这个
    /// </summary>
    private bool IsAlive => built && root != null && this != null;

    private Font font;

    // ==================================================================
    // 对外接口
    // ==================================================================

    /// <summary>
    /// 确保界面已经搭好（幂等）
    /// </summary>
    public void EnsureBuilt(RectTransform canvasRoot)
    {
        if (built || canvasRoot == null) return;

        built = true;
        font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        CodexManager.Instance.EnsureLoaded();
        CodexManager.Instance.Changed += OnCodexChanged;

        BuildUI(canvasRoot);
        RebuildAllData();
        RefreshAll();

        root.gameObject.SetActive(false);
    }

    /// <summary>打开图鉴</summary>
    public void Open()
    {
        if (!IsAlive) return;

        RebuildAllData();   //每次打开都重算解锁状态，保证是最新的
        RefreshAll();

        root.gameObject.SetActive(true);
        root.SetAsLastSibling();
    }

    /// <summary>关闭图鉴</summary>
    public void Close()
    {
        if (!IsAlive) return;
        root.gameObject.SetActive(false);
    }

    /// <summary>当前页切到哪一页</summary>
    public void ShowPage(int pageIndex)
    {
        ShowPage((Page)Mathf.Clamp(pageIndex, 0, 2));
    }

    private void OnCodexChanged()
    {
        if (!IsAlive) return;

        RebuildAllData();
        RefreshAll();
    }

    /// <summary>
    /// 场景切换时本组件会被销毁，必须把事件退订掉<br/>
    /// ⚠ <see cref="CodexManager"/> 是静态单例、跨场景存活；不退订的话，
    /// 进游戏后每次种植物/买遗物都会回调到已销毁的界面，报 MissingReferenceException
    /// </summary>
    private void OnDestroy()
    {
        CodexManager.Instance.Changed -= OnCodexChanged;
    }

    private void Update()
    {
        if (!IsAlive || !root.gameObject.activeSelf) return;

        //一键解锁全图鉴（测试用）
        if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
        {
            if (Input.GetKeyDown(KeyCode.U)
                && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)))
            {
                CodexManager.Instance.UnlockAll();
            }
        }

        //ESC 关闭
        if (Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    // ==================================================================
    // 搭界面
    // ==================================================================

    private void BuildUI(RectTransform canvasRoot)
    {
        // ---- 整块遮罩（铺满画布，挡住后面的点击） ----
        root = NewRect("CodexPanel", canvasRoot);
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
        Text title = NewText("Title", panel, "图鉴", 44, TextColor, TextAnchor.MiddleCenter);
        SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -14f), new Vector2(400f, 52f));
        title.fontStyle = FontStyle.Bold;

        // 页签
        string[] tabNames = { "植物", "遗物", "灾难" };
        for (int i = 0; i < tabNames.Length; i++)
        {
            int index = i;

            RectTransform tabRt = NewRect($"Tab_{i}", panel);
            SetRect(tabRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-330f + i * 180f, -74f), new Vector2(160f, 46f));

            Image tabImg = tabRt.gameObject.AddComponent<Image>();
            tabImg.color = TabNormalColor;

            Button tabBtn = tabRt.gameObject.AddComponent<Button>();
            tabBtn.targetGraphic = tabImg;
            tabBtn.onClick.AddListener(delegate { ShowPage(index); });
            tabButtons.Add(tabBtn);

            Text tabText = NewText("Label", tabRt, tabNames[i], 26, TextColor, TextAnchor.MiddleCenter);
            Stretch(tabText.rectTransform);
            tabLabels.Add(tabText);
        }

        // 解锁进度
        progressText = NewText("Progress", panel, "", 22, TextColor, TextAnchor.MiddleRight);
        SetRect(progressText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-30f, -74f), new Vector2(320f, 46f));

        // ---- 滚动区域 ----
        RectTransform scrollRt = NewRect("ScrollView", panel);
        SetRect(scrollRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -134f), new Vector2(ScrollWidth, ScrollHeight));

        ScrollRect scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        // Viewport（用 RectMask2D 裁剪，不需要额外 Image）
        RectTransform viewport = NewRect("Viewport", scrollRt);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.pivot = new Vector2(0.5f, 0.5f);
        viewport.offsetMin = new Vector2(0f, 0f);
        viewport.offsetMax = new Vector2(-ScrollbarWidth - 4f, 0f);
        viewport.gameObject.AddComponent<RectMask2D>();
        Image viewportImg = viewport.gameObject.AddComponent<Image>();
        viewportImg.color = new Color(1f, 1f, 1f, 0.001f);   //极淡，仅用于接收拖拽
        scroll.viewport = viewport;

        // Content（高度在 RebuildContent 里手动算，不走 LayoutGroup，避免和 ContentSizeFitter 打架）
        contentRoot = NewRect("Content", viewport);
        contentRoot.anchorMin = new Vector2(0f, 1f);
        contentRoot.anchorMax = new Vector2(1f, 1f);
        contentRoot.pivot = new Vector2(0.5f, 1f);
        contentRoot.anchoredPosition = Vector2.zero;
        contentRoot.sizeDelta = new Vector2(0f, 0f);

        scroll.content = contentRoot;

        // ---- 竖直滚动条 ----
        RectTransform scrollbarRt = NewRect("Scrollbar", scrollRt);
        scrollbarRt.anchorMin = new Vector2(1f, 0f);
        scrollbarRt.anchorMax = new Vector2(1f, 1f);
        scrollbarRt.pivot = new Vector2(1f, 0.5f);
        scrollbarRt.anchoredPosition = Vector2.zero;
        scrollbarRt.sizeDelta = new Vector2(ScrollbarWidth, 0f);

        Image scrollbarBg = scrollbarRt.gameObject.AddComponent<Image>();
        scrollbarBg.color = new Color(0.85f, 0.85f, 0.85f, 1f);

        RectTransform handleRt = NewRect("Handle", scrollbarRt);
        //⚠ sizeDelta 必须是 0：Scrollbar 只会改 handle 的 anchor，如果这里留着 100x100，
        //   handle 会被撑成「父级宽 12 + 100」，直接盖住右上角的解锁进度文字
        handleRt.sizeDelta = Vector2.zero;
        Image handleImg = handleRt.gameObject.AddComponent<Image>();
        handleImg.color = new Color(0.58f, 0.58f, 0.58f, 1f);

        Scrollbar scrollbar = scrollbarRt.gameObject.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = handleRt;
        scrollbar.targetGraphic = handleImg;

        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

        // ---- 底部详情 ----
        detailNameText = NewText("DetailName", panel, "", 26, TextColor, TextAnchor.MiddleLeft);
        SetRect(detailNameText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 104f), new Vector2(PanelWidth - 80f, 34f));
        detailNameText.fontStyle = FontStyle.Bold;

        detailDescText = NewText("DetailDesc", panel, "", 21, TextColor, TextAnchor.UpperLeft);
        SetRect(detailDescText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 22f), new Vector2(PanelWidth - 80f, 72f));

        // ---- 关闭按钮 ----
        RectTransform closeRt = NewRect("CloseButton", panel);
        SetRect(closeRt, new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-30f, -14f), new Vector2(52f, 46f));
        Image closeImg = closeRt.gameObject.AddComponent<Image>();
        closeImg.color = new Color(0.85f, 0.36f, 0.36f, 1f);
        Button closeBtn = closeRt.gameObject.AddComponent<Button>();
        closeBtn.targetGraphic = closeImg;
        closeBtn.onClick.AddListener(Close);

        Text closeText = NewText("Label", closeRt, "×", 34, Color.white, TextAnchor.MiddleCenter);
        Stretch(closeText.rectTransform);

        // ---- 一键解锁提示（小字，玩家看不到重点但开发者能发现） ----
        Text hint = NewText("Hint", panel, "Ctrl+Shift+U 一键解锁全部", 17,
            new Color(0.62f, 0.62f, 0.62f, 1f), TextAnchor.LowerRight);
        SetRect(hint.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-24f, 4f), new Vector2(340f, 24f));
    }

    // ==================================================================
    // 数据
    // ==================================================================

    /// <summary>重新扫描所有植物 / 遗物 / 灾难，并按分组排好</summary>
    private void RebuildAllData()
    {
        CodexManager.Instance.EnsureLoaded();

        plantGroups.Clear();
        relicGroups.Clear();
        disasterGroups.Clear();

        BuildPlantGroups();
        BuildRelicGroups();
        BuildDisasterGroups();
    }

    /// <summary>
    /// 植物：稀有度 白 → 绿 → 蓝 → 金；组内按流派 草 → 花 → 菇 → 果 → 无流派
    /// </summary>
    private void BuildPlantGroups()
    {
        Rarity[] order = { Rarity.White, Rarity.Green, Rarity.Blue, Rarity.Golden };

        foreach (Rarity rarity in order)
        {
            List<PlantType> types = new();

            foreach (PlantType t in System.Enum.GetValues(typeof(PlantType)))
            {
                Plant probe = null;
                try { probe = PlantFactory.Instance.GetPlant(t); }
                catch { continue; }

                if (probe == null || probe.rarity != rarity) continue;
                types.Add(t);
            }

            if (types.Count == 0) continue;

            //组内：先按流派（草花菇果无），再按名字
            types.Sort((a, b) =>
            {
                int ta = TribeRank(PlantFactory.Instance.GetPlant(a));
                int tb = TribeRank(PlantFactory.Instance.GetPlant(b));
                if (ta != tb) return ta.CompareTo(tb);

                return string.CompareOrdinal(PlantFactory.Instance.GetPlant(a).name,
                                             PlantFactory.Instance.GetPlant(b).name);
            });

            Group group = new() { title = $"{RarityLabel(rarity)}植物" };

            foreach (PlantType t in types)
            {
                Plant p = PlantFactory.Instance.GetPlant(t);

                group.entries.Add(new Entry
                {
                    id = t.ToString(),
                    name = p.name,
                    description = p.Description,
                    borderColor = RarityBorder.GetRarityColor(rarity),
                    unlocked = CodexManager.Instance.IsPlantUnlocked(t),
                    plantType = t,

                    //格子 / 详情里要显示的「成长值 / 获取金币数」
                    //⚠ 取的是新建实例的值（不含遗物、光环等运行时加成），作为图鉴的基础数值展示
                    growth = p.growthTime,
                    coin = p.coin,
                });
            }

            plantGroups.Add(group);
        }
    }

    /// <summary>
    /// 流派排序权重：草 0 / 花 1 / 菇 2 / 果 3 / 无流派 4
    /// </summary>
    private static int TribeRank(Plant p)
    {
        if (p == null || p.SpecialNames == null || p.SpecialNames.Count == 0) return 4;

        if (p.SpecialNames.Contains(SpecialName.Grass)) return 0;
        if (p.SpecialNames.Contains(SpecialName.Flower)) return 1;
        if (p.SpecialNames.Contains(SpecialName.Mushroom)) return 2;
        if (p.SpecialNames.Contains(SpecialName.Fruit)) return 3;

        return 4;
    }

    /// <summary>遗物：稀有度 白 → 绿 → 蓝 → 金，组内按名字</summary>
    private void BuildRelicGroups()
    {
        Rarity[] order = { Rarity.White, Rarity.Green, Rarity.Blue, Rarity.Golden };

        foreach (Rarity rarity in order)
        {
            List<RelicType> types = new();

            foreach (RelicType t in System.Enum.GetValues(typeof(RelicType)))
            {
                Relic probe = null;
                try { probe = RelicFactory.Instance.GetRelic(t); }
                catch { continue; }

                if (probe == null || probe.rarity != rarity) continue;
                types.Add(t);
            }

            if (types.Count == 0) continue;

            types.Sort((a, b) => string.CompareOrdinal(
                RelicFactory.Instance.GetRelic(a).name,
                RelicFactory.Instance.GetRelic(b).name));

            Group group = new() { title = $"{RarityLabel(rarity)}遗物" };

            foreach (RelicType t in types)
            {
                Relic r = RelicFactory.Instance.GetRelic(t);

                group.entries.Add(new Entry
                {
                    id = t.ToString(),
                    name = r.name,
                    description = r.DisplayDescription,
                    borderColor = RarityBorder.GetRarityColor(rarity),
                    unlocked = CodexManager.Instance.IsRelicUnlocked(t),
                    relicType = t,
                });
            }

            relicGroups.Add(group);
        }
    }

    /// <summary>灾难：即时 → 持续（灾难没有稀有度，按这个分）</summary>
    private void BuildDisasterGroups()
    {
        List<DisasterBase> instant = new();
        List<DisasterBase> lasting = new();

        //对局中灾难池会被抽掉一部分，这里用一份完整的快照
        foreach (var d in AllDisasterProbes())
        {
            if (d == null) continue;
            if (d.IsInstant) instant.Add(d);
            else lasting.Add(d);
        }

        instant.Sort((a, b) => string.CompareOrdinal(a.DisasterName, b.DisasterName));
        lasting.Sort((a, b) => string.CompareOrdinal(a.DisasterName, b.DisasterName));

        if (instant.Count > 0)
        {
            Group g = new() { title = "即时灾难" };
            foreach (var d in instant) g.entries.Add(MakeDisasterEntry(d, InstantDisasterColor));
            disasterGroups.Add(g);
        }

        if (lasting.Count > 0)
        {
            Group g = new() { title = "持续灾难" };
            foreach (var d in lasting) g.entries.Add(MakeDisasterEntry(d, LastingDisasterColor));
            disasterGroups.Add(g);
        }
    }

    private Entry MakeDisasterEntry(DisasterBase d, Color color)
    {
        return new Entry
        {
            id = d.DisasterName,
            name = d.DisasterName,
            description = d.Description,
            borderColor = color,
            unlocked = CodexManager.Instance.IsDisasterUnlocked(d.DisasterName),
        };
    }

    /// <summary>
    /// 拿一份完整的灾难原型列表（不破坏当前对局的灾难池）
    /// </summary>
    private static List<DisasterBase> AllDisasterProbes()
    {
        var result = new List<DisasterBase>();

        var pool = DisasterManager.Instance.disasterList;
        if (pool == null) return result;

        var backup = new List<DisasterBase>(pool);

        DisasterManager.Instance.ResetDisasters();
        result.AddRange(DisasterManager.Instance.disasterList);

        DisasterManager.Instance.disasterList.Clear();
        DisasterManager.Instance.disasterList.AddRange(backup);

        return result;
    }

    private static string RarityLabel(Rarity rarity)
    {
        switch (rarity)
        {
            case Rarity.White: return "白色";
            case Rarity.Blue: return "蓝色";
            case Rarity.Golden: return "金色";
            default: return "绿色";
        }
    }

    // ==================================================================
    // 刷新
    // ==================================================================

    private void ShowPage(Page page)
    {
        if (!IsAlive) return;

        currentPage = page;
        selectedEntry = null;

        RefreshTabs();
        RebuildContent();
        RefreshDetail();
    }

    private void RefreshAll()
    {
        if (!IsAlive) return;

        RefreshTabs();
        RebuildContent();
        RefreshDetail();
    }

    private void RefreshTabs()
    {
        if (!IsAlive) return;

        for (int i = 0; i < tabButtons.Count; i++)
        {
            if (tabButtons[i] == null) continue;

            bool selected = i == (int)currentPage;

            Image img = tabButtons[i].GetComponent<Image>();
            if (img != null) img.color = selected ? TabSelectedColor : TabNormalColor;

            if (i < tabLabels.Count && tabLabels[i] != null)
                tabLabels[i].fontStyle = selected ? FontStyle.Bold : FontStyle.Normal;
        }

        if (progressText != null)
        {
            int unlocked;
            int total;

            switch (currentPage)
            {
                case Page.Relic:
                    unlocked = CodexManager.Instance.UnlockedRelicCount;
                    total = CountEntries(relicGroups);
                    break;
                case Page.Disaster:
                    unlocked = CodexManager.Instance.UnlockedDisasterCount;
                    total = CountEntries(disasterGroups);
                    break;
                default:
                    unlocked = CodexManager.Instance.UnlockedPlantCount;
                    total = CountEntries(plantGroups);
                    break;
            }

            progressText.text = $"已解锁 {unlocked} / {total}";
        }
    }

    private static int CountEntries(List<Group> groups)
    {
        int n = 0;
        foreach (var g in groups) n += g.entries.Count;
        return n;
    }

    private List<Group> CurrentGroups()
    {
        switch (currentPage)
        {
            case Page.Relic: return relicGroups;
            case Page.Disaster: return disasterGroups;
            default: return plantGroups;
        }
    }

    /// <summary>
    /// 按当前页重建滚动内容<br/>
    /// <br/>
    /// <b>全手动定位</b>：不用 VerticalLayoutGroup / ContentSizeFitter 嵌套 —— 那样 Grid 的高度会被
    /// 父级 LayoutGroup 抢着算，最后被压扁，格子全挤成细条。这里自己按行数把每块的高度算出来。
    /// </summary>
    private void RebuildContent()
    {
        if (!IsAlive || contentRoot == null) return;

        //先清空旧的分组
        //⚠ 必须先脱离父级再 Destroy：Destroy 是延迟到帧末才真正销毁的，
        //   如果只调 Destroy，同一帧内新建的格子会和旧格子一起被 GridLayoutGroup 排版/显示，
        //   结果就是切页后新页面里混着上一页的残留格子（实测会看到遗物名出现在灾难页里）
        for (int i = contentRoot.childCount - 1; i >= 0; i--)
        {
            Transform child = contentRoot.GetChild(i);
            child.SetParent(null, false);
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        //Content 宽度（随 Viewport 拉伸，这里取布局后的实际宽度；还没算出来就用理论值）
        float contentWidth = ScrollWidth - ScrollbarWidth - 4f;

        float cursorY = -ContentPaddingTop;   //当前写到哪一行（负数往下走）

        foreach (Group group in CurrentGroups())
        {
            if (group.entries.Count == 0) continue;

            // ---- 分组标题 ----
            Text header = NewText($"Header_{group.title}", contentRoot, group.title, 24,
                new Color(0.28f, 0.28f, 0.28f, 1f), TextAnchor.MiddleLeft);
            header.fontStyle = FontStyle.Bold;

            SetTopLeft(header.rectTransform, cursorY, contentWidth, HeaderHeight);
            cursorY -= HeaderHeight;

            // ---- 网格 ----
            int rows = Mathf.CeilToInt(group.entries.Count / (float)ColumnCount);
            float gridHeight = rows * CellSize + Mathf.Max(0, rows - 1) * CellSpacing;

            RectTransform gridRt = NewRect($"Grid_{group.title}", contentRoot);
            SetTopLeft(gridRt, cursorY, contentWidth, gridHeight);

            GridLayoutGroup grid = gridRt.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(CellSize, CellSize);
            grid.spacing = new Vector2(CellSpacing, CellSpacing);
            grid.padding = new RectOffset(0, 0, 0, 0);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = ColumnCount;
            grid.childAlignment = TextAnchor.UpperLeft;
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;

            foreach (Entry entry in group.entries)
            {
                BuildCell(gridRt, entry);
            }

            cursorY -= gridHeight + GroupGap;
        }

        //Content 总高度：cursorY 现在是负的，取反就是已用高度
        float totalHeight = -cursorY - GroupGap + ContentPaddingBottom;
        contentRoot.sizeDelta = new Vector2(0f, Mathf.Max(totalHeight, 0f));

        //滚回顶部，避免换页后停在上次的滚动位置
        ScrollRect scroll = contentRoot.GetComponentInParent<ScrollRect>();
        if (scroll != null) scroll.verticalNormalizedPosition = 1f;
    }

    /// <summary>
    /// 按「顶部左对齐、往下第 offsetY」摆一个元素（offsetY 传负数）
    /// </summary>
    private static void SetTopLeft(RectTransform rt, float offsetY, float width, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, offsetY);
        rt.sizeDelta = new Vector2(0f, height);
    }

    /// <summary>造一个格子</summary>
    private void BuildCell(RectTransform gridRt, Entry entry)
    {
        RectTransform cellRt = NewRect($"Cell_{entry.id}", gridRt);

        Image borderImg = cellRt.gameObject.AddComponent<Image>();
        borderImg.color = entry.unlocked ? entry.borderColor : LockedBorderColor;

        Button btn = cellRt.gameObject.AddComponent<Button>();
        btn.targetGraphic = borderImg;

        Entry captured = entry;
        btn.onClick.AddListener(delegate { SelectEntry(captured); });

        //内层底色（比外框小一圈，视觉上形成边框）
        RectTransform innerRt = NewRect("Inner", cellRt);
        Stretch(innerRt);
        innerRt.offsetMin = new Vector2(4f, 4f);
        innerRt.offsetMax = new Vector2(-4f, -4f);

        Image innerImg = innerRt.gameObject.AddComponent<Image>();
        innerImg.color = entry.unlocked ? CellBgColor : LockedCellBgColor;
        innerImg.raycastTarget = false;

        //名字
        string label = entry.unlocked ? entry.name : "？？？";
        Text nameText = NewText("Name", innerRt, label, 20,
            entry.unlocked ? TextColor : LockedTextColor, TextAnchor.MiddleCenter);
        Stretch(nameText.rectTransform);
        nameText.rectTransform.offsetMin = new Vector2(4f, 4f);
        nameText.rectTransform.offsetMax = new Vector2(-4f, -4f);

        //植物格子的下半部分留给「成长 / 金币」两行小字（名字相应上移，只占上半部分）
        string stats = BuildStatsLabel(entry);
        if (!string.IsNullOrEmpty(stats))
        {
            nameText.rectTransform.anchorMin = new Vector2(0f, 0.42f);
            nameText.rectTransform.offsetMin = new Vector2(4f, 0f);

            Text statsText = NewText("Stats", innerRt, stats, 15, StatsColor, TextAnchor.MiddleCenter);
            Stretch(statsText.rectTransform);
            statsText.rectTransform.offsetMin = new Vector2(4f, 4f);
            statsText.rectTransform.offsetMax = new Vector2(-4f, 0f);
            statsText.rectTransform.anchorMax = new Vector2(1f, 0.42f);
        }

        //名字太长就缩字号（最多缩到 13）
        FitCellText(nameText, entry.unlocked ? entry.name : "？？？");
    }

    /// <summary>
    /// 格子里「成长 / 金币」两行小字（<b>已解锁的植物</b>才有，其余返回空串）
    /// </summary>
    private static string BuildStatsLabel(Entry entry)
    {
        if (entry == null || !entry.unlocked || entry.growth < 0) return "";

        return $"成长 {entry.growth}\n金币 {entry.coin}";
    }

    /// <summary>格子里的名字放不下时逐级缩字号</summary>
    private static void FitCellText(Text text, string content)
    {
        if (text == null) return;

        text.fontSize = 20;

        RectTransform rt = text.rectTransform;
        float width = rt.rect.width;
        if (width <= 0f) width = CellSize - 8f;

        //按字符宽度粗略估算：中文约等于字号，英文约一半
        for (int size = 20; size >= 13; size--)
        {
            text.fontSize = size;

            float need = EstimateWidth(content, size);
            if (need <= width) return;
        }
    }

    /// <summary>粗略估算一行文字的宽度（画布单位）</summary>
    private static float EstimateWidth(string content, int fontSize)
    {
        if (string.IsNullOrEmpty(content)) return 0f;

        float total = 0f;
        foreach (char c in content)
        {
            //中日韩字符按全角算，其余按半角
            total += c >= 0x2E80 ? fontSize : fontSize * 0.55f;
        }

        return total;
    }

    private void SelectEntry(Entry entry)
    {
        selectedEntry = entry;
        RefreshDetail();
    }

    private void RefreshDetail()
    {
        if (!IsAlive || detailNameText == null || detailDescText == null) return;

        if (selectedEntry == null)
        {
            detailNameText.text = "";
            detailDescText.text = "点击上方格子查看详情";
            return;
        }

        if (!selectedEntry.unlocked)
        {
            detailNameText.text = "？？？";
            detailDescText.text = "尚未解锁";
            return;
        }

        detailNameText.text = BuildDetailLabel(selectedEntry);
        detailDescText.text = selectedEntry.description;
    }

    /// <summary>
    /// 详情栏的名字：植物在后面额外跟一段小字的「成长 / 金币」
    /// </summary>
    private static string BuildDetailLabel(Entry entry)
    {
        if (entry == null) return "";
        if (entry.growth < 0) return entry.name;

        return $"{entry.name}    <size=20>成长 {entry.growth} · 金币 {entry.coin}</size>";
    }

    // ==================================================================
    // 小工具
    // ==================================================================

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

    /// <summary>铺满父容器</summary>
    private static void Stretch(RectTransform rt, float padding = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(padding, padding);
        rt.offsetMax = new Vector2(-padding, -padding);
    }

    /// <summary>居中并指定尺寸</summary>
    private static void Center(RectTransform rt, float width, float height)
    {
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(width, height);
    }

    /// <summary>指定锚点 / 位置 / 尺寸</summary>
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
