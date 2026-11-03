using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 「结束今天」二次确认面板<br/>
/// 只在<b>今天就是收租日、而且金币不够交今天这笔租金</b>时弹出：<br/>
/// 这时点「确定」会真的结束今天（随后在 OneDayEnd 里判定失败），点「取消」留在今天。
/// </summary>
public class EndDayConfirmUI : MonoBehaviour
{
    public Text TipText;

    /// <summary>
    /// 弹出面板<br/>
    /// requireCoin / currentCoin 只用于第二行的数字提示，传负数就不显示
    /// </summary>
    public void Show(int requireCoin = -1, int currentCoin = -1)
    {
        if (TipText != null)
        {
            string tip = "不够缴纳租金，是否要结束今天？";

            if (requireCoin >= 0 && currentCoin >= 0)
            {
                tip += $"\n（需要{requireCoin}，当前{currentCoin}）";
            }

            TipText.text = tip;
        }

        gameObject.SetActive(true);
        transform.SetAsLastSibling();   //盖在其他 UI 上面
    }

    /// <summary>关闭面板</summary>
    public void Hide()
    {
        gameObject.SetActive(false);
    }

    /// <summary>点「结束今天」：真的结算这一天</summary>
    public void ConfirmOnClick()
    {
        Hide();
        MainPlaying.Instance?.DoEndDay();
    }

    /// <summary>点「取消」：留在今天</summary>
    public void CancelOnClick()
    {
        Hide();
    }
}
