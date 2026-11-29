// Player.cs
using UnityEngine;
using System.Collections.Generic;

public class Player : MonoBehaviour
{
    [Header("耐久 / 分数（运行时只读）")]
    public float dur;
    public float invincibleTimer = 0f;
    public int kills = 0;
    public int score = 0;

    [Header("碰撞半径")]
    public float radius = 36f;

    [Header("贴图朝向偏移（度）")]
    public float spriteForwardOffsetDegrees = 90f;

    [Header("燃料")]
    public float fuel;

    [Header("临时道具状态")]
    public float strengthenTimer = 0f;   // 双发持续时间
    public float fireRateBoostTimer = 0f; // 射速提升持续时间
    public float jammingTimer = 0f; // 减速时间

    [Header("强化属性")]
    public int maxDurBonus = 0;
    public int dmgBonus = 0;
    public float fireRateBonus = 0f;
    public float fuelSaveBonus = 0f;
    public float moveSpdBonus = 0f;
    public int armorBonus = 0;
    public int bulletSizeBonus = 0;
    public int playerSizeBonus = 0;
    public float enemyBulletSlowBonus = 0f;

    [Header("海怪boss：玩家减速")]
    public float playerSlowTimer = 0f; // 秒
    public float playerSlowMult = 1f;  // 速度倍率
    public int pierceStack = 0;
    public int burnStack = 0;
    public int chainStack = 0;
    public int heavyArmorStack = 0;
    public float heavyArmorSpdPenalty = 0f;
    public int collisionDamageStack = 0;
    public int deathRingStack = 0;
    public int missileShuntStack = 0;
    public int counterStrikeStack = 0;
    public int lifestealStack = 0;
    public int fullHpPowerStack = 0;
    public int autoAimStack = 0;
    public int bombardmentStack = 0;
    public bool bloodOathPending = false;
    public int bloodOathKills = 0;
    public int bloodOathCompleted = 0;
    public int overloadReactionStack = 0;
    public int bombardmentModeStack = 0;
    public int volleyProtocolStack = 0;
    public int bloodlustStack = 0;
    public int shieldChargeStack = 0;
    public float shieldChargeTimer = 0f;
    public int reviveStack = 0;
    public bool reviveUsed = false;
    public int fireBreathStack = 0;
    public float fireBreathCd = 0f;
    public bool shieldActive = false;

    [Header("新强化：巨舰弱点/烈焰增幅/碎盾反击/烈焰扩散")]
    public int bossWeakenStack = 0;        // 蓝色：Boss 初始血量 -2%/层（上限 50%）
    public int fireBreathDmgStack = 0;     // 蓝色：烈焰喷射伤害提升（需金色烈焰喷射前置）
    public int shieldReflectStack = 0;     // 紫色：护盾破碎反弹附近敌弹，受伤加深
    public int fireBreathSpreadStack = 0;  // 紫色：烈焰喷射频率/范围增大，伤害降低（需前置）

