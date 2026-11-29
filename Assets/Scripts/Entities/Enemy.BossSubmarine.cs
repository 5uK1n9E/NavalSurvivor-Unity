// Enemy.BossSubmarine.cs
// Boss：潜水艇（typeKey == "boss_submarine"）
// 行为：常态潜伏（半透明 + 不可被攻击），在玩家周边保持距离并不停变换位置；
//       周期上浮进入可被攻击窗口：先红线预警并发射高伤害激光（贯穿全图），
//       随后窗口内持续发射追踪鱼雷（低伤害）与环形弹幕（普通伤害），窗口结束重新下潜。
//       潜伏期间仍以较低频率发射追踪鱼雷保持压制。
using UnityEngine;

public partial class Enemy
{
    [Header("boss_submarine：炮位/激光器")]
    public Transform subLaserOrigin;    // 潜望镜激光发射器（未配置时用自身位置）
    public Transform subTorpedoTube;    // 鱼雷发射管（未配置时用自身位置）

    [Header("boss_submarine：鱼雷预制体")]
    public GameObject torpedoPrefab;    // 鱼雷单位（挂 Torpedo 组件）；未配置时回退为子弹式鱼雷

    // 潜水艇潜伏状态（潜伏时不可被子弹命中，独立于海怪的 isHidden）
    public bool subHidden = false;

    private enum BossSubState { Submerged, SurfaceWarn, Attack }
    private BossSubState subState = BossSubState.Submerged;
    private float subStateTimer = 0f;

    // 环绕机动：当前环绕方向（+1 / -1）与换向计时
    private float subOrbitDir = 1f;
    private float subOrbitDirTimer = 0f;

    // 攻击冷却（鱼雷 / 弹幕）
    private float subTorpedoCd = 0f;
    private float subBarrageCd = 0f;

    // 激光：预警/发射期间冻结方向与起点（不再跟随玩家）
    private Vector2 subLaserDirFixed = Vector2.up;
    private Vector2 subLaserOriginFixed = Vector2.zero;
    private LineRenderer subLaserLine;

    // SetupStats 调用：boss_submarine 初始状态与计数
    void SetupBossSubmarineState()
    {
        if (typeKey != "boss_submarine") return;

        if (!countedAsBossSubmarine)
        {
            ActiveBossSubmarines++;
            countedAsBossSubmarine = true;
        }

        subState = BossSubState.Submerged;
        subHidden = true;
        // 首次潜伏稍短，让玩家更快见到第一次上浮攻击
        subStateTimer = GameConfig.SubSubmergeDuration * Random.Range(0.55f, 0.85f);

        subOrbitDir = Random.value < 0.5f ? 1f : -1f;
        subOrbitDirTimer = GameConfig.SubOrbitDirChangeInterval;

        subTorpedoCd = GameConfig.SubTorpedoHiddenInterval;
        subBarrageCd = 0f;

        // 激光线先销毁，避免复用旧状态
        if (subLaserLine != null)
        {
            Destroy(subLaserLine.gameObject);
            subLaserLine = null;
        }

        ApplySubHiddenVisual();
    }

    void ApplySubHiddenVisual()
    {
        if (typeKey != "boss_submarine") return;

        var sr = GetComponent<SpriteRenderer>();
        if (sr == null) return;

        Color c = sr.color;
        c.a = subHidden ? GameConfig.SubHiddenAlpha : 1f;
        sr.color = c;
    }

