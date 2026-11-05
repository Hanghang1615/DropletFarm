using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MysteriousGrassPlant : Plant
{
    public MysteriousGrassPlant() : base(name: "神秘草", PlantType.MysteriousGrass, growthTime: 1, coin: 0, price: 6, rarity: Rarity.Green)
    {
        SpecialNames.Add(SpecialName.Grass);
    }

    public override string Description => $"成熟时死亡并变为随机的其他草类植物。";

    public override void Maturing()
    {
        if (MatureCount > MatureLimitPerDay)
        {
            UI.UpdateInfos();
            return;
        }
        MatureCount++;

        GainCoin(coin);
        UI.SummonCoinNumber(coin);
        water = 0;
        ClearPerMatureBonuses();
        UI.UpdateInfos();

        PlantMaturingEventArgs e = new() { plant = this };
        MainPlaying.Instance.eventAggregator.Publish(ref e);

        //动态拿到所有草类，排除自己
        List<PlantType> allGrassTypes = System.Enum.GetValues(typeof(PlantType))
            .Cast<PlantType>()
            .Where(type =>
            {
                Plant temp = PlantFactory.Instance.GetPlant(type);
                bool isGrass = temp.SpecialNames.Contains(SpecialName.Grass);
                bool isSelf = type == PlantType.MysteriousGrass;
                return isGrass && !isSelf;
            })
            .ToList();

        if (allGrassTypes.Count > 0)
        {
            PlantType randomGrass = allGrassTypes[Random.Range(0, allGrassTypes.Count)];
            Plant newGrass = PlantFactory.Instance.GetPlant(randomGrass);
            MainPlaying.Instance.ChangePlant(this, newGrass);
        }
        //如果没有其他草：就保持原样，不变换，但是不可能
    }
}
