// Enemy.Supply.cs
// 精英：补给舰（typeKey == "supply"）—— 范围治疗友军并解除燃烧
using UnityEngine;

public partial class Enemy
{
    // 补给舰治疗计时
    private float supplyHealTimer = 0f;

    void SupplyHealUpdate()
    {
        supplyHealTimer -= Time.deltaTime;
        if (supplyHealTimer > 0f) return;

        supplyHealTimer = GameConfig.SupplyHealInterval;

        int healAmount = Mathf.RoundToInt(dmg * GameConfig.SupplyHealDmgMult);
        // 治疗只增加 hp，不会修改 All 列表，直接遍历即可（原拷贝是为了防枚举器异常）
        foreach (var e in All)
        {
            if (e == this || !e.alive) continue;

            float dd = Vector2.Distance(transform.position, e.transform.position);
            if (dd <= GameConfig.SupplyHealRadius + e.radius)
            {
                float beforeHp = e.hp;
                bool hadBurn = e.burnTimer > 0f;

                e.hp = Mathf.Min(e.maxHp, e.hp + healAmount);

                // 解除异常状态：目前主要是燃烧
                if (hadBurn)
                {
                    e.burnTimer = 0f;
                    e.burnTickAcc = 0f;
                }

                // 回血特效：只要发生实际回血，或解除燃烧，就显示一次
                bool didHeal = e.hp > beforeHp;
                if (didHeal || hadBurn)
                {
                    SpawnSupplyHealEffect(e.transform.position);
                }
            }
        }
    }

    void SpawnSupplyHealEffect(Vector2 pos)
    {
        ParticlePool.Spawn(
            pos,
            Random.insideUnitCircle * 50f + Vector2.up * 30f,
            0.86f, 0.4f, 8f, 26f,
            new Color(0.25f, 1f, 0.4f, 1f),
            new Color(0.25f, 1f, 0.4f, 0f),
            65);
    }
}
