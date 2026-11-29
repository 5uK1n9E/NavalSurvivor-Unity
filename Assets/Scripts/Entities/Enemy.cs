// Enemy.cs
// 对应原 entities.py 的敌人字典 + update_enemy + draw_enemy
// 分部类拆分（同一 MonoBehaviour，prefab 无需改动）：
//   Enemy.cs             —— 核心：字段、生命周期、通用移动/射击、受击/死亡、掉落
//   Enemy.Sea.cs         —— 精英：海怪（潜伏/近战前摇/弧形预警）
//   Enemy.Supply.cs      —— 精英：补给舰（范围治疗/解除燃烧）
//   Enemy.BossGunship.cs —— Boss：武装军舰（弹幕海/连续射击/激光状态机）
//   Enemy.BossCarrier.cs —— Boss：航母（周期召唤）
//   Enemy.BossSubmarine.cs —— Boss：潜水艇（潜伏/上浮激光/追踪鱼雷/环形弹幕）
using UnityEngine;


public partial class Enemy : MonoBehaviour
{
    // 所有当前活跃的敌人（CollisionSystem 遍历用）
    public static readonly System.Collections.Generic.List<Enemy> All = new();

    // 武装军舰（boss_gunship）存活计数：用于降低 Boss 战燃料消耗等全局逻辑
    public static int ActiveBossGunships { get; private set; } = 0;
    public static bool HasActiveBossGunship => ActiveBossGunships > 0;

    // 航母（boss_carrier）存活计数
    public static int ActiveBossCarriers { get; private set; } = 0;
    public static bool HasActiveBossCarrier => ActiveBossCarriers > 0;

    // 潜水艇（boss_submarine）存活计数
    public static int ActiveBossSubmarines { get; private set; } = 0;
    public static bool HasActiveBossSubmarine => ActiveBossSubmarines > 0;

    // 海怪boss（boss_seamonster）存活计数
    public static int ActiveBossSeaMonsters { get; private set; } = 0;
    public static bool HasActiveBossSeaMonster => ActiveBossSeaMonsters > 0;

    public static bool HasActiveAnyBoss => HasActiveBossGunship || HasActiveBossCarrier || HasActiveBossSubmarine || HasActiveBossSeaMonster;

    [Header("类型 key")]
    public string typeKey = "scout";
    public GameObject boomPrefab;

    [Header("自动配置")]
    public int hp, maxHp;
    public float speed;         // 像素/秒
    public int dmg;
    public float fireRate;      // 秒
    public float radius = 26f;  // 碰撞半径（原 sz）
    public int bulletSize;      // 原 bsz
    public float bulletSpeed;   // 像素/秒

    [Header("护甲（伤害减算）")]
    public int armor = 0;

    public float visualMaxSize = 85f;

    [Header("贴图朝向 offset（度）")]
    public float spriteForwardOffsetDegrees = 90f;

    [Header("运行时状态")]
    public int uid;
    public bool alive = true;

    private bool countedAsBossGunship = false;
    private bool countedAsBossCarrier = false;
    private bool countedAsBossSubmarine = false;
    private bool countedAsBossSeaMonster = false;

    [Header("boss_carrier：标记（区分航母召唤物）")]
    public bool isCarrierMinion = false;  // 由航母召唤出来的敌人
    public int carrierOwnerUid = 0;      // 航母 uid（用于 per-boss 计数）

    // 当前敌人由哪个波次生成（用于部分精英表现的参数标定）
    private int spawnedWave = 0;

    // 由 WaveManager 传入的“Boss 后 10 波”倍率缓存（用于航母召唤物同频生效）
    private float cachedPostBossHpMult = 1f;
    private float cachedPostBossDmgMult = 1f;

    private float shootCd = 0f;

    private Player player;
    private Camera cam;

    private static int _nextUid = 1;

    // 共享线框材质（海怪预警弧线 / Boss 激光线共用），避免每次 new Material + Shader.Find
    private static Material cachedLineMaterial;
    private static Material LineMat
    {
        get
        {
            if (cachedLineMaterial == null)
                cachedLineMaterial = new Material(Shader.Find("Sprites/Default"));
            return cachedLineMaterial;
        }
    }

