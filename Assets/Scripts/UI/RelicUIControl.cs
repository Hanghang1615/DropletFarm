using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 遗物格子：空格子只显示方格，有遗物时显示名称，鼠标悬浮显示描述，点击卖掉（返还20%金币）<br/>
/// <b>还支持拖拽换位</b>：拖到另一格松手即可调换位置，目标格有遗物时整体往后顺延（收纳式插入）。
/// </summary>
public class RelicUIControl : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public Button RelicButton;

    /// <summary>遗物名称（空格子为空字符串）</summary>
    public Text Name;

    /// <summary>飘字预制体（和植物浇水用同一个）</summary>
    public GameObject NumberTextPrefab;

    public Relic relic;

    /// <summary>所在遗物格子下标，由 MainPlaying 生成时赋值</summary>
    public int index;

    /// <summary>名称基准字号，与"使用除草剂"按钮文字一致</summary>
    private const int NameMaxFontSize = 30;
    /// <summary>名称最小字号</summary>
    private const int NameMinFontSize = 12;

    /// <summary>当前是否已经显示Tooltip，用于防抖</summary>
    private bool isShow = false;

    /// <summary>所在Canvas，射线检测时用来取正确的相机</summary>
    private Canvas canvas;

    private void Start()
    {
        canvas = GetComponentInParent<Canvas>();
    }

    private void Update()
    {
        //安全兜底：事件丢失时（鼠标实际已经离开按钮）自动隐藏Tooltip
        if (!isShow) return;

        RectTransform rect = RelicButton.transform as RectTransform;
        if (rect == null) return;

        Camera eventCamera = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? canvas.worldCamera
            : null;

        if (!RectTransformUtility.RectangleContainsScreenPoint(rect, Input.mousePosition, eventCamera))
        {
            HideTooltip();
        }
    }

    private void OnDisable()
    {
        HideTooltip();
        EndDragVisuals();
        suppressClick = false;
    }

    /// <summary>
    /// 绑定遗物，传null表示空格子
    /// </summary>
    public void SetRelic(Relic r)
    {
        HideTooltip();

        relic = r;

        if (relic != null)
        {
            relic.UI = this;
            relic.index = index;
            Name.text = relic.name;
            FitNameFontSize();

            //外框颜色 = 稀有度颜色
            RarityBorder.Apply((RectTransform)transform, relic.rarity);
        }
        else
        {
            //空格子什么都不显示，只留方格
            Name.text = "";
            Name.fontSize = NameMaxFontSize;

            //空格子不显示稀有度边框
            RarityBorder.Hide((RectTransform)transform);
        }
    }

    /// <summary>
    /// 名字超出格子宽度时等比缩小字号，保证完整显示<br/>
    /// Legacy Text 对无空格中文不会自动换行、BestFit 也不生效，所以自己量单行宽度
    /// </summary>
    private void FitNameFontSize()
    {
        Name.fontSize = NameMaxFontSize;

        float avail = ((RectTransform)Name.transform).rect.width;
        if (avail <= 0f) return;

        float need = MeasureSingleLineWidth(Name.text, NameMaxFontSize);
        if (need <= 0f || need <= avail) return;

        Name.fontSize = Mathf.Max(NameMinFontSize, Mathf.FloorToInt(NameMaxFontSize * avail / need));
    }

    /// <summary>
    /// 量出 text 在指定字号下、不换行时的真实渲染宽度<br/>
    /// （Text.preferredWidth 在 Wrap 模式下会返回偏小的值，不能直接用）
    /// </summary>
    private float MeasureSingleLineWidth(string text, int fontSize)
    {
        if (string.IsNullOrEmpty(text)) return 0f;

        var settings = Name.GetGenerationSettings(new Vector2(10000f, 100f));
        settings.horizontalOverflow = HorizontalWrapMode.Overflow;
        settings.verticalOverflow = VerticalWrapMode.Overflow;
        settings.resizeTextForBestFit = false;
        settings.fontSize = fontSize;

        var gen = new TextGenerator();
        gen.Populate(text, settings);

        var verts = gen.verts;
        if (verts.Count == 0) return 0f;

        float minX = float.MaxValue, maxX = float.MinValue;
        for (int i = 0; i < verts.Count; i++)
        {
            float px = verts[i].position.x;
            if (px < minX) minX = px;
            if (px > maxX) maxX = px;
        }

        return maxX - minX;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isShow) return;
        if (relic == null) return;
        if (IsAnyDragging) return;                 //拖拽中不弹描述，避免挡住格子
        if (!MainPlaying.Instance.ShowDescriptionUI) return;

        isShow = true;
        MainPlaying.Instance.Tooltip.Show(relic, RelicButton.transform as RectTransform);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HideTooltip();
    }

    private void HideTooltip()
    {
        if (!isShow) return;

        isShow = false;
        MainPlaying.Instance?.Tooltip?.HideIfOwner(relic);
    }

    /// <summary>
    /// 点击遗物 → 弹出回收确认面板（不直接卖掉，防误触）<br/>
    /// ⚠ 刚拖拽完的那一次松手不算点击（否则拖一下就弹出回收面板）
    /// </summary>
    public void RelicOnClick()
    {
        if (suppressClick) return;
        if (relic == null) return;

        MainPlaying.Instance.RequestSellRelic(relic);
    }

    // ==================================================================
    // 拖拽换位（收纳）
    // ==================================================================

    /// <summary>拖拽时跟随光标的半透明残影</summary>
    private GameObject dragGhost;
    private RectTransform dragGhostRect;

    /// <summary>正在拖拽中</summary>
    private bool dragging;

    /// <summary>是否任意一个遗物格子正在被拖拽（拖拽中不弹描述）</summary>
    public static bool IsAnyDragging { get; private set; }

    /// <summary>这是「拖拽的松手」而不是「点击」，<see cref="RelicOnClick"/> 要跳过</summary>
    private bool suppressClick;

    /// <summary>拖拽开始时名字的原色，松手后还原</summary>
    private Color nameColorBeforeDrag;

    /// <summary>拖拽时格子名字的不透明度</summary>
    private const float DragSourceNameAlpha = 0.3f;

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (relic == null) return;
        if (RelicButton == null || !RelicButton.IsInteractable()) return;

        dragging = true;
        IsAnyDragging = true;
        suppressClick = true;

        HideTooltip();

        ResolveCanvas();
        CreateGhost();
        UpdateGhostPosition(eventData.position);

        //原格子里的名字变淡，表示「已经被拿起来了」
        nameColorBeforeDrag = Name.color;
        Name.color = new Color(Name.color.r, Name.color.g, Name.color.b, DragSourceNameAlpha);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging) return;

        UpdateGhostPosition(eventData.position);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!dragging) return;

        RelicUIControl target = FindSlotUnder(eventData.position);

        EndDragVisuals();

        //拖拽的松手不要再触发「点击回收」
        suppressClick = false;

        if (target == null || target == this) return;

        MainPlaying.Instance?.MoveRelic(index, target.index);
    }

    /// <summary>按屏幕坐标找出指针下面的遗物格子（跳过隐藏格子）</summary>
    private static RelicUIControl FindSlotUnder(Vector2 screenPosition)
    {
        MainPlaying mp = MainPlaying.Instance;
        if (mp == null || mp.RelicUIs == null) return null;

        int capacity = mp.relicSlotCapacity;

        for (int i = 0; i < mp.RelicUIs.Count && i < capacity; i++)
        {
            RelicUIControl ui = mp.RelicUIs[i];
            if (ui == null || !ui.isActiveAndEnabled) continue;

            RectTransform rt = (RectTransform)ui.transform;
            Camera eventCamera = ui.ResolveCanvas() != null && ui.canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? ui.canvas.worldCamera
                : null;

            if (RectTransformUtility.RectangleContainsScreenPoint(rt, screenPosition, eventCamera))
            {
                return ui;
            }
        }

        return null;
    }

    /// <summary>清掉残影、还原名字颜色</summary>
    private void EndDragVisuals()
    {
        if (dragGhost != null) Destroy(dragGhost);
        dragGhost = null;
        dragGhostRect = null;

        if (!dragging) return;

        dragging = false;
        IsAnyDragging = false;

        if (Name != null) Name.color = nameColorBeforeDrag;
    }

    /// <summary>惰性取所在 Canvas（隐藏的格子在 Start 之前可能还没赋值）</summary>
    private Canvas ResolveCanvas()
    {
        if (canvas == null) canvas = GetComponentInParent<Canvas>();
        return canvas;
    }

    /// <summary>拖拽开始时造一个跟着鼠标走的半透明残影（铺满整屏的最上层）</summary>
    private void CreateGhost()
    {
        Canvas rootCanvas = canvas != null ? canvas.rootCanvas : null;
        if (rootCanvas == null) return;

        dragGhost = new GameObject("RelicDragGhost",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));

        dragGhostRect = (RectTransform)dragGhost.transform;
        dragGhostRect.SetParent(rootCanvas.transform, false);
        dragGhostRect.anchorMin = new Vector2(0.5f, 0.5f);
        dragGhostRect.anchorMax = new Vector2(0.5f, 0.5f);
        dragGhostRect.pivot = new Vector2(0.5f, 0.5f);
        dragGhostRect.sizeDelta = ((RectTransform)transform).rect.size;
        dragGhostRect.localScale = Vector3.one;
        dragGhostRect.SetAsLastSibling();

        CanvasGroup group = dragGhost.GetComponent<CanvasGroup>();
        group.alpha = 0.9f;
        group.blocksRaycasts = false;
        group.interactable = false;

        //底板：照抄格子的半透明白底
        Image bg = dragGhost.GetComponent<Image>();
        bg.raycastTarget = false;

        Image cellImage = GetComponent<Image>();
        if (cellImage != null)
        {
            bg.sprite = cellImage.sprite;
            bg.type = cellImage.type;
            bg.color = new Color(cellImage.color.r, cellImage.color.g, cellImage.color.b, 0.7f);
        }
        else
        {
            bg.color = new Color(1f, 1f, 1f, 0.6f);
        }

        //文字：照抄格子里的名字
        GameObject textObj = new GameObject("Name",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));

        RectTransform textRt = (RectTransform)textObj.transform;
        textRt.SetParent(dragGhost.transform, false);
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        Text text = textObj.GetComponent<Text>();
        text.font = Name.font;
        text.fontSize = Name.fontSize;
        text.fontStyle = Name.fontStyle;
        text.alignment = Name.alignment;
        text.horizontalOverflow = Name.horizontalOverflow;
        text.verticalOverflow = Name.verticalOverflow;
        text.color = Name.color;
        text.raycastTarget = false;
        text.text = Name.text;
    }

    /// <summary>把残影挪到光标处</summary>
    private void UpdateGhostPosition(Vector2 screenPosition)
    {
        if (dragGhostRect == null) return;
        if (canvas == null) return;

        Canvas rootCanvas = canvas.rootCanvas;
        RectTransform area = (RectTransform)rootCanvas.transform;

        Camera eventCamera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : rootCanvas.worldCamera;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                area, screenPosition, eventCamera, out Vector2 localPoint))
        {
            dragGhostRect.anchoredPosition = localPoint;
        }
    }

    /// <summary>水飘字颜色（和植物被浇水时一致）</summary>
    private static readonly Color WaterNumberColor = new Color(0f, 84 / 255f, 100 / 255f);

    /// <summary>金币飘字颜色（和植物成熟时一致）</summary>
    private static readonly Color CoinNumberColor = new Color(1f, 1f, 0f);

    /// <summary>飘字中心到格子左边缘的距离</summary>
    private const float NumberHorizontalGap = 22f;

    /// <summary>金币飘字相对水飘字的上移量，避免同格同时加水和加钱时重叠</summary>
    private const float CoinNumberYOffset = 0f;

    /// <summary>飘字的随机偏移幅度（画布单位，水和金币共用）<br/>
    /// 只在基准点附近轻轻抖一下：首先保证玩家看得出是「这个遗物」给的，
    /// 其次才让连续触发时的飘字略微错开、不至于完全盖住</summary>
    private const float NumberJitterX = 24f;
    private const float NumberJitterY = 13f;

    /// <summary>
    /// 生成一个落在基准点附近的随机偏移
    /// </summary>
    private static Vector2 RandomNumberJitter()
    {
        return new Vector2(
            Random.Range(-NumberJitterX, NumberJitterX),
            Random.Range(-NumberJitterY, NumberJitterY));
    }

    /// <summary>
    /// 在遗物格子左侧飘一个水数字（和植物被浇水时的动画一样，蓝色）<br/>
    /// <b>不立即生成物体</b>：只累加到缓冲区，等 <see cref="FlushNumbers"/> 合并生成
    /// </summary>
    public void SummonWaterNumber(int number)
    {
        pendingWater += number;
    }

    /// <summary>
    /// 在遗物格子左侧飘一个金币数字（和植物成熟时的动画一样，黄色）<br/>
    /// <b>不立即生成物体</b>：只累加到缓冲区，等 <see cref="FlushNumbers"/> 合并生成
    /// </summary>
    public void SummonCoinNumber(int number)
    {
        pendingCoin += number;
    }

    /// <summary>本帧累积待飘的水数</summary>
    private int pendingWater;

    /// <summary>本帧累积待飘的金币数</summary>
    private int pendingCoin;

    /// <summary>
    /// 把累积的飘字真正生成出来<br/>
    /// <b>为什么要合批：</b>「成长基金」这类遗物每次非玩家生长都会飘一次，
    /// 一次浇水风暴里几百次 <c>Instantiate</c> 会直接把帧卡死。
    /// </summary>
    public void FlushNumbers()
    {
        if (pendingWater == 0 && pendingCoin == 0) return;

        int water = pendingWater;
        int coin = pendingCoin;
        pendingWater = 0;
        pendingCoin = 0;

        if (water != 0) SummonNumber(water, WaterNumberColor, 0f, RandomNumberJitter());
        if (coin != 0) SummonNumber(coin, CoinNumberColor, CoinNumberYOffset, RandomNumberJitter());
    }

    /// <summary>
    /// 通用飘字：数字固定在格子左侧外部，不压住格子里的名字<br/>
    /// yOffset 用来让水/金币两种飘字上下错开，jitter 让同一位置的多次触发能区分开
    /// </summary>
    private void SummonNumber(int number, Color color, float yOffset, Vector2 jitter)
    {
        var mp = MainPlaying.Instance;
        GameObject prefab = NumberTextPrefab;

        if (prefab == null || mp == null || mp.NumberTextParents == null) return;

        RectTransform cellRt = (RectTransform)transform;
        GameObject textObj = Instantiate(prefab, mp.NumberTextParents);
        RectTransform rt = textObj.GetComponent<RectTransform>();

        //格子左边缘外侧、竖直居中（可上下偏移）+ 随机摆动 → 飘字父容器的局部坐标
        Vector3 anchorLocal = new Vector3(
            cellRt.rect.xMin - NumberHorizontalGap + jitter.x,
            cellRt.rect.center.y + yOffset + jitter.y,
            0f);
        Vector3 worldPos = cellRt.TransformPoint(anchorLocal);
        Vector3 localPos = mp.NumberTextParents.InverseTransformPoint(worldPos);
        rt.localPosition = new Vector3(localPos.x, localPos.y, 0f);

        Text text = textObj.GetComponent<Text>();
        text.color = color;
        text.text = number < 0 ? $"{number}" : $"+{number}";

        //和植物飘字一样：数值越大字号越大（基准取预制体原值，最多 3 倍）
        if (text.fontSize > 0)
        {
            int magnitude = Mathf.Abs(number);
            float progress = Mathf.Clamp01((magnitude - 1f) / 49f);
            float scale = 1f + progress * 2f;

            text.fontSize = Mathf.RoundToInt(text.fontSize * scale);

            //⚠ 预制体是 Wrap / Truncate，字号一大就会换行再被裁掉（表现为「完全没有飘字」）。
            //改成双向 Overflow 并按放大倍数撑大矩形。
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            if (scale > 1f) rt.sizeDelta = new Vector2(rt.sizeDelta.x * scale, rt.sizeDelta.y * scale);
        }

        Destroy(textObj, 1f);
    }
}
