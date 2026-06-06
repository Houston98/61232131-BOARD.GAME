using UnityEngine;
using UnityEngine.UI;

public class PlayerUIItem : MonoBehaviour
{
    public Image playerIcon;   // 角色圖片
    public Text nameText;      // 玩家名稱文字
    public Text moneyText;     // 顯示金錢的文字
    public GameObject arrow;   // 指示箭頭 (設為 GameObject 方便開關)
    public GameObject eliminateImage; // 用來放破產時的 X 圖案
}