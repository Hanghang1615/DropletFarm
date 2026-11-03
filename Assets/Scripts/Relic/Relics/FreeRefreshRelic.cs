using UnityEngine;

/// <summary>
/// 免费刷新：蓝色品质，价格30<br/>
/// 每天商店第一次刷新商品的价格为0
/// </summary>
public class FreeRefreshRelic : Relic
{
    public FreeRefreshRelic() : base(RelicType.FreeRefresh, "免费刷新", 30, Rarity.Blue, isUnique: true)
    {

    }

    public override string Description => "每天商店第一次刷新商品的价格为0。";

    public override void Activate()
    {
        //拿到遗物的当天也算新给的机会，不用等到第二天
        MainPlaying.Instance.Shop.ResetFreeRefresh();
        MainPlaying.Instance.Shop.UpdateShopUI();
    }

    public override void Deactivate()
    {
        //遗物没了，未使用的免单也一起失效
        MainPlaying.Instance.Shop.freeRefreshAvailable = false;
        MainPlaying.Instance.Shop.UpdateShopUI();
    }
}
