// Enemy.BossGunship.cs
// Boss：武装军舰（typeKey == "boss_gunship"）
// 行为：侧面环绕玩家机动；弹幕海（环形/横向互斥交替）与连续射击（独占）轮换；
//       激光按 弹幕 -> 预警 -> 发射 -> 恢复 状态机循环，预警/发射期间激光冻结不跟随玩家。
using UnityEngine;

public partial class Enemy
{
    [Header("Boss gunship：炮位/激光器")]
    public Transform bowGun;               // 船头炮口
    public Transform sternGun;            // 船尾炮口
    public Transform[] bodyGunPoints;   // 船身一排炮点（可多个）
    public Transform laserOrigin;        // 船顶部激光发射器

    private enum BossGunshipState { BulletPhase, LaserWarn, LaserFire, LaserRecovery }
    private BossGunshipState bossState = BossGunshipState.BulletPhase;

    private float bossLaserWarnTimer = 0f;
    private float bossLaserFireTimer = 0f;
    private float bossLaserRecoveryTimer = 0f;

    private float bossLaserCooldownTimer = 1.5f;

    // boss_gunship 行为微调（不改你在 GameConfig 里调整的数值，仅通过倍率拉长/区分效果）
    private const float BossGunshipRingHorizontalSpeedMult = 0.55f; // 环形/横向更慢（更明显给玩家预判空间）
    private const float BossGunshipContinuousSpeedMult = 1.25f;    // 连续射击更快
    private const float BossGunshipContinuousDamageMult = 0.65f;   // 连续射击伤害更低

    private const float BossGunshipLaserWarnWidthMult = 1.70f;      // 激光预警更粗
    private const float BossGunshipLaserFireWidthMult = 1.70f;      // 激光发射更粗

    // 横向弹幕：用“波浪”偏移让子弹堆得更密
    private const int BossGunshipHorizontalExtraBulletsPerPoint = 6;
    private const float BossGunshipHorizontalWaveOffsetStep = 10f; // 沿垂直方向的偏移步长（像素）

    private const float BossGunshipLaserCooldownMult = 1.45f;        // 弹幕→激光间隔更久
    private const float BossGunshipLaserRecoveryDurMult = 1.35f;    // 激光→弹幕恢复更久

    private const float BossGunshipBulletSkillPauseMult = 3.5f;      // 环形/横向切换暂停更久

    private float bossRingCd = 0f;
    private float bossHorizontalCd = 0f;
    private float bossContinuousCd = 0f;

    private Vector2 bossLaserDir = Vector2.up;

    // 激光在“预警/发射期间”需要冻结：不再跟随玩家移动
    private Vector2 bossLaserDirFixed = Vector2.up;
    private Vector2 bossLaserOriginFixed = Vector2.zero;

    private LineRenderer bossLaserLine;

    // 弹幕海技能：环形/横向需要互斥并交替释放
    private enum BossGunshipBulletSkillMode { Ring, Horizontal }
    private BossGunshipBulletSkillMode bulletSkillMode = BossGunshipBulletSkillMode.Ring;
    private int bulletSkillShotsFired = 0;
    private const int BulletSkillShotsPerPhase = 3;
    private float bulletSkillPauseTimer = 0f;

    // 连续射击需要：连续一段时间 + 期间间隔
    private float continuousActiveTimer = 0f;
    private float continuousPauseTimer = 0f;
    private bool continuousActive = true;

    // 弹幕海技能（环形/横向）与连续射击需要“互斥”：三种弹幕不同时存在
    private bool bossContinuousMode = false;
    private float bossContinuousModeTimer = 0f;
    private int bulletModePhaseCompleted = 0;

    private const float BossGunshipContinuousModeDur = 1.8f; // 连续射击独占持续时间（包含起手延迟）
    private const float BossGunshipContinuousStartDelay = 0.35f; // 连续射击开始前的短暂停顿
    private const int BossGunshipContinuousAfterPhases = 2; // 每完成两次环/横阶段插入一次连续射击

    // 预判用：记录上一帧玩家位置估算速度
    private Vector2 lastLeadPlayerPos = Vector2.zero;
    private bool hasLastLeadPlayerPos = false;