    void BossSubmarineUpdate(Vector2 playerPos, Vector2 dirToPlayer, float dist, float jammingMult)
    {
        float dt = Time.deltaTime;

        // ====================== 移动：环绕玩家保持距离，不停变换位置 ======================
        // 径向纠偏（保持在 minR~maxR 之间） + 切向环绕（周期换向）
        float minR = GameConfig.SubMinOrbitDist;
        float maxR = GameConfig.SubMaxOrbitDist;
        float midR = (minR + maxR) * 0.5f;
        float halfR = (maxR - minR) * 0.5f;
        float radialForce = halfR > 0.001f ? Mathf.Clamp((dist - midR) / halfR, -1f, 1f) : 0f;

        // 换向计时：制造“不停变换位置”的不可预测机动
        subOrbitDirTimer -= dt;
        if (subOrbitDirTimer <= 0f)
        {
            subOrbitDir = -subOrbitDir;
            subOrbitDirTimer = GameConfig.SubOrbitDirChangeInterval * Random.Range(0.7f, 1.3f);
        }

        Vector2 tangential = new Vector2(-dirToPlayer.y, dirToPlayer.x) * subOrbitDir;
        Vector2 moveDir = dirToPlayer * radialForce + tangential;
        if (moveDir.sqrMagnitude < 0.0001f) moveDir = tangential;
        moveDir.Normalize();

        // 激光预警期间停在原地蓄力（激光方向/起点已冻结），给玩家躲避时间
        if (subState != BossSubState.SurfaceWarn)
        {
            // 上浮攻击窗口内减速，给玩家输出机会；潜伏时更快
            float stateSpeedMult = subHidden ? GameConfig.SubHiddenMoveSpeedMult : 0.65f;
            float finalSpeed = speed * stateSpeedMult * jammingMult;

            Vector3 desired = transform.position + (Vector3)(moveDir * finalSpeed * dt);
            desired.x = Mathf.Clamp(desired.x, -GameConfig.W / 2f + radius, GameConfig.W / 2f - radius);
            desired.y = Mathf.Clamp(desired.y, -GameConfig.H / 2f + radius, GameConfig.H / 2f - radius);
            transform.position = desired;

            // 贴图朝向移动方向
            float angleRad = Mathf.Atan2(moveDir.y, moveDir.x);
            transform.rotation = Quaternion.Euler(0f, 0f, angleRad * Mathf.Rad2Deg + spriteForwardOffsetDegrees);
        }

        // ====================== 攻击状态机 ======================
        subStateTimer -= dt;

        if (subState == BossSubState.Submerged)
        {
            // 潜伏压制：低频追踪鱼雷
            subTorpedoCd -= dt;
            if (subTorpedoCd <= 0f)
            {
                subTorpedoCd = GameConfig.SubTorpedoHiddenInterval;
                FireSubTorpedo(dirToPlayer, jammingMult);
            }

            if (subStateTimer <= 0f)
            {
                // 上浮：进入可被攻击窗口，先红线预警激光
                subState = BossSubState.SurfaceWarn;
                subHidden = false;
                ApplySubHiddenVisual();
                subStateTimer = GameConfig.SubSurfaceWarnDuration;

                // 冻结激光方向与起点
                subLaserDirFixed = dirToPlayer.sqrMagnitude < 0.0001f ? Vector2.up : dirToPlayer.normalized;
                subLaserOriginFixed = GetSubLaserPos();

                EnsureSubLaserLine();

                // 预警线更细、半透明红色
                subLaserLine.startWidth = GameConfig.SubLaserThickness * 0.35f;
                subLaserLine.endWidth = GameConfig.SubLaserThickness * 0.18f;
                subLaserLine.startColor = new Color(1f, 0.2f, 0.2f, 0.55f);
                subLaserLine.endColor = new Color(1f, 0.2f, 0.2f, 0.55f);
                UpdateSubLaserLine();

                // 上浮水花特效（提示玩家输出窗口开启）
                SpawnSubSurfaceSplash();
            }
        }
        else if (subState == BossSubState.SurfaceWarn)
        {
            // 预警阶段：激光方向/起点在进入预警时已冻结，不再跟随玩家（给躲避时间）

            if (subStateTimer <= 0f)
            {
                // 发射激光：结算一次高伤害（玩家 + 波及其它敌人），随后进入攻击窗口
                int laserDmg = Mathf.RoundToInt(dmg * GameConfig.SubLaserDmgMult);
                ApplySubLaserDamage(subLaserOriginFixed, subLaserDirFixed, GameConfig.SubLaserRange, laserDmg);

                // 激光线更粗、更亮
                if (subLaserLine != null)
                {
                    subLaserLine.startWidth = GameConfig.SubLaserThickness * 0.9f;
                    subLaserLine.endWidth = GameConfig.SubLaserThickness * 0.45f;
                    subLaserLine.startColor = new Color(1f, 0.05f, 0.05f, 0.9f);
                    subLaserLine.endColor = new Color(1f, 0.05f, 0.05f, 0.9f);
                    UpdateSubLaserLine();
                    Destroy(subLaserLine.gameObject, GameConfig.SubLaserFireVisualDur);
                    subLaserLine = null;
                }

                subState = BossSubState.Attack;
                subStateTimer = GameConfig.SubAttackDuration;
                subTorpedoCd = 0f;   // 立刻来一发鱼雷
                subBarrageCd = 0.4f; // 弹幕稍缓起手
            }
        }
        else if (subState == BossSubState.Attack)
        {
            // 追踪鱼雷（低伤害）
            subTorpedoCd -= dt;
            if (subTorpedoCd <= 0f)
            {
                subTorpedoCd = GameConfig.SubTorpedoInterval;
                FireSubTorpedo(dirToPlayer, jammingMult);
            }

            // 环形弹幕（普通伤害）
            subBarrageCd -= dt;
            if (subBarrageCd <= 0f)
            {
                subBarrageCd = GameConfig.SubBarrageInterval;
                FireSubBarrage(jammingMult);
            }

            if (subStateTimer <= 0f)
            {
                // 窗口结束：重新下潜（不可被攻击）
                subState = BossSubState.Submerged;
                subHidden = true;
                ApplySubHiddenVisual();
                subStateTimer = GameConfig.SubSubmergeDuration;
                subTorpedoCd = GameConfig.SubTorpedoHiddenInterval;

                SpawnSubSurfaceSplash(); // 下潜水花
            }
        }
    }

