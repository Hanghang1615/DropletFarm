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

    /// <summary>
    /// 商店系统（商品上架 / 价格 / 除草剂 / 「买下待放置」状态 / 商店与 ESC 提示）<br/>
    /// 逻辑实现全部在 <see cref="Mains.ShopSystem"/>，这里只保留场景序列化字段与按钮转调
    /// </summary>
    public ShopSystem Shop { get; private set; }

    /// <summary>
    /// 灾难系统（生成节奏 / 生效列表 / 提示文本）<br/>
    /// 逻辑实现全部在 <see cref="Disasters.DisasterSystem"/>，这里只保留场景序列化字段与对外转调
    /// </summary>
    public DisasterSystem Disasters { get; private set; }

    public GameObject PlantPrefab;
    public GameObject FieldPrefab;
    public RectTransform PrefabParents;
    public RectTransform DescriptionParents;
    public RectTransform NumberTextParents;

    /// <summary>
    /// 全局唯一的植物悬浮提示框（TooltipCanvas/DescriptionParents/Tooltip）
    /// </summary>
    public PlantTooltip Tooltip;

    /// <summary>
    /// 植物身上 Buff 的悬浮面板（和 Tooltip 同级，运行时创建，摆 Tooltip 外侧）<br/>
    /// 只在植物真的有 Buff 时才出现
    /// </summary>
    public BuffPanel BuffTip { get; private set; }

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
    /// 数组按上限分配，实际可用数量看 <see cref="relicSlotCapacity"/>
    /// </summary>
    public Relic[] relics => Relics.relics;

    /// <summary>
    /// 遗物栏系统（格子生成 / 放入 / 回收 / 商店里的遗物商品）<br/>
    /// 逻辑实现全部在 <see cref="Mains.RelicShelf"/>，这里只保留场景序列化字段与对外转调
    /// </summary>
    public RelicShelf Relics { get; private set; }

    /// <summary>
    /// 商店一次性升级（额外遗物商品 / 额外遗物栏位），运行时创建按钮<br/>
    /// 逻辑实现全部在 <see cref="Mains.ShopUpgrades"/>
    /// </summary>
    public ShopUpgrades Upgrades { get; private set; }

    /// <summary>
    /// 当前可用的遗物栏位数（基础 4，宝宝模式 5，背包遗物生效时再 +2）<br/>
    /// ⚠ 这个字段序列化在场景里，所以必须留在本组件上（不能搬进 RelicShelf）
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
    /// UI 是否需要重刷（<see cref="UpdateUIs"/> 只置这个标记，真正重刷在 <see cref="LateUpdate"/>）
    /// </summary>
    private bool uiDirty;

    /// <summary>
    /// 每帧收尾：补飘字 + 把这一帧攒下来的 UI 刷新**合并成一次**执行<br/>
    /// <br/>
    /// ⚠ <b>为什么必须合并</b>：<see cref="UpdateUIs"/> 是全量重刷（顶部文本 + 商店 4 格 +
    /// 灾难提示（含 <c>FitDisasterTipFont</c> 的文本测量，会触发 Text 网格重建）+ 16 个格子），
    /// 而 <see cref="PlantAt"/> / <see cref="RemovePlant"/> / <see cref="ChangePlant"/> /
    /// <see cref="WaterOnce"/> 引发的每次成熟与死亡都会调它一次。<br/>
    /// 「野草 + 腐殖土 + 爆炸种子」这类连锁一天能推动近万次生长（实测对局报告：8794 次），
    /// 逐次全量重刷直接把帧率打下来。合并后每帧最多刷 1 次，玩法逻辑与表现都不变。<br/>
    /// <br/>
    /// 没东西可飘 / 没东西要刷时，这里只是几个 0 判断，开销可以忽略。
    /// </summary>
    private void LateUpdate()
    {
        FlushAllNumberTexts();

        if (!uiDirty) return;

        uiDirty = false;
        RefreshUIAll();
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

        //商店系统：纯逻辑类，通过 this 读场景引用（不能自己持有 Inspector 字段）
        Shop = new ShopSystem(this);

        //遗物栏系统：同上
        Relics = new RelicShelf(this);

        //商店一次性升级：同上（按钮运行时创建，不占场景引用）
        Upgrades = new ShopUpgrades(this);
        //灾难系统：同上
        Disasters = new DisasterSystem(this);

        //长按一键浇水：同上
        AutoWater = new AutoWaterController(this);
    }
