using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PlantUICotroller : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler
{
    public GameObject NumberTextPrefab;

    public Button PlantButton;

    public Plant plant;

    public Text Name;
    public Text Grow;
    public Text Water;
    public Text Coin;

    /// <summary>
    /// 格子下方显示的「今日成熟次数/上限」，如 <c>(12/30)</c><br/>
    /// 默认隐藏，由 <see cref="MainPlaying.ShowMatureCount"/> 控制（M 键切换）<br/>
    /// 可在预制体里手动指定；不指定则在第一次需要显示时自动创建
    /// </summary>
    public Text MatureCount;

    public int countEnert = 1;
    public int countExit = 1;

    /// <summary>
    /// 格子当前是否已经显示了Tooltip，用于防抖（鼠标在边界反复进出时不重复刷新）
    /// </summary>
    private bool isShow = false;

    // ==================================================================
    // 飘字合批缓冲
    // ==================================================================

    /// <summary>本帧累积待飘的水数（<see cref="FlushNumbers"/> 用完归零）</summary>
    private int pendingWater;

    /// <summary>本帧累积待飘的金币数（<see cref="FlushNumbers"/> 用完归零）</summary>
    private int pendingCoin;

    // ==================================================================
    // UpdateInfos 脏标记（没变的文字不重新赋值，避免 Text 重建布局）
    // ==================================================================

    private string lastGrowText;
    private string lastWaterText;
    private string lastCoinText;
    private string lastMatureCountText;

    /// <summary>上一次套的稀有度颜色（重复 Apply 会 SetColor + SetActive，没必要）</summary>
    private Rarity lastRarity = (Rarity)(-1);

    /// <summary>上一次的按钮可用性（-1 未初始化；0 不可用；1 可用）</summary>
    private int lastInteractable = -1;

    /// <summary>
    /// 所在Canvas，射线检测时用来取正确的相机
    /// </summary>
    private Canvas canvas;

    private void Start()
    {
        canvas = GetComponentInParent<Canvas>();
        UpdateInfos();
    }

    private void Update()
    {
        //安全兜底：事件丢失时（鼠标实际已经离开按钮）自动隐藏Tooltip，防止UI卡住不消失
        if (!isShow) return;

        RectTransform rect = PlantButton.transform as RectTransform;
        if (rect == null) return;

        Camera eventCamera = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? canvas.worldCamera
            : null;

        if (!RectTransformUtility.RectangleContainsScreenPoint(rect, Input.mousePosition, eventCamera))
        {
            HideTooltip();
        }
    }

    public void SetPlant(Plant p)
    {
        plant = p;
        p.UI = this;

        //换了植物：清掉文本/稀有度/按钮状态的缓存，否则新植物会沿用旧植物的显示
        lastGrowText = null;
        lastWaterText = null;
        lastCoinText = null;
        lastMatureCountText = null;
        lastRarity = (Rarity)(-1);
        lastInteractable = -1;

        //旧植物没来得及飘的数字也不要了
        pendingWater = 0;
        pendingCoin = 0;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isShow) return; //已经显示过就不再刷新
        if (plant == null) return;
        if (!MainPlaying.Instance.ShowDescriptionUI) return;

        isShow = true;
        //使用全局唯一的Tooltip + Buff 面板：只赋值文本+按目标位置摆放+激活，全程不切换父物体
        MainPlaying.Instance.ShowPlantDescription(plant, PlantButton.transform as RectTransform);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HideTooltip();
    }

    // ======================== 长按一键浇水 ========================

    /// <summary>
    /// 按下：进入长按判定期（按住 0.5 秒才真的开始浇水）
    /// </summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData != null && eventData.button != PointerEventData.InputButton.Left) return;

        MainPlaying.Instance?.StartAutoWater(plant);
    }

    /// <summary>
    /// 松开：立刻停下一键浇水（不用等 MainPlaying 那边的输入轮询）
    /// </summary>
    public void OnPointerUp(PointerEventData eventData)
    {
        MainPlaying.Instance?.StopAutoWater();
    }

    private void HideTooltip()
    {
        if (!isShow) return;

        isShow = false;
        //只关闭属于自己的Tooltip / Buff面板，避免误关其他格子的
        MainPlaying.Instance?.HidePlantDescription(plant);
    }

    private void OnDisable()
    {
        //按钮被禁用/植物被移除时也要收尾，避免Tooltip残留
        HideTooltip();
    }

    
    /// <summary>水飘字相对格子中心的水平偏移（负=偏左）</summary>
    private const float WaterNumberXOffset = -40f;

    /// <summary>金币飘字相对格子中心的水平偏移（正=偏右）</summary>
    private const float CoinNumberXOffset = 40f;

    /// <summary>两种飘字相对格子中心的竖直偏移（都在格子上方，不会压住名字）</summary>
    private const float NumberYOffset = 85f;

    /// <summary>
    /// 飘字基准点附近的随机抖动幅度（画布单位），和遗物飘字用同一套做法/同样的幅度：
    /// 先保证玩家看得出是「这一格」给的，其次让连续触发（一天多次成熟、多段加水）时略微错开
    /// </summary>
    private const float NumberJitterX = 24f;
    private const float NumberJitterY = 13f;

    /// <summary>水飘字颜色（青蓝）</summary>
    private static readonly Color WaterNumberColor = new Color(0f, 84 / 255f, 100 / 255f);

    /// <summary>金币飘字颜色（黄）</summary>
    private static readonly Color CoinNumberColor = new Color(1f, 1f, 0f);

    /// <summary>飘字的基础字号（预制体上 Text 的初始值）</summary>
    private const int NumberBaseFontSize = 30;

    /// <summary>数值大到把这个倍数时字号到达上限（<see cref="NumberMaxFontScale" /> 倍）</summary>
    private const int NumberFontFullScaleValue = 50;

    /// <summary>字号最大放大倍数</summary>
    private const float NumberMaxFontScale = 3f;

    /// <summary>
    /// 生成一个落在基准点附近的随机偏移
    /// </summary>
    private static Vector2 RandomNumberJitter()
    {
        return new Vector2(
            UnityEngine.Random.Range(-NumberJitterX, NumberJitterX),
            UnityEngine.Random.Range(-NumberJitterY, NumberJitterY));
    }

    /// <summary>
    /// 在格子上方飘一个水数字（青色）<br/>
    /// <b>不立即生成物体</b>：只累加到本帧缓冲区，等 <see cref="FlushNumbers"/> 合并成一个「+N」
    /// </summary>
    public void SummonWaterNumber(int number)
    {
        pendingWater += number;
    }

    /// <summary>
    /// 在格子上方飘一个金币数字（黄色）<br/>
    /// <b>不立即生成物体</b>：只累加到本帧缓冲区，等 <see cref="FlushNumbers"/> 合并成一个「+N」
    /// </summary>
    public void SummonCoinNumber(int number)
    {
        pendingCoin += number;
    }

    /// <summary>
    /// 把本帧累积的飘字真正生成出来（每批浇水结算完后调一次）<br/>
    /// <br/>
    /// <b>为什么不每次浇水都生成：</b> 蘑菇流 / 高堆滋养一次能触发几百次浇水，
    /// 每次 <c>Instantiate</c> 一个飘字 + 延迟 <c>Destroy</c> 会直接把帧卡死。
    /// 合批后一次浇水风暴最多每格生成 2 个物体（水 / 金币各一）。
    /// </summary>
    public void FlushNumbers()
    {
        if (pendingWater == 0 && pendingCoin == 0) return;

        int water = pendingWater;
        int coin = pendingCoin;
        pendingWater = 0;
        pendingCoin = 0;

        if (water != 0) SummonNumber(water, WaterNumberColor, WaterNumberXOffset);
        if (coin != 0) SummonNumber(coin, CoinNumberColor, CoinNumberXOffset);
    }

    /// <summary>
    /// 通用飘字：位置以「格子中心 + 固定偏移 + 随机抖动」为准，<br/>
    /// 换成 TransformPoint / InverseTransformPoint 计算，父容器缩放或布局改了也不会错位
    /// </summary>
    private void SummonNumber(int number, Color color, float xOffset)
    {
        var mp = MainPlaying.Instance;
        if (mp == null || mp.NumberTextParents == null || NumberTextPrefab == null) return;

        RectTransform cellRt = (PlantButton != null ? PlantButton.transform : transform) as RectTransform;
        if (cellRt == null) return;

        GameObject textObj = Instantiate(NumberTextPrefab, mp.NumberTextParents);
        RectTransform rt = textObj.GetComponent<RectTransform>();

        Vector2 jitter = RandomNumberJitter();

        //格子中心坐标系 → 世界 → 飘字父容器的局部坐标（两者层级缩放不一定一样）
        Vector3 anchorLocal = new Vector3(xOffset + jitter.x, NumberYOffset + jitter.y, 0f);
        Vector3 worldPos = cellRt.TransformPoint(anchorLocal);
        Vector3 localPos = mp.NumberTextParents.InverseTransformPoint(worldPos);
        rt.localPosition = new Vector3(localPos.x, localPos.y, 0f);

        Text text = textObj.GetComponent<Text>();
        text.color = color;
        text.text = number < 0 ? $"{number}" : $"+{number}";

        //数值越大字号越大（最多 3 倍）：一下加 50 会比一下加 1 明显得多
        //基准字号取预制体上的原始值，这样以后在预制体里调大小也不用改代码
        int baseFontSize = text.fontSize > 0 ? text.fontSize : NumberBaseFontSize;

        int magnitude = Mathf.Abs(number);
        float progress = Mathf.Clamp01((magnitude - 1f) / (NumberFontFullScaleValue - 1f));
        float scale = 1f + progress * (NumberMaxFontScale - 1f);

        text.fontSize = Mathf.RoundToInt(baseFontSize * scale);

        //⚠ 预制体是 80×50 + 「Wrap / Truncate」。字号一大就会换行、然后被裁掉，
        //表现为「加钱多的那次飘字完全没有」。
        //这里改成双向 Overflow，并按放大倍数同步撑大矩形，让大数字能真正画出来。
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        if (scale > 1f)
        {
            rt.sizeDelta = new Vector2(rt.sizeDelta.x * scale, rt.sizeDelta.y * scale);
        }

        Destroy(textObj, 1f);
    }

    public void UpdateInfos()
    {
        Name.text = plant.name;

        //数值后面拼的 ● = 该项被 Buff 改过（颜色区分收益/损失），没 Buff 时为空串
        //⚠ 只在文本真的变了才赋值：一帧里同一株可能被刷几十次，Text.text 赋值会触发重建布局
        string growText = $"{plant.growthTime}{plant.GrowthBuffTag}";
        if (growText != lastGrowText)
        {
            lastGrowText = growText;
            Grow.text = growText;
        }

        string waterText = plant.water.ToString();
        if (waterText != lastWaterText)
        {
            lastWaterText = waterText;
            Water.text = waterText;
        }

        string coinText = $"+{plant.coin}¥{plant.CoinBuffTag}";
        if (coinText != lastCoinText)
        {
            lastCoinText = coinText;
            Coin.text = coinText;
        }

        //外框颜色 = 稀有度颜色（可重复调用，内部会复用已有的边框）
        //⚠ 同样只在稀有度真的变了才调：Apply 里有 GetComponent + SetColor + SetActive
        if (plant.rarity != lastRarity)
        {
            lastRarity = plant.rarity;
            RarityBorder.Apply((RectTransform)transform, plant.rarity);
        }

        var mp = MainPlaying.Instance;

        //除草剂模式：玩家是**主动清除**这株植物，不该受「今日成熟次数已用完」限制。
        //否则成熟次数打满的植物按钮点不动，而且没有任何提示，玩家还会卡在除草剂选择模式里出不来。
        //（吞金蔓/神秘草/碎金花这类成长值=1 的植物最容易撞到这个上限）
        int interactable;
        if (mp != null && mp.Shop.isHerbicideTime)
        {
            interactable = 1;
        }
        else if (plant.ReachedDailyMatureLimit)
        {
            interactable = 0;
        }
        else
        {
            interactable = (mp == null || !mp.Shop.isLooking) ? 1 : 0;
        }

        if (interactable != lastInteractable)
        {
            lastInteractable = interactable;
            PlantButton.interactable = interactable == 1;
        }

        //刚好用掉最后一个成熟名额时，提示框还开着 —— 立刻把「已达到每日成熟上限」红字补上，
        //否则玩家会以为按钮坏了
        mp?.RefreshPlantDescription(plant);

        //格子下方的「今日成熟次数/上限」（只在开着时才有开销）
        RefreshMatureCountText();
    }

    // ==================================================================
    // 今日成熟次数 / 上限
    // ==================================================================

    /// <summary>
    /// 刷新格子下方的「今日成熟次数/上限」文本（如 <c>(12/30)</c>）<br/>
    /// 未开启时直接隐藏，连文本都不拼，不产生额外开销
    /// </summary>
    public void RefreshMatureCountText()
    {
        if (plant == null) return;

        var mp = MainPlaying.Instance;
        bool show = mp != null && mp.ShowMatureCount;

        if (!show)
        {
            if (MatureCount != null && MatureCount.gameObject.activeSelf)
                MatureCount.gameObject.SetActive(false);
            return;
        }

        EnsureMatureCountText();
        if (MatureCount == null) return;

        //上限是现算的（蘑菇潜力之类会改它），所以每次都要重新取
        string text = $"({plant.MatureCount}/{plant.MatureLimitPerDay})";
        if (text != lastMatureCountText)
        {
            lastMatureCountText = text;
            MatureCount.text = text;
        }

        if (!MatureCount.gameObject.activeSelf) MatureCount.gameObject.SetActive(true);
    }

    /// <summary>
    /// 确保「今日成熟次数」文本存在（预制体没手动绑定时运行时创建）<br/>
    /// 位置：格子中心下方（-42），Name / Grow / Water 都在上半区，这里正好是空白处
    /// </summary>
    private void EnsureMatureCountText()
    {
        if (MatureCount != null) return;

        RectTransform cellRt = (PlantButton != null ? PlantButton.transform : transform) as RectTransform;
        if (cellRt == null) return;

        GameObject go = new GameObject("MatureCount", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(cellRt, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, -42f);
        rt.sizeDelta = new Vector2(140f, 30f);

        Text label = go.GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.fontSize = 18;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;

        //颜色跟植物名字保持一致（不抢眼）；Name 缺失时用同一个深灰
        label.color = Name != null ? Name.color : new Color(0.196f, 0.196f, 0.196f, 1f);

        label.text = "";
        go.SetActive(false);

        MatureCount = label;
    }

    public void PlantOnClick()
    {
        var mp = MainPlaying.Instance;

        //本次按下已经用「长按」浇过水了：松手时不要再额外浇一下
        if (mp != null && mp.ConsumeAutoWaterClick()) return;

        //正在长按浇水：普通点击浇水一概禁用（用户要求）
        if (mp != null && mp.IsAutoWatering) return;

        if(!mp.Shop.isHerbicideTime)
        {
            //浇水入口统一走 MainPlaying.WaterPlantAsPlayer，和一键浇水保持完全一致
            mp.WaterPlantAsPlayer(plant);
        }
        else
        {
            //真正铲除时才扣除草剂；没有库存就取消选择，避免「白嫖铲除」
            if (!mp.Shop.ConsumeHerbicide()) return;

            mp.Shop.isHerbicideTime = false;

            //被挡下（塑料植物免死 / 旁边的叶子伞替死）：**不退还除草剂**，用掉了就是用掉了
            if (!mp.RemovePlant(plant))
            {
                mp.TipsText.text = "这次铲除被挡下了";
                mp.UpdateUIs();
                return;
            }

            mp.TipsText.text = "";
        }

    }
}