    // 激光发射位置（未配置炮位时用自身中心）
    Vector2 GetSubLaserPos()
    {
        return subLaserOrigin != null ? (Vector2)subLaserOrigin.position : (Vector2)transform.position;
    }

    void EnsureSubLaserLine()
    {
        if (subLaserLine != null) return;

        GameObject go = new GameObject("SubLaserLine");
        subLaserLine = go.AddComponent<LineRenderer>();
        subLaserLine.positionCount = 2;
        subLaserLine.useWorldSpace = true;
        subLaserLine.material = LineMat;
        subLaserLine.sortingOrder = 40;
    }

    void UpdateSubLaserLine()
    {
        if (subLaserLine == null) return;

        Vector2 end = subLaserOriginFixed + subLaserDirFixed * GameConfig.SubLaserRange;
        subLaserLine.SetPosition(0, new Vector3(subLaserOriginFixed.x, subLaserOriginFixed.y, 0f));
        subLaserLine.SetPosition(1, new Vector3(end.x, end.y, 0f));
    }

    // 激光伤害：命中玩家（高伤害）并波及路径上的其它敌人（与武装军舰激光一致）
    void ApplySubLaserDamage(Vector2 origin, Vector2 dir, float range, int laserDmg)
    {
        Vector2 nDir = dir;
        if (nDir.sqrMagnitude < 0.0001f) return;
        nDir.Normalize();

        float halfTh = GameConfig.SubLaserThickness * 0.5f;

        // 玩家判定：点到线段的垂直距离
        Player p = GameManager.I != null ? GameManager.I.player : null;
        if (p != null)
        {
            Vector2 ppos = p.transform.position;
            Vector2 rel = ppos - origin;
            float t = Vector2.Dot(rel, nDir);
            if (t >= 0f && t <= range)
            {
                Vector2 closest = origin + nDir * t;
                float perp = Vector2.Distance(ppos, closest);
                if (perp <= halfTh + p.radius)
                    p.Hurt(laserDmg);
            }
        }

        // 波及其它敌人（Hurt 销毁延迟到帧末，遍历期间 All 不会被修改，无需拷贝）
        foreach (var e in All)
        {
            if (e == this || !e.alive) continue;

            Vector2 epos = e.transform.position;
            Vector2 rel = epos - origin;
            float t = Vector2.Dot(rel, nDir);
            if (t < 0f || t > range) continue;

            Vector2 closest = origin + nDir * t;
            float perp = Vector2.Distance(epos, closest);
            if (perp <= halfTh + e.radius)
                e.Hurt(laserDmg);
        }
    }

    // 鱼雷贴图（Resources/torpedo，可选）：懒加载缓存；找不到时回退为橙色圆弹
    private static Sprite cachedTorpedoSprite;
    private static bool torpedoSpriteSearched = false;
    static Sprite TorpedoSprite
    {
        get
        {
            if (!torpedoSpriteSearched)
            {
                torpedoSpriteSearched = true;
                cachedTorpedoSprite = Resources.Load<Sprite>("torpedo");
            }
            return cachedTorpedoSprite;
        }
    }

