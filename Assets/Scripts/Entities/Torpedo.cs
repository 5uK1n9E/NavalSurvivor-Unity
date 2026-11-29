// Torpedo.cs
// 潜水艇 Boss 发射的追踪鱼雷：独立 HP 的可摧毁单位（不进 Enemy.All，不影响波次推进）。
// 玩家子弹可将其击落（CollisionSystem 判定），撞到玩家则自爆造成伤害。
// 血条：在 prefab 上挂小怪同款 EnemyHealthBar 即可（已兼容 Torpedo）。
using System.Collections.Generic;
using UnityEngine;

public class Torpedo : MonoBehaviour
{
    // 所有当前活跃的鱼雷（CollisionSystem 遍历用）
    public static readonly List<Torpedo> All = new();

    [Header("碰撞半径")]
    public float radius = 16f;

    [Header("运行时状态")]
    public int hp = 30;
    public int maxHp = 30;
    public bool alive = true;
    public int dmg = 5;

    [Header("贴图朝向偏移（度，贴图朝上用 90）")]
    public float spriteForwardOffsetDegrees = 90f;

    private Vector2 velocity;
    private float turnRate = 150f;   // 追踪转向速度（度/秒）
    private float life = 20f;        // 剩余寿命（秒）

    // 由潜水艇 Boss 调用初始化
    public void Init(Vector2 pos, Vector2 dir, float speed, float turn, int damage, int health, float torpRadius, float maxLife)
    {
        transform.position = new Vector3(pos.x, pos.y, 0f);
        velocity = dir.normalized * speed;
        turnRate = turn;
        dmg = damage;
        hp = maxHp = Mathf.Max(1, health);
        radius = torpRadius;
        life = maxLife;
        alive = true;
        AutoScaleSprite();
    }

    void Update()
    {
        if (!alive) return;
        float dt = Time.deltaTime;

        // 追踪转向：朝玩家方向逐步修正速度方向，速率不变
        Player pl = GameManager.I != null ? GameManager.I.player : null;
        if (pl != null)
        {
            Vector2 toTarget = (Vector2)pl.transform.position - (Vector2)transform.position;
            if (toTarget.sqrMagnitude > 0.0001f)
            {
                float curAng = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
                float tgtAng = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg;
                float nextAng = Mathf.MoveTowardsAngle(curAng, tgtAng, turnRate * dt);
                float rad = nextAng * Mathf.Deg2Rad;
                velocity = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * velocity.magnitude;
            }
        }

        // 移动
        transform.position += (Vector3)(velocity * dt);

        // 贴图随速度方向旋转（贴图朝上用 -90 对齐）
        float ang = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, ang - 90f + (spriteForwardOffsetDegrees - 90f));

        // 寿命 / 出屏回收
        life -= dt;
        Vector3 p = transform.position;
        float halfW = GameConfig.W / 2f + 150f;
        float halfH = GameConfig.H / 2f + 150f;
        if (life <= 0f || p.x < -halfW || p.x > halfW || p.y < -halfH || p.y > halfH)
        {
            alive = false;
            Destroy(gameObject); // 悄无声息地消失（不爆炸）
        }
    }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    // 被玩家子弹/烈焰命中
    public void Hurt(int damage)
    {
        if (!alive) return;
        hp -= Mathf.Max(1, damage);
        if (hp <= 0) Die(true);
    }

    // 撞到玩家自爆（由 CollisionSystem 调用）
    public void ExplodeOnPlayer()
    {
        if (!alive) return;
        Player p = GameManager.I != null ? GameManager.I.player : null;
        if (p != null) p.Hurt(dmg);
        Die(true);
    }

    void Die(bool withExplosion)
    {
        if (!alive) return;
        alive = false;

        if (withExplosion)
        {
            // 小型爆炸粒子（橙色）
            for (int i = 0; i < 6; i++)
            {
                ParticlePool.Spawn(
                    transform.position + (Vector3)(Random.insideUnitCircle * radius * 0.6f),
                    Random.insideUnitCircle * 140f,
                    0.9f, Random.Range(0.2f, 0.35f), Random.Range(8f, 14f), 0f,
                    new Color(1f, 0.6f, 0.15f, 1f),
                    new Color(1f, 0.2f, 0f, 0f),
                    55);
            }
        }

        Destroy(gameObject);
    }

    void AutoScaleSprite()
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr == null || sr.sprite == null) return;

        Vector2 size = sr.sprite.bounds.size;
        float maxSide = Mathf.Max(size.x, size.y);
        if (maxSide > 0.001f)
        {
            // 视觉尺寸 = 碰撞圈直径 × 倍率（比碰撞圈大，便于看清与瞄准）
            float target = radius * 2f * GameConfig.SubTorpedoVisualScaleMult;
            float s = target / maxSide;
            transform.localScale = new Vector3(s, s, 1f);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