#region Start
    private void Start()
    {
        //Buff 面板与 Tooltip 同级，运行时创建（场景里不用挂任何东西）
        EnsureBuffTip();

        Init();
    }
#endregion

    /// <summary>
    /// 确保 Buff 面板已创建：挂在 Tooltip 的同一个父容器下，所以和 Tooltip 同级
    /// </summary>
    private void EnsureBuffTip()
    {
        if (BuffTip != null) return;
        if (Tooltip == null) return;

        RectTransform parent = Tooltip.transform.parent as RectTransform;
        if (parent == null) return;

        BuffTip = BuffPanel.Create(parent);
    }

    private Dictionary<(int, int), PlantType> onlyTestInitPlants = new();

    public void Init()
    {
        coin = 100000;
        dayCount = 1;
        coefficient = RentIntervalDays;
        waterCount = WaterPerDay;

        //开新局：按存档 / 默认规则定下本局流派（商店只刷这几个流派的植物和遗物）
        RunTribeSelection.BeginRun();

        Shop.ResetForNewGame();

        //商店一次性升级：开新局清空购买状态
        Upgrades.ResetForNewGame();
        rentMultiplier = 1f;
        isGameOver = false;
        endlessMode = false;
        pendingVictoryReport = false;

        //开新局：上一局残留的一键浇水状态必须清掉
        StopAutoWater();

        //开新局：清空上一局的对局报告统计数据
        GameStats.Reset();

        //清掉上一个对局可能残留的「待退款购买」记录
        Shop.ClearPendingPurchase();
        TipsText.text = "";

        plants = new();

        const float cellSize = 140f;
        float step = cellSize + spacing;
        float half = (size - 1) / 2f;

        cellGameObjects = new GameObject[size, size];

        currentDisasters.Clear();
        Shop.shopLastSlotSoldOut = false;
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
        Shop.CloseShopButtonOnClick();//关闭商店
        Shop.RefreshShopProducts();//刷新商店
        Shop.ResetFreeRefresh();//新开局也算新的一天，免费刷新可用
        InitRelicSlots();//生成遗物格子
        RefreshRelicProductOnNewDay();//遗物商店上架遗物商品

        //刷新按钮上提到遗物商品下方，并在其下排好两个一次性升级按钮
        Upgrades.LayoutButtons();
    }

    public void OneDayStart()
    {
        BeforeOneDayStartEventArgs beforeEvent = BeforeOneDayStartEventArgs.Shared;
        eventAggregator.Publish(ref beforeEvent);

        //冰淇淋：没用完的水保留到第二天（否则每天直接重置为 10）
        int waterPerDay = WaterPerDay;
        waterCount = IsRelicOwned(RelicType.IceCream) ? waterCount + waterPerDay : waterPerDay;

        //每天重置每个植物的成熟次数
        List<Plant> dayStartPlants = new(size * size);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Plant p = plants[y][x];
                if (p == null) continue;

                p.MatureCount = 0;

                //顺手清掉来源植物已经死掉的 Buff（防订阅泄漏）
                //⚠ 撤掉光环类 Buff 会让成长值回升，可能当场成熟甚至死亡，所以下面用 ?.
                p.buffs?.RemoveDeadSources();

                dayStartPlants.Add(p);
            }
        }

        //「滋养」这类：每天开始时的 Buff 效果（会成长，可能连锁成熟 / 死亡，甚至改变场地）
        foreach (Plant p in dayStartPlants)
        {
            if (p == null || p.UI == null) continue;

            p.buffs?.NotifyDayStart();
        }

        //统一刷格子（上面可能已经改变场地）
        //⚠ 用 ?. 而不是直接调：NotifyDayStart 可能已经把这株植物弄没了
        foreach (Plant p in dayStartPlants)
        {
            p?.UI?.UpdateInfos();
        }

        //滋养兑现可能产生大量飘字，这里一次性合并生成
        FlushAllNumberTexts();

        AfterOneDayStartEventArgs afterEvent = AfterOneDayStartEventArgs.Shared;
        eventAggregator.Publish(ref afterEvent);

        //新的一天：免费刷新（遗物）重新可用，每天都给一次
        Shop.ResetFreeRefresh();
    }

    public void OneDayEnd()
    {
        BeforeOneDayEndEventArgs beforeEvent = BeforeOneDayEndEventArgs.Shared;
        eventAggregator.Publish(ref beforeEvent);

        if (dayCount % 2 == 0)
        {
            Shop.refreshTimes = 0;
            Shop.refreshPrice = 2 + dayCount/2;
            Shop.RefreshShopProducts();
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

            //真正通关（打完第 30 天）→ 内容解锁进度 +1，下一个流派解锁
            //⚠ 只挂在这里，不能挂在 victory 上：无尽模式里失败也会置 victory = true
            PlayerProgress.ReportVictory();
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
        Disasters.TickDisplayRemainDays();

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
    private readonly Queue<(Plant plant, WaterSource water, object source)> _waterQueue = new();

    /// <summary>
    /// 只入队，不立刻浇水，所有要浇水的逻辑统一调用这个
    /// </summary>
    /// <param name="plant">要浇的植物</param>
    /// <param name="water">水来源（玩家 / 蘑菇 / 滋养）；不传 = 纯系统来源</param>
    /// <param name="source">
    /// 造成这次浇水（生长）的植物 / 遗物，<b>只用于对局报告的「生长排行」归属</b>。<br/>
    /// 玩家浇水、灾难逼迫生长等都传 null
    /// </param>
    public void EnqueueWaterPlant(Plant plant, WaterSource water = default, object source = null)
    {
        if (plant == null) return;
        _waterQueue.Enqueue((plant, water, source));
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

            target.WaterOnce(PlantItem.water, PlantItem.source);
        }

        //一整批浇水结算完，把各格累加的飘字合并生成（见 PlantUICotroller.FlushNumbers）
        FlushAllNumberTexts();
    }

    /// <summary>
    /// 把场上所有格子累加的飘字真正生成出来<br/>
    /// <b>只在「一批浇水全部结算完」时调用</b>（浇水队列消费完 / 日结前后），
    /// 不要在每次浇水里调 —— 那样就退回成「每次 Instantiate 一个物体」了
    /// </summary>
    public void FlushAllNumberTexts()
    {
        //植物格子
        if (plants != null)
        {
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Plant p = plants[y][x];
                    if (p == null || p.UI == null) continue;

                    p.UI.FlushNumbers();
                }
            }
        }

        //遗物格子（成长基金 / 花蜜罐 这类会被大量生长反复触发）
        if (relics != null)
        {
            for (int i = 0; i < relics.Length; i++)
            {
                relics[i]?.UI?.FlushNumbers();
            }
        }
    }

    //给某植物增加水
    public void PlayerWaterPlant(Plant target)
    {
        _waterQueue.Clear(); //清空残留旧任务
        EnqueueWaterPlant(target, WaterSource.Player);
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

    #region 长按 · 一键浇水（逻辑在 AutoWaterController，这里只保留对外转调）

    /// <summary>
    /// 一键浇水系统（0.5 秒判定期 / 0.1 秒节流 / 松手后跳过 onClick）<br/>
    /// 逻辑实现全部在 <see cref="AutoWaterController"/>
    /// </summary>
    public AutoWaterController AutoWater { get; private set; }

    /// <summary>是否正处于长按状态（包括刚开始的 0.5 秒判定期）</summary>
    public bool IsAutoWatering => AutoWater.IsAutoWatering;

    /// <summary>是否已经真正进入一键浇水（过了 0.5 秒判定期）</summary>
    public bool IsAutoWaterStarted => AutoWater.IsAutoWaterStarted;

    /// <summary>能否对这株植物开始一键浇水（有其他未完成操作时返回 false）</summary>
    public bool CanStartAutoWater(Plant target) => AutoWater.CanStartAutoWater(target);

    /// <summary>按下时调用：只进入长按判定期，不会立刻浇水</summary>
    public void StartAutoWater(Plant target) => AutoWater.StartAutoWater(target);

    /// <summary>停止一键浇水（松手 / 植物死亡 / 水用完 / 到达上限）</summary>
    public void StopAutoWater() => AutoWater.StopAutoWater();

    /// <summary>长按已经浇过水了，松手时那次 onClick 要跳过（读取后自动清除）</summary>
    public bool ConsumeAutoWaterClick() => AutoWater.ConsumeAutoWaterClick();

    /// <summary>一键浇水的节流逻辑（不含输入判断，方便测试按固定 deltaTime 驱动）</summary>
    public void DriveAutoWater(float deltaTime) => AutoWater.DriveAutoWater(deltaTime);

    /// <summary>每帧驱动：先判鼠标是否还按着，再交给 DriveAutoWater</summary>
    private void TickAutoWater() => AutoWater.TickAutoWater();

    #endregion


    /// <summary>
    /// 请求刷新 UI：<b>只置脏标记</b>，真正的重刷在 <see cref="LateUpdate"/> 里每帧合并执行一次<br/>
    /// <br/>
    /// ⚠ 调用方**不要**指望它同步生效（本方法原本就是纯表现刷新，没有任何逻辑依赖它的返回值）。
    /// 如果确实需要立刻拿到最新显示（极少见），直接调 <see cref="RefreshUIAll"/>。
    /// </summary>
    public void UpdateUIs()
    {
        uiDirty = true;
    }

    /// <summary>
    /// 全量重刷 UI（由 <see cref="LateUpdate"/> 每帧最多调一次）
    /// </summary>
    private void RefreshUIAll()
    {
        DayInfo.text = endlessMode ? $"第{dayCount}天（无尽）" : $"第{dayCount}天";
        CoinInfo.text = $"金币:{coin}¥";
        WaterInfo.text = $"水:{waterCount}";
        buttons.SetActive(!Shop.isLooking && !Shop.isHerbicideTime);
        UseHerbicideText.text = $"使用除草剂({Shop.herbicideCount})";
        UseHerbicideButton.interactable = Shop.herbicideCount > 0;

        //顶部「按 ESC 取消」提示（买下植物待放置 / 使用除草剂待选择时才显示）
        Shop.RefreshCancelTip();

        //商店价格可能随金币/格子/灾难倍率/免费刷新变化，统一走 UpdateShopUI
        Shop.UpdateShopUI();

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

        //Buff 面板和 Tooltip 是一对，一起收起
        BuffTip?.Hide();
    }

    /// <summary>
    /// 在植物格子旁边显示描述（Tooltip + Buff 面板）<br/>
    /// <b>所有植物悬停提示都应该走这里</b>，不要单独调 Tooltip.Show，否则 Buff 面板不会跟着出来
    /// </summary>
    public void ShowPlantDescription(Plant plant, RectTransform target)
    {
        Tooltip?.Show(plant, target);
        BuffTip?.Show(plant, target);
    }

    /// <summary>
    /// 收起某个目标占着的描述（Tooltip + Buff 面板一起）<br/>
    /// 只有「当前正在展示 requester」时才隐藏，不会误关别的格子
    /// </summary>
    public void HidePlantDescription(object requester)
    {
        Tooltip?.HideIfOwner(requester);
        BuffTip?.HideIfOwner(requester);
    }

    /// <summary>
    /// 悬停期间植物的数值/Buff 变了：重刷 Tooltip 描述与 Buff 面板<br/>
    /// （植物成熟、浇水、Buff 到期都会走到这里）
    /// </summary>
    public void RefreshPlantDescription(Plant plant)
    {
        Tooltip?.RefreshPlantDescription(plant);
        BuffTip?.RefreshPlant(plant);
    }

    #region 遗物系统（逻辑在 RelicShelf，这里只保留场景引用与对外转调）

    // ===== 以下字段是场景 Inspector 绑定，必须留在本组件上 =====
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

// ===== 对外转调：保持原有 API 不变 =====

    /// <summary>生成遗物格子（按上限生成，实际显示几个由 <see cref="relicSlotCapacity"/> 决定）</summary>
    public void InitRelicSlots() => Relics.InitRelicSlots();

    /// <summary>设置遗物栏位数量（背包遗物用），缩容时多出来的格子里还有遗物就拒绝</summary>
    public bool SetRelicSlotCapacity(int capacity) => Relics.SetRelicSlotCapacity(capacity);

    /// <summary>是否还有空遗物格子</summary>
    public bool HasEmptyRelicSlot() => Relics.HasEmptyRelicSlot();

    /// <summary>把遗物放进第一个空格子，成功返回 true</summary>
    public bool AddRelic(Relic relic) => Relics.AddRelic(relic);

    /// <summary>
    /// 拖拽换位：把 from 格子的遗物挪到 to 格子（目标有遗物则整体往后顺延）<br/>
    /// 顺带把空格子压到末尾，方便玩家把好遗物挤到前面、之后卖掉背包
    /// </summary>
    public bool MoveRelic(int from, int to) => Relics.MoveRelic(from, to);

    /// <summary>点击遗物：记录待回收目标并弹出确认面板</summary>
    public void RequestSellRelic(Relic relic) => Relics.RequestSellRelic(relic);

    /// <summary>能否回收该遗物（背包额外栏位里还有遗物时不能回收）</summary>
    public bool CanSellRelic(Relic relic) => Relics.CanSellRelic(relic);

    /// <summary>确认回收</summary>
    public void ConfirmSellRelic() => Relics.ConfirmSellRelic();

    /// <summary>取消回收</summary>
    public void CancelSellRelic() => Relics.CancelSellRelic();

    /// <summary>卖掉遗物（只返还 SellPrice）</summary>
    public void SellRelic(Relic target) => Relics.SellRelic(target);

    /// <summary>是否已经拥有某类型的遗物</summary>
    public bool IsRelicOwned(RelicType type) => Relics.IsRelicOwned(type);

    /// <summary>重新上架遗物（没买走的也换新的）</summary>
    public void RefreshRelicProductOnNewDay() => Relics.RefreshRelicProductOnNewDay();

    /// <summary>商店刷新时：已买走的保持已售出，没买走的逐个换新</summary>
    public void RefreshRelicProductIfUnsold() => Relics.RefreshRelicProductIfUnsold();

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

    #region 商店系统（逻辑在 ShopSystem，这里只保留场景引用与按钮转调）

    // ===== 以下 12 个字段是场景 Inspector 绑定，必须留在本组件上 =====
    [Header("===商店专用===")]
    public GameObject ShopView;
    public GameObject PlantProductPrefab;
    public RectTransform PlantProductParents;

    public Button RefresButton;
    public Text RefreshButtonText;

    // ===== 商店一次性升级的两个按钮（已摆进 SampleScene，可直接在 Inspector 里调位置/尺寸）=====
    /// <summary>「额外遗物商品」按钮（场景引用，留空则运行时兜底创建）</summary>
    public Button ShopUpgradeProductButton;
    public Text ShopUpgradeProductText;

    /// <summary>「额外遗物栏位」按钮（场景引用，留空则运行时兜底创建）</summary>
    public Button ShopUpgradeSlotButton;
    public Text ShopUpgradeSlotText;

    /// <summary>
    /// 商店左上角的补货提示文本（可留空，运行时会自动创建）
    /// </summary>
    public Text ShopRefreshTipText;

    public Button UseHerbicideButton;
    public Text BuyHerbicideText;
    public Button BuyHerbicideButton;
    public Text UseHerbicideText;

    /// <summary>屏幕左侧的通用提示（商店购买 / 遗物回收 / 铲除结果共用）</summary>
    public Text TipsText;
    public GameObject NoEmptyTips;

    // ===== 下面 5 个方法的名称被场景按钮的 onClick 持久监听引用，绝对不能改名或删除 =====
    // 它们只是转调，真正的实现都在 ShopSystem

    public void ReFreshButtonOnClick() => Shop.ReFreshButtonOnClick();
    public void ShopButtonOnClick() => Shop.ShopButtonOnClick();
    public void CloseShopButtonOnClick() => Shop.CloseShopButtonOnClick();
    public void BuyHerbicideButtonOnClick() => Shop.BuyHerbicideButtonOnClick();
    public void UseHerbicideButtonOnClick() => Shop.UseHerbicideButtonOnClick();

    #endregion

    #region ESC 取消未完成操作

    /// <summary>
    /// 按 ESC：撤销「买下植物待放置」或「使用除草剂待选择」的中间状态，并退回金币/除草剂<br/>
    /// 两个状态都不在时什么都不做<br/>
    /// <br/>
    /// 这个入口<b>留在 MainPlaying</b> 是刻意的：它要在「一键浇水 / 遗物回收确认 / 结束今天确认 /
    /// 商店的两个中间状态」之间排优先级，属于跨系统调度；商店那两步交给
    /// <see cref="ShopSystem.TryCancelPendingShopAction"/> 处理。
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

        //2)+3) 除草剂选择模式 / 买下植物待放置 —— 交给商店系统
        Shop.TryCancelPendingShopAction();
    }

    #endregion

    #region 灾难系统（逻辑在 DisasterSystem，这里只保留场景引用与对外转调）

    [Header("=== 灾难系统 ===")]

    /// <summary>灾难提示文本框（场景 Inspector 绑定，必须留在本组件上）</summary>
    public Text DisasterTipText;

    /// <summary>
    /// <b>无尽模式</b>下每个灾难日同时来几个灾难（无尽模式里每个灾难日都是双灾难）<br/>
    /// 普通模式的规则见 <see cref="DisasterSystem.GetDisasterCountOfDay"/>
    /// </summary>
    public const int EndlessDisastersPerDisasterDay = DisasterSystem.EndlessDisastersPerDisasterDay;

    /// <summary>
    /// 判断某一天是否要刷灾难（常规第 7/13/19/25/31… 天，另加第 28 天）<br/>
    /// 细节见 <see cref="DisasterSystem.IsDisasterDay"/>
    /// </summary>
    private static bool IsDisasterDay(int day) => DisasterSystem.IsDisasterDay(day);

    /// <summary>
    /// 某一天该同时存在几个灾难（无尽模式 2 个；宝宝/简单 1 个；其余看双灾难日）<br/>
    /// 细节见 <see cref="DisasterSystem.GetDisasterCountOfDay"/>
    /// </summary>
    public static int GetDisasterCountOfDay(int day) => DisasterSystem.GetDisasterCountOfDay(day);

