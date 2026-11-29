// CardView.cs
// 卡牌模板 prefab 的视图引用组件：替代 transform.Find("Title"/"Desc") 字符串查找。
// 用法：把本组件挂在卡牌模板 prefab 根节点，并在 Inspector 中拖入 Title / Desc 两个 Text。
// 未配置时 CardSelectionUI 会自动回退到原来的 transform.Find 查找，行为不变。
using UnityEngine;
using UnityEngine.UI;

public class CardView : MonoBehaviour
{
    public Text titleText;
    public Text descText;
}
