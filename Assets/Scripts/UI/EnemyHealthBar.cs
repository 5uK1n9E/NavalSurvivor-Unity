using UnityEngine;
using UnityEngine.UI;

// 敌人/鱼雷通用头顶血条：挂在带 Image 的子物体上，自动寻找父级 Enemy 或 Torpedo
public class EnemyHealthBar : MonoBehaviour
{
    public Image fillImage;
    private Enemy enemy;
    private Torpedo torpedo;
    private Vector3 offset = new Vector3(0, 60f, 0);

    void Start()
    {
        enemy = GetComponentInParent<Enemy>();
        if (enemy != null)
        {
            // 根据敌人半径自动计算头顶高度
            offset = new Vector3(0, enemy.radius + 20f, 0);
        }
        else
        {
            torpedo = GetComponentInParent<Torpedo>();
            if (torpedo != null)
                offset = new Vector3(0, torpedo.radius + 14f, 0);
        }
    }

    void LateUpdate()
    {
        if (enemy != null)
        {
            if (!enemy.alive)
            {
                if (fillImage != null) fillImage.fillAmount = 0;
                return;
            }

            if (fillImage != null)
                fillImage.fillAmount = (float)enemy.hp / enemy.maxHp;

            transform.position = enemy.transform.position + offset;
            transform.rotation = Quaternion.identity;
        }
        else if (torpedo != null)
        {
            if (!torpedo.alive)
            {
                if (fillImage != null) fillImage.fillAmount = 0;
                return;
            }

            if (fillImage != null)
                fillImage.fillAmount = (float)torpedo.hp / torpedo.maxHp;

            transform.position = torpedo.transform.position + offset;
            transform.rotation = Quaternion.identity;
        }
    }
}
