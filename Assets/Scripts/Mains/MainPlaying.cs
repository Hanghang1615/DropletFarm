using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Numerics;
using UnityEngine;
using UnityEngine.UI;
using Vector3 = UnityEngine.Vector3;

public class MainPlaying : MonoBehaviour
{
    /// <summary>
    /// 单例
    /// </summary>
    public static MainPlaying Instance { get; private set; }

    public GameObject PlantPrefab;
    public GameObject FieldPrefab;
    public RectTransform PrefabParents;
    public RectTransform DescriptionParents;
    public RectTransform NumberTextParents;

    /// <summary>
    /// 全局唯一的植物悬浮提示框（TooltipCanvas/DescriptionParents/Tooltip）
    /// </summary>
    public PlantTooltip Tooltip;

    public Text DayInfo;
    public Text CoinInfo;
    public Text WaterInfo;

    public GameObject buttons;

    public int size = 4;
    public int spacing = 20;

    /// <summary>
    /// 基础遗物栏位数（没装背包时）
    /// </summary>
    public const int BaseRelicSlotCount = 4;

    /// <summary>
    /// 遗物栏位上限（基础 4 格；宝宝模式基础 5 格；背包遗物再 +2 格 → 最多 7 格）
    /// </summary>
    public const int MaxRelicSlotCount = 7;

    /// <summary>
    /// 遗物格子：下标对应格子，null 代表空格子<br/>
    /// 数组按上限分配，实际可用数量看 relicSlotCapacity
    /// </summary>
    public Relic[] relics = new Relic[MaxRelicSlotCount];

    /// <summary>
    /// 当前可用的遗物栏位数（基础 4，宝宝模式 5，背包遗物生效时再 +2）
    /// </summary>
    public int relicSlotCapacity = BaseRelicSlotCount;

    /// <summary>
    /// 当前难度下的「基础遗物栏位数」= 4 + 难度额外栏位<br/>
    /// 背包遗物在此基础上再 +2（上限 <see cref="MaxRelicSlotCount"/>）
    /// </summary>
    public static int DifficultyBaseRelicSlotCount =>
        BaseRelicSlotCount + GameSettings.CurrentSettings.extraRelicSlots;
    /// <summary>
    /// 4个遗物格子的UI
    /// </summary>
    public List<RelicUIControl> RelicUIs = new();

    /// <summary>
    /// 回收确认面板
    /// </summary>
    public RelicSellConfirmUI RelicSellConfirm;

    /// <summary>
    /// 「结束今天」二次确认面板<br/>
    /// 只在今天要交租、而且金币不够时弹（见 <see cref="EndDayButtonOnClick"/>）
    /// </summary>
    public EndDayConfirmUI EndDayConfirm;

    /// <summary>
    /// 等待确认回收的遗物
    /// </summary>
    private Relic pendingSellRelic;

    /// <summary>
    /// 玩家金币个数
    /// </summary>
    public int coin = 0;
    public int dayCount = 0;
    public int waterCount = 0;
    public int waterInOneDay = 10;

    /// <summary>
    /// 当前难度下每天实际补给的水滴数 = waterInOneDay + 难度额外补水
    /// </summary>
    public static int WaterPerDay =>
        MainPlaying.Instance != null
            ? MainPlaying.Instance.waterInOneDay + GameSettings.CurrentSettings.extraWaterPerDay
            : 10 + GameSettings.CurrentSettings.extraWaterPerDay;

    /// <summary>
    /// 收租系数（即收租间隔天数：每多少天收一次租）
    /// </summary>
    public int coefficient = RentIntervalDays;

    /// <summary>
    /// 收租间隔天数：每 3 天收一次租（第 3/6/9/... 天）
    /// </summary>
    public const int RentIntervalDays = 3;

    /// <summary>
    /// 通关日：第 30 天缴完当天租金后即通关
    /// </summary>
    public const int FinalDay = 30;

    /// <summary>
    /// 收租金额表：下标 = dayCount / RentIntervalDays - 1<br/>
    /// 第3/6/9/12/15/18/21/24/27/30 天依次取 10 项；
    /// 超出表尾（第33天起）按 RentAfterListGrowth 连乘，为后续无尽模式做准备
    /// </summary>
    private static readonly int[] RentList = { 5, 10, 20, 60, 180, 500, 1500, 3750, 5500, 10000 };


    /// <summary>
    /// 超出 RentList 之后的每期增长倍率（第33天 = 22500 × 1.5 = 33750）
    /// </summary>
    private const float RentAfterListGrowth = 1.5f;

    /// <summary>
    /// 收租倍率：1=正常，背包遗物（+20%）生效时为 1.2<br/>
    /// 与难度增减量是<b>加法叠加</b>（宝宝 -20% + 背包 +20% = 原价）
    /// </summary>
    public float rentMultiplier = 1f;

    /// <summary>
    /// 取某一档租金（已含收租倍率与难度增减，向上取整）<br/>
    /// index 小于 0 时按第 0 档算；超出 RentList 时按每期 ×RentAfterListGrowth 推算（无尽模式预留）
    /// </summary>
    public int GetRentCost(int index)
    {
        if (index < 0) index = 0;

        float baseCost;
        if (index < RentList.Length)
        {
            baseCost = RentList[index];
        }
        else
        {
            //表外用「最后一项 × 1.5^超出期数」连乘：第33天(index=10) = 15000×1.5 = 22500
            baseCost = RentList[RentList.Length - 1] * Mathf.Pow(RentAfterListGrowth, index - (RentList.Length - 1));
        }

        //遗物侧（背包 +20%）与难度侧（前5次/后5次）都是「相对原价的百分比增量」，直接相加。
        //⚠ 必须换算成整数百分比再乘：直接加 float 会带入 1.2f-1f=0.20000005 的误差，
        //   让 180×1.0 变成 180.0000090 被 CeilToInt 进位成 181。
        int percent = Mathf.RoundToInt((rentMultiplier - 1f) * 100f)
                      + Mathf.RoundToInt(GameSettings.CurrentSettings.RentDeltaFor(index, RentList.Length) * 100f);

        return Mathf.CeilToInt(baseCost * ((100 + percent) / 100f));
    }

    public List<List<Plant>> plants = new();
    public GameObject[,] cellGameObjects;

    public EventAggregator eventAggregator = new();//事件聚合器

    public bool ShowDescriptionUI = true;

    /// <summary>
    /// 是否在植物格子下方显示「今日成熟次数/上限」，如 <c>(12/30)</c><br/>
    /// <b>M 键切换，默认关闭</b>（用户 2026-11-03 指定）
    /// </summary>
    public bool ShowMatureCount;

    public GameObject OverView;
    public Text OverText;
    public Text GoalText;

    /// <summary>
    /// 结算面板上的「进入无尽模式」按钮<br/>
    /// 场景里没拖的话会在第一次需要显示时用 <see cref="UpdateEndlessButton"/> 自动创建
    /// </summary>
    public Button EndlessButton;

    /// <summary>
    /// 结算面板的副标题（「无尽模式 · 坚持到第 X 天」）<br/>
    /// 运行时按需创建
    /// </summary>
    public Text OverSubText;

    /// <summary>
    /// 本局是否已经结束（失败或通关）<br/>
    /// 结束后不再结算日子，玩家只能选择重开或退出
    /// </summary>
    public bool isGameOver;

    /// <summary>
    /// 是否处于<b>无尽模式</b>（第 30 天通关后玩家选择继续才为 true）<br/>
    /// <br/>
    /// 无尽模式与普通模式的差别：<br/>
    /// 1. 不再在第 30 天判定通关，可以一直玩下去；<br/>
    /// 2. 租金按 <see cref="RentList"/> 表尾后每期 ×<see cref="RentAfterListGrowth"/>（1.5）连乘；<br/>
    /// 3. <b>失败仍然算通关</b>（毕竟已经过了第 30 关）。
    /// </summary>
    public bool endlessMode;

    private void Update()
    {
        if (Input.GetKeyUp(KeyCode.F))
        {
            ShowDescriptionUI = !ShowDescriptionUI;
            if (!ShowDescriptionUI)
            {
                HideAllDescriptionUI();
            }
        }

        //ESC：取消「买下植物待放置」/「使用除草剂」这两步未完成的操作，并把钱/除草剂退回来
        if (Input.GetKeyUp(KeyCode.Escape))
        {
            CancelPendingAction();
        }

        //M：切换植物格子下方的「今日成熟次数/上限」(12/30)，默认不显示
        if (Input.GetKeyUp(KeyCode.M))
        {
            ShowMatureCount = !ShowMatureCount;
            RefreshAllMatureCountText();
        }

        //Ctrl 长按一键浇水：节流 + 停止条件都在这里判
        TickAutoWater();
    }

