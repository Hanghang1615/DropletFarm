using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 新手教程面板（运行时用代码搭出来，不依赖任何美术资源）<br/>
/// <br/>
/// 结构刻意和 <see cref="CodexUI"/> 保持一致：半透明遮罩 + 灰面板 + 右上角关闭按钮，
/// 只是<b>只有一页</b>、内容极简（目标 / 两个数值 / 核心循环 / 操作），不需要滚动。<br/>
/// <br/>
/// 显示内容全部集中在下方几个常量里，改文案只要动那几个字符串即可。
/// </summary>
public class TutorialUI : MonoBehaviour
{
    // ==================== 尺寸常量（画布单位，参考分辨率 1200x750） ====================

    private const float PanelWidth = 920f;
    private const float PanelHeight = 640f;

    /// <summary>正文距面板左右边的最小距离</summary>
    private const float MarginX = 55f;

    /// <summary>正文可用宽度</summary>
    private const float ContentWidth = PanelWidth - MarginX * 2f;

    /// <summary>「操作」表格里按键那一列的宽度</summary>
    private const float KeyColumnWidth = 190f;

    /// <summary>「操作」表格每行的高度</summary>
    private const float KeyRowHeight = 32f;

    /// <summary>标题占据的高度（正文从这个位置往下排）</summary>
    private const float ContentStartY = 84f;

    // ==================== 文案 ====================

    private const string Title = "新手教程";

    private const string GoalHeading = "目标";
    private const string GoalBody = "活到第 <b>30</b> 天。每 <b>3</b> 天交一次租，交不起就结束。";
    private const float GoalBodyHeight = 34f;

    private const string ValuesHeading = "两个数值";
    private const string ValuesBody =
        "<b>成长值</b>：(左上角数字)浇几滴水成熟一次\n" +
        "<b>金币值</b>：(右上角数字)每成熟一次赚多少";
    private const float ValuesBodyHeight = 58f;

    private const string LoopHeading = "怎么玩";
    private const string LoopBody =
        "浇水 → 成熟 → 拿钱 → 商店买植物 / 遗物 → 赚更多钱\n" +
        "每天水补满（<b>10</b> 滴），没用完不会留到第二天。同一株每天最多成熟 <b>30</b> 次。";
    private const float LoopBodyHeight = 60f;

    private const string KeysHeading = "操作";

    /// <summary>「操作」两列表格：左列按键、右列效果</summary>
    private static readonly string[,] KeyRows =
    {
        { "点击植物",  "浇 1 滴水" },
        { "长按植物", "连续快速浇水" },
        { "F",         "显示 / 隐藏植物描述" },
        { "M",         "显示 / 隐藏今日成熟次数" },
        { "ESC",       "取消种下植物/取消使用除草剂" },
    };

    // ==================== 颜色 ====================

    private static readonly Color MaskColor = new(0f, 0f, 0f, 0.55f);
    private static readonly Color PanelColor = new(0.94f, 0.94f, 0.94f, 1f);
    private static readonly Color HeadingColor = new(0.09f, 0.09f, 0.09f, 1f);
    private static readonly Color BodyColor = new(0.24f, 0.24f, 0.24f, 1f);

    // ==================== 运行时状态 ====================

    private RectTransform root;

    /// <summary>是否已经搭好界面</summary>
    private bool built;

    /// <summary>界面是否打开</summary>
    public bool IsOpen => root != null && root.gameObject.activeSelf;

    /// <summary>
    /// 界面是否可用（已搭好、且对象还没被销毁）<br/>
    /// 跨场景后 <see cref="root"/> 会变成 Unity 的「假 null」，所有回调前都要先判这个
    /// </summary>
    private bool IsAlive => built && root != null && this != null;

    // ==================================================================
    // 对外接口
    // ==================================================================

    /// <summary>
    /// 确保界面已经搭好（幂等，重复调用不会有副作用）
    /// </summary>
    public void EnsureBuilt(RectTransform canvasRoot)
    {
        if (built || canvasRoot == null) return;

        built = true;
        BuildUI(canvasRoot);

        root.gameObject.SetActive(false);
    }