    [Header("掉落物贴图")]
    public Sprite fuelSprite;
    public Sprite repairSprite;
    public Sprite upgradeSprite;
    public GameObject dropPrefab;
    public Sprite shieldSprite;
    public Sprite fireRateSprite;
    public Sprite jammingSprite;

    public float burnTimer = 0f;      // 燃烧剩余时间
    public float burnTickAcc = 0f;    // 伤害结算累积器
    public bool killedByRing = false;

    void Start()
    {
        uid = _nextUid++;
        // 优先复用 GameManager 缓存的玩家引用，避免每次生成敌人都全场景查找
        player = (GameManager.I != null && GameManager.I.player != null)
            ? GameManager.I.player
            : FindObjectOfType<Player>();
        cam = Camera.main;
        shootCd = Random.Range(0f, fireRate);
        AutoScaleSprite();
    }

    // 各类型的贴图最大尺寸（统一来源，OnValidate 与 SetupStats 共用，避免两处不一致）
    static float GetVisualMaxSize(string key) => key switch
    {
        "scout" => 85f,
        "cruiser" => 110f,
        "battleship" => 145f,
        "armored" => 120f,
        "aircraft" => 85f,
        "sea" => 150f,
        "supply" => 130f,
        "boss_gunship" => 250f,
        "boss_carrier" => 280f,
        "boss_submarine" => 170f,
        "boss_seamonster" => 320f,
        "boss_tentacle" => 160f,
        _ => 85f
    };

    void OnValidate()
    {
        if (Application.isPlaying) return;
        if (string.IsNullOrEmpty(typeKey)) return;
        if (!GameConfig.ETYPES.ContainsKey(typeKey)) return;

        var s = GameConfig.ETYPES[typeKey];
        hp = maxHp = s.hp;
        speed = s.speed;
        dmg = s.dmg;
        fireRate = s.fireRate;
        radius = s.sz;

        if (typeKey == "boss_carrier")
            radius *= GameConfig.CarrierBossRadiusMult;
        bulletSize = s.bulletSize;
        bulletSpeed = s.bulletSpeed;
        armor = s.armor;
        visualMaxSize = GetVisualMaxSize(typeKey);

        // 让 Prefab 在编辑器中也能根据 typeKey 自动缩放显示
        AutoScaleSprite();
    }

    // 供 WaveManager 生成时调用，根据波次计算属性
    public void SetupStats(int waveNum, float postBossHpMult = 1f, float postBossDmgMult = 1f)
    {
        spawnedWave = waveNum;
        cachedPostBossHpMult = postBossHpMult;
        cachedPostBossDmgMult = postBossDmgMult;

        if (!GameConfig.ETYPES.ContainsKey(typeKey)) return;
        var s = GameConfig.ETYPES[typeKey];

        // 计算血量倍率
        int stage = (waveNum - 1) / GameConfig.WaveStageLength;
        float hpMult = (1.0f + waveNum * GameConfig.WaveHpPerWave + stage * GameConfig.WaveHpStageBonus) * postBossHpMult;

        // 计算伤害倍率
        float dmgMult = (1.0f + waveNum * 0.05f) * postBossDmgMult;

        // 赋值
        hp = Mathf.RoundToInt(s.hp * hpMult);
        maxHp = hp;
        dmg = Mathf.RoundToInt(s.dmg * dmgMult);

        // 巨舰弱点：Boss 初始血量按玩家强化层数降低（至多 50%）
        if (typeKey == "boss_gunship" || typeKey == "boss_carrier" || typeKey == "boss_submarine")
        {
            Player pl = GameManager.I != null ? GameManager.I.player : null;
            if (pl != null && pl.bossWeakenStack > 0)
            {
                float weaken = Mathf.Min(GameConfig.BossWeakenHpCap, pl.bossWeakenStack * GameConfig.BossWeakenHpPerStack);
                hp = Mathf.Max(1, Mathf.RoundToInt(hp * (1f - weaken)));
                maxHp = hp;
            }
        }

        speed = s.speed;
        fireRate = s.fireRate;
        radius = s.sz;

        if (typeKey == "boss_carrier")
            radius *= GameConfig.CarrierBossRadiusMult;
        bulletSize = s.bulletSize;
        bulletSpeed = s.bulletSpeed;
        armor = s.armor;


        visualMaxSize = GetVisualMaxSize(typeKey);

        // 各类型特定初始状态（分部类各自处理，内部判断 typeKey）
        SetupSeaState();
        SetupBossGunshipState();
        SetupBossCarrierState();
        SetupBossSubmarineState();
        SetupBossSeaMonsterState();
        SetupBossTentacleState();

        supplyHealTimer = (typeKey == "supply") ? Random.Range(0f, GameConfig.SupplyHealInterval) : 0f;

        // 更新贴图缩放（精英外观可能会在 ApplyEliteSpriteAndColor 中被替换）
        AutoScaleSprite();
        ApplySeaHiddenVisual();
    }

