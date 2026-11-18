using System.Collections;
using UnityEngine;

/// <summary>
/// 小草回收站：绿色品质，价格15，唯一<br/>
/// <b>除幽灵草外的草类植物死亡时，获得 1 金币，并在其原位置生成一株幽灵草</b><br/>
/// <br/>
/// 细节：<br/>
/// - 「死亡」= <see cref="PlantDeathEventArgs"/>，覆盖除草剂铲除、灾难致死、被顶替、自己枯死、狗尾草金币耗尽等。<br/>
/// - ⚠ <b>幽灵草自己的死亡不触发</b>（用户 2026-11-16 指定）：幽灵草带草标签，如果不排除，
///   它到期/被杀 → 又长出新幽灵草 → 无限产金币 + 永久占格（死循环）。<br/>
/// - 金币是<b>固定 1</b>（不再按价格比例返还）。<br/>
/// - 幽灵生成<b>延迟一帧</b>：<see cref="MainPlaying.RemovePlant"/> 是「先 Destroy（发死亡事件）、后清网格」，
///   死亡事件里格子还被死者占着，当场 <see cref="MainPlaying.PlantAt"/> 会走 ChangePlant 并因 UI 已空而失败。<br/>
/// - 下一帧时若该格已被别的植物占用（连锁里种了别的东西），幽灵就不出现，<b>不做顶替</b>。<br/>
/// - 幽灵草带草标签 → 会正常参与其它草类联动（腐殖土 / 出生证明 / 吸魂草 / 黄金草…），这正是设计意图。<br/>
/// - 游戏已结束时不再生成。
/// </summary>
public class GrassRecyclingRelic : Relic
{
    /// <summary>草类死亡固定返还的金币</summary>
    private const int CoinGain = 1;

    public GrassRecyclingRelic() : base(RelicType.GrassRecycling, "小草回收站", 15, Rarity.Green, isUnique: true)
    {
    }

    public override string Description => $"除幽灵草外的草类植物死亡时，获得{CoinGain}金币，并在其原位置生成1株幽灵草。";

    public override void Activate()
    {
        MainPlaying.Instance.eventAggregator.Subscribe<PlantDeathEventArgs>(OnPlantDied);
    }

    public override void Deactivate()
    {
        MainPlaying.Instance.eventAggregator.Unsubscribe<PlantDeathEventArgs>(OnPlantDied);
    }

    /// <summary>
    /// 草类植物死亡（铲除、被除草剂、被其他植物顶掉、灾难致死都会触发）
    /// </summary>
    private void OnPlantDied(PlantDeathEventArgs e)
    {
        Plant dead = e.plant;
        if (dead == null) return;
        if (dead.SpecialNames == null || !dead.SpecialNames.Contains(SpecialName.Grass)) return;

        //幽灵草自己死亡不再触发本遗物（否则到期死亡→长新幽灵草→无限循环）
        if (dead.type == PlantType.GhostGrass) return;

        var mp = MainPlaying.Instance;
        if (mp == null) return;

        //1) 固定 1 金币
        mp.coin += CoinGain;

        //格子左侧飘金币
        SummonCoinNumber(CoinGain);

        //此刻 plants 里还残留着 UI 已置空的植株，只能单独刷新金币文本
        mp.RefreshCoinUI();

        //2) 在其原位置长出一株幽灵草（延迟一帧，原因见类注释）
        //   死亡事件里 dead.x / dead.y 仍然有效（RemovePlant 先 Destroy、后清网格）
        mp.StartCoroutine(SpawnGhostNextFrame(mp, dead.x, dead.y));
    }

    /// <summary>
    /// 等 <see cref="MainPlaying.RemovePlant"/> 把网格清干净后，再往原位置种幽灵草
    /// </summary>
    private IEnumerator SpawnGhostNextFrame(MainPlaying mp, int px, int py)
    {
        yield return null;

        if (mp == null || mp.isGameOver) yield break;
        if (mp.plants == null) yield break;
        if (px < 0 || px >= mp.size || py < 0 || py >= mp.size) yield break;

        //格子已经被占了：不顶替，直接放弃这次生成
        if (mp.plants[py][px] != null) yield break;

        Plant ghost = PlantFactory.Instance.GetPlant(PlantType.GhostGrass);
        if (ghost == null) yield break;

        mp.PlantAt(ghost, px, py);
    }
}
