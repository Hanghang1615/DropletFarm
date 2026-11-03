using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 灾难系统（从 <see cref="MainPlaying"/> 拆出）<br/>
/// <br/>
/// 负责：<br/>
/// · 灾难生成节奏（哪些天来、来几个）与随机抽取<br/>
/// · 「当前正在生效的灾难」列表的增删<br/>
/// · 灾难提示文本的刷新与自动缩字号<br/>
/// <br/>
/// <b>为什么是普通类而不是 MonoBehaviour：</b><br/>
/// <see cref="MainPlaying.DisasterTipText"/> 序列化在 SampleScene 里，
/// 搬到别的组件会让场景绑定丢失。所以这里只搬「数据 + 逻辑」，
/// UI 引用一律通过 <see cref="mp"/> 读写。<br/>
/// <br/>
/// <b>注意：各灾难自己结束时调的是 <see cref="MainPlaying.RemoveDisaster"/>（外壳转调到这里），
/// 不要改成直接调本类，否则 <c>DisasterBase</c> 会多一条对本类的耦合。</b>
/// </summary>
public class DisasterSystem
{
    private readonly MainPlaying mp;

    public DisasterSystem(MainPlaying owner)
    {
        mp = owner;
    }

    // ==================================================================
    // 数据
    // ==================================================================

    /// <summary>
    /// 当前正在生效的灾难（可以同时存在多个）<br/>
    /// 「同时发生」的接口就是这里：新增灾难直接 Add 进这个列表、激活即可，<br/>
    /// 各灾难自己负责在结束时调 MainPlaying.RemoveDisaster(this) 把自己摘掉。
    /// </summary>
    public List<DisasterBase> currentDisasters = new();

    /// <summary>
    /// 为了兼容只关心「有没有灾难 / 显示哪一个」的旧代码：返回第一个正在生效的灾难（没有则 null）<br/>
    /// **只读**：增删请用 currentDisasters / RemoveDisaster，不要依赖它赋值
    /// </summary>
    public DisasterBase currentDisaster =>
        currentDisasters.Count > 0 ? currentDisasters[0] : null;

    // ==================================================================
    // 生成节奏（纯静态规则，不依赖实例状态，除了无尽模式 / 难度设置）
    // ==================================================================

    /// <summary>第一次灾难发生的天数（头 6 天没有灾难）</summary>
    public const int FirstDisasterDay = 7;

    /// <summary>灾难间隔天数：每 6 天来一次</summary>
    public const int DisasterIntervalDays = 6;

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
    public static bool IsDisasterDay(int day)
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
        if (MainPlaying.Instance != null && MainPlaying.Instance.endlessMode)
            return EndlessDisastersPerDisasterDay;

        //宝宝 / 简单模式：每个灾难日只来 1 个
        if (GameSettings.CurrentSettings.singleDisasterOnly) return 1;

        //其余难度：仅第 19/25/28 天是双灾难
        return System.Array.IndexOf(DoubleDisasterDays, day) >= 0 ? 2 : 1;
    }

    // ==================================================================
    // 生成 / 移除
    // ==================================================================

    /// <summary>
    /// 灾难生成规则：
    /// 1. 头 6 天（day &lt; 7）不刷灾难
    /// 2. 每 6 天触发一次（第 7/13/19/25/31... 天），另外第 28 天额外有一次
    /// 3. 普通难度下第 19/25/28 天同时发生 2 个灾难；宝宝/简单永远 1 个；无尽模式每天都是 2 个
    /// 4. 已经生效的灾难不重复生成：本局抽过的灾难会从灾难池里移除；
    ///    池子抽空后自动重新装满（每个灾难又能再出现一次）
    /// </summary>
    public void TrySpawnDisaster()
    {
        if (!IsDisasterDay(mp.dayCount))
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

        int want = GetDisasterCountOfDay(mp.dayCount);
        int lacking = want - activeCount;

        for (int i = 0; i < lacking; i++)
        {
            //把正在生效的灾难名传进去，尽量不让两个同名灾难同时挂着
            List<string> activeNames = new();
            for (int j = 0; j < currentDisasters.Count; j++)
            {
                if (currentDisasters[j] != null)
                    activeNames.Add(currentDisasters[j].DisasterName);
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
    /// 灾难自己结束时（<see cref="DisasterBase.End"/>）必须调 MainPlaying.RemoveDisaster，
    /// 否则会被当成一直在生效
    /// </summary>
    public void RemoveDisaster(DisasterBase disaster)
    {
        if (disaster == null) return;

        currentDisasters.Remove(disaster);

        //移除后剩下的灾难可能对同一块 UI 有影响，统一刷新一次
        RefreshDisasterTip();
    }

    /// <summary>
    /// 每过一天，把列表里所有灾难的「显示剩余天数」减 1<br/>
    /// 统一处理的原因见 <see cref="MainPlaying.OneDayEnd"/> 里的注释
    /// </summary>
    public void TickDisplayRemainDays()
    {
        for (int i = 0; i < currentDisasters.Count; i++)
        {
            currentDisasters[i]?.TickDisplayRemainDays();
        }
    }

    /// <summary>清空全部灾难（开新局时用）</summary>
    public void Clear()
    {
        currentDisasters.Clear();
    }

    // ==================================================================
    // 提示文本
    // ==================================================================

    /// <summary>单个灾难时的提示字号（与场景里的默认值保持一致）</summary>
    private const int DefaultDisasterTipFontSize = 30;

    /// <summary>多灾难时允许缩到的最小字号</summary>
    private const int MinDisasterTipFontSize = 12;

    /// <summary>
    /// 只刷新灾难提示文本（不触碰商店/格子），供灾难中途结束/开始时调用<br/>
    /// 支持同时显示多个灾难：文本换行拼接，字号自动缩小到能装下为止
    /// </summary>
    public void RefreshDisasterTip()
    {
        Text tip = mp.DisasterTipText;
        if (tip == null) return;

        int count = currentDisasters.Count;

        if (count == 0)
        {
            tip.text = "当前没有灾难发生";
            tip.fontSize = DefaultDisasterTipFontSize;
            return;
        }

        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < count; i++)
        {
            if (i > 0) sb.Append("\n\n");
            sb.Append($"{currentDisasters[i].DisasterName}：{currentDisasters[i].Description}");
        }
        tip.text = sb.ToString();

        FitDisasterTipFont();
    }

    /// <summary>
    /// 按当前文本量自动缩小字号，保证不被截断<br/>
    /// （1 个灾难用原字号；2 个约 24；继续叠加会继续缩，最少 <see cref="MinDisasterTipFontSize"/>）
    /// </summary>
    private void FitDisasterTipFont()
    {
        Text tip = mp.DisasterTipText;
        if (tip == null) return;

        RectTransform rt = tip.transform as RectTransform;
        float avail = rt != null ? rt.rect.height : 0f;

        tip.fontSize = DefaultDisasterTipFontSize;

        //装得下就不用缩
        if (avail <= 0f || tip.preferredHeight <= avail) return;

        for (int size = DefaultDisasterTipFontSize - 2; size >= MinDisasterTipFontSize; size -= 2)
        {
            tip.fontSize = size;
            if (tip.preferredHeight <= avail) return;
        }
    }

    /// <summary>
    /// 灾难提示框在运行时可能被改过字号，重开/初始化时还原
    /// </summary>
    public void ResetDisasterTipFont()
    {
        if (mp.DisasterTipText == null) return;
        mp.DisasterTipText.fontSize = DefaultDisasterTipFontSize;
    }
}