    void ApplyEliteSpriteAndColor()
    {
        if (typeKey != "armored" && typeKey != "aircraft" && typeKey != "sea" && typeKey != "supply")
            return;

        var sr = GetComponent<SpriteRenderer>();
        if (sr == null) return;

        Sprite eliteSprite = null;
        switch (typeKey)
        {
            case "armored": eliteSprite = Resources.Load<Sprite>("armored ship"); break;
            case "aircraft": eliteSprite = Resources.Load<Sprite>("plane"); break;
            case "sea": eliteSprite = Resources.Load<Sprite>("moster"); break;
            case "supply": eliteSprite = Resources.Load<Sprite>("supply ship"); break;
        }

        if (eliteSprite != null)
            sr.sprite = eliteSprite;

        // 给精英怪上基础颜色（用于区分与海怪半透明）
        if (GameConfig.ETYPES.TryGetValue(typeKey, out var s))
            sr.color = s.color;
    }

    void Update()
    {
        if (!alive || player == null) return;

        Vector2 pos = transform.position;
        Vector2 playerPos = player.transform.position;

        Vector2 toPlayer = playerPos - pos;
        float dist = toPlayer.magnitude;
        Vector2 dirToPlayer = dist > 0.0001f ? toPlayer / dist : Vector2.up;

        Player p = GameManager.I != null ? GameManager.I.player : null;
        float jammingMult = (p != null && p.jammingTimer > 0f) ? GameConfig.JammingSpeedMult : 1f;

        // ====================== 类型分发（Boss / 海怪 / 常规） ======================
        if (typeKey == "boss_gunship")
        {
            BossGunshipUpdate(playerPos, dirToPlayer, dist, jammingMult);
        }
        else if (typeKey == "boss_carrier")
        {
            BossCarrierUpdate(playerPos, dirToPlayer, dist, jammingMult);
        }
        else if (typeKey == "boss_submarine")
        {
            BossSubmarineUpdate(playerPos, dirToPlayer, dist, jammingMult);
        }
        else if (typeKey == "boss_seamonster")
        {
            BossSeaMonsterUpdate(playerPos, dirToPlayer, dist, jammingMult);
        }
        else if (typeKey == "boss_tentacle")
        {
            TentacleUpdate(playerPos, dirToPlayer, dist, jammingMult);
        }
        else if (typeKey == "sea")
        {
            SeaUpdate(playerPos, dirToPlayer, dist, jammingMult);
        }
        else
        {
            // ------------------ 移动 ------------------
            float finalSpeed = speed * jammingMult;
            Vector2 moveDir = dirToPlayer;

            // 飞机：高速盘旋（切向持续环绕 + 径向纠偏到目标半径）
            if (typeKey == "aircraft")
            {
                float orbitRadius = 170f;

                // radial：指向玩家的单位向量
                Vector2 radial = dirToPlayer;

                // radialError > 0 表示“离玩家太远”，需要更靠近；< 0 表示“太近”，需要离远一点
                float radialError = dist - orbitRadius;
                float radialForce = Mathf.Clamp(radialError / orbitRadius, -1f, 1f);

                // tangential：与 radial 垂直，提供环绕
                Vector2 tangential = new Vector2(-radial.y, radial.x);

                // 组合（根据 radialForce 动态拉近/推远）
                float tangentialW = 1.0f;
                float radialW = 0.9f;
                moveDir = tangential * tangentialW + radial * radialForce * radialW;

                if (moveDir.sqrMagnitude > 0.0001f) moveDir.Normalize();
            }

            // 为了避免飞机被边界“卡死”，先计算期望位置再 clamp
            Vector2 curPos = transform.position;
            Vector2 desiredPos = curPos + moveDir * finalSpeed * Time.deltaTime;

            Vector2 clampedPos = desiredPos;
            clampedPos.x = Mathf.Clamp(clampedPos.x, -GameConfig.W / 2f + radius, GameConfig.W / 2f - radius);
            clampedPos.y = Mathf.Clamp(clampedPos.y, -GameConfig.H / 2f + radius, GameConfig.H / 2f - radius);

            // 如果期望位置被 clamp（说明撞到边缘），飞机立刻改成“直接追向玩家”纠正
            if (typeKey == "aircraft" && (clampedPos - desiredPos).sqrMagnitude > 0.0001f)
            {
                moveDir = dirToPlayer;

                desiredPos = curPos + moveDir * finalSpeed * Time.deltaTime;
                clampedPos = desiredPos;
                clampedPos.x = Mathf.Clamp(clampedPos.x, -GameConfig.W / 2f + radius, GameConfig.W / 2f - radius);
                clampedPos.y = Mathf.Clamp(clampedPos.y, -GameConfig.H / 2f + radius, GameConfig.H / 2f - radius);
            }

            transform.position = new Vector3(clampedPos.x, clampedPos.y, transform.position.z);

            // 贴图旋转
            float angleRadMove = Mathf.Atan2(moveDir.y, moveDir.x);
            transform.rotation = Quaternion.Euler(0f, 0f,
                angleRadMove * Mathf.Rad2Deg + spriteForwardOffsetDegrees);

            // ------------------ 射击 ------------------
            float shootDist = 350f;
            if (typeKey == "aircraft") shootDist = 520f;
            else if (typeKey == "armored") shootDist = 460f;
            if (dist < shootDist)
            {
                shootCd -= Time.deltaTime;
                if (shootCd <= 0f)
                {
                    if (BulletPool.I != null)
                    {
                        float finalBspd = bulletSpeed * jammingMult;
                        BulletPool.I.Spawn(
                            transform.position,
                            dirToPlayer,
                            finalBspd,
                            dmg,
                            isPlayer: false,
                            radius: bulletSize
                        );
                    }
                    shootCd = fireRate;
                }
            }

            // ------------------ 补给舰治疗 ------------------
            if (typeKey == "supply")
                SupplyHealUpdate();
        }

        // ====================== 燃烧 DoT 结算 ======================
        if (burnTimer > 0f)
        {
            burnTimer -= Time.deltaTime;
            burnTickAcc += Time.deltaTime;

            if (burnTickAcc >= GameConfig.BurnTickRate)
            {
                burnTickAcc = 0f;
                int burnDps = (int)(GameConfig.BurnBaseDps + player.burnStack * GameConfig.BurnDpsPerStack);
                // 海怪boss：火焰 DoT 额外提升
                if (typeKey == "boss_seamonster")
                    burnDps = Mathf.RoundToInt(burnDps * 2.0f);
                // 每个 tick 共造成 1.5 倍 DPS；保留原实现（两次 Hurt 各自结算一次护甲减算）
                Hurt(burnDps);
                Hurt((int)(burnDps * 0.5f));
            }
        }

        // ====================== 信号干扰电弧特效 ======================
        if (p != null && p.jammingTimer > 0f && !(typeKey == "sea" && isHidden) && !(typeKey == "boss_submarine" && subHidden) && Random.value < 0.15f)
        {
            ParticlePool.Spawn(
                transform.position + (Vector3)(Random.insideUnitCircle * radius),
                Random.insideUnitCircle * 50f,
                0.9f, 0.2f, 6f, 0f,
                new Color(0.2f, 0.8f, 1f, 1f), // 蓝色
                new Color(0.2f, 0.8f, 1f, 0f),
                50);
        }
    }

