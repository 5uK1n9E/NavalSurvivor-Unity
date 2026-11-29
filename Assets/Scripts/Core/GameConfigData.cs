// GameConfigData.cs
// 可调数值的 ScriptableObject 配置资产。
// GameConfig 静态门面在运行时读取本资产；找不到资产时使用内存默认实例（数值与原常量一致）。
//
// 创建资产（可选，一次性）：
//   Project 窗口右键 -> Create -> NavalSurvivor -> Game Config
//   并把资产移动到 Assets/Resources/GameConfig.asset 即可被自动加载。
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "GameConfig", menuName = "NavalSurvivor/Game Config", order = 0)]
public class GameConfigData : ScriptableObject
{
    [System.Serializable]
    public class EnemyTypeEntry
    {
        public string key;
        public int hp;
        [Tooltip("帧速（像素/帧，60FPS）")] public float speedPerFrame;
        public int dmg;
        [Tooltip("射击间隔（帧，60FPS）")] public float fireRateFrames;
        public int sz;
        public int bulletSize;
        [Tooltip("弹速（像素/帧，60FPS）")] public float bulletSpeedPerFrame;
        public int armor;
        public Color32 color;
    }

    // ==================== 资源管理 ====================
    [Header("资源管理")]
    public float maxFuel = 100f;
    [Tooltip("帧")] public float fuelCostPerFrame = 0.015f;
    [Tooltip("帧")] public float fuelCostSprintPerFrame = 0.05f;
    public float fuelDepletedDurDrainPerSecond = 2.5f;
    public int maxDur = 100;

    // ==================== 胜利波次 ====================
    [Header("胜利波次")]
    public int winWaves = 10;
    public int winWavesStory1 = 3;
    public int winWavesStory2 = 3;
    public int winWavesStory3 = 5;
    public float[] storyHpMult = { 0.15f, 0.30f, 0.45f };

    // ==================== 导弹轰炸 ====================
    [Header("导弹轰炸")]
    [Tooltip("帧")] public float missileMinSpacingFrames = 900f;
    public int missileCountMin = 2;
    public int missileCountMax = 4;
    [Tooltip("帧")] public float missileCountdownFrames = 120f;
    [Tooltip("帧")] public float missileExplodeDurationFrames = 180f;
    public int missileRadius = 80;
    public int missileDamage = 25;
    public int missileEnemyDamage = 10;

    // ==================== 道具掉落 ====================
    [Header("道具掉落")]
    public int dropFuel = 18;
    public int dropRepair = 12;
    public int dropUp = 5;
    public int dropRepP = 35;
    public int dropShieldP = 5;
    public int dropFireRateP = 5;
    public int dropJammingP = 5;

    // ==================== 得分 ====================
    [Header("得分")]
    public int scoreEnemy = 10;
    public int scoreBoss = 50;
    public int scoreFuel = 5;
    public int scoreRepair = 8;
    public int scoreUpgrade = 15;

    // ==================== 战斗参数 ====================
    [Header("战斗参数")]
    [Tooltip("帧速")] public float playerSpeedPerFrame = 3.5f;
    [Tooltip("帧速")] public float playerSprintSpeedPerFrame = 6.3f;
    [Tooltip("帧")] public float shootIntervalFrames = 13f;
    public int bulletDmg = 10;
    [Tooltip("帧速")] public float bulletSpeedPerFrame = 8f;
    public float spread = 0.15f;
    public int range = 380;
    [Tooltip("帧")] public float hintDurationFrames = 180f;
    [Tooltip("帧")] public float invincibleDurationFrames = 45f;
    [Tooltip("帧")] public float strengthenDurationFrames = 600f;

    [Header("贴图尺寸")]
    public int playerSize = 80;

    // ==================== 强化道具 ====================
    [Header("强化道具")]
    [Tooltip("帧")] public float fireRateBoostDurationFrames = 900f;
    public float fireRateBoostMult = 0.6f;
    [Tooltip("帧")] public float signalJammingDurationFrames = 360f;
    public float jammingSpeedMult = 0.45f;