    // SetupStats 调用：boss_gunship 初始状态与计数
    void SetupBossGunshipState()
    {
        if (typeKey != "boss_gunship") return;

        if (!countedAsBossGunship)
        {
            ActiveBossGunships++;
            countedAsBossGunship = true;
        }

        bossState = BossGunshipState.BulletPhase;
        bossLaserWarnTimer = 0f;
        bossLaserFireTimer = 0f;
        bossLaserCooldownTimer = GameConfig.BossGunshipLaserCooldown * BossGunshipLaserCooldownMult;

        // 弹幕海技能状态（环形/横向互斥交替）
        bulletSkillMode = BossGunshipBulletSkillMode.Ring;
        bulletSkillShotsFired = 0;
        bulletSkillPauseTimer = 0f;

        // 连续射击独占模式（与环/横互斥）
        bossContinuousMode = false;
        bossContinuousModeTimer = 0f;
        bulletModePhaseCompleted = 0;

        // 连续射击开关（连续一段后暂停）
        continuousActive = true;
        continuousActiveTimer = Mathf.Max(0.01f, GameConfig.BossGunshipContinuousInterval * 8f);
        continuousPauseTimer = Mathf.Max(0.01f, GameConfig.BossGunshipContinuousInterval * 3f);

        // 预判用上帧玩家位置初始化
        hasLastLeadPlayerPos = false;

        bossRingCd = 0f;
        bossHorizontalCd = 0f;
        bossContinuousCd = 0f;

        // 激光冻结相关
        bossLaserDirFixed = Vector2.up;
        bossLaserOriginFixed = Vector2.zero;

        // 激光 line 先销毁，避免复用旧状态
        if (bossLaserLine != null)
        {
            Destroy(bossLaserLine.gameObject);
            bossLaserLine = null;
        }
    }

    Vector2 GetGunPosOrFallback(Transform gun, Vector2 fallback)
    {
        return gun != null ? (Vector2)gun.position : fallback;
    }