    void OnEnable() => All.Add(this);
    void OnDisable()
    {
        All.Remove(this);
        if (countedAsBossGunship)
        {
            ActiveBossGunships = Mathf.Max(0, ActiveBossGunships - 1);
            countedAsBossGunship = false;
        }

        if (countedAsBossCarrier)
        {
            ActiveBossCarriers = Mathf.Max(0, ActiveBossCarriers - 1);
            countedAsBossCarrier = false;
        }

        if (countedAsBossSubmarine)
        {
            ActiveBossSubmarines = Mathf.Max(0, ActiveBossSubmarines - 1);
            countedAsBossSubmarine = false;
        }

        if (countedAsBossSeaMonster)
        {
            ActiveBossSeaMonsters = Mathf.Max(0, ActiveBossSeaMonsters - 1);
            countedAsBossSeaMonster = false;
        }
    }

    // 受到伤害 hp归零死亡
    public void Hurt(int dmg)
    {
        if (!alive) return;

        // 海怪潜伏时不可被攻击
        if (typeKey == "sea" && isHidden) return;

        // 潜水艇潜伏时不可被攻击
        if (typeKey == "boss_submarine" && subHidden) return;

        // 护甲：伤害减算（直接减算，允许减到 0）
        dmg -= armor;
        if (dmg <= 0) return;

        // 装甲舰：在护甲减算基础上再乘减伤系数
        if (typeKey == "armored")
            dmg = Mathf.RoundToInt(dmg * GameConfig.ArmoredDamageTakenMult);

        if (dmg <= 0) return;

        hp -= dmg;
        if (hp <= 0)
            Die();
    }

