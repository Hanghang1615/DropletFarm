using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 全局唯一的悬浮提示框（挂在 TooltipCanvas/DescriptionParents/Tooltip 上）<br/>
/// 全程只改文本、位置和显隐，不切换父物体，避免 UGUI 射线时序 bug
/// </summary>
public class PlantTooltip : MonoBehaviour
{
    public Text Name;
    public Text Grow;
    public Text Description;

    /// <summary>
    /// 当前正在显示的对象（Plant 或 Relic），null 表示 Tooltip 未显示
    /// </summary>
    public object CurrentOwner { get; private set; }

    /// <summary>
    /// 提示框与目标之间的间距
    /// </summary>
    private const float Gap = 8f;

    /// <summary>
    /// 提示框距离父容器边缘的最小留白
    /// </summary>
    private const float EdgePadding = 10f;

    /// <summary>
    /// 描述框顶部距面板顶部的距离（Name/Grow 占掉的高度）
    /// </summary>
    private const float DescriptionTop = 70f;

    /// <summary>
    /// 描述框默认高度（短描述时不缩小，保持原面板大小）
    /// </summary>
    private const float MinDescriptionHeight = 180f;

    /// <summary>
    /// 描述文本下方的留白
    /// </summary>
    private const float DescriptionBottomPadding = 8f;

    /// <summary>
    /// 描述文本超出默认高度时，面板跟着长高，避免长描述被截断
    /// </summary>
    private void FitDescriptionHeight()
    {
        RectTransform self = (RectTransform)transform;
        RectTransform descRt = (RectTransform)Description.transform;

        float need = MeasureDescriptionHeight(descRt.rect.width);
        float height = need > 0f ? need + DescriptionBottomPadding : 0f;
        height = Mathf.Max(MinDescriptionHeight, height);

        //上限：面板总高不能超过父容器的可用高度，否则不管怎么夹都会有一截在屏幕外
        RectTransform parents = transform.parent as RectTransform;
        if (parents != null)
        {
            float maxPanelHeight = parents.rect.height - EdgePadding * 2f;
            float maxDescHeight = maxPanelHeight - DescriptionTop;
            if (maxDescHeight >= MinDescriptionHeight)
                height = Mathf.Min(height, maxDescHeight);
        }

        //描述框保持贴顶伸展
        descRt.sizeDelta = new Vector2(descRt.sizeDelta.x, height);
        //面板高度 = 上方固定区 + 描述高度
        self.sizeDelta = new Vector2(self.sizeDelta.x, DescriptionTop + height);
    }

    /// <summary>
    /// 量出描述文本在指定宽度下换行后的实际高度（画布单位）<br/>
    /// 注意不能用 TextGenerator.rectExtents（它返回的是"框高与内容高的较大值"，会失真）
    /// </summary>
    private float MeasureDescriptionHeight(float width)
    {
        if (string.IsNullOrEmpty(Description.text) || width <= 0f) return 0f;

        //preferredHeight 已经是「画布单位」（UGUI 内部会除 pixelsPerUnit），直接用最准
        float preferred = Description.preferredHeight;
        if (preferred > 0f) return preferred;

        //兜底：自己按行累加。
        //⚠ lines[i].height 是**像素**（已经乘过 settings.scaleFactor = canvas.scaleFactor），
        //  而 sizeDelta 用的是**画布单位**，所以必须除回来。
        //  以前少了这一步，测量值直接放大 scaleFactor 倍：分辨率/DPI 越高的机器越是灾难，
        //  长描述的面板会被撑得比整个画布还高（下方留一大片空白、上方顶出屏幕）。
        var settings = Description.GetGenerationSettings(new Vector2(width, 10000f));
        var gen = new TextGenerator();
        gen.Populate(Description.text, settings);

        float height = 0f;
        var lines = gen.lines;
        for (int i = 0; i < lines.Count; i++)
        {
            height += lines[i].height;
        }

        float scaleFactor = GetCanvasScaleFactor();
        if (scaleFactor <= 0f) scaleFactor = 1f;

        return height / scaleFactor;
    }