    /// <summary>
    /// 把所有场上植物格子的「今日成熟次数/上限」文本刷一遍<br/>
    /// M 键切换时调用；平时由各格子的 UpdateInfos 自己维护
    /// </summary>
    private void RefreshAllMatureCountText()
    {
        if (plants == null) return;

        for (int y = 0; y < plants.Count; y++)
        {
            List<Plant> row = plants[y];
            if (row == null) continue;

            for (int x = 0; x < row.Count; x++)
            {
                Plant p = row[x];
                if (p == null || p.UI == null) continue;

                p.UI.RefreshMatureCountText();
            }
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // 已经存在实例，销毁重复对象
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        /*
        //测试开局：(1,1) 一株伞菇，它上下左右四格是雨菇，其余全是大喷菇
        //⚠ key 是 (y, x)，和 Init 里的 (int y, int x) = kvp.Key 一致，写反会沿对角线镜像
        onlyTestInitPlants.Add((0, 0), PlantType.FumeShroom);
        onlyTestInitPlants.Add((0, 1), PlantType.RainShroom);
        onlyTestInitPlants.Add((0, 2), PlantType.FumeShroom);
        onlyTestInitPlants.Add((0, 3), PlantType.FumeShroom);

        onlyTestInitPlants.Add((1, 0), PlantType.RainShroom);
        onlyTestInitPlants.Add((1, 1), PlantType.UmbrellaMushroom);
        onlyTestInitPlants.Add((1, 2), PlantType.RainShroom);
        onlyTestInitPlants.Add((1, 3), PlantType.FumeShroom);

        onlyTestInitPlants.Add((2, 0), PlantType.FumeShroom);
        onlyTestInitPlants.Add((2, 1), PlantType.RainShroom);
        onlyTestInitPlants.Add((2, 2), PlantType.FumeShroom);
        onlyTestInitPlants.Add((2, 3), PlantType.FumeShroom);

        onlyTestInitPlants.Add((3, 0), PlantType.FumeShroom);
        onlyTestInitPlants.Add((3, 1), PlantType.FumeShroom);
        onlyTestInitPlants.Add((3, 2), PlantType.FumeShroom);
        onlyTestInitPlants.Add((3, 3), PlantType.FumeShroom);
        */
        Init();
    }

    private Dictionary<(int, int), PlantType> onlyTestInitPlants = new();

    public void Init()
    {
        coin = 0;
        dayCount = 1;
        coefficient = RentIntervalDays;
        waterCount = WaterPerDay;

        refreshPrice = 2;
        refreshTimes = 0;
        isLooking = false;
        herbicidePrice = 10;
        herbicideCount = 0;
        isHerbicideTime = false;
        shopPriceMultiplier = 1f;
        rentMultiplier = 1f;
        freeRefreshAvailable = false;
        isGameOver = false;
        endlessMode = false;
        pendingVictoryReport = false;

        //开新局：上一局残留的一键浇水状态必须清掉
        StopAutoWater();

        //开新局：清空上一局的对局报告统计数据
        GameStats.Reset();

        //清掉上一个对局可能残留的「待退款购买」记录
        ClearPendingPurchase();
        TipsText.text = "";

        plants = new();

        const float cellSize = 140f;
        float step = cellSize + spacing;
        float half = (size - 1) / 2f;

        cellGameObjects = new GameObject[size, size];

        currentDisasters.Clear();
        shopLastSlotSoldOut = false;
        ResetDisasterTipFont();

        OverView.SetActive(false);

        //全部先生成空地预制体，缓存游戏对象，plants目前全是null
        for (int y = 0; y < size; y++)
        {
            List<Plant> row = new();
            for (int x = 0; x < size; x++)
            {
                row.Add(null);

                GameObject fieldObj = Instantiate(FieldPrefab, PrefabParents);
                RectTransform rt = fieldObj.GetComponent<RectTransform>();
                rt.localPosition = new Vector3((x - half) * step, (half - y) * step, 0);
                Field field = fieldObj.GetComponent<Field>();
                field.x = x;
                field.y = y;

                cellGameObjects[y, x] = fieldObj;
            }
            plants.Add(row);
        }
        
        //随机位置种玉米
        int randX = Random.Range(0, size);
        int randY = Random.Range(0, size);
        PlantAt(PlantFactory.Instance.GetPlant(PlantType.Corn), randX, randY);

        //随机生成杂草，不和玉米同格
        int weedX, weedY;
        do
        {
            weedX = Random.Range(0, size);
            weedY = Random.Range(0, size);
        } while (weedX == randX && weedY == randY);
        PlantAt(PlantFactory.Instance.GetPlant(PlantType.Weeds), weedX, weedY);
        

        //遍历测试字典，替换对应坐标格子
        foreach (var kvp in onlyTestInitPlants)
        {
            (int y, int x) = kvp.Key;
            Plant plant = PlantFactory.Instance.GetPlant(kvp.Value);
            PlantAt(plant, x, y);
        }

        UpdateUIs();
        CloseShopButtonOnClick();//关闭商店
        RefreshShopProducts();//刷新商店
        ResetFreeRefresh();//新开局也算新的一天，免费刷新可用
        InitRelicSlots();//生成遗物格子
        RefreshRelicProductOnNewDay();//遗物商店上架遗物商品
    }

    public void OneDayStart()
    {
        BeforeOneDayStartEventArgs beforeEvent = BeforeOneDayStartEventArgs.Shared;
        eventAggregator.Publish(ref beforeEvent);

        //冰淇淋：没用完的水保留到第二天（否则每天直接重置为 10）
        int waterPerDay = WaterPerDay;
        waterCount = IsRelicOwned(RelicType.IceCream) ? waterCount + waterPerDay : waterPerDay;

        //每天重置每个植物的成熟次数
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (plants[y][x] != null)
                {
                    plants[y][x].MatureCount = 0;
                    plants[y][x].UI.UpdateInfos();
                }
            }
        }

        AfterOneDayStartEventArgs afterEvent = AfterOneDayStartEventArgs.Shared;
        eventAggregator.Publish(ref afterEvent);

        //新的一天：免费刷新（遗物）重新可用，每天都给一次
        ResetFreeRefresh();

