using UnityEngine;

/// <summary>
/// 一档难度的具体参数<br/>
/// <br/>
/// 设计约定：<br/>
/// 1. 收租按「前 5 次 / 后 5 次」分别给一个<b>增减量</b>（不是倍率），
///    因为要和背包遗物的 +20% <b>加法叠加</b>（宝宝 -20% + 背包 +20% = 原价）。<br/>
/// 2. 价格加成只按稀有度给倍率，且<b>同时作用于商店售价和回收价</b>。<br/>
/// 3. 稀有度权重留 0 表示「沿用默认 57 : 36 : 7」。
/// </summary>
public sealed class DifficultySettings
{
    /// <summary>显示名（主界面的按钮文字）</summary>
    public readonly string displayName;

    /// <summary>主界面下方的一句话说明</summary>
    public readonly string description;

    // ===== 收租 =====

    /// <summary>前 5 次收租（第 3/6/9/12/15 天）的增减量，-0.2 = 便宜 20%</summary>
    public readonly float earlyRentDelta;

    /// <summary>后 5 次收租（第 18/21/24/27/30 天）的增减量</summary>
    public readonly float lateRentDelta;

    // ===== 资源 =====

    /// <summary>额外遗物栏位（基础 4 格之上）</summary>
    public readonly int extraRelicSlots;

    /// <summary>每天额外补给的水滴数</summary>
    public readonly int extraWaterPerDay;

    // ===== 灾难 =====

    /// <summary>true = 每个灾难日只来 1 个灾难（宝宝、简单模式）</summary>
    public readonly bool singleDisasterOnly;

    /// <summary>true = 取消第 28 天那次额外灾难</summary>
    public readonly bool cancelLateExtraDisaster;

    // ===== 价格 =====

    /// <summary>绿色物品价格倍率（1 = 原价）</summary>
    public readonly float greenPriceMultiplier;

    /// <summary>蓝色物品价格倍率</summary>
    public readonly float bluePriceMultiplier;

    /// <summary>金色物品价格倍率</summary>
    public readonly float goldenPriceMultiplier;

    // ===== 稀有度权重（0 = 用默认） =====

    public readonly float greenWeight;
    public readonly float blueWeight;
    public readonly float goldenWeight;

    /// <summary>这一档是否自定义了稀有度权重</summary>
    public bool hasCustomRarityWeights =>
        greenWeight > 0f && blueWeight > 0f && goldenWeight > 0f;

    public DifficultySettings(
        string displayName,
        string description,
        float earlyRentDelta = 0f,
        float lateRentDelta = 0f,
        int extraRelicSlots = 0,
        int extraWaterPerDay = 0,
        bool singleDisasterOnly = false,
        bool cancelLateExtraDisaster = false,
        float greenPriceMultiplier = 1f,
        float bluePriceMultiplier = 1f,
        float goldenPriceMultiplier = 1f,
        float greenWeight = 0f,
        float blueWeight = 0f,
        float goldenWeight = 0f)
    {
        this.displayName = displayName;
        this.description = description;
        this.earlyRentDelta = earlyRentDelta;
        this.lateRentDelta = lateRentDelta;
        this.extraRelicSlots = extraRelicSlots;
        this.extraWaterPerDay = extraWaterPerDay;
        this.singleDisasterOnly = singleDisasterOnly;
        this.cancelLateExtraDisaster = cancelLateExtraDisaster;
        this.greenPriceMultiplier = greenPriceMultiplier;
        this.bluePriceMultiplier = bluePriceMultiplier;
        this.goldenPriceMultiplier = goldenPriceMultiplier;
        this.greenWeight = greenWeight;
        this.blueWeight = blueWeight;
        this.goldenWeight = goldenWeight;
    }

    /// <summary>
    /// 某一次收租的租金增减量<br/>
    /// index 是 0 基的「第几次收租」，前一半算「前 5 次」，后一半算「后面 5 次」
    /// </summary>
    public float RentDeltaFor(int index, int totalPayments)
    {
        if (totalPayments <= 0) return lateRentDelta;

        int half = totalPayments / 2;
        return index < half ? earlyRentDelta : lateRentDelta;
    }

    /// <summary>按稀有度取价格倍率</summary>
    public float PriceMultiplierFor(Rarity rarity)
    {
        switch (rarity)
        {
            case Rarity.Blue: return bluePriceMultiplier;
            case Rarity.Golden: return goldenPriceMultiplier;
            case Rarity.Green: return greenPriceMultiplier;
            default: return 1f;
        }
    }
}

/// <summary>
/// 全局游戏设置（跨场景保留）<br/>
/// <br/>
/// 用 <see cref="PlayerPrefs"/> 记住玩家选的难度，重开游戏/返回主界面都还在。
/// </summary>
public static class GameSettings
{
    private const string DifficultyKey = "DropletFarm.Difficulty";

    /// <summary>主界面场景名（返回主界面 / 开始游戏都用它）</summary>
    public const string MainMenuSceneName = "MainMenu";

