public class OnionPlant : Plant
{
    public OnionPlant() : base(name: "洋葱", PlantType.Onion, growthTime: 5, coin: 3, price: 6, rarity: Rarity.Green)
    {

    }
    public override string Description => $"成熟时获得{coin}金币，并永久-1成长值。成长值最低为1。";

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
        //减少成长值（最低为1）
        ReduceGrowthTime(1);
        ClearPerMatureBonuses();
        UI.UpdateInfos();

        PlantMaturingEventArgs e = new() { plant = this };
        MainPlaying.Instance.eventAggregator.Publish(ref e);
    }
}