// ===== 对外转调：保持原有 API，灾难子类无需改动 =====

    /// <summary>
    /// 当前正在生效的灾难（可以同时存在多个）<br/>
    /// 增删请用 Add / <see cref="RemoveDisaster"/>，各灾难自己负责在结束时把自己摘掉
    /// </summary>
    public List<DisasterBase> currentDisasters => Disasters.currentDisasters;

    /// <summary>
    /// 为了兼容只关心「有没有灾难 / 显示哪一个」的旧代码：返回第一个正在生效的灾难（没有则 null）<br/>
    /// **只读**：增删请用 currentDisasters / RemoveDisaster，不要依赖它赋值
    /// </summary>
    public DisasterBase currentDisaster => Disasters.currentDisaster;

    /// <summary>
    /// 把某个灾难从「正在生效」列表里摘掉<br/>
    /// 灾难自己结束时（<see cref="DisasterBase.End"/>）必须调这个，否则会被当成一直在生效
    /// </summary>
    public void RemoveDisaster(DisasterBase disaster) => Disasters.RemoveDisaster(disaster);

    /// <summary>只刷新灾难提示文本（不触碰商店/格子），支持同时显示多个灾难</summary>
    public void RefreshDisasterTip() => Disasters.RefreshDisasterTip();

    /// <summary>按当天规则尝试刷出灾难</summary>
    private void TrySpawnDisaster() => Disasters.TrySpawnDisaster();

    /// <summary>灾难提示框字号还原</summary>
    private void ResetDisasterTipFont() => Disasters.ResetDisasterTipFont();

    #endregion
}
