using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FlameFlowerPlant : Plant
{
    public FlameFlowerPlant() : base(name: "火焰花", PlantType.FlameFlower, growthTime: 4, coin: 2, price: 35, rarity: Rarity.Golden)
    {
        SpecialNames.Add(SpecialName.Flower);
    }

    public override string Description => $"成熟时获得{coin}金币，烧毁周围8格随机一个花类植物，其获得金币数增加到此植物身上。";

    public override void Maturing()
    {
        base.Maturing();

        List<Plant> neighbors = Get8Neighbors();
        //属于花类（花之痴迷会让所有植物都算花类，所以这里可能包括塑料植物等）
        List<Plant> flowerNeighbors = neighbors.FindAll(p => p != null && p.UI != null
            && p.SpecialNames != null && p.SpecialNames.Contains(SpecialName.Flower));

        if (flowerNeighbors.Count > 0)
        {
            int randomIndex = Random.Range(0, flowerNeighbors.Count);
            Plant burnTarget = flowerNeighbors[randomIndex];

            //先把金币值取出来，再尝试烧毁
            int stolen = burnTarget.coin;

            //⚠ 必须先烧再判断：RemovePlant 返回 false 说明目标免除了这次死亡（塑料植物），
            //  那种情况下不能把它的金币偷过来，否则「没烧掉也能拿到钱」
            if (MainPlaying.Instance.RemovePlant(burnTarget))
            {
                //把烧毁植物当时的金币值加到自身（层数 = 金额，Add 内部会刷 UI）
                buffs.Add(BuffType.FlameFlowerConsume, this, stolen);
            }

            UI.UpdateInfos();
        }

        MainPlaying.Instance.UpdateUIs();
    }
}