        //遗物商店不再每天上架，改成和植物一样在 OneDayEnd 的补货节点（每 2 天）刷新
    }

    public void OneDayEnd()
    {
        BeforeOneDayEndEventArgs beforeEvent = BeforeOneDayEndEventArgs.Shared;
        eventAggregator.Publish(ref beforeEvent);

        if (dayCount % 2 == 0)
        {
            refreshTimes = 0;
            refreshPrice = 2 + dayCount/2;
            RefreshShopProducts();
            //遗物和植物一样：每 2 天补货时重新上架（2026-11-03 由「每天上架」改为此节奏）
            RefreshRelicProductOnNewDay();
            //免费刷新改成「每天一次」，在 OneDayStart 里重置，不再跟商店补货绑定
        }

        bool rentFailed = false;
        bool victory = false;

        //失败时「还差多少钱」/ 胜利时「多出多少钱」，给对局报告用
        int shortfall = 0;
        int surplus = 0;

        if (dayCount % RentIntervalDays == 0)
        {
            int money = GetRentCostOfDay(dayCount);
            int coinBefore = coin;

            if (coin < money)
            {
                rentFailed = true;
                isGameOver = true;

                if (endlessMode)
                {
                    //无尽模式：已经过了第 30 关，这里失败仍然算通关
                    victory = true;
                    surplus = coin;
                }
                else
                {
                    shortfall = money - coin;
                }

                //对局报告：交不起的这一次也记下来（paid=false）
                GameStats.LogRent(dayCount, coinBefore, money, coin, paid: false);
            }
            else
            {
                coin -= money;

                //对局报告：交租前 / 租金 / 交租后 三个都记
                GameStats.LogRent(dayCount, coinBefore, money, coin);

                //交租成功事件（「旧账本」等遗物订阅它）
                RentPaidEventArgs rentPaidEvent = new() { amount = money };
                eventAggregator.Publish(ref rentPaidEvent);
            }
        }

        //最后一天（第 FinalDay 天，即第30天）如果租金不够，上面已经判失败，不能又被胜利覆盖
        //这个顺序也保证了第30天那笔租金必须先交得起
        //
        //⚠ 必须排除无尽模式：进无尽后天数已经是 31+，`dayCount >= FinalDay` 会一直成立，
        //   不排除的话第 31 天又会「恭喜通关」一次
        bool reachedFinalDay = false;
        if (!rentFailed && !endlessMode && dayCount >= FinalDay)
        {
            isGameOver = true;
            victory = true;
            surplus = coin;
            reachedFinalDay = true;
        }

        //结束的那一天（下面 dayCount++ 之后就取不到了）
        int endedDay = dayCount;

        //日子判断
        dayCount++;

        AfterOneDayEndEventArgs afterEvent = AfterOneDayEndEventArgs.Shared;
        eventAggregator.Publish(ref afterEvent);

        //灾难「剩余天数」统一在这里减 1。
        //
        //⚠ 为什么集中在这里，而不是各灾难自己减：
        //   多日灾难的内部倒计时 RemainDays 递减时机五花八门（AfterOneDayStart / BeforeOneDayEnd /
        //   用 _isWaitingFinalRestore 拖一天…），拿它拼描述会「刚刷出来就显示 4 天」或「有的灾难少一天」。
        //   这里放在 AfterOneDayEnd 之后、TrySpawnDisaster 之前 —— 这样：
        //   · 刚刷出来的灾难（在 TrySpawnDisaster 里）不会被当天多减一次；
        //   · 玩家在一整天里看到的数字是「今天 + 之后还能影响几天」，到 1 的那天正好是最后一天。
        for (int i = 0; i < currentDisasters.Count; i++)
        {
            currentDisasters[i]?.TickDisplayRemainDays();
        }

        RefreshDisasterTip();

        ProcessWaterQueue();

        //结算画面统一在这里刷新，保证文案和按钮状态一致
        if (isGameOver)
        {
            ShowGameOverPanel(victory, reachedFinalDay, endedDay);
        }

        //对局报告：
        //- 普通模式失败 / 无尽模式结束 → 立刻写
        //- 第 30 天通关 → **先不写**，玩家可能选「进入无尽模式」；等真离开时才写
        //  （见 FlushPendingVictoryReport）
        if (isGameOver)
        {
            if (reachedFinalDay)
            {
                pendingVictoryReport = true;
                pendingEndDay = endedDay;
                pendingCoinAtEnd = coin;
                pendingSurplus = surplus;
            }
            else
            {
                GenerateRunReport(victory, endedDay, coin, shortfall, surplus);
            }
        }

        //已经通关/失败就不要再刷灾难了，避免结束画面上又冒出一个灾难
        if (!isGameOver) TrySpawnDisaster();
    }

    // ==================================================================
    // 无尽模式 / 结算
    // ==================================================================

    /// <summary>
    /// 第 30 天通关后「先不写报告」的暂存标记（玩家可能选择进入无尽模式）
    /// </summary>
    private bool pendingVictoryReport;
    private int pendingEndDay;
    private int pendingCoinAtEnd;
    private int pendingSurplus;

    /// <summary>
    /// 刷新结算面板：文案 + 「进入无尽模式」按钮是否需要显示
    /// </summary>
    /// <param name="victory">本局算通关还是失败</param>
    /// <param name="reachedFinalDay">是不是「刚打完第 30 天」（只有这一种情况能进无尽）</param>
    /// <param name="endedDay">刚结束的那一天</param>
    private void ShowGameOverPanel(bool victory, bool reachedFinalDay, int endedDay)
    {
        OverView.SetActive(true);

        if (reachedFinalDay)
        {
            OverText.text = "恭喜通关!";
            SetOverSubText("");
        }
        else if (victory)
        {
            //无尽模式里失败：仍然算通关，但要告诉玩家坚持到了第几天
            //⚠ 不能挤进 OverText：那个框只有 500×100、字号 64、垂直截断，两行会被切掉
            OverText.text = "恭喜通关!";
            SetOverSubText($"无尽模式 · 坚持到第 {endedDay} 天");
        }
        else
        {
            OverText.text = "游戏失败!";
            SetOverSubText("");
        }

        //只有「刚打完第 30 天」才给进入无尽模式的入口
        ShowEndlessButton(reachedFinalDay);
    }

    /// <summary>
    /// 结算面板的副标题（目前只有「无尽模式 · 坚持到第 X 天」用）<br/>
    /// 文本为空时隐藏，避免占版面
    /// </summary>
    private void SetOverSubText(string text)
    {
        if (OverSubText == null)
        {
            if (string.IsNullOrEmpty(text)) return;

            OverSubText = CreateOverSubText(OverView.transform as RectTransform);
            if (OverSubText == null) return;
        }

        OverSubText.text = text;
        OverSubText.gameObject.SetActive(!string.IsNullOrEmpty(text));
    }

    /// <summary>
    /// 运行时创建结算面板副标题文本<br/>
    /// 位置在 <c>OverText</c>（中心 500×100）上方，不碰场景里已有的布局
    /// </summary>
    private Text CreateOverSubText(RectTransform parent)
    {
        if (parent == null) return null;

        GameObject go = new GameObject("OverSubText", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = new UnityEngine.Vector2(0.5f, 0.5f);
        rt.anchorMax = new UnityEngine.Vector2(0.5f, 0.5f);
        rt.pivot = new UnityEngine.Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new UnityEngine.Vector2(0f, 92f);
        rt.sizeDelta = new UnityEngine.Vector2(800f, 50f);

        Text label = go.GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.fontSize = 34;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new UnityEngine.Color(1f, 0.86f, 0.35f, 1f);
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.text = "";

        go.SetActive(false);
        return label;
    }

    /// <summary>
    /// 显示/隐藏结算面板上的「进入无尽模式」按钮（按钮不存在时什么都不做）
    /// </summary>
    private void ShowEndlessButton(bool show)
    {
        UpdateEndlessButton();

        if (EndlessButton != null) EndlessButton.gameObject.SetActive(show);
    }

    /// <summary>
    /// 点「进入无尽模式」：关掉结算面板，接着当前这一局往下玩
    /// </summary>
    public void EnterEndlessModeButtonOnClick()
    {
        if (!isGameOver) return;

        endlessMode = true;
        isGameOver = false;

        //玩家选了继续，第 30 天那份「通关报告」作废（等无尽结束时再写一份带 endless 标记的）
        pendingVictoryReport = false;

        //按钮本身也收起来：无尽模式里再失败时不该再出现「进入无尽模式」
        if (EndlessButton != null) EndlessButton.gameObject.SetActive(false);

        OverView.SetActive(false);

        //刚打完第 30 天那一晚会跳过灾难生成（isGameOver 时跳过），进无尽后补一次
        TrySpawnDisaster();

        UpdateUIs();
    }

    /// <summary>
    /// 玩家没进无尽模式、直接重开/返回时，把第 30 天那份通关报告补写出来
    /// </summary>
    private void FlushPendingVictoryReport()
    {
        if (!pendingVictoryReport) return;

        pendingVictoryReport = false;
        GenerateRunReport(true, pendingEndDay, pendingCoinAtEnd, 0, pendingSurplus);
    }

    /// <summary>
    /// 确保「进入无尽模式」按钮存在，并绑好点击事件<br/>
    /// 场景里没手动拖时运行时创建：放在结算面板 OverText 上方，不挡住已有的两个按钮
    /// </summary>
    private void UpdateEndlessButton()
    {
        if (EndlessButton != null)
        {
            EndlessButton.onClick.RemoveListener(EnterEndlessModeButtonOnClick);
            EndlessButton.onClick.AddListener(EnterEndlessModeButtonOnClick);
            return;
        }

        if (OverView == null) return;

        EndlessButton = CreateEndlessButton(OverView.transform as RectTransform);
    }

    /// <summary>
    /// 运行时创建一个「进入无尽模式」按钮（挂在结算面板下面）
    /// </summary>
    private Button CreateEndlessButton(RectTransform parent)
    {
        if (parent == null) return null;

        GameObject go = new GameObject("EndlessModeButton",
            typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = new UnityEngine.Vector2(0.5f, 0.5f);
        rt.anchorMax = new UnityEngine.Vector2(0.5f, 0.5f);
        rt.pivot = new UnityEngine.Vector2(0.5f, 0.5f);
        //放在 OverText 上方：OverText 是中心 500×100（占据 -50~+50），按钮 90 高 →
        //中心 125 时正好占 80~170，既不挡标题也不挡下面的两个按钮（y=-150 / -270）
        rt.anchoredPosition = new UnityEngine.Vector2(0f, 125f);
        rt.sizeDelta = new UnityEngine.Vector2(300f, 90f);

        Image bg = go.GetComponent<Image>();
        bg.color = new UnityEngine.Color(0.98f, 0.72f, 0.12f, 1f);

        Button button = go.GetComponent<Button>();
        button.targetGraphic = bg;

        GameObject textGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
        textGo.transform.SetParent(go.transform, false);

        RectTransform textRt = (RectTransform)textGo.transform;
        textRt.anchorMin = UnityEngine.Vector2.zero;
        textRt.anchorMax = UnityEngine.Vector2.one;
        textRt.offsetMin = UnityEngine.Vector2.zero;
        textRt.offsetMax = UnityEngine.Vector2.zero;

        Text label = textGo.GetComponent<Text>();
        label.text = "进入无尽模式";
        label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.fontSize = 20;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new UnityEngine.Color(0.16f, 0.10f, 0.02f, 1f);
        label.raycastTarget = false;

        //默认隐藏，等第 30 天通关时才由 ShowEndlessButton(true) 打开
        go.SetActive(false);

        button.onClick.RemoveListener(EnterEndlessModeButtonOnClick);
        button.onClick.AddListener(EnterEndlessModeButtonOnClick);

        return button;
    }

    /// <summary>
    /// 生成并写出本局的对局报告（json + txt）<br/>
    /// <b>失败不影响游戏</b>：写文件出问题只会在控制台报错
    /// </summary>
    private void GenerateRunReport(bool victory, int endDay, int coinAtEnd, int shortfall, int surplus)
    {
        //统计被全局关掉时（回归测试）不要写文件，否则测试会往报告目录里灌一堆空报告
        if (!GameStats.Enabled) return;

        try
        {
            RunReport report = GameStats.BuildReport(victory, endDay, coinAtEnd, shortfall, surplus, endlessMode);
            GameReportWriter.Write(report);
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[报告] 生成对局报告失败：{ex}");
        }
    }

    /// <summary>
    /// 在 <paramref name="dying"/> 的周围 8 格里找一株**愿意替它死**的植物（叶子伞）<br/>
    /// 多株同时愿意时**随机**挑一株；都没有就返回 null<br/>
    /// <br/>
    /// 注意：这里只做挑选，**不负责弄死替死者** —— 因为「死亡」和「被替换」两种情况的后续动作不同，
    /// 由 <see cref="RemovePlant"/> / <see cref="ChangePlant"/> 各自处理。
    /// </summary>
    private Plant FindDeathSubstitute(Plant dying)
    {
        if (dying == null || dying.UI == null) return null;

        List<Plant> neighbors = dying.Get8Neighbors();
        if (neighbors == null || neighbors.Count == 0) return null;

        List<Plant> willing = new();
        for (int i = 0; i < neighbors.Count; i++)
        {
            Plant n = neighbors[i];
            if (n == null || n == dying || n.UI == null) continue;

            if (n.CanSubstituteDeath(dying)) willing.Add(n);
        }

        if (willing.Count == 0) return null;

        return willing[Random.Range(0, willing.Count)];
    }

    /// <summary>
    /// 删除指定植物，销毁预制体，格子还原为空地<br/>
    /// 返回 false 表示**这次移除被挡下了**（植物还在场上：免死 / 叶子伞替死）
    /// </summary>
    /// <param name="allowSubstitute">
    /// 是否允许周围 8 格的叶子伞替死。<br/>
    /// 「替死」本身造成的移除必须传 false，否则两株叶子伞会互相救、无限递归。
    /// </param>
    public bool RemovePlant(Plant target, bool allowSubstitute = true)
    {
        if (target == null) return false;

        //已经死了（在别的连锁里刚被移除）：直接返回，避免重复销毁预制体 + 重复发布死亡事件。
        //典型场景：某个灾难在 PlantMaturing 事件里杀掉了彼岸花，而彼岸花自己随后还会再调一次
        //RemovePlant(this)，不拦住就会把刚生成的空地预制体又销毁一遍。
        if (target.UI == null) return false;

        //叶子伞替死：**先于植物自己的免死**（用户指定），同样必须在 Destroy() 之前判
        if (allowSubstitute)
        {
            Plant substitute = FindDeathSubstitute(target);

            if (substitute != null)
            {
                //叶子伞自己去死；它这一次死亡不允许再被别的叶子伞挡下
                RemovePlant(substitute, false);

                //如果目标在替死的连锁里也被弄死了（比如死亡草又顺手杀了它），就按"已经移除"上报
                return target.UI == null;
            }
        }

        //免死（塑料植物）：**必须在 Destroy() 之前判**。
        //Destroy() 会先置空 UI 再发死亡事件，之后再拦就只剩 UI 已空却还在网格里的僵尸对象。
        if (target.TryPreventDeath())
        {
            target.UI?.UpdateInfos();
            UpdateUIs();
            return false;
        }

        int px = target.x;
        int py = target.y;

        // 调用植物销毁回调
        target.Destroy();

        //对局报告：「第x天 第x排x列 xx植物死亡了」
        //放在这里而不是 Plant.Destroy：这里坐标还是准的，而且全游戏的死亡最终都要经过本方法
        GameStats.LogPlantDeath(target, px, py);

        // 销毁原有植物GameObject
        Destroy(cellGameObjects[py, px]);

        // 生成空地预制体
        GameObject fieldObj = Instantiate(FieldPrefab, PrefabParents);
        const float cellSize = 140f;
        float step = cellSize + spacing;
        float half = (size - 1) / 2f;
        RectTransform rt = fieldObj.GetComponent<RectTransform>();
        rt.localPosition = new Vector3((px - half) * step, (half - py) * step, 0);

        Field field = fieldObj.GetComponent<Field>();
        field.x = px;
        field.y = py;

        // 更新缓存
        cellGameObjects[py, px] = fieldObj;
        plants[py][px] = null;

        UpdateUIs();
        return true;
    }

    /// <summary>
    /// 将旧植物原地替换为新植物，复用原有GameObject与UI，不销毁预制体<br/>
    /// 返回 false 表示**这次替换被挡下了**（旧植物还在，新植物没种上去：免死 / 叶子伞替死）
    /// </summary>
    /// <param name="allowSubstitute">
    /// 是否允许周围 8 格的叶子伞替身。<br/>
    /// true 时：叶子伞**代替旧植物去被替换** —— 新植物种到叶子伞原来的格子，旧植物原地不动。<br/>
    /// 「替身」本身造成的替换必须传 false，否则多株叶子伞会互相接手、无限递归。
    /// </param>
    public bool ChangePlant(Plant oldPlant, Plant newPlant, bool allowSubstitute = true)
    {
        if (oldPlant == null || newPlant == null) return false;

        //已经被移除了（例如成熟事件里先被灾难杀掉）：此时格子已经是空地预制体，
        //继续往下走会拿到 null 的 PlantUICotroller 而空引用
        if (oldPlant.UI == null) return false;

        //叶子伞替身：**先于植物自己的免死**（用户指定），同样必须在 Destroy() 之前判。
        //「代替它进行交换」= 新植物种到叶子伞自己的格子上，旧植物原地保留
        if (allowSubstitute)
        {
            Plant substitute = FindDeathSubstitute(oldPlant);

            if (substitute != null)
            {
                //让叶子伞去被替换；它这一次替换不允许再被别的叶子伞接手
                return ChangePlant(substitute, newPlant, false);
            }
        }

        //免死：被新植物顶替也算一次死亡，同样必须在 Destroy() 之前判
        if (oldPlant.TryPreventDeath())
        {
            oldPlant.UI?.UpdateInfos();
            UpdateUIs();
            return false;
        }

        int px = oldPlant.x;
        int py = oldPlant.y;

        //旧植物执行销毁清理
        oldPlant.Destroy();

        //对局报告：被顶替也算死亡
        GameStats.LogPlantDeath(oldPlant, px, py);

        //新植物继承坐标
        newPlant.x = px;
        newPlant.y = py;

        //新植物绑定事件
        newPlant.Summon();

        //获取原有UI控制器，绑定新植物
        PlantUICotroller uiCtrl = cellGameObjects[py, px].GetComponent<PlantUICotroller>();
        uiCtrl.SetPlant(newPlant);

        //更新网格数据
        plants[py][px] = newPlant;

        //刷新UI面板信息
        uiCtrl.UpdateInfos();
        UpdateUIs();

        //图鉴：原地替换也算「这株植物被种下了」
        CodexManager.Instance.UnlockPlant(newPlant.type);

        //对局报告：原地替换也算一次生成
        GameStats.LogPlantPlanted(newPlant, px, py);

        //植物种下事件（原地替换也算种下）
        PlantPlantedEventArgs plantedEvent = new() { plant = newPlant };
        eventAggregator.Publish(ref plantedEvent);

        return true;
    }

    /// <summary>
    /// 在指定坐标种植植物<br/>
    /// 如果格子已有植物：调用ChangePlant原地替换<br/>
    /// 如果格子为空：删除空地，实例化植物预制体，绑定数据
    /// </summary>
    /// <returns>false 表示没种上（越界 / 参数为空 / 被免死挡下）</returns>
    /// <param name="newPlant">要种植的植物实例</param>
    /// <param name="x">格子x</param>
    /// <param name="y">格子y</param>
    public bool PlantAt(Plant newPlant, int x, int y)
    {
        //边界校验
        if (x < 0 || x >= size || y < 0 || y >= size)
            return false;
        if (newPlant == null)
            return false;

        Plant old = plants[y][x];
        if (old != null)
        {
            //已有植物，原地替换（可能被免死挡下）
            return ChangePlant(old, newPlant);
        }

        //坐标必须先写好再 Summon：像臭臭花这种「影响周围格子的光环」在 Summon 里就要读到正确坐标
        newPlant.x = x;
        newPlant.y = y;

        newPlant.Summon();
        //格子为空：销毁空地物体
        Destroy(cellGameObjects[y, x]);

        const float cellSize = 140f;
        float step = cellSize + spacing;
        float half = (size - 1) / 2f;

        //实例化植物预制体
        GameObject plantObj = Instantiate(PlantPrefab, PrefabParents);
        RectTransform rt = plantObj.GetComponent<RectTransform>();
        rt.localPosition = new Vector3((x - half) * step, (half - y) * step, 0);

        cellGameObjects[y, x] = plantObj;

        PlantUICotroller uiCtrl = plantObj.GetComponent<PlantUICotroller>();

        plants[y][x] = newPlant;
        uiCtrl.SetPlant(newPlant);
        uiCtrl.UpdateInfos();

        UpdateUIs();

        //图鉴：植物被种下即解锁
        CodexManager.Instance.UnlockPlant(newPlant.type);

        //对局报告：「第x天 第x排x列 xx植物生成了」
        GameStats.LogPlantPlanted(newPlant, x, y);

        //植物种下事件，遗物可以在这里修改新植物
        PlantPlantedEventArgs plantedEvent = new() { plant = newPlant };
        eventAggregator.Publish(ref plantedEvent);

        return true;
    }

    /// <summary>
    /// 把格子里的对象摆到指定坐标（grid 坐标系 → 世界局部坐标）
    /// </summary>
    private void PlaceCellObject(GameObject obj, int x, int y)
    {
        if (obj == null) return;

        RectTransform rt = obj.GetComponent<RectTransform>();
        if (rt == null) return;

        const float cellSize = 140f;
        float step = cellSize + spacing;
        float half = (size - 1) / 2f;

        rt.localPosition = new Vector3((x - half) * step, (half - y) * step, 0);
    }

    /// <summary>
    /// 批量移动植物：只挪动数据 + 刷新 UI<br/>
    /// 不触发种下/死亡事件、也不实例化或销毁预制体（所以不会误触遗物、不会打断 Tooltip）<br/>
    /// 目标格必须来自「这些植物的原位置」或「当前空地」的排列
    /// </summary>
    /// <param name="moves">每项表示某株植物要去哪个格子</param>
    /// <returns>全部成功返回 true；参数非法时不做任何改动并返回 false</returns>
    public bool MovePlants(List<(Plant plant, int x, int y)> moves)
    {
        if (moves == null || moves.Count == 0) return false;
        if (plants == null || cellGameObjects == null) return false;

        // ================= 校验 =================
        HashSet<(int x, int y)> srcCells = new();
        HashSet<(int x, int y)> dstCells = new();

        foreach (var m in moves)
        {
            if (m.plant == null) return false;

            int sx = m.plant.x;
            int sy = m.plant.y;

            if (sx < 0 || sx >= size || sy < 0 || sy >= size) return false;
            if (m.x < 0 || m.x >= size || m.y < 0 || m.y >= size) return false;

            //网格数据必须还认这株植物，否则说明状态已经乱了
            if (plants[sy][sx] != m.plant) return false;

            if (!srcCells.Add((sx, sy))) return false;   //同一株出现两次
            if (!dstCells.Add((m.x, m.y))) return false; //两株抢同一个格子
        }

        //目标格若已有植物，只能是本次也要挪走的植株
        foreach (var m in moves)
        {
            Plant occupant = plants[m.y][m.x];
            if (occupant != null && occupant != m.plant && !srcCells.Contains((m.x, m.y))) return false;
        }

        // ================= 收集涉及的格子 =================
        HashSet<(int x, int y)> cells = new();
        foreach (var c in srcCells) cells.Add(c);
        foreach (var c in dstCells) cells.Add(c);

        //把格子上的预制体分成「植物」和「空地」两堆，后面按需重新摆放
        List<GameObject> plantPool = new();
        List<GameObject> fieldPool = new();

        foreach (var c in cells)
        {
            GameObject go = cellGameObjects[c.y, c.x];

            if (plants[c.y][c.x] != null) plantPool.Add(go);
            else fieldPool.Add(go);
        }

        //数量必须严格吻合，否则说明目标格集合不合法（会丢植物或凭空多出格子）
        if (plantPool.Count != moves.Count) return false;
        if (fieldPool.Count != cells.Count - dstCells.Count) return false;

        // ================= 先清空格子数据 =================
        foreach (var c in cells)
        {
            plants[c.y][c.x] = null;
        }

        // ================= 重新摆放植物 =================
        for (int i = 0; i < moves.Count; i++)
        {
            var (plant, x, y) = moves[i];
            GameObject go = plantPool[i];

            cellGameObjects[y, x] = go;
            plants[y][x] = plant;
            plant.x = x;
            plant.y = y;

            PlaceCellObject(go, x, y);

            //关键：预制体换了位置，它身上的 UI 控制器必须重新绑定到新的植物
            PlantUICotroller ctrl = go.GetComponent<PlantUICotroller>();
            if (ctrl != null)
            {
                ctrl.SetPlant(plant);
                ctrl.UpdateInfos();
            }
        }

        // ================= 剩下的格子放回空地 =================
        int fi = 0;
        foreach (var c in cells)
        {
            if (dstCells.Contains(c)) continue;

            GameObject go = fieldPool[fi++];

            cellGameObjects[c.y, c.x] = go;
            PlaceCellObject(go, c.x, c.y);

            Field field = go.GetComponent<Field>();
            if (field != null)
            {
                field.x = c.x;
                field.y = c.y;
                field.UpdateUI();
            }
        }

        //通知「位置变了」：影响周围植物/格子的光环病要重算影响范围
        PlantMovedEventArgs movedEvent = new() { plants = new List<Plant>() };
        foreach (var m in moves)
        {
            if (m.plant != null) movedEvent.plants.Add(m.plant);
        }
        eventAggregator.Publish(ref movedEvent);

        UpdateUIs();
        return true;
    }

    /// <summary>
    /// 待浇水任务队列
    /// </summary>
    private readonly Queue<(Plant plant, bool isPlayerWater, object source)> _waterQueue = new();

    /// <summary>
    /// 只入队，不立刻浇水，所有要浇水的逻辑统一调用这个
    /// </summary>
    /// <param name="plant">要浇的植物</param>
    /// <param name="isPlayerWater">是不是玩家自己浇的</param>
    /// <param name="source">
    /// 造成这次浇水（生长）的植物 / 遗物，<b>只用于对局报告的「生长排行」归属</b>。<br/>
    /// 玩家浇水、灾难逼迫生长等都传 null
    /// </param>
    public void EnqueueWaterPlant(Plant plant, bool isPlayerWater = false, object source = null)
    {
        if (plant == null) return;
        _waterQueue.Enqueue((plant, isPlayerWater, source));
    }

    /// <summary>消费队列，必须在调用栈全部展开后执行，while循环迭代处理</summary>
    private void ProcessWaterQueue()
    {
        while (_waterQueue.Count > 0)
        {
            var PlantItem = _waterQueue.Dequeue();

            //排队期间可能已经被移除了（如彼岸花、死亡草、孢子等连带清场）
            Plant target = PlantItem.plant;
            if (target == null || target.UI == null) continue;

            target.WaterOnce(PlantItem.isPlayerWater, PlantItem.source);
        }
    }

    //给某植物增加水
    public void PlayerWaterPlant(Plant target)
    {
        _waterQueue.Clear(); //清空残留旧任务
        EnqueueWaterPlant(target, true);
        ProcessWaterQueue();

        //玩家浇水完成（连锁生长也已结算），遗物在这里追加效果
        PlayerWateredPlantEventArgs wateredEvent = new() { plant = target };
        eventAggregator.Publish(ref wateredEvent);

        UpdateUIs();
    }

    /// <summary>
    /// 玩家给某株植物浇「一」次水（扣 1 滴水并结算连锁）<br/>
    /// 普通点击和 Ctrl 长按一键浇水都走这里，保证两条路径效果完全一致<br/>
    /// 返回是否真的浇了（没水/植物已死/已经到今日成熟上限时返回 false）
    /// </summary>
    public bool WaterPlantAsPlayer(Plant target)
    {
        if (target == null || target.UI == null) return false;
        if (waterCount <= 0) return false;
        if (target.ReachedDailyMatureLimit) return false;

        PlayerWaterEventArgs e = PlayerWaterEventArgs.shared;
        eventAggregator.Publish(ref e);

        waterCount--;
        PlayerWaterPlant(target);

        //PlayerWaterPlant 内部已经 UpdateUIs（含这株植物的 UpdateInfos），这里不用再刷一遍
        return true;
    }

    #region 长按 · 一键浇水

    /// <summary>
    /// 一键浇水的间隔：每秒最多浇 10 次<br/>
    /// 植物生长会连锁（十字菇/雨菇/魔力菇…），一次性把水全灌进去容易卡死，所以必须节流
    /// </summary>
    private const float AutoWaterInterval = 0.1f;

    /// <summary>
    /// 按住多久才开始「一键浇水」<br/>
    /// 有这段判定期，单点就不会意外触发长按效果、白白多浇一滴水
    /// </summary>
    private const float AutoWaterHoldDelay = 0.5f;

    /// <summary>
    /// 当前正在被「长按」的植物，null 表示没有在按（可能还在 0.5 秒判定期内）
    /// </summary>
    private Plant autoWaterTarget;

    /// <summary>按下后已经按住了多久（用于 0.5 秒判定）</summary>
    private float autoWaterHoldTime;

    /// <summary>真正开始浇水后，距下一次浇水已经累积了多久（用于 0.1 秒节流）</summary>
    private float autoWaterElapsed;

    /// <summary>是否已经过完 0.5 秒判定期、进入真正的一键浇水</summary>
    private bool autoWaterStarted;

    /// <summary>
    /// 上一次按下最终是否真的触发了一键浇水<br/>
    /// 松手后的那次 onClick 要靠它判断「该不该跳过」，所以要跨 StopAutoWater 保留
    /// </summary>
    private bool autoWaterAteClick;

    /// <summary>是否正处于长按状态（包括刚开始的 0.5 秒判定期）</summary>
    public bool IsAutoWatering => autoWaterTarget != null;

    /// <summary>是否已经真正进入一键浇水（过了 0.5 秒判定期）</summary>
    public bool IsAutoWaterStarted => autoWaterTarget != null && autoWaterStarted;

    /// <summary>
    /// 能不能对这株植物开始一键浇水<br/>
    /// 有其他「未完成的操作」（买下植物待放置 / 除草剂选目标）时不接管，避免状态打架
    /// </summary>
    public bool CanStartAutoWater(Plant target)
    {
        if (isGameOver) return false;
        if (autoWaterTarget != null) return false;
        if (isLooking || isHerbicideTime) return false;
        if (target == null || target.UI == null) return false;
        if (waterCount <= 0) return false;
        if (target.ReachedDailyMatureLimit) return false;

        return true;
    }

    /// <summary>
    /// 按下时调用：只进入「长按判定期」，**不会立刻浇水**<br/>
    /// 按住不足 <see cref="AutoWaterHoldDelay"/> 秒就松手 → 当成普通点击，由 onClick 浇一滴
    /// </summary>
    public void StartAutoWater(Plant target)
    {
        //每次按下都重置，避免上一次的残留把这一次的点击吐掉
        autoWaterAteClick = false;

        if (!CanStartAutoWater(target)) return;

        autoWaterTarget = target;
        autoWaterHoldTime = 0f;
        autoWaterElapsed = 0f;
        autoWaterStarted = false;
    }

    /// <summary>
    /// 停止一键浇水（松开鼠标、植物死亡、水用完、到达上限都会走到这里）<br/>
    /// **不重置 autoWaterAteClick**：松手后紧跟的 onClick 还要靠它判断要不要跳过
    /// </summary>
    public void StopAutoWater()
    {
        autoWaterTarget = null;
        autoWaterHoldTime = 0f;
        autoWaterElapsed = 0f;
        autoWaterStarted = false;
    }

    /// <summary>
    /// 长按已经浇过水了，松手时那次 onClick 要跳过（否则会多浇一滴）<br/>
    /// 读取后自动清除，保证只消费一次
    /// </summary>
    public bool ConsumeAutoWaterClick()
    {
        if (!autoWaterAteClick) return false;

        autoWaterAteClick = false;
        return true;
    }

    /// <summary>
    /// 每帧驱动一键浇水：先判「鼠标是否还按着」，再交给 <see cref="DriveAutoWater"/>
    /// </summary>
    private void TickAutoWater()
    {
        Plant target = autoWaterTarget;
        if (target == null) return;

        //松开鼠标左键：玩家主动停下
        if (!Input.GetMouseButton(0))
        {
            StopAutoWater();
            return;
        }

        DriveAutoWater(Time.deltaTime);
    }

    /// <summary>
    /// 一键浇水的实际节流逻辑（**不含输入判断**，方便测试按固定 deltaTime 驱动）<br/>
    /// 停止条件：游戏结束 / 植物死亡 / 水用完 / 到达今日成熟上限
    /// </summary>
    public void DriveAutoWater(float deltaTime)
    {
        Plant target = autoWaterTarget;
        if (target == null) return;

        //停止条件：游戏结束 / 植物死亡 / 水用完 / 到达今日成熟上限
        if (isGameOver || target.UI == null || waterCount <= 0 || target.ReachedDailyMatureLimit)
        {
            StopAutoWater();
            return;
        }

        //节流：用「累加已过时间」而不是「递减剩余时间」，避免浮点误差把 10 次/秒变成 8 次/秒；
        //每次浇完归零，保证一帧最多只浇一下，掉帧后也不会一口气补很多次

        //1) 还没按满 0.5 秒：只累计时间，一滴都不浇
        if (!autoWaterStarted)
        {
            autoWaterHoldTime += deltaTime;

            //加一点小容差，保证 60FPS 下正好第 30 帧（0.5 秒）成立
            if (autoWaterHoldTime + 0.0001f < AutoWaterHoldDelay) return;

            //长按成立：从这一刻开始才浇第一下，并标记「这次松手别再浇一次」
            autoWaterStarted = true;
            autoWaterAteClick = true;
            autoWaterElapsed = 0f;

            WaterPlantAsPlayer(target);
            return;
        }

        //2) 已经进入一键浇水：每 0.1 秒浇一次
        autoWaterElapsed += deltaTime;
        if (autoWaterElapsed < AutoWaterInterval) return;
        autoWaterElapsed = 0f;

        WaterPlantAsPlayer(target);
    }

    #endregion


    public void UpdateUIs()
    {
        DayInfo.text = endlessMode ? $"第{dayCount}天（无尽）" : $"第{dayCount}天";
        CoinInfo.text = $"金币:{coin}¥";
        WaterInfo.text = $"水:{waterCount}";
        buttons.SetActive(!isLooking && !isHerbicideTime);
        UseHerbicideText.text = $"使用除草剂({herbicideCount})";
        UseHerbicideButton.interactable = herbicideCount > 0;

        //顶部「按 ESC 取消」提示（买下植物待放置 / 使用除草剂待选择时才显示）
        RefreshCancelTip();

        //商店价格可能随金币/格子/灾难倍率/免费刷新变化，统一走 UpdateShopUI
        UpdateShopUI();

        //灾难提示（支持同时多个灾难）
        RefreshDisasterTip();

        // ========== 新增 GoalText 逻辑 ==========
        int nextCheckDay = ((dayCount - 1) / RentIntervalDays + 1) * RentIntervalDays;
        int remainDay = nextCheckDay - dayCount;
        int requireMoney = GetRentCost(nextCheckDay / RentIntervalDays - 1);
        if (remainDay == 0)
        {
            GoalText.text = $"今天需要缴纳{requireMoney}金币！";
        }
        else
        {
            GoalText.text = $"{remainDay}天后需要缴纳{requireMoney}金币！";
        }
        // ========================================

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Plant p = plants[y][x];

                // p != null 但 UI == null：这株植物正在 RemovePlant 里销毁（Destroy 会把 UI 置空，
                // 而死亡事件期间的订阅回调可能又连锁弄死别的植物、进而再调一次 UpdateUIs）。
                // 此时它马上就会从网格里被清掉，跳过即可，否则会空引用。
                if (p != null)
                {
                    if (p.UI != null) p.UI.UpdateInfos();
                }
                else
                {
                    cellGameObjects[y, x].GetComponent<Field>()?.UpdateUI();
                }
            }
        }
    }

    /// <summary>
    /// 只刷新金币显示<br/>
    /// 用于在植物死亡等「网格数据尚未稳定」的时机更新金币：此时 plants 里还残留着
    /// UI 已被置空的植株，完整调 UpdateUIs() 会碰到空引用
    /// </summary>
    public void RefreshCoinUI()
    {
        CoinInfo.text = $"金币：{coin}¥";
    }

    /// <summary>
    /// 只刷新水滴显示<br/>
    /// 用于浇水队列中途加水（如遗物「汇流」）的时机，和 RefreshCoinUI 同理
    /// </summary>
    public void RefreshWaterUI()
    {
        WaterInfo.text = $"水：{waterCount}";
    }

    public void EndDayButtonOnClick()
    {
        //已经失败/通关，不再结算
        if (isGameOver) return;

        //今天要交租、金币又不够：先弹确认框，避免玩家一点就把自己点死了
        int money = GetRentCostOfDay(dayCount);
        if (money > 0 && coin < money)
        {
            if (EndDayConfirm != null)
            {
                EndDayConfirm.Show(money, coin);
                return;
            }

            //场景里没绑确认面板时的兜底：保持旧逻辑直接结算
        }

        DoEndDay();
    }

    /// <summary>
    /// 真正结束今天：结算 → 开新一天 → 刷新 UI<br/>
    /// 由 <see cref="EndDayButtonOnClick"/> 和确认面板的「确定」共同调用
    /// </summary>
    public void DoEndDay()
    {
        if (isGameOver) return;

        //确认面板可能还开着（旧面板被重复点了）
        EndDayConfirm?.Hide();

        //结束今天：正在 Ctrl 长按浇水也必须立刻停，否则会往新的一天里继续浇
        StopAutoWater();

        _waterQueue.Clear();

        OneDayEnd();

        OneDayStart();
        UpdateUIs();
    }

    /// <summary>
    /// 某一天要交的租金；不是收租日返回 0<br/>
    /// （与 <see cref="OneDayEnd"/> 里的判定保持一致，别各写一份）
    /// </summary>
    public int GetRentCostOfDay(int day)
    {
        if (day <= 0 || day % RentIntervalDays != 0) return 0;

        return GetRentCost(day / RentIntervalDays - 1);
    }

    /// <summary>
    /// 失败/通关后点「重新开始」
    /// </summary>
    public void RestartGameButtonOnClick()
    {
        RestartGame();
    }

    /// <summary>
    /// 重开一局：整场景重载，所有数据（金币/场地/遗物/商店/灾难）都回到初始状态<br/>
    /// 灾难池是静态的，必须手动还原，否则本局消耗掉的灾难重开后不会回来
    /// </summary>
    public void RestartGame()
    {
        //还没写出的第 30 天通关报告，先补上再重载场景（重载后统计会被清空）
        FlushPendingVictoryReport();

        DisasterManager.Instance.ResetDisasters();

        Time.timeScale = 1f;

        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    /// <summary>
    /// 全局隐藏描述UI
    /// </summary>
    public void HideAllDescriptionUI()
    {
        //格子与商品共用同一个全局Tooltip，直接隐藏即可
        if (Tooltip != null)
        {
            Tooltip.Hide();
        }
    }

    #region 遗物系统

    [Header("===遗物系统===")]
    public GameObject RelicCellPrefab;
    public RectTransform RelicParents;
    public GameObject RelicProductPrefab;
    public RectTransform RelicProductParents;
    public List<RelicProductUIControl> RelicProductUIs = new();

    /// <summary>
    /// 商店里<b>同时</b>上架的遗物商品数量（同屏保证不会出现两个相同遗物）<br/>
    /// 想加宽商店就往大调，位置会自动往右排
    /// </summary>
    public const int RelicProductSlotCount = 2;

    /// <summary>第一个遗物商品的位置（与植物商品第一列对齐，摆在下方一行）</summary>
    private static readonly UnityEngine.Vector2 RelicProductFirstPos = new(-350f, -60f);

    /// <summary>遗物商品之间的水平间距（植物商品也是 200）</summary>
    private const float RelicProductGapX = 200f;

    /// <summary>格子高度（与"使用除草剂"按钮一致）</summary>
    private const float RelicCellHeight = 50f;
    /// <summary>格子行距</summary>
    private const float RelicRowGap = 10f;

    /// <summary>
    /// 容器在"基础栏位数"下的原始 anchoredPosition，重排时以它作基准
    /// </summary>
    private UnityEngine.Vector2 relicParentsBaseAnchoredPos;
    private bool relicParentsBaseCached;

    /// <summary>
    /// 生成遗物格子（一排一个，竖直排列，中轴线对准上方按钮），初始都是空格子<br/>
    /// 格子按上限生成，实际显示几个由 relicSlotCapacity 决定
    /// </summary>
    public void InitRelicSlots()
    {
        //清空旧格子
        foreach (var ui in RelicUIs)
        {
            if (ui != null) Destroy(ui.gameObject);
        }
        RelicUIs.Clear();

        relics = new Relic[MaxRelicSlotCount];
        relicSlotCapacity = DifficultyBaseRelicSlotCount;

        for (int i = 0; i < MaxRelicSlotCount; i++)
        {
            GameObject cellObj = Instantiate(RelicCellPrefab, RelicParents);

            RelicUIControl ui = cellObj.GetComponent<RelicUIControl>();
            ui.index = i;
            ui.SetRelic(null);  //空格子只显示方格
            RelicUIs.Add(ui);
        }

        LayoutRelicSlots();
    }

    /// <summary>
    /// 按当前容量重排格子：多出来的格子隐藏，第一行位置保持不变，多出的行往下排<br/>
    /// 首行与上方"使用除草剂"按钮的间距由场景里 RelicParents 的 anchoredPosition 决定
    /// （当前 -335）
    /// </summary>
    private void LayoutRelicSlots()
    {
        if (RelicParents == null) return;

        const float step = RelicCellHeight + RelicRowGap;

        if (!relicParentsBaseCached)
        {
            relicParentsBaseAnchoredPos = RelicParents.anchoredPosition;
            relicParentsBaseCached = true;
        }

        float baseTopOffset = (BaseRelicSlotCount - 1) / 2f * step;   //4格时的首行 y
        float curTopOffset = (relicSlotCapacity - 1) / 2f * step;

        //容器整体下移，保证首行仍在原位置
        RelicParents.anchoredPosition = new UnityEngine.Vector2(
            relicParentsBaseAnchoredPos.x,
            relicParentsBaseAnchoredPos.y - (curTopOffset - baseTopOffset));

        for (int i = 0; i < RelicUIs.Count; i++)
        {
            if (RelicUIs[i] == null) continue;

            bool visible = i < relicSlotCapacity;
            RelicUIs[i].gameObject.SetActive(visible);

            if (!visible) continue;

            var rt = (RectTransform)RelicUIs[i].transform;
            rt.anchoredPosition = new UnityEngine.Vector2(0f, curTopOffset - i * step);
        }
    }

    /// <summary>
    /// 设置遗物栏位数量（背包遗物用）<br/>
    /// 缩容时如果多出来的格子里还有遗物，拒绝缩容并返回 false
    /// </summary>
    public bool SetRelicSlotCapacity(int capacity)
    {
        capacity = Mathf.Clamp(capacity, BaseRelicSlotCount, MaxRelicSlotCount);

        if (capacity < relicSlotCapacity && relics != null)
        {
            for (int i = capacity; i < relics.Length; i++)
            {
                if (relics[i] != null) return false;
            }
        }

        relicSlotCapacity = capacity;
        LayoutRelicSlots();
        UpdateShopUI();
        return true;
    }

    /// <summary>
    /// 是否还有空遗物格子
    /// </summary>
    public bool HasEmptyRelicSlot()
    {
        if (relics == null) return false;

        for (int i = 0; i < relicSlotCapacity && i < relics.Length; i++)
        {
            if (relics[i] == null) return true;
        }

        return false;
    }

    /// <summary>
    /// 把遗物放进第一个空格子，成功返回true
    /// </summary>
    public bool AddRelic(Relic relic)
    {
        if (relic == null || relics == null) return false;

        //唯一遗物只能拥有一份
        if (relic.isUnique && IsRelicOwned(relic.type)) return false;

        for (int i = 0; i < relicSlotCapacity && i < relics.Length; i++)
        {
            if (relics[i] != null) continue;

            relics[i] = relic;
            RelicUIs[i].SetRelic(relic);
            relic.Activate();   //订阅事件，开始生效

            //图鉴：遗物被买下即解锁
            CodexManager.Instance.UnlockRelic(relic.type);

            //对局报告：「第x天 xx遗物被购买」
            GameStats.LogRelicBought(relic);

            UpdateShopUI();
            return true;
        }

        return false;
    }

    /// <summary>
    /// 点击遗物：只记录待回收目标并弹出确认面板，不立刻回收
    /// </summary>
    public void RequestSellRelic(Relic relic)
    {
        if (relic == null) return;

        //背包会把栏位缩回4格，多出来的格子里有遗物时先不允许回收
        if (!CanSellRelic(relic))
        {
            TipsText.text = "请先回收额外栏位中的遗物";
            return;
        }

        pendingSellRelic = relic;
        RelicSellConfirm?.Show(relic);
    }

    /// <summary>
    /// 能否回收该遗物：目前只有「背包」有约束——额外栏位里还有遗物时不能回收
    /// </summary>
    public bool CanSellRelic(Relic relic)
    {
        if (relic == null) return false;

        if (relic.type != RelicType.Backpack) return true;

        for (int i = BaseRelicSlotCount; i < relics.Length; i++)
        {
            if (relics[i] != null) return false;
        }

        return true;
    }

    /// <summary>
    /// 确认回收：真正执行
    /// </summary>
    public void ConfirmSellRelic()
    {
        Relic target = pendingSellRelic;
        pendingSellRelic = null;

        if (target != null) SellRelic(target);
    }

    /// <summary>
    /// 取消回收
    /// </summary>
    public void CancelSellRelic()
    {
        pendingSellRelic = null;
    }

    /// <summary>
    /// 卖掉遗物，只返还20%金币
    /// </summary>
    public void SellRelic(Relic target)
    {
        if (target == null || relics == null) return;

        int i = target.index;
        if (i < 0 || i >= relics.Length || relics[i] != target) return;

        //兜底：确认面板可能已经开着（如快捷键），这里再检查一次
        if (!CanSellRelic(target)) return;

        int refund = target.SellPrice;
        coin += refund;

        //对局报告：回收返还单独统计（**不计入遗物收益**）
        GameStats.AddRelicRefund(refund);
        GameStats.LogRelicSold(target);

        target.Deactivate();        //取消订阅，效果立即失效
        Tooltip?.HideIfOwner(target);
        relics[i] = null;
        target.UI?.SetRelic(null);
        target.UI = null;
        target.index = -1;

        //⚠ 不再在屏幕左侧提示「卖掉XX，返还Y¥」：
        //那条文字在左中位置，一旦出现就会一直卡在那里没人清，玩家反馈很丑很没用。
        //这里主动清空，避免上一次操作留下的旧提示继续挂着；返还结果看左上角金币数就行。
        TipsText.text = "";

        UpdateUIs();
        UpdateShopUI();
    }

    /// <summary>
    /// 当前已拥有的唯一遗物类型（商店不再刷出这些）
    /// </summary>
    private HashSet<RelicType> GetOwnedUniqueRelicTypes()
    {
        HashSet<RelicType> owned = new();
        if (relics == null) return owned;

        foreach (var r in relics)
        {
            if (r != null && r.isUnique) owned.Add(r.type);
        }

        return owned;
    }

    /// <summary>
    /// 是否已经拥有某类型的遗物
    /// </summary>
    public bool IsRelicOwned(RelicType type)
    {
        if (relics == null) return false;

        foreach (var r in relics)
        {
            if (r != null && r.type == type) return true;
        }

        return false;
    }

    /// <summary>
    /// 抽遗物时要排除的类型 = 已拥有的唯一遗物 + 同屏已经占用的类型
    /// </summary>
    private HashSet<RelicType> BuildRelicExcludeSet(HashSet<RelicType> occupied)
    {
        HashSet<RelicType> exclude = GetOwnedUniqueRelicTypes();

        if (occupied != null)
        {
            foreach (var t in occupied) exclude.Add(t);
        }

        return exclude;
    }

    /// <summary>
    /// 抽一个不与 <paramref name="occupied"/> 重复的遗物（唯一遗物也会被避开）<br/>
    /// 极端情况下（可选遗物被排干净了）可能抽不出来，这里重试几次后兜底返回最后一次结果，<b>绝不返回 null</b>
    /// </summary>
    private Relic RollRelicAvoidingDuplicates(HashSet<RelicType> occupied)
    {
        Relic relic = null;

        for (int i = 0; i < 10; i++)
        {
            relic = RelicFactory.Instance.GetRandomRelic(BuildRelicExcludeSet(occupied));
            if (relic == null) continue;

            if (!occupied.Contains(relic.type)) return relic;
        }

        return relic ?? RelicFactory.Instance.GetRelic(RelicType.SmallDroplet);
    }

    /// <summary>
    /// 清掉现有的全部遗物商品预制体
    /// </summary>
    private void ClearRelicProducts()
    {
        foreach (var ui in RelicProductUIs)
        {
            if (ui != null) Destroy(ui.gameObject);
        }

        RelicProductUIs.Clear();
    }

    /// <summary>
    /// 重新上架遗物（没买走的也换新的）<br/>
    /// 调用时机：<see cref="Init"/>（开局）、<see cref="OneDayEnd"/> 的补货节点（每 2 天，与植物同步）、回归测试收尾<br/>
    /// 共 <see cref="RelicProductSlotCount"/> 个，同屏保证不会出现相同的遗物
    /// </summary>
    public void RefreshRelicProductOnNewDay()
    {
        ClearRelicProducts();

        //这一批已经用掉的类型：保证同屏不重复
        HashSet<RelicType> usedThisBatch = new();

        for (int i = 0; i < RelicProductSlotCount; i++)
        {
            GameObject productObj = Instantiate(RelicProductPrefab, RelicProductParents);
            RectTransform rt = productObj.GetComponent<RectTransform>();
            //和植物商品一样横排，间距 200
            rt.anchoredPosition = new UnityEngine.Vector2(
                RelicProductFirstPos.x + RelicProductGapX * i,
                RelicProductFirstPos.y);

            RelicProductUIControl uiCtrl = productObj.GetComponent<RelicProductUIControl>();

            //唯一遗物已拥有则不再刷出；同屏也不能重复
            Relic relic = RollRelicAvoidingDuplicates(usedThisBatch);
            usedThisBatch.Add(relic.type);

            uiCtrl.SetRelic(relic);
            RelicProductUIs.Add(uiCtrl);
        }
    }

    /// <summary>
    /// 商店刷新时调用：<b>已经买走的保持"已售出"</b>（等第二天再补），<b>没买走的逐个换新</b><br/>
    /// 换新时会避开：已拥有的唯一遗物、已售出的商品、当前其他未售出商品 → 同屏永远不会重复
    /// </summary>
    public void RefreshRelicProductIfUnsold()
    {
        //1) 已售出的商品原样保留，它们的类型也不能再被别的槽位抽到
        HashSet<RelicType> occupied = new();

        for (int i = 0; i < RelicProductUIs.Count; i++)
        {
            RelicProductUIControl ui = RelicProductUIs[i];
            if (ui == null) continue;
            if (!ui.isSold) continue;
            if (ui.relic == null) continue;

            occupied.Add(ui.relic.type);
        }

        //2) 未售出的槽位的旧类型也一起避开，保证换新后看得出变化
        for (int i = 0; i < RelicProductUIs.Count; i++)
        {
            RelicProductUIControl ui = RelicProductUIs[i];
            if (ui == null || ui.isSold || ui.relic == null) continue;

            occupied.Add(ui.relic.type);
        }

        //3) 逐个换新：每换一个就把新类型也记入 occupied，避免两个槽位换成同一个
        for (int i = 0; i < RelicProductUIs.Count; i++)
        {
            RelicProductUIControl ui = RelicProductUIs[i];
            if (ui == null || ui.isSold) continue;

            Relic relic = RollRelicAvoidingDuplicates(occupied);
            occupied.Add(relic.type);

            ui.SetRelic(relic);
        }
    }

    #endregion

    /// <summary>
    /// 统计当前网格中空格子（plants[y][x] == null）的总数
    /// </summary>
    /// <returns>空格子数量</returns>
    public int GetEmptyCellCount()
    {
        int count = 0;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (plants[y][x] == null)
                {
                    count++;
                }
            }
        }
        return count;
    }

    /// <summary>
    /// 统计当前网格中的植物数量（空格子不算）
    /// </summary>
    /// <returns>植物数量</returns>
    public int GetPlantCount()
    {
        int count = 0;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (plants[y][x] != null)
                {
                    count++;
                }
            }
        }
        return count;
    }

    /// <summary>
    /// 失败/通关后点「返回主页面」：回到主界面<br/>
    /// （原来这里是「退出游戏」，改成回主界面，玩家可以直接换难度重开）
    /// </summary>
    public void ExitButtonOnClick()
    {
        BackToMainMenu();
    }

    /// <summary>
    /// 返回主界面场景<br/>
    /// 灾难池是静态的、跨场景复用，所以离开对局前必须还原，否则下一局抽不到灾难
    /// </summary>
    public void BackToMainMenu()
    {
        //还没写出的第 30 天通关报告，先补上再切场景
        FlushPendingVictoryReport();

        DisasterManager.Instance.ResetDisasters();

        Time.timeScale = 1f;

        UnityEngine.SceneManagement.SceneManager.LoadScene(GameSettings.MainMenuSceneName);
    }