    // 追踪鱼雷：低伤害、速度较慢但会持续追踪玩家；独立 HP 可被玩家子弹摧毁
    void FireSubTorpedo(Vector2 dirToPlayer, float jammingMult)
    {
        Vector2 from = subTorpedoTube != null ? (Vector2)subTorpedoTube.position : (Vector2)transform.position;

        int tDmg = Mathf.Max(1, Mathf.RoundToInt(dmg * GameConfig.SubTorpedoDmgMult));
        float tSpd = bulletSpeed * GameConfig.SubTorpedoSpeedMult * jammingMult;

        // 优先使用鱼雷预制体（独立血条、可摧毁）
        if (torpedoPrefab != null)
        {
            GameObject obj = Instantiate(torpedoPrefab, new Vector3(from.x, from.y, 0f), Quaternion.identity);
            Torpedo torp = obj.GetComponent<Torpedo>();
            if (torp != null)
            {
                // 鱼雷血量随波次轻度成长
                int tHp = Mathf.Max(1, Mathf.RoundToInt(GameConfig.SubTorpedoHp * (1f + spawnedWave * GameConfig.WaveHpPerWave)));
                torp.Init(from, dirToPlayer, tSpd, GameConfig.SubTorpedoTurnRate, tDmg, tHp,
                    GameConfig.SubTorpedoRadius, GameConfig.SubTorpedoLife);
            }
            return;
        }

        // 回退：未配置鱼雷预制体时使用子弹式鱼雷（无独立血条、不可被摧毁）
        if (BulletPool.I == null) return;

        Bullet t = BulletPool.I.Spawn(from, dirToPlayer, tSpd, tDmg, isPlayer: false, radius: bulletSize + 2f);
        if (t == null) return;

        t.isHoming = true;
        t.homingTurnRate = GameConfig.SubTorpedoTurnRate;

        var sr = t.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            Sprite tsp = TorpedoSprite;
            if (tsp != null)
            {
                // 使用鱼雷贴图：白色（不染橙色）+ 随速度方向旋转
                sr.sprite = tsp;
                sr.color = Color.white;
                t.rotateToVelocity = true;

                // 归一化缩放：最长边映射到碰撞圈附近（略大便于看清）
                Vector2 size = tsp.bounds.size;
                float maxSide = Mathf.Max(size.x, size.y);
                if (maxSide > 0.001f)
                {
                    float s = (t.radius * 2f * 2.2f) / maxSide;
                    t.transform.localScale = new Vector3(s, s, 1f);
                }
            }
            else
            {
                // 无贴图回退：橙色圆弹区分普通红色弹幕，便于玩家识别“追踪弹”
                sr.color = new Color(1f, 0.72f, 0.25f);
            }
        }
    }

    // 环形弹幕：以自身为中心一圈（普通伤害）
    void FireSubBarrage(float jammingMult)
    {
        if (BulletPool.I == null) return;

        int bDmg = Mathf.Max(1, Mathf.RoundToInt(dmg * GameConfig.SubBarrageDmgMult));
        float bSpd = bulletSpeed * jammingMult;
        int count = Mathf.Max(3, GameConfig.SubBarrageCount);

        float baseAngle = Random.Range(0f, Mathf.PI * 2f);
        for (int i = 0; i < count; i++)
        {
            float ang = baseAngle + i * (Mathf.PI * 2f / count);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            BulletPool.I.Spawn(transform.position, dir, bSpd, bDmg, isPlayer: false, radius: bulletSize);
        }
    }

    // 上浮/下潜水花（白蓝色粒子提示状态切换）
    void SpawnSubSurfaceSplash()
    {
        for (int i = 0; i < 8; i++)
        {
            ParticlePool.Spawn(
                transform.position + (Vector3)(Random.insideUnitCircle * radius * 0.8f),
                Random.insideUnitCircle * 120f + Vector2.up * 40f,
                0.88f, Random.Range(0.3f, 0.5f), Random.Range(10f, 18f), 0f,
                new Color(0.7f, 0.9f, 1f, 0.9f),
                new Color(0.4f, 0.7f, 1f, 0f),
                55);
        }
    }
}