    /// <summary>所在画布的缩放系数（Overlay 画布也可能是 CanvasScaler 算出的非 1 值）</summary>
    private float GetCanvasScaleFactor()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        return canvas != null ? canvas.scaleFactor : 1f;
    }

    /// <summary>
    /// 在植物格子旁边显示提示框
    /// </summary>
    public void Show(Plant plant, RectTransform target)
    {
        if (plant == null) return;

        Show(plant.DisplayName, $"成长值：{plant.growthTime}", plant.DisplayDescription, plant, target);
    }

    /// <summary>
    /// 植物描述需要重刷时调用（如刚浇完水到达今日成熟上限）<br/>
    /// 只在当前正显示这株植物时才生效，不会干扰别的提示框
    /// </summary>
    public void RefreshPlantDescription(Plant plant)
    {
        if (plant == null || Description == null) return;
        if (!ReferenceEquals(CurrentOwner, plant)) return;

        string text = plant.DisplayDescription;
        if (Description.text == text) return;

        Description.text = text;

        //描述多了一行红字，面板高度和位置都要跟着重算
        FitDescriptionHeight();
        if (currentTarget != null) PlaceNear(currentTarget);
    }

    /// <summary>
    /// 在遗物格子旁边显示提示框<br/>
    /// 副标题显示回收价格（不显示商店售价），描述前面自动带[唯一]<br/>
    /// 「收益来自被回收」的遗物（洒水壶/神秘金）不显示这一行，避免误导
    /// </summary>
    public void Show(Relic relic, RectTransform target)
    {
        if (relic == null) return;

        string subTitle = relic.ShowSellPriceInTooltip
            ? $"回收价格：{relic.SellRewardText}"
            : string.Empty;

        Show(relic.name, subTitle, relic.DisplayDescription, relic, target);
    }

    /// <summary>
    /// 当前对齐的目标格子（描述变长重算位置时用）
    /// </summary>
    private RectTransform currentTarget;

    /// <summary>
    /// 通用显示：赋值文本 + 摆位置 + 激活<br/>
    /// owner 用来区分是谁在占着提示框，HideIfOwner 靠它判断
    /// </summary>
    private void Show(string title, string subTitle, string description, object owner, RectTransform target)
    {
        CurrentOwner = owner;
        currentTarget = target;

        Name.text = title;
        Grow.text = subTitle;
        Description.text = description;

        //先激活再算尺寸/位置，保证 RectTransform 处于有效状态
        gameObject.SetActive(true);
        FitTitleFont();
        FitDescriptionHeight();
        PlaceNear(target);
    }

    /// <summary>
    /// 标题（植物名）的原始字号，第一次使用时记下来，自动缩字前先还原
    /// </summary>
    private int titleDefaultFontSize;

    /// <summary>标题字号的下限（再缩就看不清了）</summary>
    private const int MinTitleFontSize = 12;

    /// <summary>
    /// 让标题始终单行装下<br/>
    /// 带流派前缀后名字会变长（如「(草类;花类)死亡草」），而标题框只有 30 高、垂直方向是 Truncate，<br/>
    /// 一旦换行就会被截掉半个字，所以这里按需缩小字号
    /// </summary>
    private void FitTitleFont()
    {
        if (Name == null) return;

        if (titleDefaultFontSize <= 0) titleDefaultFontSize = Name.fontSize;

        Name.fontSize = titleDefaultFontSize;

        float available = ((RectTransform)Name.transform).rect.width;
        if (available <= 0f) return;

        //preferredWidth 已经是当前字号下的实际宽度（画布单位），超过就缩一档
        while (Name.fontSize > MinTitleFontSize && Name.preferredWidth > available)
        {
            Name.fontSize--;
        }
    }

    /// <summary>
    /// 隐藏 Tooltip
    /// </summary>
    public void Hide()
    {
        CurrentOwner = null;
        currentTarget = null;
        gameObject.SetActive(false);
    }

    /// <summary>
    /// 只有当 Tooltip 正在显示 requester 时才隐藏，避免误关其他目标的提示框
    /// </summary>
    public void HideIfOwner(object requester)
    {
        if (CurrentOwner != requester) return;
        Hide();
    }

    /// <summary>
    /// 把提示框摆到目标旁边并夹紧在父容器内<br/>
    /// 目标在屏幕左半边 → 显示在右侧；右半边 → 显示在左侧<br/>
    /// 上下越界时自动往里收（上方溢出就下移，下方溢出就上移）
    /// </summary>
    private void PlaceNear(RectTransform target)
    {
        PlaceBeside((RectTransform)transform, target);
    }

    /// <summary>
    /// 把任意悬浮面板摆到目标格子的旁边，并夹紧在它自己的父容器内<br/>
    /// <br/>
    /// 规则：目标在屏幕左半边 → 摆右侧；右半边 → 摆左侧（永远朝屏幕中心方向，这样最不容易越界）<br/>
    /// <br/>
    /// <paramref name="extraOffset"/> 是额外的水平偏移（画布单位，正数=更远离目标），
    /// <see cref="BuffPanel"/> 用它把自己排在 Tooltip 的更外侧。
    /// </summary>
    public static void PlaceBeside(RectTransform panel, RectTransform target, float extraOffset = 0f)
    {
        if (panel == null || target == null) return;

        RectTransform parents = panel.parent as RectTransform;
        if (parents == null) return;

        Vector2 size = panel.rect.size;

        //目标在屏幕上的矩形（不同 Canvas 的相机不同，必须用目标自己的 Canvas 相机）
        Canvas targetCanvas = target.GetComponentInParent<Canvas>();
        Camera targetCam = targetCanvas != null ? targetCanvas.worldCamera : null;

        //面板自身的相机（Overlay 画布为 null）
        Canvas selfCanvas = panel.GetComponentInParent<Canvas>();
        Camera selfCam = selfCanvas != null ? selfCanvas.worldCamera : null;

        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners);
        Vector2 screenMin = RectTransformUtility.WorldToScreenPoint(targetCam, corners[0]);
        Vector2 screenMax = RectTransformUtility.WorldToScreenPoint(targetCam, corners[2]);

        //先把目标矩形换算到父容器的局部坐标，后面所有计算都用同一套单位，避免像素与单位混算
        Vector2 min, max;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parents, screenMin, selfCam, out min)) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parents, screenMax, selfCam, out max)) return;

        //水平方向：左半屏放右边，右半屏放左边（越往屏幕中心越有空间）
        float screenCenterX = (screenMin.x + screenMax.x) * 0.5f;
        float x;
        if (screenCenterX < Screen.width * 0.5f)
            x = max.x + Gap + extraOffset + size.x * 0.5f;
        else
            x = min.x - Gap - extraOffset - size.x * 0.5f;

        //垂直方向：先与目标中心对齐，再由下面的夹紧逻辑处理越界
        float y = (min.y + max.y) * 0.5f;

        //夹紧：先算出允许的中心范围，再进去夹
        //⚠ 面板比容器还大时不能直接跳过夹紧（以前就是跳过的），否则会整块跑出屏幕
        Rect range = parents.rect;
        float halfW = size.x * 0.5f;
        float halfH = size.y * 0.5f;

        float xMin = range.xMin + halfW + EdgePadding;
        float xMax = range.xMax - halfW - EdgePadding;
        x = xMin <= xMax ? Mathf.Clamp(x, xMin, xMax) : range.center.x;

        float yMin = range.yMin + halfH + EdgePadding;
        float yMax = range.yMax - halfH - EdgePadding;
        //面板比容器还高：贴顶显示，优先保证标题和描述开头可见
        y = yMin <= yMax ? Mathf.Clamp(y, yMin, yMax) : range.yMax - halfH - EdgePadding;

        panel.anchoredPosition = new Vector2(x, y);
    }
}
