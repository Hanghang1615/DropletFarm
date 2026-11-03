using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PlantProductUIControl : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Button ProductButton;

    public Plant plant;

    public Text Name;
    public Text Grow;
    public Text Coin;
    public Text Price;

    public int countEnert = 1;
    public int countExit = 1;

    /// <summary>
    /// 是否已经售出
    /// </summary>
    public bool isSold = false;

    /// <summary>
    /// 本商品格在商店里的序号（0~3，由 MainPlaying.Shop.RefreshShopProducts 赋值）<br/>
    /// 灾难「缺货」会把最后一个格锁成已售出
    /// </summary>
    public int productIndex;

    /// <summary>
    /// 是否被灾难「缺货」锁成已售出（实时读 MainPlaying 的标记，不做缓存）
    /// </summary>
    private bool IsLockedByDisaster =>
        MainPlaying.Instance != null && MainPlaying.Instance.Shop.IsProductSlotSoldOut(productIndex);

    /// <summary>
    /// 当前是否已经显示Tooltip，用于防抖
    /// </summary>
    private bool isShow = false;

    /// <summary>
    /// 所在Canvas，射线检测时用来取正确的相机
    /// </summary>
    private Canvas canvas;

    private void Start()
    {
        canvas = GetComponentInParent<Canvas>();
    }

    private void Update()
    {
        //安全兜底：事件丢失时（鼠标实际已经离开按钮）自动隐藏Tooltip
        if (!isShow) return;

        RectTransform rect = ProductButton.transform as RectTransform;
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
        //商品被刷新/售出隐藏时收尾，避免Tooltip残留
        HideTooltip();
    }

    public void SetPlant(Plant p)
    {
        plant = p;
        UpdateInfos();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isShow) return; //已经显示过就不再刷新
        if (isSold) return;
        if (IsLockedByDisaster) return;   //缺货：不显示描述
        if (plant == null) return;
        if (!MainPlaying.Instance.ShowDescriptionUI) return;

        isShow = true;
        //和格子共用同一个全局Tooltip
        MainPlaying.Instance.Tooltip.Show(plant, ProductButton.transform as RectTransform);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HideTooltip();
    }

    private void HideTooltip()
    {
        if (!isShow) return;

        isShow = false;
        MainPlaying.Instance?.Tooltip?.HideIfOwner(plant);
    }

    public void UpdateInfos()
    {
        //缺货被锁：显示成已售出，但**不真的写 isSold**，灾难结束后能自动恢复
        if (!isSold && IsLockedByDisaster)
        {
            Name.text = "已售出";
            Grow.text = "";
            Coin.text = "";
            Price.text = "";
            HideTooltip();
            ProductButton.interactable = false;

            //缺货的格子也不显示稀有度边框
            RarityBorder.Hide((RectTransform)transform);
            return;
        }

        if(!isSold)
        {
            int price = MainPlaying.Instance.Shop.GetShopPrice(plant.price, plant.rarity);

            Name.text = plant.name;
            Grow.text = plant.growthTime.ToString();
            Coin.text = $"+{plant.Coin}¥";
            Price.text = $"价格：{price}";

            //外框颜色 = 稀有度颜色
            RarityBorder.Apply((RectTransform)transform, plant.rarity);

            if (MainPlaying.Instance.coin < price || MainPlaying.Instance.GetEmptyCellCount() <= 0)
            {
                ProductButton.interactable = false;
            }
            else
            {
                ProductButton.interactable = true;
            }
        }
        else
        {
            Name.text = "已售出";
            Grow.text = "";
            Coin.text = "";
            Price.text = "";
            HideTooltip();
            ProductButton.interactable = false;

            //已售出的商品不再显示稀有度边框
            RarityBorder.Hide((RectTransform)transform);
        }
    }

    public void ProductOnClick()
    {
        var mp = MainPlaying.Instance;

        //缺货格子不可购买
        if (IsLockedByDisaster) return;

        int price = mp.Shop.GetShopPrice(plant.price, plant.rarity);

        if (mp.coin >= price && !isSold)
        {
            isSold = true;
            mp.coin -= price;

            //对局报告：买植物花费（按 ESC 取消时会撤销这笔）
            GameStats.AddPlantSpend(price);

            mp.Shop.shopTemPlant = plant;
            mp.Shop.isLooking = true;
            mp.TipsText.text = "请选择新植物的位置";

            //登记「买了但还没放下」的退款信息：按 ESC 取消时要把这笔钱退回来
            mp.Shop.RegisterPendingPurchase(this, price);

            mp.Shop.CloseShopButtonOnClick();
            mp.UpdateUIs();
            mp.Shop.UpdateAllProducts();
        }
    }
}