#region 商店系统
    [Header("===商店专用===")]
    public GameObject ShopView;
    public GameObject PlantProductPrefab;
    public RectTransform PlantProductParents;

    public Button RefresButton;
    public Text RefreshButtonText;
    public int refreshPrice = 3;
    public int refreshTimes = 0;

    /// <summary>
    /// 商店左上角的补货提示文本（可留空，运行时会自动创建）
    /// </summary>
    public Text ShopRefreshTipText;

    /// <summary>
    /// 商店价格倍率：1=正常，灾难「涨价」生效时为 1.25<br/>
    /// 所有“商店售价”（植物/遗物/刷新/除草剂）都要经 GetShopPrice 换算，
    /// 直接读 plant.price / relic.price 会滲到回收价等其它系统
    /// </summary>
    public float shopPriceMultiplier = 1f;

    /// <summary>
    /// 把基础价格换算成当前实际售价（向上取整）<br/>
    /// 不限稀有度的版本（划线价、除草剂、刷新费用等）
    /// </summary>
    public int GetShopPrice(int basePrice)
    {
        if (basePrice <= 0) return basePrice;
        return Mathf.CeilToInt(basePrice * shopPriceMultiplier);
    }

    /// <summary>
    /// 把基础价格换算成当前实际售价（向上取整），额外乘上难度对该稀有度的价格加成
    /// </summary>
    public int GetShopPrice(int basePrice, Rarity rarity)
    {
        if (basePrice <= 0) return basePrice;
        return Mathf.CeilToInt(basePrice * shopPriceMultiplier * GameSettings.PriceMultiplierFor(rarity));
    }

    /// <summary>
    /// 免费刷新遗物给的免单：**每天**第一次刷新可用，用过一次就失效，第二天重新开始
    /// </summary>
    public bool freeRefreshAvailable;

    /// <summary>
    /// 当前点一次刷新按钮要花多少钱（免单可用时为0）
    /// </summary>
    public int CurrentRefreshPrice => (freeRefreshAvailable && IsRelicOwned(RelicType.FreeRefresh))
        ? 0
        : GetShopPrice(refreshPrice);

    /// <summary>
    /// 每天开始时调用：免费刷新重新可用
    /// </summary>
    public void ResetFreeRefresh()
    {
        freeRefreshAvailable = true;
    }

    public Button UseHerbicideButton;
    public Text BuyHerbicideText;
    public Button BuyHerbicideButton;
    public Text UseHerbicideText;
    public int herbicidePrice = 10;//除草剂价格
    public int herbicideCount = 0;//除草剂数量

    public List<PlantProductUIControl> PlantProductUIs = new();
    public Plant shopTemPlant;
    public bool isLooking = false;
    public bool isHerbicideTime = false;

    /// <summary>
    /// 灾难「缺货」生效时为 true：商店**最后一个**植物商品格（最右）一直显示「已售出」<br/>
    /// 注意：不会写进商品的 isSold，那个字段代表「真的被买走了」，混用会导致灾难结束后仍不能买。
    /// </summary>
    public bool shopLastSlotSoldOut = false;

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

    public Text TipsText;
    public GameObject NoEmptyTips;
    /// <summary>
    /// 刷新商店商品：生成4个互不重复随机植物商品预制体
    /// </summary>
    public void RefreshShopProducts()
    {
        //清空父物体下旧的商品
        foreach (Transform child in PlantProductParents)
        {
            Destroy(child.gameObject);
        }
        PlantProductUIs.Clear();

        //获取4种互不相同随机植物
        List<Plant> shopPlants = PlantFactory.Instance.GetRandomDifferentPlantList();

        //商品对应的坐标
        UnityEngine.Vector2[] productLocalPos =
        {new(-350, 150),
        new(-150, 150),
        new(50, 150),
        new(250, 150)};

        //实例化商品
        for (int i = 0; i < 4; i++)
        {
            GameObject productObj = Instantiate(PlantProductPrefab, PlantProductParents);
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

    public void ReFreshButtonOnClick()
    {
        int cost = CurrentRefreshPrice;

        if(coin < cost)
        {
            return;
        }

        coin -= cost;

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
        RefreshRelicProductIfUnsold();   //遗物没被买走，也跟着刷新
        UpdateUIs();
    }

    public void CloseShopButtonOnClick()
    {
        ShopView.SetActive(false);
    }

    public void ShopButtonOnClick()
    {
        UpdateAllProducts();
        UpdateShopUI();
        ShopView.SetActive(true);
    }

    public void UpdateAllProducts()
    {

        foreach (var item in PlantProductUIs)
        {
            item.UpdateInfos();
        }
    }

    public void BuyHerbicideButtonOnClick()
    {
        int cost = GetShopPrice(herbicidePrice);
        if(coin < cost) 
        {
            return; 
        }
        coin -= cost;
        herbicideCount++;
        herbicidePrice += 10;

        //对局报告：除草剂消费
        GameStats.AddHerbicideSpend(cost);

        UpdateShopUI();
        UpdateUIs();
    }

    public void UseHerbicideButtonOnClick()
    {
        if(herbicideCount <= 0)
        {
            return;
        }

        //注意：这里**不扣次数**，真正铲掉一株植物时才扣。
        //否则玩家进入选择模式后误点空地/切走，除草剂就白白浪费了
        isHerbicideTime = true;
        TipsText.text = "请选择除草剂使用对象";
        UpdateUIs();
    }

    /// <summary>
    /// 取消「选择除草剂使用对象」状态（不消耗除草剂）<br/>
    /// 用于玩家在选择模式下点了空地等情况，避免状态残留把按钮组一直藏起来
    /// </summary>
    public void CancelHerbicideSelection()
    {
        if (!isHerbicideTime) return;

        isHerbicideTime = false;
        TipsText.text = "";
        UpdateUIs();
    }

    /// <summary>
    /// 真正铲掉一株植物：扣掉1个除草剂<br/>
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

    #region ESC 取消未完成操作

    /// <summary>
    /// 「买了植物但还没放下」时对应的商品（可能因为商店刷新已经被销毁）<br/>
    /// 按 ESC 取消时用它把商品恢复成可购买
    /// </summary>
    private PlantProductUIControl pendingPlantProduct;

    /// <summary>
    /// 买植物时**实际付了多少钱**（含涨价倍率/灾难加价），取消时按这个数原样退回
    /// </summary>
    private int pendingPlantRefund;

    /// <summary>
    /// 记下「这笔购买还没完成」，等玩家放下植物或按 ESC 取消
    /// </summary>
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
    /// 按 ESC：撤销「买下植物待放置」或「使用除草剂待选择」的中间状态，并退回金币/除草剂<br/>
    /// 两个状态都不在时什么都不做
    /// </summary>
    public void CancelPendingAction()
    {
        if (isGameOver) return;

        //0) 正在 Ctrl 长按一键浇水：先停下（松开鼠标本来也会停，这里只是兜底）
        if (IsAutoWatering)
        {
            StopAutoWater();
            return;
        }

        //1) 遗物回收确认面板开着：先关面板（等价于点「取消」）
        if (RelicSellConfirm != null && RelicSellConfirm.gameObject.activeSelf)
        {
            RelicSellConfirm.CancelOnClick();
            return;
        }

        //1.5) 「结束今天」确认面板开着：先关面板（等价于点「取消」）
        if (EndDayConfirm != null && EndDayConfirm.gameObject.activeSelf)
        {
            EndDayConfirm.CancelOnClick();
            return;
        }

        //2) 除草剂选择模式：取消选择。
        //   UseHerbicideButtonOnClick 本来就不扣次数，所以这里只需要退出状态，个数天然还在。
        if (isHerbicideTime)
        {
            CancelHerbicideSelection();
            return;
        }

        //3) 买下植物待放置：退钱 + 商品恢复可购买
        if (isLooking)
        {
            CancelPlantPurchase();
            return;
        }
    }

    /// <summary>
    /// 取消「买了植物还没放下」：退回金币、商品恢复可购买、重新打开商店<br/>
    /// 退款金额用购买时**实际支付**的钱，不受之后涨价/灾难倍率变化影响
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

        coin += refund;

        //对局报告：这次没买成，把刚记的那笔植物消费撤销
        GameStats.CancelPlantSpend(refund);

        shopTemPlant = null;
        isLooking = false;
        TipsText.text = "";

        UpdateUIs();
        UpdateAllProducts();

        //回到商店，方便玩家直接换一个买
        ShopButtonOnClick();
    }

    #endregion

    #region 顶部「按 ESC 取消」提示

    /// <summary>
    /// 屏幕顶端正中的取消提示（运行时自动创建，不需要在场景里手动摆）
    /// </summary>
    private Text cancelTip;

    /// <summary>取消提示的颜色（暖黄，和常规提示区分开）</summary>
    private static readonly UnityEngine.Color CancelTipColor = new UnityEngine.Color(1f, 0.88f, 0.45f, 1f);

    /// <summary>
    /// 取出（必要时创建）屏幕顶端的取消提示文本
    /// </summary>
    private Text EnsureCancelTip()
    {
        if (cancelTip != null) return cancelTip;
        if (TipsText == null) return null;

        Canvas canvas = TipsText.GetComponentInParent<Canvas>();
        if (canvas == null) return null;

        GameObject go = new GameObject("CancelTip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(canvas.transform, false);

        //顶部正中：锚点顶部居中、轴心顶部居中。
        //注意竖直空间只有画布顶到植物网格顶那一小条（16:9 下约 27px），
        //所以高度给 28、字号 23，刚好落在网格上方不压住格子。
        rt.anchorMin = new UnityEngine.Vector2(0.5f, 1f);
        rt.anchorMax = new UnityEngine.Vector2(0.5f, 1f);
        rt.pivot = new UnityEngine.Vector2(0.5f, 1f);
        rt.anchoredPosition = new UnityEngine.Vector2(0f, -1f);
        rt.sizeDelta = new UnityEngine.Vector2(760f, 28f);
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

    /// <summary>
    /// 按当前状态刷新顶部取消提示（由 <see cref="UpdateUIs"/> 统一调用）
    /// </summary>
    private void RefreshCancelTip()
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

    #endregion

    public void UpdateShopUI()
    {
        int curRefreshPrice = CurrentRefreshPrice;
        int curHerbicidePrice = GetShopPrice(herbicidePrice);

        RefreshButtonText.text = $"刷新({curRefreshPrice}¥)";
        RefresButton.interactable = coin >= curRefreshPrice;
        BuyHerbicideText.text = $"购买除草剂({curHerbicidePrice}¥)";
        BuyHerbicideButton.interactable = coin >= curHerbicidePrice;

        NoEmptyTips.SetActive(GetEmptyCellCount() <= 0);

        //柜台左上角的「商店已刷新 / 明天刷新 / 两天后刷新」
        UpdateShopRefreshTip();

        //价格倍率/免费刷新可能随灾难或遗物变化，植物商品也要跟着刷
        UpdateAllProducts();

        //打开商店/金币变化后，遗物商品也要刷新能否购买
        UpdateRelicProducts();
    }

    /// <summary>
    /// 商店左上角的补货提示（运行时自动创建，不需要在场景里手动摆）<br/>
    /// 场景里给 ShopRefreshTipText 赋值也可以手动指定，优先用场景里的
    /// </summary>
    private Text shopRefreshTip;

    /// <summary>商店补货周期：每 2 天补一次货（第 2、4、6…天结束时补）</summary>
    private const int ShopRestockIntervalDays = 2;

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

        if (dayCount <= 1)
        {
            tip.text = "商店两天后刷新";
            tip.color = RestockFarColor;
        }
        else if (dayCount % ShopRestockIntervalDays == 0)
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

    /// <summary>「两天后刷新」的淡色</summary>
    private static readonly UnityEngine.Color RestockFarColor = new UnityEngine.Color(0.70f, 0.70f, 0.70f, 1f);
    /// <summary>「明天刷新」的亮黄色</summary>
    private static readonly UnityEngine.Color RestockSoonColor = new UnityEngine.Color(1f, 0.93f, 0.55f, 1f);
    /// <summary>「已刷新」的绿色</summary>
    private static readonly UnityEngine.Color RestockDoneColor = new UnityEngine.Color(0.55f, 0.92f, 0.55f, 1f);

    /// <summary>
    /// 取出（必要时创建）商店左上角的提示文本
    /// </summary>
    private Text EnsureShopRefreshTip()
    {
        //场景里手动指定的优先
        if (ShopRefreshTipText != null)
        {
            shopRefreshTip = ShopRefreshTipText;
            return shopRefreshTip;
        }

        if (shopRefreshTip != null) return shopRefreshTip;
        if (ShopView == null) return null;

        //放在商店左上角：锚点左上、轴心左上，往里缩 12/8
        GameObject go = new GameObject("ShopRefreshTip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(ShopView.transform, false);

        rt.anchorMin = new UnityEngine.Vector2(0f, 1f);
        rt.anchorMax = new UnityEngine.Vector2(0f, 1f);
        rt.pivot = new UnityEngine.Vector2(0f, 1f);
        rt.anchoredPosition = new UnityEngine.Vector2(12f, -8f);
        rt.sizeDelta = new UnityEngine.Vector2(420f, 40f);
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

    /// <summary>
    /// 找一个可用字体：优先沿用场景里已有的 Tips 文本，其次内置 Arial
    /// </summary>
    private Font ResolveShopTipFont()
    {
        if (TipsText != null && TipsText.font != null) return TipsText.font;

        Font builtin = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (builtin != null) return builtin;

        Text anyText = FindObjectOfType<Text>();
        return anyText != null ? anyText.font : null;
    }

    /// <summary>
    /// 刷新所有遗物商品的可购买状态
    /// </summary>
    private void UpdateRelicProducts()
    {
        foreach (var relicProduct in RelicProductUIs)
        {
            if (relicProduct != null) relicProduct.UpdateInfos();
        }
    }

    [Header("=== 灾难系统 ===")]

    /// <summary>
    /// 当前正在生效的灾难（可以同时存在多个）<br/>
    /// 「同时发生」的接口就是这里：新增灾难直接 Add 进这个列表、激活即可，<br/>
    /// 各灾难自己负责在结束时调 MainPlaying.RemoveDisaster(this) 把自己摘掉。
    /// </summary>
    public List<DisasterBase> currentDisasters = new();

    public Text DisasterTipText;

    /// <summary>
    /// 为了兼容只关心「有没有灾难 / 显示哪一个」的旧代码：返回第一个正在生效的灾难（没有则 null）<br/>
    /// **只读**：增删请用 currentDisasters / RemoveDisaster，不要依赖它赋值
    /// </summary>
    public DisasterBase currentDisaster => currentDisasters.Count > 0 ? currentDisasters[0] : null;

    /// <summary>第一次灾难发生的天数（头 6 天没有灾难）</summary>
    private const int FirstDisasterDay = 7;

    /// <summary>灾难间隔天数：每 6 天来一次</summary>
    private const int DisasterIntervalDays = 6;

    /// <summary>
    /// 额外指定「必定来灾难」的日子（不在常规节奏上的）<br/>
    /// 注意这里的数字是 dayCount，即「玩家正在玩的那一天」的编号
    /// </summary>
    private static readonly int[] ExtraDisasterDays = { 28 };

    /// <summary>
    /// 额外指定「同时来 2 个灾难」的日子（其余灾难日只来 1 个）
    /// </summary>
    private static readonly int[] DoubleDisasterDays = { 19, 25, 28 };

    /// <summary>
    /// <b>无尽模式</b>下每个灾难日同时来几个灾难（无尽模式里每个灾难日都是双灾难）<br/>
    /// 普通模式请看 <see cref="DoubleDisasterDays"/>
    /// </summary>
    public const int EndlessDisastersPerDisasterDay = 2;

    /// <summary>
    /// 判断某一天是否要刷灾难<br/>
    /// 常规节奏：第 7/13/19/25/31... 天（每 6 天一次，头 6 天不来）<br/>
    /// 额外节奏：见 ExtraDisasterDays（当前是第 28 天）
    /// </summary>
    private static bool IsDisasterDay(int day)
    {
        //头 6 天没有灾难
        if (day < FirstDisasterDay)
            return false;

        //每 6 天一次的常规节奏
        if ((day - FirstDisasterDay) % DisasterIntervalDays == 0)
            return true;

        //宝宝模式：取消第 28 天那次额外灾难
        if (GameSettings.CurrentSettings.cancelLateExtraDisaster)
            return false;

        //额外指定的日子
        return System.Array.IndexOf(ExtraDisasterDays, day) >= 0;
    }

    /// <summary>
    /// 某一天该同时存在几个灾难<br/>
    /// <list type="number">
    /// <item><b>无尽模式</b>：每个灾难日都来 <see cref="EndlessDisastersPerDisasterDay"/> 个</item>
    /// <item>宝宝 / 简单模式：永远只有 1 个（<see cref="DifficultySettings.singleDisasterOnly"/>）</item>
    /// <item>其余难度：<see cref="DoubleDisasterDays"/> 里的日子 2 个，其他灾难日 1 个</item>
    /// </list>
    /// </summary>
    public static int GetDisasterCountOfDay(int day)
    {
        //无尽模式：每个灾难日都是双灾难
        if (Instance != null && Instance.endlessMode) return EndlessDisastersPerDisasterDay;

        //宝宝 / 简单模式：每个灾难日只来 1 个
        if (GameSettings.CurrentSettings.singleDisasterOnly) return 1;

        //其余难度：仅第 19/25/28 天是双灾难
        return System.Array.IndexOf(DoubleDisasterDays, day) >= 0 ? 2 : 1;
    }

    /// <summary>
    /// 灾难生成规则：
    /// 1. 头 6 天（day &lt; 7）不刷灾难
    /// 2. 每 6 天触发一次（第 7/13/19/25/31... 天），另外第 28 天额外有一次
    /// 3. 普通难度下第 19/25/28 天同时发生 2 个灾难；宝宝/简单永远 1 个；无尽模式每天都是 2 个
    /// 4. 已经生效的灾难不重复生成：本局抽过的灾难会从灾难池里移除；
    ///    池子抽空后自动重新装满（每个灾难又能再出现一次）
    /// </summary>
    private void TrySpawnDisaster()
    {
        if (!IsDisasterDay(dayCount))
            return;

        //目标数量 - 仍在正常倒计时的数量 = 这轮还要补几个
        //
        //⚠ 为什么用「RemainDays > 0」而不是「列表长度」：
        //   多日灾难的倒计时是在**新一天开始时**（AfterOneDayStart）递减的，而本方法在新一天
        //   开始**之前**（OneDayEnd 末尾）执行。所以「昨天就已经剩 0 天、只等今天开局收尾」的
        //   灾难此刻还挂在列表里，但它今天开局就会自己结束。若把它算进名额，灾难日就会被
        //   白白占掉、刷不出来（第 31 天实测踩到过）。
        //   即时灾难（瘟疫/季风）在同一个 OneDayEnd 里已经结束并摘掉了，不会走到这里。
        int activeCount = 0;
        for (int i = 0; i < currentDisasters.Count; i++)
        {
            if (currentDisasters[i] != null && currentDisasters[i].RemainDays > 0)
                activeCount++;
        }

        int want = GetDisasterCountOfDay(dayCount);
        int lacking = want - activeCount;

        for (int i = 0; i < lacking; i++)
        {
            //把正在生效的灾难名传进去，尽量不让两个同名灾难同时挂着
            List<string> activeNames = new();
            for (int j = 0; j < currentDisasters.Count; j++)
            {
                if (currentDisasters[j] != null) activeNames.Add(currentDisasters[j].DisasterName);
            }

            //GetRandomDisaster 会把抽到的从池子里移除；池子用完了会自动重装
            DisasterBase dis = DisasterManager.Instance.GetRandomDisaster(activeNames);

            //池子抽完了（灾难总数不够）
            if (dis == null) break;

            //图鉴：灾难发生即解锁
            CodexManager.Instance.UnlockDisaster(dis.DisasterName);

            //对局报告：「第x天 xx灾难发生了」
            GameStats.LogDisaster(dis.DisasterName);

            //先入列表再激活：Activate 里会调 UpdateUIs，那时就应该能看到自己
            currentDisasters.Add(dis);
            dis.Activate();
        }
    }

    /// <summary>
    /// 把某个灾难从「正在生效」列表里摘掉<br/>
    /// 灾难自己结束时（DisasterBase.End）必须调这个，否则会被当成一直在生效
    /// </summary>
    public void RemoveDisaster(DisasterBase disaster)
    {
        if (disaster == null) return;

        currentDisasters.Remove(disaster);

        //移除后剩下的灾难可能对同一块 UI 有影响，统一刷新一次
        RefreshDisasterTip();
    }

    /// <summary>
    /// 只刷新灾难提示文本（不触碰商店/格子），供灾难中途结束/开始时调用<br/>
    /// 支持同时显示多个灾难：文本换行拼接，字号自动缩小到能装下为止
    /// </summary>
    public void RefreshDisasterTip()
    {
        if (DisasterTipText == null) return;

        int count = currentDisasters.Count;

        if (count == 0)
        {
            DisasterTipText.text = "当前没有灾难发生";
            DisasterTipText.fontSize = DefaultDisasterTipFontSize;
            return;
        }

        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < count; i++)
        {
            if (i > 0) sb.Append("\n\n");
            sb.Append($"{currentDisasters[i].DisasterName}：{currentDisasters[i].Description}");
        }
        DisasterTipText.text = sb.ToString();

        FitDisasterTipFont();
    }

    /// <summary>
    /// 按当前文本量自动缩小字号，保证不被截断<br/>
    /// （1 个灾难用原字号；2 个约 24；继续叠加会继续缩，最少 MinDisasterTipFontSize）
    /// </summary>
    private void FitDisasterTipFont()
    {
        RectTransform rt = DisasterTipText.transform as RectTransform;
        float avail = rt != null ? rt.rect.height : 0f;

        DisasterTipText.fontSize = DefaultDisasterTipFontSize;

        //装得下就不用缩
        if (avail <= 0f || DisasterTipText.preferredHeight <= avail) return;

        for (int size = DefaultDisasterTipFontSize - 2; size >= MinDisasterTipFontSize; size -= 2)
        {
            DisasterTipText.fontSize = size;
            if (DisasterTipText.preferredHeight <= avail) return;
        }
    }

    /// <summary>单个灾难时的提示字号（与场景里的默认值保持一致）</summary>
    private const int DefaultDisasterTipFontSize = 30;

    /// <summary>多灾难时允许缩到的最小字号</summary>
    private const int MinDisasterTipFontSize = 12;

    /// <summary>
    /// 灾难提示框在运行时可能被改过字号，重开/初始化时还原
    /// </summary>
    private void ResetDisasterTipFont()
    {
        if (DisasterTipText == null) return;
        DisasterTipText.fontSize = DefaultDisasterTipFontSize;
    }
}
#endregion