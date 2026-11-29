// Bullet.cs
using System.Collections.Generic;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    // 所有当前活跃的子弹（CollisionSystem 遍历用）
    public static readonly System.Collections.Generic.List<Bullet> All = new();
    [Header("碰撞半径（默认 r=5）")]
    public float radius = 5f;

    // 运行时常量
    public float damage;
    public bool isPlayerBullet = true;

    // 运动状态
    private Vector2 velocity;
    private float life;                     // 剩余寿命（秒）
    private const float MaxLife = 200f / 60f;      // 玩家子弹寿命（秒）
    private const float EnemyMaxLife = 12f;        // 敌方子弹寿命（秒）：足够飞完全图

    // 追踪（敌方鱼雷用）：持续转向追踪玩家
    [Header("追踪（敌方鱼雷用）")]
    public bool isHoming = false;
    public float homingTurnRate = 150f;     // 转向速度（度/秒）
    public bool rotateToVelocity = false;   // 贴图随速度方向旋转（鱼雷等有方向贴图用）

    // 池化复用时恢复默认贴图（防止鱼雷贴图残留到普通子弹）
    private Sprite defaultSprite;

    void Awake()
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null) defaultSprite = sr.sprite;
    }

    // 穿透
    public int pierce = 0;                  // 剩余穿透次数
    public bool infinitePierce = false;     // 无限穿透标记
    public HashSet<int> hitIds = new();     // 已命中敌人的 UID（防重复伤害）
    public bool isRingBullet = false;

    public void Init(Vector2 pos, Vector2 dir, float speed, int dmg, bool isPlayer = true, float radius = 5f, int pierceCount = 0)
    {
        transform.position = new Vector3(pos.x, pos.y, 0f);
        velocity = dir.normalized * speed;
        damage = dmg;
        isPlayerBullet = isPlayer;
        this.radius = radius;   // 碰撞半径
        life = isPlayer ? MaxLife : EnemyMaxLife;   // 敌方弹幕需要更长寿命覆盖全图
        hitIds.Clear();
        isRingBullet = false;
        isHoming = false;
        homingTurnRate = 150f;
        rotateToVelocity = false;
        transform.rotation = Quaternion.identity;
        if (pierceCount == -1) infinitePierce = true;
        else { infinitePierce = false; pierce = pierceCount; }

        transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            if (defaultSprite != null) sr.sprite = defaultSprite; // 恢复默认贴图（防止鱼雷贴图残留）
            sr.color = isPlayer
                ? new Color(255f / 255f, 240f / 255f, 70f / 255f)    // C_BULLET
                : new Color(255f / 255f, 90f / 255f, 90f / 255f);    // C_ENEMY_B
        }
    }

    void Update()
    {
        // 追踪转向（敌方鱼雷）：朝玩家方向逐步修正速度方向，速率不变
        if (isHoming && !isPlayerBullet)
        {
            Player pl = GameManager.I != null ? GameManager.I.player : null;
            if (pl != null)
            {
                Vector2 toTarget = (Vector2)pl.transform.position - (Vector2)transform.position;
                if (toTarget.sqrMagnitude > 0.0001f)
                {
                    float curAng = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
                    float tgtAng = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg;
                    float nextAng = Mathf.MoveTowardsAngle(curAng, tgtAng, homingTurnRate * Time.deltaTime);
                    float rad = nextAng * Mathf.Deg2Rad;
                    velocity = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * velocity.magnitude;
                }
            }
        }

        // 移动（秒）
        transform.position += (Vector3)(velocity * Time.deltaTime);

        // 贴图随速度方向旋转（贴图默认朝向“上”，-90 对齐）
        if (rotateToVelocity && velocity.sqrMagnitude > 0.0001f)
        {
            float ang = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, ang - 90f);
        }

        // 寿命
        life -= Time.deltaTime;

        // 出屏 / 超时 → 回收
        // 敌方弹幕给更大的回收边距：彻底飞出玩家视野后再回收
        float margin = isPlayerBullet ? 20f : 120f;
        Vector3 p = transform.position;
        float halfW = GameConfig.W / 2f + margin;
        float halfH = GameConfig.H / 2f + margin;
        if (life <= 0f ||
            p.x < -halfW || p.x > halfW ||
            p.y < -halfH || p.y > halfH)
        {
            ReturnToPool();
        }
    }
    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    // 护盾反弹：把敌方子弹转化为玩家子弹（碎盾反击强化用）
    public void ReflectTo(Vector2 dir, int newDmg)
    {
        if (dir.sqrMagnitude < 0.0001f)
        {
            // 无目标时原路弹回
            dir = velocity.sqrMagnitude > 0.0001f ? -velocity.normalized : Vector2.up;
        }
        velocity = dir.normalized * velocity.magnitude;
        damage = newDmg;
        isPlayerBullet = true;
        isHoming = false;
        hitIds.Clear();
        pierce = 0;
        infinitePierce = false;
        isRingBullet = false;
        life = MaxLife;

        // 恢复默认贴图与玩家子弹配色
        transform.rotation = Quaternion.identity;
        transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            if (defaultSprite != null) sr.sprite = defaultSprite;
            sr.color = new Color(255f / 255f, 240f / 255f, 70f / 255f);
        }
    }

    void ReturnToPool()
    {
        if (BulletPool.I != null)
            BulletPool.I.Recycle(this);
        else
            Destroy(gameObject);
    }
}