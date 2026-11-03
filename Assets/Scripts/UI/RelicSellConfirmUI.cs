using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 遗物回收确认面板：点击遗物后先弹这里，确认了才真的回收，防误触
/// </summary>
public class RelicSellConfirmUI : MonoBehaviour
{
    public Text TipText;

    /// <summary>
    /// 弹出确认面板
    /// </summary>
    public void Show(Relic relic)
    {
        if (relic == null) return;

        TipText.text = $"确定回收{relic.name}？\n回收价格：{relic.SellRewardText}";
        gameObject.SetActive(true);
        transform.SetAsLastSibling();   //保证盖在其他UI上面
    }

    /// <summary>
    /// 关闭确认面板
    /// </summary>
    public void Hide()
    {
        gameObject.SetActive(false);
    }

    /// <summary>
    /// 确认回收
    /// </summary>
    public void ConfirmOnClick()
    {
        Hide();
        MainPlaying.Instance.ConfirmSellRelic();
    }

    /// <summary>
    /// 取消回收
    /// </summary>
    public void CancelOnClick()
    {
        Hide();
        MainPlaying.Instance.CancelSellRelic();
    }
}