    // ==================== 敌舰配置 ====================
    [Header("敌舰配置（speed/fireRate/bulletSpeed 以 60FPS 帧为单位）")]
    public List<EnemyTypeEntry> etypes = DefaultEntries();

    // ==================== 生存模式敌军成长 ====================
    [Header("生存模式敌军成长")]
    public int waveStageLength = 10;
    public float waveHpPerWave = 0.10f;
    public float waveHpStageBonus = 0.80f;
    public int waveCountPerWave = 2;
    public int waveCountStageBonus = 5;

    // ==================== 精英：海怪 ====================
    [Header("精英：海怪（潜伏->逼近->近战）")]
    public float seaRevealDistance = 220f;
    public float seaMeleeRange = 190f;
    public float seaMeleeArcHalfAngle = 80f;
    public float seaMeleeWindup = 0.6f;
    public float seaMeleeCooldown = 1.2f;
    public float seaMeleeWarnRadius = 170f;
    public float seaMeleeDamageMult = 2.5f;
    public float seaAttackDuration = 7.0f;
    public float seaMaxHiddenTime = 18.0f;
    public float seaMinHiddenTime = 2.0f;
    public float seaHiddenMoveSpeedMult = 1.35f;
    public float seaHiddenAlpha = 0.40f;

    // ==================== Boss 通用 ====================
    [Header("Boss 通用")]
    public int bossWaveInterval = 10;
    public int bossPostKillBoostWaves = 10;
    public float bossPostKillStatBoostMult = 1.35f;
    public float bossMinionRatio = 0.60f;
    public float bossFuelCostMult = 0.60f;
    public float bossFuelDropInterval = 10.0f;
    public int bossFuelDropCount = 1;

    // ==================== Boss：航母 ====================
    [Header("Boss：航母召唤")]
    public float carrierSummonRadiusMin = 320f;
    public float carrierSummonRadiusMax = 520f;
    public float carrierSummonInterval = 10f;
    public int carrierAircraftPerSummonMin = 4;
    public int carrierAircraftPerSummonMax = 6;
    public int carrierNormalShipsPerSummonMin = 2;
    public int carrierNormalShipsPerSummonMax = 3;
    public int carrierSupplyPerSummonMin = 1;
    public int carrierSupplyPerSummonMax = 2;
    public int carrierMaxMinions = 14;
    public float carrierMinionRadiusMult = 1.15f;
    public float carrierMinionVisualSizeMult = 1.25f;
    public float carrierBossRadiusMult = 0.25f;

    [Header("Boss：航母技能【战斗动员】——召唤时强化本批召唤物")]
    [Tooltip("召唤物移动速度倍率")] public float carrierMinionSpeedBuffMult = 1.35f;
    [Tooltip("召唤物弹幕速度倍率")] public float carrierMinionBulletSpeedBuffMult = 1.30f;