    /// <summary>打开教程</summary>
    public void Open()
    {
        if (!IsAlive) return;

        root.gameObject.SetActive(true);
        root.SetAsLastSibling();   //盖在其他面板之上
    }

    /// <summary>关闭教程</summary>
    public void Close()
    {
        if (!IsAlive) return;
        root.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!IsAlive || !root.gameObject.activeSelf) return;

        //ESC 关闭（和图鉴一致）
        if (Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    // ==================================================================
    // 搭界面
    // ==================================================================

    private void BuildUI(RectTransform canvasRoot)
    {
        // ---- 整块遮罩（铺满画布，挡住后面的点击） ----
        root = NewRect("TutorialPanel", canvasRoot);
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
            new Vector2(0f, -14f), new Vector2(500f, 54f));
        title.fontStyle = FontStyle.Bold;

        // ---- 正文（按顺序往下排，y 是「距面板顶部的距离」） ----
        float y = ContentStartY;

        y = AddSection(panel, y, GoalHeading, GoalBody, GoalBodyHeight);
        y = AddSection(panel, y, ValuesHeading, ValuesBody, ValuesBodyHeight);
        y = AddSection(panel, y, LoopHeading, LoopBody, LoopBodyHeight);

        y = AddHeading(panel, y, KeysHeading);
        AddKeyTable(panel, y);

        // ---- 关闭按钮 ----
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

    // ==================================================================
    // 正文排版小工具
    // ==================================================================

    /// <summary>加一个小标题，返回下一个可用位置（距面板顶部）</summary>
    private static float AddHeading(RectTransform panel, float y, string heading)
    {
        Text text = NewText("Heading_" + heading, panel, heading, 27, HeadingColor, TextAnchor.UpperLeft);
        text.fontStyle = FontStyle.Bold;

        SetRect(text.rectTransform, AnchorTopLeft, AnchorTopLeft,
            new Vector2(MarginX, -y), new Vector2(ContentWidth, 32f));

        return y + 34f;
    }

    /// <summary>加一段「小标题 + 正文」，返回下一个可用位置（距面板顶部）</summary>
    private static float AddSection(RectTransform panel, float y, string heading, string body, float bodyHeight)
    {
        y = AddHeading(panel, y, heading);

        Text text = NewText("Body_" + heading, panel, body, 21, BodyColor, TextAnchor.UpperLeft);
        SetRect(text.rectTransform, AnchorTopLeft, AnchorTopLeft,
            new Vector2(MarginX, -y), new Vector2(ContentWidth, bodyHeight));

        //段落之间留一点呼吸空间
        return y + bodyHeight + 22f;
    }

    /// <summary>「操作」两列表格（左列按键、右列效果）</summary>
    private static void AddKeyTable(RectTransform panel, float y)
    {
        for (int i = 0; i < KeyRows.GetLength(0); i++)
        {
            float rowY = y + i * KeyRowHeight;

            Text key = NewText("Key_" + i, panel, KeyRows[i, 0], 21, HeadingColor, TextAnchor.MiddleLeft);
            SetRect(key.rectTransform, AnchorTopLeft, AnchorTopLeft,
                new Vector2(MarginX, -rowY), new Vector2(KeyColumnWidth, KeyRowHeight));

            Text desc = NewText("Desc_" + i, panel, KeyRows[i, 1], 21, BodyColor, TextAnchor.MiddleLeft);
            SetRect(desc.rectTransform, AnchorTopLeft, AnchorTopLeft,
                new Vector2(MarginX + KeyColumnWidth, -rowY),
                new Vector2(ContentWidth - KeyColumnWidth, KeyRowHeight));
        }
    }

    // ==================================================================
    // 通用小工具（和 CodexUI 保持一致）
    // ==================================================================

    private static readonly Vector2 AnchorTopLeft = new(0f, 1f);
    private static readonly Vector2 AnchorTopCenter = new(0.5f, 1f);
    private static readonly Vector2 AnchorTopRight = new(1f, 1f);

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