    private static Sprite cachedCircleSprite;
    private GameObject shieldVisual;
    public float fireBreathVisualTimer = 0f; // 喷射计时器
    // 特效用圆
    public static Sprite GetCircleSprite()
    {
        if (cachedCircleSprite == null)
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size);
            Vector2 center = new Vector2(size / 2f, size / 2f);
            float radius = size / 2f;
            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    if (dist < radius)
                    {
                        float alpha = Mathf.Clamp01((radius - dist) / 4f);
                        tex.SetPixel(x, y, new Color(1, 1, 1, alpha));
                    }
                    else tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            cachedCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
        return cachedCircleSprite;
    }

    // 玩家朝向
    private float angle = Mathf.PI / 2f;

    // 调试 HUD 显示
    private bool sprinting = false;
    private bool moving = false;

    // 射击相关
    private float shootCd = 0f;      // 射击冷却（秒）
    private int bcount = 1;          // 基础弹数
    private Camera cam;

    void Start()
    {
        fuel = GameConfig.MaxFuel;
        AutoScaleSprite();
        cam = Camera.main;
        dur = GameConfig.MaxDur;
        if (GameManager.I != null) GameManager.I.player = this;
        // 注意：体型缩放由 UpgradeManager（目标缩小/重型装甲）直接修改 radius，
        // 此处的 radius 保持初始碰撞半径即可。

        shieldVisual = new GameObject("ShieldVisual");
        shieldVisual.transform.SetParent(transform);
        shieldVisual.transform.localPosition = Vector3.zero;
        SpriteRenderer shieldSr = shieldVisual.AddComponent<SpriteRenderer>();
        shieldSr.sprite = GetCircleSprite();
        shieldSr.color = new Color(0.3f, 0.7f, 1f, 0.4f);
        shieldSr.sortingOrder = 15;
        shieldVisual.SetActive(false);
    }

    void Update()
    {
        // 移动输入
        float dx = 0f, dy = 0f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) dy += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) dy -= 1f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) dx -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) dx += 1f;

        moving = (dx != 0f || dy != 0f);
        sprinting = Input.GetKey(KeyCode.Space) && moving;

        if (playerSlowTimer > 0f)
            playerSlowTimer -= Time.deltaTime;

        // 移动
        if (moving)
        {
            Vector2 dir = new Vector2(dx, dy).normalized;
            float baseSpeed = sprinting ? GameConfig.PlayerSprintSpeed : GameConfig.PlayerSpeed;
            float speed = Mathf.Max(10f, baseSpeed + moveSpdBonus * 60f - heavyArmorSpdPenalty * 60f);
            if (playerSlowTimer > 0f) speed *= playerSlowMult;
            speed = Mathf.Max(10f, speed);
            transform.position += (Vector3)(dir * speed * Time.deltaTime);
            angle = Mathf.Atan2(dir.y, dir.x);
        }

        // 燃料
        bool fuelFree = (shieldActive && shieldChargeStack > 0);
        if (!fuelFree)
        {
            float rate = sprinting ? GameConfig.FuelCostSprintPerSecond : GameConfig.FuelCostPerSecond;
            rate = rate * (1f - (fuelSaveBonus / 100f));

            // Boss 期间进一步降低燃料消耗（含航母）
            if (Enemy.HasActiveAnyBoss)
                rate *= GameConfig.BossFuelCostMult;

            fuel = Mathf.Max(0f, fuel - rate * Time.deltaTime);
        }

        // 燃料耗尽后：缓慢扣除耐久 dur（不立刻失败）
        if (fuel <= 0f && !fuelFree)
        {
            dur = Mathf.Max(0f, dur - GameConfig.FuelDepletedDurDrainPerSecond * Time.deltaTime);
        }

        // 临时道具计时
        if (strengthenTimer > 0f) strengthenTimer -= Time.deltaTime;
        if (fireRateBoostTimer > 0f) fireRateBoostTimer -= Time.deltaTime;


        // 特效生成

        // 护盾显示与脉动
        if (shieldVisual != null)
        {
            shieldVisual.SetActive(shieldActive);
            if (shieldActive)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.05f;
                float targetDiameter = radius * 0.5f;
                shieldVisual.transform.localScale = Vector3.one * targetDiameter * pulse;
            }
        }

        // 双发
        if (strengthenTimer > 0f && Random.value < 0.5f)
        {
            ParticlePool.Spawn(
                transform.position + (Vector3)(Random.insideUnitCircle * radius),
                Random.insideUnitCircle * 80f, // 往外飞
                0.9f, 0.4f, 8f, 0f,
                new Color(0.8f, 0.2f, 1f, 0.8f),
                new Color(0.8f, 0.2f, 1f, 0f),
                60);
        }

        // 射速
        if (fireRateBoostTimer > 0f && Random.value < 0.5f)
        {
            ParticlePool.Spawn(
                transform.position + (Vector3)(Random.insideUnitCircle * radius),
                Random.insideUnitCircle * 100f,
                0.9f, 0.3f, 6f, 0f,
                new Color(1f, 0.9f, 0.1f, 1f),
                new Color(1f, 0.9f, 0.1f, 0f),
                60);
        }

        // 烈焰喷射
        if (fireBreathStack > 0)
        {
            fireBreathCd -= Time.deltaTime;

            // 触发伤害和视觉计时器
            if (fireBreathCd <= 0f && (Enemy.All.Count > 0 || Torpedo.All.Count > 0))
            {
                // 烈焰扩散：冷却缩短（有下限）
                float cd = 3f;
                if (fireBreathSpreadStack > 0)
                    cd = Mathf.Max(GameConfig.FireBreathSpreadCdMin,
                        cd * (1f - GameConfig.FireBreathSpreadCdReducePerStack * fireBreathSpreadStack));
                fireBreathCd = cd;
                fireBreathVisualTimer = 0.4f; // ★ 视觉持续喷 0.4 秒

                Vector2 forward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

                // 烈焰扩散：范围与半角增大
                float range = GameConfig.FireBreathRange + fireBreathSpreadStack * GameConfig.FireBreathSpreadRangePerStack;
                float halfAngle = GameConfig.FireBreathHalfAngle + fireBreathSpreadStack * GameConfig.FireBreathSpreadAnglePerStack;

                int baseBulletDmg = GetFinalDamage();
                // 伤害判定（一次）：基于子弹伤害 + 近距离额外收益
                // 直接遍历 Enemy.All：Hurt 导致的死亡销毁是延迟到帧末的，遍历期间列表不会被修改
                foreach (var e in Enemy.All)
                {
                    Vector2 toEnemy = (Vector2)e.transform.position - (Vector2)transform.position;
                    float dist = toEnemy.magnitude;

                    if (dist <= range + e.radius && Vector2.Angle(forward, toEnemy.normalized) <= halfAngle)
                    {
                        float t = Mathf.Clamp01(1f - dist / Mathf.Max(1f, range)); // 越近 t 越大
                        float mult = GameConfig.FireBreathBulletDmgMult * (1f + t * GameConfig.FireBreathCloseRangeExtraMult);
                        // 烈焰增幅：每层提升伤害
                        mult *= 1f + fireBreathDmgStack * GameConfig.FireBreathDmgMultPerStack;
                        // 烈焰扩散：每层降低伤害（有下限）
                        if (fireBreathSpreadStack > 0)
                            mult *= Mathf.Max(GameConfig.FireBreathSpreadDmgMinMult,
                                1f - fireBreathSpreadStack * GameConfig.FireBreathSpreadDmgPenaltyPerStack);
                        int fireDmg = Mathf.Max(1, Mathf.RoundToInt(baseBulletDmg * mult));
                        e.Hurt(fireDmg);
                    }
                }

                // 烈焰同样可以烧毁鱼雷
                foreach (var tp in Torpedo.All)
                {
                    if (!tp.alive) continue;
                    Vector2 toTorp = (Vector2)tp.transform.position - (Vector2)transform.position;
                    float dist = toTorp.magnitude;
                    if (dist <= range + tp.radius && Vector2.Angle(forward, toTorp.normalized) <= halfAngle)
                    {
                        float t = Mathf.Clamp01(1f - dist / Mathf.Max(1f, range));
                        float mult = GameConfig.FireBreathBulletDmgMult * (1f + t * GameConfig.FireBreathCloseRangeExtraMult);
                        mult *= 1f + fireBreathDmgStack * GameConfig.FireBreathDmgMultPerStack;
                        if (fireBreathSpreadStack > 0)
                            mult *= Mathf.Max(GameConfig.FireBreathSpreadDmgMinMult,
                                1f - fireBreathSpreadStack * GameConfig.FireBreathSpreadDmgPenaltyPerStack);
                        tp.Hurt(Mathf.Max(1, Mathf.RoundToInt(baseBulletDmg * mult)));
                    }
                }
            }

            // 持续生成粒子
            if (fireBreathVisualTimer > 0f)
            {
                fireBreathVisualTimer -= Time.deltaTime;
                Vector2 forward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

                for (int i = 0; i < 4; i++)
                {
                    float spread = Random.Range(-35f, 35f) * Mathf.Deg2Rad;
                    float rot = Mathf.Atan2(forward.y, forward.x) + spread;
                    Vector2 dir = new Vector2(Mathf.Cos(rot), Mathf.Sin(rot));

                    ParticlePool.Spawn(
                        transform.position + (Vector3)(dir * Random.Range(10f, 40f)),
                        dir * Random.Range(600f, 900f),
                        0.95f, Random.Range(0.2f, 0.4f),
                        Random.Range(15f, 25f), Random.Range(50f, 80f),
                        new Color(1f, 0.9f, 0.3f, 1f),
                        new Color(1f, 0.1f, 0f, 0f),
                        90);
                }
            }
        }
        // 信号干扰减速特效
        if (jammingTimer > 0f) jammingTimer -= Time.deltaTime;
        if (jammingTimer > 0f && Random.value < 0.4f)
        {
            ParticlePool.Spawn(
                transform.position + (Vector3)(Random.insideUnitCircle * radius),
                Random.insideUnitCircle * 100f,
                0.9f, 0.3f, 8f, 0f,
                new Color(0.2f, 0.8f, 1f, 1f),
                new Color(0.2f, 0.8f, 1f, 0f),
                60);
        }

        // 无敌帧计时
        invincibleTimer = Mathf.Max(0f, invincibleTimer - Time.deltaTime);

        // 边界
        ClampToScreen();

        // 贴图旋转
        float rotZ = angle * Mathf.Rad2Deg + spriteForwardOffsetDegrees;
        transform.rotation = Quaternion.Euler(0f, 0f, rotZ);

        // 自动射击
        shootCd -= Time.deltaTime;
        if (shootCd <= 0f)
        {
            Fire();
            float interval = GameConfig.ShootInterval + fireRateBonus;
            if (fireRateBoostTimer > 0f) interval *= 0.6f;

            shootCd = Mathf.Max(0.05f, interval);
        }
        // 无敌帧闪烁：每 4 帧切换一次半透明
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            Color c = sr.color;
            if (invincibleTimer > 0f)
                c.a = (Mathf.FloorToInt(Time.time * 15f) % 2 == 0) ? 0.5f : 1f;
            else
                c.a = 1f;
            sr.color = c;
        }

        // 静海协议
        if (shieldChargeStack > 0)
        {
            if (shieldActive) shieldChargeTimer = 0f;
            else
            {
                shieldChargeTimer += Time.deltaTime;
                if (shieldChargeTimer >= 8f) { shieldActive = true; shieldChargeTimer = 0f; }
            }
        }

    }

    public int GetFinalDamage()
    {
        int baseDmg = GameConfig.BulletDmg + dmgBonus;

        // 满盈之力
        if (fullHpPowerStack > 0 && dur >= GameConfig.MaxDur + maxDurBonus)
            baseDmg += fullHpPowerStack * 4;

        // 自动瞄准
        if (autoAimStack > 0)
        {
            float mult = Mathf.Max(0.4f, 1f - autoAimStack * 0.12f);
            baseDmg = Mathf.RoundToInt(baseDmg * mult);
        }

        // 齐射协议
        if (volleyProtocolStack > 0) baseDmg = Mathf.RoundToInt(baseDmg * 1.8f);

        // 血怒
        if (bloodlustStack > 0)
        {
            float maxHp = GameConfig.MaxDur + maxDurBonus;
            float ratio = Mathf.Clamp01(dur / maxHp);
            float bonus = ratio <= 0.1f ? 1.0f : 0.1f + (1f - ratio) / 0.9f * 0.9f;
            baseDmg = Mathf.RoundToInt(baseDmg * (1f + bonus));
        }

        return Mathf.Max(1, baseDmg);
    }

    void Fire()
    {
        if (cam == null || BulletPool.I == null) return;

        Vector3 mouseWorld = cam.ScreenToWorldPoint(Input.mousePosition);
        mouseWorld.z = 0f;
        Vector2 playerPos = transform.position;
        Vector2 aimDir = (new Vector2(mouseWorld.x, mouseWorld.y) - playerPos);

        // 自动瞄准
        if (autoAimStack > 0 && Enemy.All.Count > 0)
        {
            Enemy nearest = Enemy.All[0];
            float minD = float.MaxValue;
            foreach (var e in Enemy.All)
            {
                float d = Vector2.Distance(playerPos, e.transform.position);
                if (d < minD) { minD = d; nearest = e; }
            }
            aimDir = ((Vector2)nearest.transform.position - playerPos).normalized;
        }
        else
        {
            if (aimDir.sqrMagnitude < 0.0001f) aimDir = Vector2.up;
            aimDir.Normalize();
        }

        float baseAngle = Mathf.Atan2(aimDir.y, aimDir.x);

        // 弹数计算
        int totalBullets = bcount + (volleyProtocolStack > 0 ? 1 : 0) + (strengthenTimer > 0f ? 1 : 0);

        int finalDmg = GetFinalDamage();
        float finalRadius = 5f + bulletSizeBonus;

        for (int i = 0; i < totalBullets; i++)
        {
            float off = (i - (totalBullets - 1) / 2f) * GameConfig.Spread;
            float a = baseAngle + off;
            Vector2 bulletDir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));

            // 无限穿透：齐射协议传 -1 表示无限
            int pCount = volleyProtocolStack > 0 ? -1 : pierceStack;

            BulletPool.I.Spawn(playerPos, bulletDir, GameConfig.BulletSpeed, finalDmg, true, finalRadius, pCount);
        }
    }

    public void Hurt(float dmg)
    {
        // 护盾优先吸收
        if (shieldActive)
        {
            shieldActive = false;
            shieldChargeTimer = 0f;

            // 碎盾反击：反弹附近敌方子弹
            if (shieldReflectStack > 0)
                ReflectNearbyBullets();
            return;
        }
        // 如果处于无敌帧，直接无视伤害
        if (invincibleTimer > 0f) return;
        // 扣血计算
        float final = Mathf.Max(1f, dmg + armorBonus);

        // 碎盾反击副作用：每层受到的伤害加深
        if (shieldReflectStack > 0)
            final *= 1f + shieldReflectStack * GameConfig.ShieldReflectDamageTakenPerStack;

        dur = Mathf.Max(0f, dur - final);
        invincibleTimer = GameConfig.InvincibleDuration;

        // 不屈意志（复活机制）
        if (dur <= 0f && reviveStack > 0 && !reviveUsed)
        {
            reviveUsed = true;
            dur = (GameConfig.MaxDur + maxDurBonus) * 0.5f; // 恢复50%
            invincibleTimer = 2f; // 2秒无敌

            // 特效
            for (int i = 0; i < 20; i++)
            {
                float a = i * (Mathf.PI * 2f / 20f);
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                LightningEffect.Draw(transform.position, (Vector2)transform.position + dir * 100f);
            }
        }

        // 反击冲击
        if (counterStrikeStack > 0)
        {
            for (int i = 0; i < counterStrikeStack; i++)
            {
                if (Enemy.All.Count > 0)
                {
                    Enemy target = Enemy.All[Random.Range(0, Enemy.All.Count)];
                    target.Hurt(18);
                    LightningEffect.Draw(transform.position, target.transform.position);
                }
            }
        }

        // 钢铁碰撞
        if (collisionDamageStack > 0)
        {
            int cdm = 10 * collisionDamageStack;
            // 直接遍历即可：Hurt 的销毁在帧末才生效，遍历期间 Enemy.All 不会被修改
            foreach (var e in Enemy.All)
            {
                if (e.alive && Vector2.Distance(transform.position, e.transform.position) < radius + e.radius)
                    e.Hurt(cdm);
            }
        }
    }

    // 碎盾反击：把附近敌方子弹反弹回去（转化为玩家子弹，射向最近敌人）
    void ReflectNearbyBullets()
    {
        float rr = GameConfig.ShieldReflectRadius;
        int reflDmg = GameConfig.ShieldReflectDmgBase + shieldReflectStack * GameConfig.ShieldReflectDmgPerStack;
        Vector2 ppos = transform.position;

        // 找最近的可见敌人作为反弹目标
        Enemy nearest = null;
        float minD = float.MaxValue;
        foreach (var e in Enemy.All)
        {
            if (!e.alive || e.isHidden) continue;
            float d = Vector2.Distance(ppos, e.transform.position);
            if (d < minD) { minD = d; nearest = e; }
        }

        // 倒序遍历：ReflectTo 只做状态转化，不增删列表元素，遍历安全
        var bullets = Bullet.All;
        for (int i = bullets.Count - 1; i >= 0; i--)
        {
            var b = bullets[i];
            if (b.isPlayerBullet || !b.gameObject.activeInHierarchy) continue;
            if (Vector2.Distance(ppos, b.transform.position) > rr) continue;

            Vector2 dir = nearest != null
                ? ((Vector2)nearest.transform.position - (Vector2)b.transform.position).normalized
                : Vector2.zero;
            b.ReflectTo(dir, reflDmg);
        }

        // 反弹提示特效：一圈蓝色电弧
        for (int i = 0; i < 8; i++)
        {
            float a = i * (Mathf.PI * 2f / 8f);
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            LightningEffect.Draw(ppos, ppos + dir * (radius + 30f));
        }
    }

    public void Pickup(string type)
    {
        if (type == "fuel")
        {
            fuel = Mathf.Min(GameConfig.MaxFuel, fuel + GameConfig.DropFuel);
            score += GameConfig.ScoreFuel;
        }
        else if (type == "repair")
        {
            float maxDur = GameConfig.MaxDur + maxDurBonus;
            dur = Mathf.Min(maxDur, dur + GameConfig.DropRepair);
            score += GameConfig.ScoreRepair;
        }
        else if (type == "upgrade") // 双发
        {
            strengthenTimer = 10f; // 持续 10 秒
            score += GameConfig.ScoreUpgrade;
        }
        else if (type == "shield") // 护盾
        {
            shieldActive = true;
            score += GameConfig.ScoreUpgrade;
        }
        else if (type == "fire_rate") // 射速提升
        {
            fireRateBoostTimer = 15f; // 持续 15 秒
            score += GameConfig.ScoreUpgrade;
        }
        else if (type == "jamming")
        {
            jammingTimer = GameConfig.SignalJammingDuration; // 6 秒
            score += GameConfig.ScoreUpgrade;
        }
    }
    void ClampToScreen()
    {
        float minX = -GameConfig.W / 2f + radius;
        float maxX = GameConfig.W / 2f - radius;
        float minY = -GameConfig.H / 2f + radius;
        float maxY = GameConfig.H / 2f - radius;

        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(pos.x, minX, maxX);
        pos.y = Mathf.Clamp(pos.y, minY, maxY);
        transform.position = pos;
    }

    void AutoScaleSprite()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null || sr.sprite == null) return;

        Vector2 size = sr.sprite.bounds.size;
        float maxSide = Mathf.Max(size.x, size.y);
        if (maxSide > 0.001f)
        {
            float s = GameConfig.PlayerSize / maxSide;
            transform.localScale = new Vector3(s, s, 1f);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radius);
    }

}