    // ==================== Boss：潜水艇 ====================
    [Header("Boss：潜水艇（潜伏->上浮攻击->下潜）")]
    public float subMinOrbitDist = 320f;
    public float subMaxOrbitDist = 480f;
    [Tooltip("环绕换向平均间隔（秒）")] public float subOrbitDirChangeInterval = 1.6f;
    [Tooltip("潜伏持续时间（不可被攻击）")] public float subSubmergeDuration = 6.0f;
    [Tooltip("上浮激光预警时长（可被攻击，预警期激光方向已冻结供躲避）")] public float subSurfaceWarnDuration = 1.5f;
    [Tooltip("上浮攻击窗口（可被攻击）")] public float subAttackDuration = 4.0f;
    public float subHiddenAlpha = 0.35f;
    [Tooltip("潜伏时移速倍率")] public float subHiddenMoveSpeedMult = 1.2f;
    [Tooltip("激光射程（贯穿全图）")] public float subLaserRange = 3000f;
    [Tooltip("激光粗细")] public float subLaserThickness = 16f;
    [Tooltip("激光伤害倍率（低频率高伤害）")] public float subLaserDmgMult = 3.2f;
    [Tooltip("激光发射后视觉残留时长（秒）")] public float subLaserFireVisualDur = 0.3f;
    [Tooltip("上浮时鱼雷间隔（秒）")] public float subTorpedoInterval = 1.4f;
    [Tooltip("潜伏时鱼雷间隔（秒，更低频）")] public float subTorpedoHiddenInterval = 2.6f;
    [Tooltip("鱼雷伤害倍率（低伤害）")] public float subTorpedoDmgMult = 0.45f;
    [Tooltip("鱼雷速度倍率（较慢但追踪）")] public float subTorpedoSpeedMult = 0.75f;
    [Tooltip("鱼雷追踪转向速度（度/秒）")] public float subTorpedoTurnRate = 150f;
    [Tooltip("鱼雷基础血量（可被玩家子弹摧毁）")] public int subTorpedoHp = 30;
    [Tooltip("鱼雷碰撞半径")] public float subTorpedoRadius = 16f;
    [Tooltip("鱼雷寿命（秒）")] public float subTorpedoLife = 20f;
    [Tooltip("鱼雷视觉尺寸 = 碰撞圈直径 × 该倍率")] public float subTorpedoVisualScaleMult = 3.0f;
    [Tooltip("环形弹幕间隔（秒，上浮时）")] public float subBarrageInterval = 0.8f;
    public int subBarrageCount = 10;
    [Tooltip("弹幕伤害倍率")] public float subBarrageDmgMult = 0.5f;

    // ==================== Boss：武装军舰 ====================
    [Header("Boss：武装军舰")]
    public float bossGunshipMinOrbitDist = 280f;
    public float bossGunshipMaxOrbitDist = 430f;
    public float bossGunshipSideFacingSpeed = 1.0f;
    public float bossGunshipBulletPhaseDur = 4.0f;
    [Tooltip("激光预警时长（预警期方向已冻结供躲避）")] public float bossGunshipLaserWarnDur = 1.0f;
    public float bossGunshipLaserFireDur = 0.35f;
    public float bossGunshipLaserCooldown = 6.0f;
    public float bossGunshipRingInterval = 0.55f;
    public int bossGunshipRingCount = 22;
    public float bossGunshipHorizontalInterval = 0.45f;
    public float bossGunshipContinuousInterval = 0.10f;
    [Tooltip("激光射程（贯穿全图）")] public float bossGunshipLaserRange = 3000f;
    [Tooltip("激光粗细")] public float bossGunshipLaserThickness = 18f;
    public float bossGunshipBulletDmgMult = 0.35f;
    public float bossGunshipLaserDmgMult = 2.8f;
    public float bossGunshipBulletSpeedMult = 1.0f;

    // ==================== 精英：装甲舰 / 补给舰 ====================
    [Header("精英：装甲舰 / 补给舰")]
    public float armoredDamageTakenMult = 0.60f;
    public float supplyHealRadius = 220f;
    public float supplyHealInterval = 4.0f;
    public float supplyHealDmgMult = 1.0f;

    // ==================== 卡牌强化系统 ====================
    [Header("卡牌强化系统")]
    public int cardWaveInterval = 1;
    public float upgradeRareChance = 0.20f;
    public float upgradeEpicChance = 0.08f;
    public float upgradeGoldChance = 0.03f;

    // ==================== 新强化：巨舰弱点 / 碎盾反击 / 烈焰增幅 / 烈焰扩散 ====================
    [Header("巨舰弱点（蓝）：Boss 初始血量降低")]
    public int bossWeakenMaxStack = 25;
    [Tooltip("每层降低比例")] public float bossWeakenHpPerStack = 0.02f;
    [Tooltip("降低上限")] public float bossWeakenHpCap = 0.5f;

    [Header("碎盾反击（紫）：护盾破碎反弹附近敌弹")]
    public float shieldReflectRadius = 240f;
    public int shieldReflectDmgBase = 12;
    [Tooltip("每层增加反弹伤害")] public int shieldReflectDmgPerStack = 8;
    [Tooltip("每层受到的伤害加深比例（副作用）")] public float shieldReflectDamageTakenPerStack = 0.10f;