    void Die()
    {
        alive = false;

        if (countedAsBossGunship)
        {
            ActiveBossGunships = Mathf.Max(0, ActiveBossGunships - 1);
            countedAsBossGunship = false;
        }

        if (countedAsBossCarrier)
        {
            ActiveBossCarriers = Mathf.Max(0, ActiveBossCarriers - 1);
            countedAsBossCarrier = false;
        }

        if (countedAsBossSubmarine)
        {
            ActiveBossSubmarines = Mathf.Max(0, ActiveBossSubmarines - 1);
            countedAsBossSubmarine = false;
        }

        if (countedAsBossSeaMonster)
        {
            ActiveBossSeaMonsters = Mathf.Max(0, ActiveBossSeaMonsters - 1);
            countedAsBossSeaMonster = false;
        }

        // 统计得分
        if (player != null)
        {
            player.kills++;
            player.score += (typeKey == "battleship" || typeKey == "boss_gunship" || typeKey == "boss_carrier" || typeKey == "boss_submarine" || typeKey == "boss_seamonster")
                ? GameConfig.ScoreBoss
                : GameConfig.ScoreEnemy;
        }
        if (boomPrefab != null) Instantiate(boomPrefab, transform.position, Quaternion.identity);

        // 死亡回响
        Player p = GameManager.I.player;
        if (p != null && p.deathRingStack > 0 && !killedByRing && BulletPool.I != null) //如果是环弹击杀就不触发
        {
            int ringCount = GameConfig.DeathRingBulletCount;
            int ringDmg = Mathf.Max(1, (int)((GameConfig.BulletDmg + p.dmgBonus) * GameConfig.DeathRingDmgRatio)); // 一半伤害
            for (int i = 0; i < ringCount; i++)
            {
                float angle = i * (Mathf.PI * 2f / ringCount);
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

                // 生成环形子弹（传入速度、伤害、半径）
                Bullet ringB = BulletPool.I.Spawn(transform.position, dir, GameConfig.DeathRingBulletSpeed, ringDmg, true, GameConfig.DeathRingBulletRadius);
                ringB.isRingBullet = true; // 标记为环弹
            }
        }
        if (p != null)
        {
            // 吸血
            if (p.lifestealStack > 0)
                p.dur = Mathf.Min(GameConfig.MaxDur + p.maxDurBonus, p.dur + (3 + p.lifestealStack * 2));

            // 杀戮契约
            if (p.bloodOathPending)
            {
                p.bloodOathKills++;
                if (p.bloodOathKills >= 15)
                {
                    p.dmgBonus += 20;
                    p.bloodOathPending = false;
                    p.bloodOathCompleted++;
                }
            }
        }
        // 掉落判定
        float r = Random.Range(0f, 100f);
        float fuelDropRate = (typeKey == "battleship" || typeKey == "boss_gunship" || typeKey == "boss_carrier" || typeKey == "boss_submarine" || typeKey == "boss_seamonster") ? 25f : 100f; // 战舰/Boss 掉燃料概率低

        string dropType = null;
        Sprite dropSprite = null;

        // 护盾
        if (r < GameConfig.DropShieldP)
        {
            dropType = "shield"; dropSprite = shieldSprite;
        }
        // 射速
        else if (r < GameConfig.DropShieldP + GameConfig.DropFireRateP)
        {
            dropType = "fire_rate"; dropSprite = fireRateSprite;
        }
        // 减速
        else if (r < GameConfig.DropShieldP + GameConfig.DropFireRateP + GameConfig.DropJammingP) // ★ 新增 5% 减速
        {
            dropType = "jamming"; dropSprite = jammingSprite;
        }
        // 双发
        else if (r < GameConfig.DropShieldP + GameConfig.DropFireRateP + GameConfig.DropJammingP + GameConfig.DropUp)
        {
            dropType = "upgrade"; dropSprite = upgradeSprite;
        }
        // 修复
        else if (r < GameConfig.DropShieldP + GameConfig.DropFireRateP + GameConfig.DropUp + GameConfig.DropRepP)
        {
            dropType = "repair";
            dropSprite = repairSprite;
        }
        // 燃料
        else if (r < fuelDropRate)
        {
            dropType = "fuel";
            dropSprite = fuelSprite;
        }

        if (dropType != null && dropPrefab != null)
        {
            GameObject dropObj = Instantiate(dropPrefab, transform.position, Quaternion.identity);
            dropObj.GetComponent<Drop>().Init(dropType, dropSprite);
        }

        // 修复：Boss/精英死亡时清理残留预警/蓄力特效
        if (typeKey == "boss_gunship" && bossLaserLine != null)
        {
            Destroy(bossLaserLine.gameObject);
            bossLaserLine = null;
        }

        // 触手：蓄力框对象未挂父物体，需要手动清理
        if (typeKey == "boss_tentacle")
        {
            if (tentacleChargeBoxLine != null)
            {
                Destroy(tentacleChargeBoxLine.gameObject);
                tentacleChargeBoxLine = null;
            }
            if (tentacleChargeFillGo != null)
            {
                Destroy(tentacleChargeFillGo);
                tentacleChargeFillGo = null;
            }
            tentacleChargeMeshFilter = null;
            tentacleChargeMeshRenderer = null;
            tentacleChargeMesh = null;
        }

        // 海怪精英：近战弧形填充对象未挂父物体
        if (typeKey == "sea")
        {
            DestroySeaMeleeWarnFill();
        }

        // 海怪boss：波浪线条/嘴部扇形填充对象未挂父物体
        if (typeKey == "boss_seamonster")
        {
            if (seaBossWaveLine != null)
            {
                Destroy(seaBossWaveLine.gameObject);
                seaBossWaveLine = null;
            }
            if (seaBossWaveLineSide1 != null)
            {
                Destroy(seaBossWaveLineSide1.gameObject);
                seaBossWaveLineSide1 = null;
            }
            if (seaBossWaveLineSide2 != null)
            {
                Destroy(seaBossWaveLineSide2.gameObject);
                seaBossWaveLineSide2 = null;
            }
            if (seaBossMouthConeFillGo != null)
            {
                Destroy(seaBossMouthConeFillGo);
                seaBossMouthConeFillGo = null;
            }
            seaBossMouthConeMesh = null;
            seaBossMouthConeMeshFilter = null;
            seaBossMouthConeMeshRenderer = null;
        }

        Destroy(gameObject);
        if (AudioManager.I != null) AudioManager.I.PlayBoom();
    }

    void AutoScaleSprite()
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr == null || sr.sprite == null) return;
        Vector2 size = sr.sprite.bounds.size;
        float maxSide = Mathf.Max(size.x, size.y);
        if (maxSide > 0.001f)
        {
            float s = visualMaxSize / maxSide;
            transform.localScale = new Vector3(s, s, 1f);

        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
