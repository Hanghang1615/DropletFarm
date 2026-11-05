using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 植物身上 Buff 的悬浮面板（和 <see cref="PlantTooltip"/> 同级，独立的另一个面板）<br/>
/// <br/>
/// <b>和 Tooltip 的分工：</b><br/>
/// · Tooltip 回答「这株植物是干什么的」（玩法描述，永远显示）<br/>
/// · 本面板回答「它身上现在有什么临时效果」（只在真的有 Buff 时出现）<br/>
/// <br/>
/// <b>实现要点：</b><br/>
/// · 全程运行时创建，不需要改 <c>SampleScene</c>（和 <see cref="TutorialUI"/>、MatureCount 一样）<br/>
/// · 纯文字、无背景框，与 Tooltip 的视觉风格一致（Tooltip 本身也没有背景）<br/>
/// · 摆在 Tooltip <b>更外侧</b>（继续朝屏幕中心方向），复用 <see cref="PlantTooltip.PlaceBeside"/>
/// </summary>
public class BuffPanel : MonoBehaviour
{
    /// <summary>面板宽度（与 Tooltip 一致）</summary>
    private const float Width = 150f;

    /// <summary>左右内边距</summary>
    private const float PaddingX = 8f;

    /// <summary>上下内边距</summary>
    private const float PaddingY = 6f;

    /// <summary>与 Tooltip 之间的间隔</summary>
    private const float Gap = 8f;

    /// <summary>正文字号（比 Tooltip 小一档，能塞下更多行）</summary>
    private const int FontSize = 17;

    /// <summary>背景色：淡米白，略透明——纯文字会看不清压在底下的格子内容</summary>
    private static readonly Color BackgroundColor = new Color(0.98f, 0.97f, 0.92f, 0.96f);

    /// <summary>描边色（和文字同色系，让面板边界清楚）</summary>
    private static readonly Color BorderColor = new Color(0.35f, 0.35f, 0.35f, 0.85f);

    /// <summary>描边厚度</summary>
    private const float BorderThickness = 1.5f;

    /// <summary>
    /// 最多显示多少行；超出后截断并补一行「…另有 N 条」<br/>
    /// 画布只有 1200×750，Buff 堆太多时不能无限长高
    /// </summary>
    private const int MaxLines = 8;

    private Text label;

    /// <summary>正在展示的对象（HideIfOwner 靠它判断，和 Tooltip 用同一套约定）</summary>
    public object CurrentOwner { get; private set; }

    private RectTransform currentTarget;
    private Plant currentPlant;

    /// <summary>拼文本用的复用缓冲，避免每次悬停都分配</summary>
    private readonly StringBuilder sb = new();

    // ==================================================================
    // 创建
    // ==================================================================

    /// <summary>
    /// 在指定父容器下创建一个 Buff 面板（初始隐藏）<br/>
    /// 父容器应该和 Tooltip 相同（<c>DescriptionParents</c>）
    /// </summary>
    public static BuffPanel Create(RectTransform parent)
    {
        if (parent == null) return null;

        //⚠ Text 必须是**子物体**：如果和面板在同一个 GameObject 上，
        //   后面给 label 设 anchorMin=0/anchorMax=1 会连面板自己的锚点一起改成拉伸，
        //   面板尺寸就会变成父容器大小（实测 1350×740），必然错位
        GameObject go = new GameObject("__BuffPanel",
            typeof(RectTransform), typeof(Image), typeof(BuffPanel));
        go.transform.SetParent(parent, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(Width, 100f);

        //背景：纯色矩形（不用美术资源，和 RarityBorder 一样的思路）
        Image bg = go.GetComponent<Image>();
        bg.color = BackgroundColor;
        bg.raycastTarget = false;           //不挡射线，避免影响格子的 Hover

        //描边：复用 RarityBorder 的做法——4 条纯色 Image 拼边框
        CreateBorder(go.transform);

        GameObject textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
        textGo.transform.SetParent(go.transform, false);

        Text text = textGo.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = FontSize;
        text.lineSpacing = 1.3f;             //每个 Buff 单开一行，行距留大些避免挤在一起
        text.alignment = TextAnchor.UpperLeft;
        text.supportRichText = true;
        text.raycastTarget = false;                 //不挡射线，避免影响格子的 Hover
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.color = new Color(0.12f, 0.12f, 0.12f, 1f);
        text.text = "";

        BuffPanel panel = go.GetComponent<BuffPanel>();
        panel.label = text;

        go.SetActive(false);
        return panel;
    }

    /// <summary>
    /// 在面板四周画一圈纯色描边（上/下/左/右 4 条 Image）<br/>
    /// 做法与 <see cref="RarityBorder"/> 一致：不依赖任何 sprite，避免多一个要维护的美术资源
    /// </summary>
    private static void CreateBorder(Transform owner)
    {
        GameObject root = new GameObject("__Border", typeof(RectTransform));
        root.transform.SetParent(owner, false);

        RectTransform rootRt = (RectTransform)root.transform;
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        //上、下：横向铺满，高度 = 厚度
        MakeEdge(root.transform, "Top",
            new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0f, 0f), new Vector2(0f, BorderThickness));

        MakeEdge(root.transform, "Bottom",
            new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(0f, 0f), new Vector2(0f, BorderThickness));

        //左、右：纵向铺满，宽度 = 厚度
        MakeEdge(root.transform, "Left",
            new Vector2(0f, 0f), new Vector2(0f, 1f),
            new Vector2(0f, 0f), new Vector2(BorderThickness, 0f));

        MakeEdge(root.transform, "Right",
            new Vector2(1f, 0f), new Vector2(1f, 1f),
            new Vector2(0f, 0f), new Vector2(BorderThickness, 0f));
    }