    [Header("烈焰增幅（蓝）：喷射火焰伤害提升")]
    [Tooltip("每层伤害倍率提升")] public float fireBreathDmgMultPerStack = 0.25f;

    [Header("烈焰扩散（紫）：频率/范围增大、伤害降低")]
    [Tooltip("每层冷却缩短比例")] public float fireBreathSpreadCdReducePerStack = 0.15f;
    [Tooltip("冷却下限（秒）")] public float fireBreathSpreadCdMin = 1.2f;
    [Tooltip("每层范围增加")] public float fireBreathSpreadRangePerStack = 40f;
    [Tooltip("每层半角增加（度）")] public float fireBreathSpreadAnglePerStack = 8f;
    [Tooltip("每层伤害降低比例")] public float fireBreathSpreadDmgPenaltyPerStack = 0.12f;
    [Tooltip("伤害倍率下限")] public float fireBreathSpreadDmgMinMult = 0.5f;

    // ==================== 燃烧子弹 DoT ====================
    [Header("燃烧子弹 DoT")]
    public float burnBaseDps = 2f;
    public float burnBaseDuration = 3.0f;
    public float burnDpsPerStack = 1f;
    public float burnDurPerStack = 0.8f;
    public float burnTickRate = 0.5f;

    // ==================== 连锁闪电 ====================
    [Header("连锁闪电")]
    public int chainLightningBaseRadius = 120;
    public int chainLightningBaseDamage = 6;
    public int chainLightningRadiusPerStack = 25;
    public int chainLightningDmgPerStack = 3;
    public int chainLightningMaxTarget = 4;

    // ==================== 导弹偏转 ====================
    [Header("导弹偏转")]
    public float missileShuntPlayerDamageReducePerStack = 0.15f;
    public float missileShuntEnemyDamageBonusPerStack = 0.20f;
    public float missileShuntPlayerMinMult = 0.10f;

    // ==================== 反击 / 浴血 / 满盈 ====================
    [Header("反击 / 浴血 / 满盈")]
    public int counterStrikeDamage = 18;
    public int lifestealBaseHeal = 3;
    public int lifestealPerStack = 2;
    public int fullHpBonusDmgPerStack = 4;

    // ==================== 重型装甲 / 钢铁碰撞 ====================
    [Header("重型装甲 / 钢铁碰撞")]
    public int heavyArmorPlayerSizePerStack = 6;
    public int heavyArmorDefPerStack = 8;
    public float heavyArmorSpdPenaltyPerStack = 0.4f;
    public int collisionDamagePerStack = 10;
    public int collisionArmorPenaltyPerStack = 3;

    // ==================== 自动瞄准 ====================
    [Header("自动瞄准")]
    public float autoAimFireRateMultPerStack = 0.20f;
    public float autoAimFireRateMultMin = 0.30f;
    public float autoAimDmgMultPerStack = 0.12f;
    public float autoAimDmgMultMin = 0.40f;

    // ==================== 强化轰炸 ====================
    [Header("强化轰炸")]
    public float bombardmentDmgMultPerStack = 0.30f;
    public float bombardmentSpacingMultPerStack = 0.15f;
    public float bombardmentSpacingMultMin = 0.20f;
    [Tooltip("帧")] public float bombardmentSpacingFloorFrames = 180f;
    public int missileCountPerStack = 1;
    public int missileCountCap = 12;

    // ==================== 血祭 / 杀戮契约 ====================
    [Header("血祭 / 杀戮契约")]
    public int bloodPactMaxDurPerStack = 50;
    public float bloodPactDurMult = 0.7f;
    public int bloodPactMinDur = 20;
    public int bloodOathDmgPenalty = 8;
    public int bloodOathKillTarget = 15;
    public int bloodOathDmgReward = 20;

    // ==================== 超载反应 ====================
    [Header("超载反应")]
    public float overloadBaseMult = 1.5f;
    public float overloadChainBonus = 0.2f;
    public float overloadBurnBonus = 0.2f;

