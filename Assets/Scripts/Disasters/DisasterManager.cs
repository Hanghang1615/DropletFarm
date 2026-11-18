using System.Collections;
using System.Collections.Generic;

public class DisasterManager
{
    //单例
    public static DisasterManager Instance { get; private set; }

    //存放所有灾难原型
    public readonly List<DisasterBase> disasterList;

    //静态构造，初始化单例
    static DisasterManager()
    {
        Instance = new DisasterManager();
    }

    private DisasterManager()
    {
        disasterList = CreateAllDisasters();
    }

    /// <summary>
    /// 新建一整套灾难原型
    /// </summary>
    private static List<DisasterBase> CreateAllDisasters()
    {
        return new List<DisasterBase>
        {
            new WaterShortage_Disaster(),//缺水
            new WeedOvergrow_Disaster(),//杂草丛生
            new Plague_Disaster(),//瘟疫
            new Drought_Disaster(),//干旱
            new InsectPlague_Disaster(),//虫灾
            new Wither_Disaster(),//凋零
            new Envy_Disaster(),//嫉妒
            new Monsoon_Disaster(),//季风
            new ParasiticSpore_Disaster(),//寄生孢子
            new Devaluation_Disaster(),//贬值
            new PriceIncrease_Disaster(),//涨价
            new Overripe_Disaster(),//熟过头
            new Mutation_Disaster(),//变异
            new Scramble_Disaster(),//争抢
            new OutOfStock_Disaster(),//缺货
            new Possession_Disaster(),//夺舍
            new Plasticize_Disaster(),//塑料化
            new Overcrowding_Disaster(),//合理密植
            new Rumor_Disaster(),//谣言
            new Curse_Disaster(),//魔咒
            new Theft_Disaster(),//盗窃
            new Virus_Disaster(),//病毒

        };
    }

    /// <summary>
    /// 还原灾难池（重开游戏时调用）<br/>
    /// 灾难原型是本局被抽一个少一个的，重开必须重新装满
    /// </summary>
    public void ResetDisasters()
    {
        disasterList.Clear();
        disasterList.AddRange(CreateAllDisasters());
    }

    /// <summary>
    /// 随机获取一个灾难原型，并从 List 中移除<br/>
    /// <br/>
    /// <b>池子用完会自动重新装满</b>：无尽模式天数一多，19 个灾难不够用，
    /// 以前抽完就 forever 返回 null（再也刷不出灾难）。<br/>
    /// 重新装满后「每个灾难又能再出现一次」。
    /// </summary>
    /// <param name="excludeNames">
    /// 尽量避开的灾难名（传当前正在生效的灾难，避免两个同名灾难同时挂着）<br/>
    /// 如果池子里只剩这些名，会先重刷一次再挑；再挑不到就只能重复
    /// </param>
    public DisasterBase GetRandomDisaster(ICollection<string> excludeNames = null)
    {
        //池子空了 → 重新装满
        if (disasterList.Count == 0)
        {
            ResetDisasters();
        }

        //理论上不会发生（连原型都建不出来），兜底
        if (disasterList.Count == 0) return null;

        int index = PickIndex(excludeNames);

        if (index < 0)
        {
            //池子里只剩「正在生效的那几个」：再装满一次，重新挑
            ResetDisasters();
            index = PickIndex(excludeNames);

            //实在避不开（场上灾难数量比总池子还多），就只能重复
            if (index < 0) index = UnityEngine.Random.Range(0, disasterList.Count);
        }

        DisasterBase disaster = disasterList[index];
        disasterList.RemoveAt(index);
        return disaster;
    }

    /// <summary>
    /// 在池子里挑一个不在 <paramref name="excludeNames"/> 里的下标；挑不到返回 -1
    /// </summary>
    private int PickIndex(ICollection<string> excludeNames)
    {
        if (disasterList.Count == 0) return -1;

        //不排除任何东西：直接随机
        if (excludeNames == null || excludeNames.Count == 0)
            return UnityEngine.Random.Range(0, disasterList.Count);

        List<int> candidates = new();
        for (int i = 0; i < disasterList.Count; i++)
        {
            DisasterBase d = disasterList[i];
            if (d == null) continue;
            if (excludeNames.Contains(d.DisasterName)) continue;
            candidates.Add(i);
        }

        if (candidates.Count == 0) return -1;

        return candidates[UnityEngine.Random.Range(0, candidates.Count)];
    }
}