    /// <summary>画一条边</summary>
    private static void MakeEdge(Transform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;

        Image img = go.GetComponent<Image>();
        img.color = BorderColor;
        img.raycastTarget = false;
    }

    // ==================================================================
    // 显示 / 隐藏
    // ==================================================================

    /// <summary>
    /// 显示某株植物的 Buff 面板<br/>
    /// 植物没有任何「净数值不为 0」的 Buff 时什么都不显示（面板保持隐藏）
    /// </summary>
    public void Show(Plant plant, RectTransform target)
    {
        if (plant == null || plant.buffs == null || !plant.buffs.HasVisibleEffect)
        {
            Hide();
            return;
        }

        CurrentOwner = plant;
        currentTarget = target;
        currentPlant = plant;

        gameObject.SetActive(true);     //先激活，RectTransform 才算得出有效尺寸
        Rebuild();
        FitAndPlace();
    }

    /// <summary>
    /// 悬停期间 Buff 变了（浇水 / 被遗物改 / 成熟清空）时重刷<br/>
    /// 只在「当前正在展示的就是这株植物」时生效，不会干扰别的格子
    /// </summary>
    public void RefreshPlant(Plant plant)
    {
        if (plant == null) return;
        if (!ReferenceEquals(CurrentOwner, plant)) return;

        //Buff 全没了就直接收起面板
        if (plant.buffs == null || !plant.buffs.HasVisibleEffect)
        {
            Hide();
            return;
        }

        Rebuild();
        FitAndPlace();
    }

    /// <summary>隐藏面板</summary>
    public void Hide()
    {
        CurrentOwner = null;
        currentTarget = null;
        currentPlant = null;

        if (gameObject.activeSelf) gameObject.SetActive(false);
    }

    /// <summary>
    /// 只有当面板正在展示 requester 时才隐藏，避免误关别的格子的面板<br/>
    /// 用 <see cref="object.ReferenceEquals"/> 比对，和 Tooltip 的约定一致
    /// </summary>
    public void HideIfOwner(object requester)
    {
        if (!ReferenceEquals(CurrentOwner, requester)) return;
        Hide();
    }

    // ==================================================================
    // 内部：文本与布局
    // ==================================================================

    /// <summary>重新生成文本（按 BuffType 聚合 + 行数截断）</summary>
    private void Rebuild()
    {
        if (label == null || currentPlant == null) return;

        sb.Clear();
        currentPlant.buffs.BuildDescription(sb);

        string text = TruncateLines(sb.ToString(), MaxLines - 1, out int hiddenLines);
        if (hiddenLines > 0) text = $"{text}\n…另有 {hiddenLines} 项";

        label.text = text;
    }

    /// <summary>
    /// 把文本截断到最多 <paramref name="maxLines"/> 行<br/>
    /// <paramref name="hiddenLines"/> 返回被砍掉的行数（0 表示没砍）
    /// </summary>
    private static string TruncateLines(string text, int maxLines, out int hiddenLines)
    {
        hiddenLines = 0;
        if (string.IsNullOrEmpty(text) || maxLines <= 0) return text;

        int lineCount = 1;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '\n') lineCount++;
        }
        if (lineCount <= maxLines) return text;

        //找第 maxLines 个换行的位置，从那里截断
        int seen = 0;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] != '\n') continue;

            seen++;
            if (seen < maxLines) continue;

            hiddenLines = lineCount - maxLines;
            return text.Substring(0, i);
        }

        return text;
    }

    /// <summary>
    /// 按文本量算高度，并摆到 Tooltip 的更外侧
    /// </summary>
    private void FitAndPlace()
    {
        if (label == null) return;

        RectTransform self = (RectTransform)transform;
        RectTransform labelRt = label.rectTransform;

        //面板宽度固定，先把 self 尺寸定下来，label 拉伸出来的宽度才是对的（preferredHeight 依赖它）
        self.sizeDelta = new Vector2(Width, 100f);

        //label 铺满面板，四周留 padding
        labelRt.anchorMin = Vector2.zero;
        labelRt.anchorMax = Vector2.one;
        labelRt.offsetMin = new Vector2(PaddingX, PaddingY);
        labelRt.offsetMax = new Vector2(-PaddingX, -PaddingY);

        float need = label.preferredHeight;
        if (need <= 0f) need = FontSize;

        self.sizeDelta = new Vector2(Width, need + PaddingY * 2f);

        //摆在 Tooltip 外侧（继续朝屏幕中心方向），避免和 Tooltip 重叠
        float extra = 0f;
        var mp = MainPlaying.Instance;
        if (mp != null && mp.Tooltip != null)
        {
            RectTransform tooltipRt = (RectTransform)mp.Tooltip.transform;
            if (tooltipRt.gameObject.activeSelf)
                extra = tooltipRt.rect.width + Gap;
        }

        PlantTooltip.PlaceBeside(self, currentTarget, extra);
    }
}