    // ==================== 轰炸协议 / 齐射协议 ====================
    [Header("轰炸协议 / 齐射协议")]
    [Tooltip("帧")] public float bombardmentModeSpacingFrames = 450f;
    public float bombardmentModeDmgMult = 3.0f;
    public int bombardmentModeCountBonus = 5;
    public float volleyProtocolDmgMult = 1.8f;

    // ==================== 血怒 / 静海协议 ====================
    [Header("血怒 / 静海协议")]
    public float bloodlustBaseMult = 0.10f;
    public float bloodlustMaxMult = 1.00f;
    public float bloodlustTriggerRatio = 0.10f;
    [Tooltip("帧")] public float shieldChargeDurationFrames = 480f;

    // ==================== 不屈意志 / 死亡回响 ====================
    [Header("不屈意志 / 死亡回响")]
    public float reviveHealRatio = 0.5f;
    [Tooltip("帧")] public float reviveInvincibleDurationFrames = 120f;
    public int deathRingBulletCount = 12;
    public float deathRingDmgRatio = 0.5f;
    [Tooltip("帧速")] public float deathRingBulletSpeedPerFrame = 6.0f;
    public int deathRingBulletRadius = 4;

    // ==================== 烈焰喷射 ====================
    [Header("烈焰喷射")]
    [Tooltip("帧")] public float fireBreathCooldownFrames = 180f;
    public float fireBreathBulletDmgMult = 2.0f;
    public float fireBreathCloseRangeExtraMult = 2.0f;
    public int fireBreathRange = 280;
    public int fireBreathHalfAngle = 35;
    [Tooltip("帧")] public float fireBreathVisualDurationFrames = 24f;

    // ==================== 默认敌舰表 ====================
    public static List<EnemyTypeEntry> DefaultEntries() => new List<EnemyTypeEntry>
    {
        new EnemyTypeEntry { key = "scout",       hp = 25,   speedPerFrame = 1.5f,  dmg = 5,  fireRateFrames = 100f, sz = 26,  bulletSize = 8,  bulletSpeedPerFrame = 3f,   armor = 2,  color = new Color32(175, 55, 55, 255) },
        new EnemyTypeEntry { key = "cruiser",     hp = 60,   speedPerFrame = 0.9f,  dmg = 10, fireRateFrames = 80f,  sz = 40,  bulletSize = 12, bulletSpeedPerFrame = 3f,   armor = 3,  color = new Color32(150, 45, 45, 255) },
        new EnemyTypeEntry { key = "battleship",  hp = 90,   speedPerFrame = 0.5f,  dmg = 15, fireRateFrames = 55f,  sz = 50,  bulletSize = 16, bulletSpeedPerFrame = 4f,   armor = 4,  color = new Color32(130, 38, 38, 255) },
        // 精英怪（第 5 波后出现）
        new EnemyTypeEntry { key = "armored",     hp = 150,  speedPerFrame = 0.62f, dmg = 22, fireRateFrames = 70f,  sz = 78,  bulletSize = 12, bulletSpeedPerFrame = 3.2f, armor = 6,  color = new Color32(120, 200, 70, 255) },
        new EnemyTypeEntry { key = "aircraft",    hp = 100,  speedPerFrame = 1.85f, dmg = 10, fireRateFrames = 28f,  sz = 28,  bulletSize = 6,  bulletSpeedPerFrame = 4f,   armor = 1,  color = new Color32(230, 215, 90, 255) },
        new EnemyTypeEntry { key = "sea",         hp = 100,  speedPerFrame = 0.8f,  dmg = 20, fireRateFrames = 999f, sz = 32,  bulletSize = 10, bulletSpeedPerFrame = 3.2f, armor = 5,  color = new Color32(70, 190, 255, 255) },
        new EnemyTypeEntry { key = "supply",      hp = 100,  speedPerFrame = 0.9f,  dmg = 10, fireRateFrames = 60f,  sz = 42,  bulletSize = 10, bulletSpeedPerFrame = 3.2f, armor = 1,  color = new Color32(255, 170, 60, 255) },
        // Boss（武装军舰：高火力高防御）
        new EnemyTypeEntry { key = "boss_gunship", hp = 1800, speedPerFrame = 0.5f, dmg = 40, fireRateFrames = 18f,  sz = 100, bulletSize = 15, bulletSpeedPerFrame = 5.2f, armor = 10, color = new Color32(235, 90, 40, 255) },
        // Boss（航母：大型，高生命防御，不发射弹幕，周期性召唤）
        new EnemyTypeEntry { key = "boss_carrier", hp = 3800, speedPerFrame = 0.0f, dmg = 22, fireRateFrames = 999f, sz = 260, bulletSize = 15, bulletSpeedPerFrame = 5.0f, armor = 5,  color = new Color32(70, 160, 255, 255) },
        // Boss（潜水艇：生命较低、体型较小、移速更高，常态潜伏仅攻击前后可被攻击）
        new EnemyTypeEntry { key = "boss_submarine", hp = 1200, speedPerFrame = 2.2f, dmg = 26, fireRateFrames = 45f, sz = 70, bulletSize = 10, bulletSpeedPerFrame = 4.2f, armor = 4, color = new Color32(90, 140, 180, 255) },

        // Boss（海怪boss：更高生命、更低防御，嘴炮弹幕+触手+海浪+召唤精英）
        new EnemyTypeEntry { key = "boss_seamonster", hp = 5200, speedPerFrame = 0.0f, dmg = 28, fireRateFrames = 999f, sz = 320, bulletSize = 15, bulletSpeedPerFrame = 5.0f, armor = 3, color = new Color32(70, 180, 140, 255) },

        // 触手召唤物：负责红色长方框蓄力拍击 + 治疗海怪boss
        new EnemyTypeEntry { key = "boss_tentacle", hp = 650, speedPerFrame = 1.8f, dmg = 30, fireRateFrames = 999f, sz = 95, bulletSize = 10, bulletSpeedPerFrame = 4.0f, armor = 1, color = new Color32(110, 220, 180, 255) },
    };

