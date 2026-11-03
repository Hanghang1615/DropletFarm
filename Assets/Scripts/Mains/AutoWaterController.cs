using UnityEngine;

/// <summary>
/// 长按 · 一键浇水系统（从 <see cref="MainPlaying"/> 拆出）<br/>
/// <br/>
/// 负责：<br/>
/// · 0.5 秒判定期（按住不足就当成普通单击）<br/>
/// · 成立后每 0.1 秒浇一次水的节流<br/>
/// · 停止条件（松手 / 游戏结束 / 植物死亡 / 水用完 / 到达今日成熟上限）<br/>
/// · 松手后那次 onClick 的「已经浇过、请跳过」标记<br/>
/// <br/>
/// <b>为什么是普通类而不是 MonoBehaviour：</b><br/>
/// 这里不需要任何 Inspector 绑定，也不需要自己的 Update（由 <see cref="MainPlaying"/> 每帧
/// 通过 <see cref="TickAutoWater"/> 驱动）。做成普通类可以保持
/// <see cref="MainPlaying"/> 的组件结构不变，场景无需改动。
/// </summary>
public class AutoWaterController
{
    private readonly MainPlaying mp;

    public AutoWaterController(MainPlaying owner)
    {
        mp = owner;
    }

    // ==================================================================
    // 常量
    // ==================================================================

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

    // ==================================================================
    // 状态
    // ==================================================================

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
    /// 松手后的那次 onClick 要靠它判断「该不该跳过」，所以要跨 <see cref="StopAutoWater"/> 保留
    /// </summary>
    private bool autoWaterAteClick;

    /// <summary>是否正处于长按状态（包括刚开始的 0.5 秒判定期）</summary>
    public bool IsAutoWatering => autoWaterTarget != null;

    /// <summary>是否已经真正进入一键浇水（过了 0.5 秒判定期）</summary>
    public bool IsAutoWaterStarted => autoWaterTarget != null && autoWaterStarted;

    // ==================================================================
    // 开始 / 停止
    // ==================================================================

    /// <summary>
    /// 能不能对这株植物开始一键浇水<br/>
    /// 有其他「未完成的操作」（买下植物待放置 / 除草剂选目标）时不接管，避免状态打架
    /// </summary>
    public bool CanStartAutoWater(Plant target)
    {
        if (mp.isGameOver) return false;
        if (autoWaterTarget != null) return false;
        if (mp.Shop.isLooking || mp.Shop.isHerbicideTime) return false;
        if (target == null || target.UI == null) return false;
        if (mp.waterCount <= 0) return false;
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

    // ==================================================================
    // 每帧驱动
    // ==================================================================

    /// <summary>
    /// 每帧驱动一键浇水：先判「鼠标是否还按着」，再交给 <see cref="DriveAutoWater"/>
    /// </summary>
    public void TickAutoWater()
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
        if (mp.isGameOver || target.UI == null || mp.waterCount <= 0 || target.ReachedDailyMatureLimit)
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

            mp.WaterPlantAsPlayer(target);
            return;
        }

        //2) 已经进入一键浇水：每 0.1 秒浇一次
        autoWaterElapsed += deltaTime;
        if (autoWaterElapsed < AutoWaterInterval) return;
        autoWaterElapsed = 0f;

        mp.WaterPlantAsPlayer(target);
    }
}