    void BossGunshipUpdate(Vector2 playerPos, Vector2 dirToPlayer, float dist, float jammingMult)
    {
        Vector2 pos = transform.position;
        Vector3 posBeforeMove = transform.position;
        Quaternion rotBeforeMove = transform.rotation;

        // 侧面朝向玩家
        Vector2 sideFacingDir = new Vector2(dirToPlayer.y, -dirToPlayer.x);
        if (sideFacingDir.sqrMagnitude < 0.0001f) sideFacingDir = Vector2.right;
        sideFacingDir.Normalize();

        // 保持与玩家一定距离的机动（径向纠偏 + 切向环绕）
        float minR = GameConfig.BossGunshipMinOrbitDist;
        float maxR = GameConfig.BossGunshipMaxOrbitDist;
        float midR = (minR + maxR) * 0.5f;
        float halfR = (maxR - minR) * 0.5f;
        float radialForce = halfR > 0.001f ? Mathf.Clamp((dist - midR) / halfR, -1f, 1f) : 0f;

        Vector2 radial = dirToPlayer; // 指向玩家
        Vector2 tangential = sideFacingDir;

        Vector2 moveDir = radial * radialForce + tangential * 0.9f;
        if (moveDir.sqrMagnitude < 0.0001f) moveDir = radial;
        moveDir.Normalize();

        float finalSpeed = speed * GameConfig.BossGunshipSideFacingSpeed * jammingMult;
        Vector2 desiredPos = pos + moveDir * finalSpeed * Time.deltaTime;

        if (bossState == BossGunshipState.BulletPhase)
        {
            // 边界 clamp
            Vector3 clp = transform.position;
            clp.x = Mathf.Clamp(desiredPos.x, -GameConfig.W / 2f + radius, GameConfig.W / 2f - radius);
            clp.y = Mathf.Clamp(desiredPos.y, -GameConfig.H / 2f + radius, GameConfig.H / 2f - radius);
            transform.position = clp;

            // 旋转：尽量侧面面向玩家
            float faceAngle = Mathf.Atan2(sideFacingDir.y, sideFacingDir.x) * Mathf.Rad2Deg + spriteForwardOffsetDegrees;
            transform.rotation = Quaternion.Euler(0f, 0f, faceAngle);
        }

        // === 炮位（未在 prefab 上配置时给一个合理 fallback）===
        Vector2 bowFallback = pos + dirToPlayer * (radius * 0.85f);
        Vector2 sternFallback = pos - dirToPlayer * (radius * 0.85f);
        Vector2 laserFallback = pos + sideFacingDir * (radius * 0.25f) + Vector2.up * (radius * 0.2f);

        Vector2 bowPos = GetGunPosOrFallback(bowGun, bowFallback);
        Vector2 sternPos = GetGunPosOrFallback(sternGun, sternFallback);
        Vector2 laserPos = GetGunPosOrFallback(laserOrigin, laserFallback);

        Vector2 aimDir = dirToPlayer;
        if (aimDir.sqrMagnitude < 0.0001f) aimDir = Vector2.up;
        aimDir.Normalize();

        float dt = Time.deltaTime;

        // === 攻击状态机 ===
        if (bossState == BossGunshipState.BulletPhase)
        {
            // 激光冷却倒计时（只在弹幕阶段减少）
            bossLaserCooldownTimer -= dt;

            // 激光启动条件
            if (bossLaserCooldownTimer <= 0f)
            {
                // 进入预警：这一帧也要“停在原地”（撤销刚才在弹幕阶段做的移动）
                transform.position = posBeforeMove;
                transform.rotation = rotBeforeMove;

                bossState = BossGunshipState.LaserWarn;
                bossLaserWarnTimer = GameConfig.BossGunshipLaserWarnDur;

                // 冻结激光方向与起点：之后不再跟随玩家移动
                bossLaserDirFixed = dirToPlayer.sqrMagnitude < 0.0001f ? Vector2.up : dirToPlayer.normalized;
                bossLaserOriginFixed = laserOrigin != null ? (Vector2)laserOrigin.position : laserPos;
                bossLaserDir = bossLaserDirFixed; // 兼容旧变量

                // 创建/更新红线预警
                if (bossLaserLine == null)
                {
                    GameObject go = new GameObject("BossLaserLine");
                    bossLaserLine = go.AddComponent<LineRenderer>();
                    bossLaserLine.positionCount = 2;
                    bossLaserLine.useWorldSpace = true;
                    bossLaserLine.material = LineMat;
                    bossLaserLine.sortingOrder = 40;
                }

                // 警示线更细
                bossLaserLine.startWidth = GameConfig.BossGunshipLaserThickness * 0.35f * BossGunshipLaserWarnWidthMult;
                bossLaserLine.endWidth = GameConfig.BossGunshipLaserThickness * 0.18f * BossGunshipLaserWarnWidthMult;

                bossLaserLine.startColor = new Color(1f, 0.2f, 0.2f, 0.5f);
                bossLaserLine.endColor = new Color(1f, 0.2f, 0.2f, 0.5f);

                Vector2 end = bossLaserOriginFixed + bossLaserDirFixed * GameConfig.BossGunshipLaserRange;
                bossLaserLine.SetPosition(0, new Vector3(bossLaserOriginFixed.x, bossLaserOriginFixed.y, 0f));
                bossLaserLine.SetPosition(1, new Vector3(end.x, end.y, 0f));

                return;
            }

            // 子弹伤害/速度
            int bulletDmg = Mathf.RoundToInt(dmg * GameConfig.BossGunshipBulletDmgMult);
            float bspd = bulletSpeed * jammingMult * GameConfig.BossGunshipBulletSpeedMult;

            // 环形/横向更慢；连续射击更快但伤害更低
            float ringBspd = bspd * BossGunshipRingHorizontalSpeedMult;
            int continuousDmg = Mathf.RoundToInt(bulletDmg * BossGunshipContinuousDamageMult);
            float continuousBspd = bspd * BossGunshipContinuousSpeedMult;

            // 轻微预判：用玩家最近速度提前一点点瞄准
            Vector2 bossPosForAim = (Vector2)transform.position;
            if (hasLastLeadPlayerPos)
            {
                float dtd = Mathf.Max(0.0001f, dt);
                Vector2 playerVel = (playerPos - lastLeadPlayerPos) / dtd;

                float travelT = dist / (bspd + 0.0001f);
                float leadT = Mathf.Clamp(travelT * 0.35f, 0f, 0.45f);

                Vector2 predicted = playerPos + playerVel * leadT;
                aimDir = predicted - bossPosForAim;
                if (aimDir.sqrMagnitude < 0.0001f) aimDir = dirToPlayer;
                aimDir.Normalize();
            }
            else
            {
                aimDir = dirToPlayer;
                if (aimDir.sqrMagnitude < 0.0001f) aimDir = Vector2.up;
                aimDir.Normalize();
            }

            lastLeadPlayerPos = playerPos;
            hasLastLeadPlayerPos = true;

            if (BulletPool.I != null)
            {
                // 三种弹幕不同时存在：环形 / 横向 / 连续（三选一）
                if (bossContinuousMode)
                {
                    bossContinuousModeTimer -= dt;

                    // 连续射击：连续一段时间 -> 暂停，给玩家调整空间
                    if (continuousActive)
                    {
                        continuousActiveTimer -= dt;
                        if (continuousActiveTimer <= 0f)
                        {
                            continuousActive = false;
                            continuousPauseTimer = Mathf.Max(0.01f, GameConfig.BossGunshipContinuousInterval * 3f);
                        }
                    }
                    else
                    {
                        continuousPauseTimer -= dt;
                        if (continuousPauseTimer <= 0f)
                        {
                            continuousActive = true;
                            continuousActiveTimer = Mathf.Max(0.01f, GameConfig.BossGunshipContinuousInterval * 8f);
                            bossContinuousCd = 0f;
                        }
                    }

                    if (continuousActive)
                    {
                        bossContinuousCd -= dt;
                        if (bossContinuousCd <= 0f)
                        {
                            bossContinuousCd = GameConfig.BossGunshipContinuousInterval;
                            BulletPool.I.Spawn(bowPos, aimDir, continuousBspd, continuousDmg, isPlayer: false, radius: bulletSize);
                            BulletPool.I.Spawn(sternPos, aimDir, continuousBspd, continuousDmg, isPlayer: false, radius: bulletSize);
                        }
                    }

                    // 连续模式结束：给玩家一次明显的间隔，然后回到环形/横向
                    if (bossContinuousModeTimer <= 0f)
                    {
                        bossContinuousMode = false;
                        bulletSkillPauseTimer = Mathf.Max(GameConfig.BossGunshipRingInterval, GameConfig.BossGunshipHorizontalInterval)
                            * BossGunshipBulletSkillPauseMult;

                        bossRingCd = GameConfig.BossGunshipRingInterval;
                        bossHorizontalCd = GameConfig.BossGunshipHorizontalInterval;
                    }
                }
                else
                {
                    // 弹幕海技能：环形 / 横向 两种互斥并交替释放
                    if (bulletSkillPauseTimer > 0f)
                    {
                        bulletSkillPauseTimer -= dt;
                    }
                    else
                    {
                        if (bulletSkillMode == BossGunshipBulletSkillMode.Ring)
                        {
                            bossRingCd -= dt;
                            if (bossRingCd <= 0f)
                            {
                                bossRingCd = GameConfig.BossGunshipRingInterval;
                                bulletSkillShotsFired++;

                                float baseAngle = Mathf.Atan2(aimDir.y, aimDir.x);
                                for (int i = 0; i < GameConfig.BossGunshipRingCount; i++)
                                {
                                    float ang = baseAngle + (i * Mathf.PI * 2f / GameConfig.BossGunshipRingCount);
                                    Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                                    Vector2 o = (i % 2 == 0) ? bowPos : sternPos; // 船头/船尾交替发射
                                    BulletPool.I.Spawn(o, dir, ringBspd, bulletDmg, isPlayer: false, radius: bulletSize);
                                }

                                if (bulletSkillShotsFired >= BulletSkillShotsPerPhase)
                                {
                                    bulletSkillShotsFired = 0;
                                    bulletSkillMode = BossGunshipBulletSkillMode.Horizontal;
                                    bossHorizontalCd = GameConfig.BossGunshipHorizontalInterval;

                                    bulletModePhaseCompleted++;
                                    if (bulletModePhaseCompleted >= BossGunshipContinuousAfterPhases)
                                    {
                                        // 插入连续射击（独占）
                                        bulletModePhaseCompleted = 0;
                                        bossContinuousMode = true;
                                        bossContinuousModeTimer = BossGunshipContinuousModeDur;

                                        // 连续模式起手先停一下，再开始连发
                                        continuousActive = false;
                                        continuousActiveTimer = Mathf.Max(0.01f, GameConfig.BossGunshipContinuousInterval * 8f);
                                        continuousPauseTimer = BossGunshipContinuousStartDelay;

                                        bossContinuousCd = 0f;

                                        bulletSkillPauseTimer = 0f;
                                    }
                                    else
                                    {
                                        bulletSkillPauseTimer = Mathf.Max(GameConfig.BossGunshipRingInterval, GameConfig.BossGunshipHorizontalInterval)
                                            * BossGunshipBulletSkillPauseMult;
                                    }
                                }
                            }
                        }
                        else // Horizontal
                        {
                            bossHorizontalCd -= dt;
                            if (bossHorizontalCd <= 0f)
                            {
                                bossHorizontalCd = GameConfig.BossGunshipHorizontalInterval;
                                bulletSkillShotsFired++;

                                int bodyCount = (bodyGunPoints != null && bodyGunPoints.Length > 0) ? bodyGunPoints.Length : 1;
                                Vector2 perpToAim = new Vector2(-aimDir.y, aimDir.x);

                                for (int i = 0; i < bodyCount; i++)
                                {
                                    Vector2 o = (bodyGunPoints != null && bodyGunPoints.Length > 0)
                                        ? (Vector2)bodyGunPoints[i].position
                                        : pos;

                                    // 在“横向直线”上叠加一排波浪子弹（互不影响其它技能互斥逻辑）
                                    for (int j = 0; j < BossGunshipHorizontalExtraBulletsPerPoint; j++)
                                    {
                                        float k = j - (BossGunshipHorizontalExtraBulletsPerPoint - 1) / 2f;
                                        Vector2 oo = o + perpToAim * (k * BossGunshipHorizontalWaveOffsetStep);
                                        BulletPool.I.Spawn(oo, aimDir, ringBspd, bulletDmg, isPlayer: false, radius: bulletSize);
                                    }
                                }

                                if (bulletSkillShotsFired >= BulletSkillShotsPerPhase)
                                {
                                    bulletSkillShotsFired = 0;
                                    bulletSkillMode = BossGunshipBulletSkillMode.Ring;
                                    bossRingCd = GameConfig.BossGunshipRingInterval;

                                    bulletModePhaseCompleted++;
                                    if (bulletModePhaseCompleted >= BossGunshipContinuousAfterPhases)
                                    {
                                        // 插入连续射击（独占）
                                        bulletModePhaseCompleted = 0;
                                        bossContinuousMode = true;
                                        bossContinuousModeTimer = BossGunshipContinuousModeDur;

                                        // 连续模式起手先停一下，再开始连发
                                        continuousActive = false;
                                        continuousActiveTimer = Mathf.Max(0.01f, GameConfig.BossGunshipContinuousInterval * 8f);
                                        continuousPauseTimer = BossGunshipContinuousStartDelay;

                                        bossContinuousCd = 0f;

                                        bulletSkillPauseTimer = 0f;
                                    }
                                    else
                                    {
                                        bulletSkillPauseTimer = Mathf.Max(GameConfig.BossGunshipRingInterval, GameConfig.BossGunshipHorizontalInterval)
                                            * BossGunshipBulletSkillPauseMult;
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
        else if (bossState == BossGunshipState.LaserWarn)
        {
            bossLaserWarnTimer -= dt;

            if (bossLaserLine != null)
            {
                // 冻结方向：不要再跟随玩家移动
                Vector2 end = bossLaserOriginFixed + bossLaserDirFixed * GameConfig.BossGunshipLaserRange;
                bossLaserLine.startColor = new Color(1f, 0.2f, 0.2f, 0.55f);
                bossLaserLine.endColor = new Color(1f, 0.2f, 0.2f, 0.55f);
                bossLaserLine.SetPosition(0, new Vector3(bossLaserOriginFixed.x, bossLaserOriginFixed.y, 0f));
                bossLaserLine.SetPosition(1, new Vector3(end.x, end.y, 0f));
            }

            if (bossLaserWarnTimer <= 0f)
            {
                bossState = BossGunshipState.LaserFire;
                bossLaserFireTimer = GameConfig.BossGunshipLaserFireDur;

                // 进入激光瞬间：结算一次高伤（使用冻结方向与起点）
                int laserDmg = Mathf.RoundToInt(dmg * GameConfig.BossGunshipLaserDmgMult);
                ApplyBossGunshipLaserDamage(bossLaserOriginFixed, bossLaserDirFixed, GameConfig.BossGunshipLaserRange, laserDmg);

                // 激光线条更粗、更亮
                if (bossLaserLine != null)
                {
                    bossLaserLine.startColor = new Color(1f, 0.05f, 0.05f, 0.9f);
                    bossLaserLine.endColor = new Color(1f, 0.05f, 0.05f, 0.9f);
                    bossLaserLine.startWidth = GameConfig.BossGunshipLaserThickness * 0.9f * BossGunshipLaserFireWidthMult;
                    bossLaserLine.endWidth = GameConfig.BossGunshipLaserThickness * 0.45f * BossGunshipLaserFireWidthMult;
                }
            }
        }
        else if (bossState == BossGunshipState.LaserFire)
        {
            bossLaserFireTimer -= dt;

            if (bossLaserLine != null)
            {
                Vector2 end = bossLaserOriginFixed + bossLaserDirFixed * GameConfig.BossGunshipLaserRange;
                bossLaserLine.SetPosition(0, new Vector3(bossLaserOriginFixed.x, bossLaserOriginFixed.y, 0f));
                bossLaserLine.SetPosition(1, new Vector3(end.x, end.y, 0f));
            }

            if (bossLaserFireTimer <= 0f)
            {
                bossState = BossGunshipState.LaserRecovery;
                bossLaserRecoveryTimer = Mathf.Max(0.01f, GameConfig.BossGunshipLaserFireDur * BossGunshipLaserRecoveryDurMult);

                // 激光结束后移除预警线
                if (bossLaserLine != null)
                {
                    Destroy(bossLaserLine.gameObject);
                    bossLaserLine = null;
                }

                // 重新开始预判：避免激光阶段跳帧导致速度估算失真
                hasLastLeadPlayerPos = false;
            }
        }
        else if (bossState == BossGunshipState.LaserRecovery)
        {
            bossLaserRecoveryTimer -= dt;
            if (bossLaserRecoveryTimer <= 0f)
            {
                bossState = BossGunshipState.BulletPhase;
                bossLaserCooldownTimer = GameConfig.BossGunshipLaserCooldown * BossGunshipLaserCooldownMult;

                // 重新开始预判：避免恢复后跳帧导致速度估算失真
                hasLastLeadPlayerPos = false;
            }
        }
    }

    void ApplyBossGunshipLaserDamage(Vector2 origin, Vector2 dir, float range, int laserDmg)
    {
        Vector2 nDir = dir;
        if (nDir.sqrMagnitude < 0.0001f) return;
        nDir.Normalize();

        float halfTh = GameConfig.BossGunshipLaserThickness * 0.5f;

        // 玩家判定：点到线段的垂直距离（激光为主要威胁手段，命中玩家造成高伤害）
        Player p = GameManager.I != null ? GameManager.I.player : null;
        if (p != null)
        {
            Vector2 ppos = p.transform.position;
            Vector2 relP = ppos - origin;
            float tP = Vector2.Dot(relP, nDir);
            if (tP >= 0f && tP <= range)
            {
                Vector2 closestP = origin + nDir * tP;
                float perpP = Vector2.Distance(ppos, closestP);
                if (perpP <= halfTh + p.radius)
                    p.Hurt(laserDmg);
            }
        }

        // Hurt 导致的销毁延迟到帧末，遍历期间 All 不会被修改，无需拷贝
        foreach (var e in All)
        {
            if (e == this || !e.alive) continue;

            Vector2 epos = e.transform.position;
            Vector2 rel = epos - origin;
            float t = Vector2.Dot(rel, nDir);
            if (t < 0f || t > range) continue;

            Vector2 closest = origin + nDir * t;
            float perp = Vector2.Distance(epos, closest);

            // 允许把敌人碰撞半径也算进激光“厚度”
            if (perp <= halfTh + e.radius)
            {
                e.Hurt(laserDmg);
            }
        }
    }
}