    // ==================== 加载与缓存 ====================
    private static GameConfigData loaded;
    private static bool loadAttempted;

    // 优先从 Resources/GameConfig.asset 加载；不存在则用内存默认实例（保证零配置可运行）
    public static GameConfigData Load()
    {
        if (!loadAttempted)
        {
            loadAttempted = true;
            loaded = Resources.Load<GameConfigData>("GameConfig");
        }
        if (loaded == null)
            loaded = CreateInstance<GameConfigData>();
        return loaded;
    }

#if UNITY_EDITOR
    void OnValidate() => InvalidateCaches();
#endif
    public static void InvalidateCaches()
    {
        etypesCache = null;
    }

    // ==================== 敌舰字典构建（帧 -> 秒换算在这里完成） ====================
    private static Dictionary<string, GameConfig.EnemyStats> etypesCache;

    public Dictionary<string, GameConfig.EnemyStats> GetETypes()
    {
        if (etypesCache != null) return etypesCache;

        etypesCache = new Dictionary<string, GameConfig.EnemyStats>();

        // 合并默认敌舰表：确保即使 Resources/GameConfig.asset 旧版本没有新 key 也能正常运行
        var src = new List<EnemyTypeEntry>(DefaultEntries());
        if (etypes != null && etypes.Count > 0)
        {
            foreach (var custom in etypes)
            {
                if (custom == null || string.IsNullOrEmpty(custom.key)) continue;
                int idx = src.FindIndex(x => x != null && x.key == custom.key);
                if (idx >= 0) src[idx] = custom;
                else src.Add(custom);
            }
        }
        foreach (var e in src)
        {
            if (e == null || string.IsNullOrEmpty(e.key)) continue;
            etypesCache[e.key] = new GameConfig.EnemyStats
            {
                hp = e.hp,
                speed = e.speedPerFrame * GameConfig.FPS,
                dmg = e.dmg,
                fireRate = e.fireRateFrames / GameConfig.FPS,
                sz = e.sz,
                bulletSize = e.bulletSize,
                bulletSpeed = e.bulletSpeedPerFrame * GameConfig.FPS,
                armor = e.armor,
                color = e.color
            };
        }
        return etypesCache;
    }
}
