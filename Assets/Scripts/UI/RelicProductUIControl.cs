using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 商店里的遗物商品：一次只卖1个遗物，买走后变“已售出”，刷新商店不补货，等商店补货日（每 2 天）才补
/// </summary>
public class RelicProductUIControl : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Button RelicButton;

    public Text Name;
    public Text Price;

    /// <summary>
    /// 遗物栏已满时显示的红字提示（商品下方）
    /// </summary>
    public Text FullTip;

    public Relic relic;

    /// <summary>是否已经卖出</summary>
    public bool isSold = false;

    /// <summary>当前是否已经显示Tooltip，用于防抖</summary>
    private bool isShow = false;

    /// <summary>所在Canvas，射线检测时用来取正确的相机</summary>
    private Canvas canvas;

    private void Start()
    {
        canvas = GetComponentInParent<Canvas>();
    }

    private void Update()
    {
        //安全兜底：事件丢失时（鼠标实际已经离开按钮）自动隐藏Tooltip
        if (!isShow) return;

        RectTransform rect = RelicButton.transform as RectTransform;
        if (rect == null) return;

        Camera eventCamera = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? canvas.worldCamera
            : null;

        if (!RectTransformUtility.RectangleContainsScreenPoint(rect, Input.mousePosition, eventCamera))
        {
            HideTooltip();
        }
    }

    private void OnDisable()
    {
        HideTooltip();
    }

    public void SetRelic(Relic r)
    {
        relic = r;
        isSold = false;
        UpdateInfos();
    }

    public void UpdateInfos()
    {
        if (isSold || relic == null)
        {
            Name.text = "已售出";
            Price.text = "";
            HideTooltip();
            RelicButton.interactable = false;
            ShowFullTip(false);

            //已售出的商品不再显示稀有度边框
            RarityBorder.Hide((RectTransform)transform);
            return;
        }

        Name.text = relic.name;
            Price.text = $"价格：{MainPlaying.Instance.Shop.GetShopPrice(relic.price, relic.rarity)}";
        RelicButton.interactable = CanBuy();

        //外框颜色 = 稀有度颜色
        RarityBorder.Apply((RectTransform)transform, relic.rarity);

        //遗物栏满了就提示原因（唯一遗物已拥有时不提示，那种情况不会再刷出来）
        ShowFullTip(!CanBuy() && !MainPlaying.Instance.HasEmptyRelicSlot());
    }

    /// <summary>
    /// 显示/隐藏"遗物栏已满"红字
    /// </summary>
    private void ShowFullTip(bool show)
    {
        if (FullTip == null) return;
        FullTip.gameObject.SetActive(show);
    }

    /// <summary>
    /// 钱够 + 有空遗物格子 +不是已拥有的唯一遗物，才能买
    /// </summary>
    private bool CanBuy()
    {
        var mp = MainPlaying.Instance;
        if (mp.coin < mp.Shop.GetShopPrice(relic.price, relic.rarity)) return false;
        if (!mp.HasEmptyRelicSlot()) return false;

        //唯一遗物已经拥有一份了，不能再买
        if (relic.isUnique && mp.IsRelicOwned(relic.type)) return false;

        return true;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isShow) return;
        if (isSold || relic == null) return;
        if (!MainPlaying.Instance.ShowDescriptionUI) return;

        isShow = true;
        MainPlaying.Instance.Tooltip.Show(relic, RelicButton.transform as RectTransform);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HideTooltip();
    }

    private void HideTooltip()
    {
        if (!isShow) return;

        isShow = false;
        MainPlaying.Instance?.Tooltip?.HideIfOwner(relic);
    }

    /// <summary>
    /// 点击购买遗物
    /// </summary>
    public void RelicOnClick()
    {
        var mp = MainPlaying.Instance;
        if (isSold || relic == null) return;
        if (!CanBuy()) return;

        int price = mp.Shop.GetShopPrice(relic.price, relic.rarity);
        mp.coin -= price;

        //对局报告：买遗物花费
        GameStats.AddRelicSpend(price);

        mp.AddRelic(relic);

        isSold = true;
        HideTooltip();
        UpdateInfos();
        mp.UpdateUIs();
    }
}
