using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 稀有度外框：紧贴目标矩形边界画一圈纯色边框，颜色 = 该稀有度对应的颜色<br/>
/// <br/>
/// 实现方式：在目标下挂一个铺满的子物体，里面再用 4 条纯色 Image 拼出上下左右四边。<br/>
/// 之所以不用 Outline 组件：Outline 只是把原图形复制偏移，底色不透明时贴在同一位置根本看不见；
/// 也不用美术资源，避免多一个必须维护的 sprite。<br/>
/// <br/>
/// 边框会插到父物体的**第一个子节点**：这样它盖住目标自己的底色，但仍在文字之下（不挡名字/数值）。
/// </summary>
public class RarityBorder : MonoBehaviour
{
    /// <summary>子物体名字，用于复用时不重复创建</summary>
    private const string BorderRootName = "__RarityBorder";

    /// <summary>默认边框厚度（画布单位）</summary>
    public const float DefaultThickness = 4f;

    /// <summary>四边的 Image，顺序：上、下、左、右</summary>
    private Image[] edges;

    // ==================== 稀有度颜色 ====================
    // 格子底色是白色，所以「白色品质」用中灰（太浅会和白底融在一起看不见）

    private static readonly Color WhiteColor = new Color(0.60f, 0.60f, 0.60f, 1f);
    private static readonly Color GreenColor = new Color(0.25f, 0.76f, 0.33f, 1f);
    private static readonly Color BlueColor = new Color(0.22f, 0.52f, 0.95f, 1f);
    private static readonly Color GoldenColor = new Color(1f, 0.78f, 0.15f, 1f);

    /// <summary>
    /// 取稀有度对应的边框颜色
    /// </summary>
    public static Color GetRarityColor(Rarity rarity)
    {
        switch (rarity)
        {
            case Rarity.White: return WhiteColor;
            case Rarity.Green: return GreenColor;
            case Rarity.Blue: return BlueColor;
            case Rarity.Golden: return GoldenColor;
            default: return WhiteColor;
        }
    }

    /// <summary>
    /// 给目标套上/更新稀有度边框（可重复调用，不会叠加）<br/>
    /// target 为 null 时什么都不做
    /// </summary>
    public static void Apply(RectTransform target, Rarity rarity, float thickness = DefaultThickness)
    {
        if (target == null) return;

        RarityBorder border = GetOrCreate(target, thickness);
        border.SetColor(GetRarityColor(rarity));
        border.gameObject.SetActive(true);
    }

    /// <summary>
    /// 隐藏边框（例如空遗物格子）。没有边框时直接跳过
    /// </summary>
    public static void Hide(RectTransform target)
    {
        if (target == null) return;

        Transform existing = target.Find(BorderRootName);
        if (existing != null) existing.gameObject.SetActive(false);
    }

    /// <summary>
    /// 取出已有边框（挂在 target 上），没有就创建
    /// </summary>
    private static RarityBorder GetOrCreate(RectTransform target, float thickness)
    {
        RarityBorder border = target.GetComponent<RarityBorder>();
        if (border != null && border.edges != null && border.edges.Length == 4)
        {
            //厚度只在第一次创建时用，之后沿用（不同格子尺寸不同，但同一个格子不会变）
            return border;
        }

        //可能上一次创建了子物体但组件丢了（例如编辑器里手动删过），先清掉残留
        Transform stale = target.Find(BorderRootName);
        if (stale != null) Destroy(stale.gameObject);

        GameObject rootGo = new GameObject(BorderRootName, typeof(RectTransform));
        RectTransform root = (RectTransform)rootGo.transform;
        root.SetParent(target, false);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;
        root.pivot = new Vector2(0.5f, 0.5f);
        root.localScale = Vector3.one;

        //排在第一个：盖住父物体底色，但仍在名字/数值等文字下面
        root.SetAsFirstSibling();

        border = rootGo.AddComponent<RarityBorder>();
        border.edges = new Image[4]
        {
            CreateEdge(root, "Top",    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, thickness)),
            CreateEdge(root, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, thickness)),
            CreateEdge(root, "Left",   new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(thickness, 0f)),
            CreateEdge(root, "Right",  new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(thickness, 0f)),
        };

        return border;
    }

    /// <summary>
    /// 造一条贴着某一边的纯色细条
    /// </summary>
    private static Image CreateEdge(RectTransform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);

        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        //贴边：anchoredPosition 归零即与对应边齐平（上/左/下/右各自由锚点决定）
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = sizeDelta;

        Image img = go.GetComponent<Image>();
        img.sprite = null;          //无 sprite 的 Image 会渲染成纯色矩形
        img.type = Image.Type.Simple;
        img.raycastTarget = false;  //别挡住格子的点击
        img.maskable = false;

        return img;
    }

    /// <summary>
    /// 设置四边颜色
    /// </summary>
    public void SetColor(Color color)
    {
        if (edges == null) return;

        for (int i = 0; i < edges.Length; i++)
        {
            if (edges[i] == null) continue;
            edges[i].color = color;
        }
    }
}