    /// <summary>对局场景名</summary>
    public const string GameSceneName = "SampleScene";

    // ===== 默认稀有度权重（绿 : 蓝 : 金 = 57 : 36 : 7） =====

    public const float DefaultGreenWeight = 57f;
    public const float DefaultBlueWeight = 36f;
    public const float DefaultGoldenWeight = 7f;

    /// <summary>所有难度档位（顺序 = 主界面按钮顺序）</summary>
    public static readonly Difficulty[] AllDifficulties =
    {
        Difficulty.Baby,
        Difficulty.Easy,
        Difficulty.Normal,
        Difficulty.Hard,
        Difficulty.Nightmare,
    };

    /// <summary>各难度档的具体参数</summary>
    private static readonly DifficultySettings[] Settings =
    {
        //宝宝模式：收租 -20%（前5次）/-40%（后5次），+1遗物栏，+2水滴，单灾难，无第28天额外灾难
        new(
            displayName: DifficultyLabel(Difficulty.Baby),
            description: "收租价格降低，多一个遗物栏，每天多两滴水，灾难更少",
            earlyRentDelta: -0.20f,
            lateRentDelta: -0.40f,
            extraRelicSlots: 1,
            extraWaterPerDay: 2,
            singleDisasterOnly: true,
            cancelLateExtraDisaster: true),

        //简单模式：后5次收租 -30%，每个灾难日只来 1 个灾难
        new(
            displayName: DifficultyLabel(Difficulty.Easy),
            description: "收租价格降低，灾难更少",
            lateRentDelta: -0.30f,
            singleDisasterOnly: true),

        //普通模式：经典体验
        new(
            displayName: DifficultyLabel(Difficulty.Normal),
            description: "经典的游戏体验"),

        //困难模式：后5次收租 +20%，金色物品价格 +30%
        new(
            displayName: DifficultyLabel(Difficulty.Hard),
            description: "租金上涨，金色物品价格升高",
            lateRentDelta: 0.20f,
            goldenPriceMultiplier: 1.30f),

        //噩梦模式：后5次收租 +30%，蓝 +15%，金 +30%，绿:蓝:金 = 70:25:5
        new(
            displayName: DifficultyLabel(Difficulty.Nightmare),
            description: "租金上涨，蓝色和金色物品价格升高且出现比例下降",
            lateRentDelta: 0.30f,
            bluePriceMultiplier: 1.15f,
            goldenPriceMultiplier: 1.30f,
            greenWeight: 70f,
            blueWeight: 25f,
            goldenWeight: 5f),
    };

    /// <summary>
    /// 当前选中的难度（默认普通模式）
    /// </summary>
    public static Difficulty Current
    {
        get
        {
            int index = PlayerPrefs.GetInt(DifficultyKey, (int)Difficulty.Normal);

            //夹一下，防止存档里是脏数据
            if (index < 0 || index >= AllDifficulties.Length) index = (int)Difficulty.Normal;

            return (Difficulty)index;
        }
        set
        {
            PlayerPrefs.SetInt(DifficultyKey, (int)value);
            PlayerPrefs.Save();
        }
    }

    /// <summary>当前难度的参数</summary>
    public static DifficultySettings CurrentSettings => Get(Current);

    /// <summary>取某一档的参数</summary>
    public static DifficultySettings Get(Difficulty difficulty)
    {
        int index = (int)difficulty;
        if (index < 0 || index >= Settings.Length) return Settings[(int)Difficulty.Normal];

        return Settings[index];
    }

    /// <summary>难度显示名（宝宝模式 / 简单模式 / …）</summary>
    public static string DifficultyLabel(Difficulty difficulty)
    {
        switch (difficulty)
        {
            case Difficulty.Baby: return "宝宝模式";
            case Difficulty.Easy: return "简单模式";
            case Difficulty.Hard: return "困难模式";
            case Difficulty.Nightmare: return "噩梦模式";
            default: return "普通模式";
        }
    }

    /// <summary>
    /// 当前难度下某个稀有度的价格倍率（1 = 原价）<br/>
    /// 同时作用于商店售价与回收价
    /// </summary>
    public static float PriceMultiplierFor(Rarity rarity)
    {
        return CurrentSettings.PriceMultiplierFor(rarity);
    }

    /// <summary>
    /// 取当前难度的稀有度权重（绿, 蓝, 金）<br/>
    /// 没自定义就返回默认的 57 : 36 : 7
    /// </summary>
    public static void GetRarityWeights(out float green, out float blue, out float golden)
    {
        DifficultySettings settings = CurrentSettings;

        if (settings.hasCustomRarityWeights)
        {
            green = settings.greenWeight;
            blue = settings.blueWeight;
            golden = settings.goldenWeight;
            return;
        }

        green = DefaultGreenWeight;
        blue = DefaultBlueWeight;
        golden = DefaultGoldenWeight;
    }
}
