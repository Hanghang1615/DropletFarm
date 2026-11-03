using UnityEngine;

public abstract class DisasterBase
{
    /// <summary>
    /// 当前局的 MainPlaying<br/>
    /// 必须每次现取：灾难原型是长生命周期的 C# 对象，重开游戏后 MainPlaying 会换新实例，
    /// 如果在构造时缓存就会一直指向已销毁的旧对象（会报 MissingReferenceException）
    /// </summary>
    protected MainPlaying mp => MainPlaying.Instance;
    //灾难名
    public abstract string DisasterName { get; }
    //灾难描述
    public abstract string Description { get; }
    /// <summary>是否是即时灾难（瘟疫、季风：触发一次就消失，不持续3天）</summary>
    public abstract bool IsInstant { get; }

    /// <summary>
    /// 后台倒计时（每次日循环减 1）<br/>
    /// ⚠ <b>不要拿它拼描述文字</b>：它是实现细节，各灾难的递减时机都不一样
    /// （有的在 AfterOneDayStart、有的在 BeforeOneDayEnd…），
    /// 直接读会出现「刚刷出来就显示 4 天」「隔一天不少」这类诡异现象。<br/>
    /// 玩家能看到的天数请用 <see cref="DisplayRemainDays"/>
    /// </summary>
    public abstract int RemainDays { get; set; }

    /// <summary>
    /// <b>玩家能感知到的持续天数</b>（即时灾难为 0）<br/>
    /// 同时是 <see cref="DisplayRemainDays"/> 的初始值
    /// </summary>
    public virtual int DurationDays => 0;

    /// <summary>
    /// 上一次重置后的剩余天数（-1 表示还没重置过，取 <see cref="DurationDays"/>）
    /// </summary>
    private int displayRemainDays = -1;

    /// <summary>
    /// <b>玩家看到的「剩余天数」</b>（即时灾难为 0；永远不会小于 1）<br/>
    /// <br/>
    /// 与内部的 <see cref="RemainDays"/> <b>完全解耦</b>：由 <see cref="MainPlaying"/> 在每天结束时
    /// 统一减 1，所以它永远是「今天 + 之后还能影响几天」这个玩家心里的数字，不会因为
    /// 某个灾难的递减时机不同而多一天少一天。<br/>
    /// <br/>
    /// ⚠ 描述文字请统一用 `灾难剩余{DisplayRemainDays}天` 拼接
    /// </summary>
    public int DisplayRemainDays
    {
        get
        {
            //即时灾难没有天数概念（描述里写的是「立即…」）
            if (DurationDays <= 0) return 0;

            int days = displayRemainDays < 0 ? DurationDays : displayRemainDays;

            //兜底：内部倒计时已经过完、只等收尾的那一小段时间里也不要显示 0
            return days > 0 ? days : 1;
        }
    }

    /// <summary>
    /// 把显示天数重置回 <see cref="DurationDays"/>（灾难刚刷出来 / 重新激活时调用）
    /// </summary>
    public void ResetDisplayRemainDays()
    {
        displayRemainDays = DurationDays;
    }

    /// <summary>
    /// 每天结束时由 <see cref="MainPlaying.OneDayEnd"/> 统一调用一次
    /// </summary>
    public void TickDisplayRemainDays()
    {
        if (displayRemainDays > 0) displayRemainDays--;
    }

    /// <summary>灾难激活：在这里订阅自己关心的事件</summary>
    public virtual void Activate()
    {
        //每次激活都从头开始倒计时（灾难原型可能被重复使用）
        ResetDisplayRemainDays();

        mp.UpdateUIs();
    }

    /// <summary>灾难结束，一定要取消订阅！防止内存泄漏、回调乱跑</summary>
    public virtual void End()
    {
        mp.UpdateUIs();

        //把自己从「正在生效的灾难」列表里摘掉（现在可以同时存在多个，不能直接置 null）
        mp.RemoveDisaster(this);
    }

    /// <summary>
    /// 多日灾难每天开始时调一次：消耗一天倒计时<br/>
    /// 返回 true 表示<b>已经过完最后一天</b>——调用方应立刻清理订阅并 End()，且当天不再施加效果
    /// </summary>
    protected bool TickDay()
    {
        if (RemainDays <= 0) return true;

        RemainDays--;
        return false;
    }
}
