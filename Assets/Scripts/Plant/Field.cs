using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Field : MonoBehaviour
{
    public Button fieldButton;
    public int x;
    public int y;

    private void Start()
    {
        UpdateUI();
    }

    public void UpdateUI()
    {
        fieldButton.interactable = MainPlaying.Instance.Shop.isLooking;
    }

    public void FieldButtonOnClick()
    {
        var mp = MainPlaying.Instance;

        //除草剂选择模式下点到空地：取消选择（不浪费除草剂），也不顺手把待放的植物种下去
        if (mp.Shop.isHerbicideTime)
        {
            mp.Shop.CancelHerbicideSelection();
            return;
        }

        mp.Shop.isLooking = false;
        mp.TipsText.text = "";
        mp.PlantAt(mp.Shop.shopTemPlant, x: x, y: y);

        //植物已经放下了：清掉待退款记录（ESC 不能再把钱退回来）
        mp.Shop.ClearPendingPurchase();

        mp.Shop.ShopButtonOnClick();
    }
}
