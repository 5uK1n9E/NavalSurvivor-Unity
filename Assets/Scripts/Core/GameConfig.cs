// GameConfig.cs
// 静态门面：所有调用方保持 GameConfig.Xxx 不变。
// 可调数值转发到 GameConfigData（ScriptableObject，Resources/GameConfig.asset 可选；
// 不存在资产时使用内存默认值，数值与原常量完全一致）。
using System.Collections.Generic;
using UnityEngine;

public static class GameConfig
{
    private static GameConfigData d;
    private static GameConfigData D => d != null ? d : (d = GameConfigData.Load());

    //  调试
    public const bool DebugMode = false;

    //  屏幕 / 分辨率
    public const int W = 2400;
    public const int H = 1600;
    public const float FPS = 60f;

    public const float PixelsPerUnit = 1f;
    // 坐标系原点偏移
    public const float OriginOffsetX = W / 2f;
    public const float OriginOffsetY = H / 2f;

    // 帧秒换算
    public static float FramesToSeconds(float frames) => frames / FPS;
    public static float SecondsToFrames(float seconds) => seconds * FPS;

    //  颜色
    public static readonly Color32 C_SEA = new Color32(8, 35, 75, 255);
    public static readonly Color32 C_WAVE = new Color32(18, 65, 115, 255);
    public static readonly Color32 C_PLAYER = new Color32(70, 90, 110, 255);
    public static readonly Color32 C_PLAYER_D = new Color32(155, 55, 55, 255);
    public static readonly Color32 C_FUEL = new Color32(240, 200, 40, 255);
    public static readonly Color32 C_REPAIR = new Color32(40, 215, 90, 255);
    public static readonly Color32 C_UPGRADE = new Color32(200, 75, 240, 255);
    public static readonly Color32 C_SHIELD = new Color32(60, 140, 255, 255);
    public static readonly Color32 C_FIRE_RATE = new Color32(255, 220, 50, 255);
    public static readonly Color32 C_JAMMING = new Color32(60, 180, 255, 255);
    public static readonly Color32 C_BULLET = new Color32(255, 240, 70, 255);
    public static readonly Color32 C_ENEMY_B = new Color32(255, 90, 90, 255);
    public static readonly Color32 C_WHITE = new Color32(255, 255, 255, 255);
    public static readonly Color32 C_DIM = new Color32(150, 150, 150, 255);
    public static readonly Color32 C_DARK = new Color32(15, 28, 50, 255);

    // 按钮颜色
    public static readonly Color32 BTN_START = new Color32(25, 65, 90, 255);
    public static readonly Color32 BTN_START_H = new Color32(35, 90, 120, 255);
    public static readonly Color32 BTN_EXIT = new Color32(55, 35, 35, 255);
    public static readonly Color32 BTN_EXIT_H = new Color32(80, 45, 45, 255);
    public static readonly Color32 BTN_MENU = new Color32(30, 55, 80, 255);
    public static readonly Color32 BTN_MENU_H = new Color32(42, 78, 110, 255);
    public static readonly Color32 BTN_RESTART = new Color32(30, 70, 50, 255);
    public static readonly Color32 BTN_RESTART_H = new Color32(42, 100, 70, 255);
    public static readonly Color32 BTN_PAUSE = new Color32(40, 40, 60, 255);
    public static readonly Color32 BTN_PAUSE_H = new Color32(60, 60, 90, 255);

    //  资源管理
    public static float MaxFuel => D.maxFuel;
    // 燃料消耗
    public static float FuelCostPerSecond => D.fuelCostPerFrame * FPS;
    public static float FuelCostSprintPerSecond => D.fuelCostSprintPerFrame * FPS;

    // 燃料耗尽后：不立刻失败，而是缓慢扣除耐久（dur）
    public static float FuelDepletedDurDrainPerSecond => D.fuelDepletedDurDrainPerSecond;

    public static int MaxDur => D.maxDur;

    // 胜利波次
    public static int WinWaves => D.winWaves;
    public static int WinWavesStory1 => D.winWavesStory1;
    public static int WinWavesStory2 => D.winWavesStory2;
    public static int WinWavesStory3 => D.winWavesStory3;
    public static float[] StoryHpMult => D.storyHpMult;

    //  导弹轰炸
    public static float MissileMinSpacing => D.missileMinSpacingFrames / FPS;
    public static int MissileCountMin => D.missileCountMin;
    public static int MissileCountMax => D.missileCountMax;
    public static float MissileCountdown => D.missileCountdownFrames / FPS;
    public static float MissileExplodeDuration => D.missileExplodeDurationFrames / FPS;
    public static int MissileRadius => D.missileRadius;
    public static int MissileDamage => D.missileDamage;
    public static int MissileEnemyDamage => D.missileEnemyDamage;

    //  道具掉落
    public static int DropFuel => D.dropFuel;
    public static int DropRepair => D.dropRepair;
    public static int DropUp => D.dropUp;
    public static int DropRepP => D.dropRepP;
    public static int DropShieldP => D.dropShieldP;
    public static int DropFireRateP => D.dropFireRateP;
    public static int DropJammingP => D.dropJammingP;

    //  得分
    public static int ScoreEnemy => D.scoreEnemy;
    public static int ScoreBoss => D.scoreBoss;
    public static int ScoreFuel => D.scoreFuel;
    public static int ScoreRepair => D.scoreRepair;
    public static int ScoreUpgrade => D.scoreUpgrade;

    //  战斗参数
    public static float PlayerSpeed => D.playerSpeedPerFrame * FPS;
    public static float PlayerSprintSpeed => D.playerSprintSpeedPerFrame * FPS;
    public static float ShootInterval => D.shootIntervalFrames / FPS;
    public static int BulletDmg => D.bulletDmg;
    public static float BulletSpeed => D.bulletSpeedPerFrame * FPS;
    public static float Spread => D.spread;
    public static int Range => D.range;
    public static float HintDuration => D.hintDurationFrames / FPS;
    public static float InvincibleDuration => D.invincibleDurationFrames / FPS;
    public static float StrengthenDuration => D.strengthenDurationFrames / FPS;

    //  贴图尺寸
    public static int PlayerSize => D.playerSize;


    //  强化道具
    public static float FireRateBoostDuration => D.fireRateBoostDurationFrames / FPS;
    public static float FireRateBoostMult => D.fireRateBoostMult;
    public static float SignalJammingDuration => D.signalJammingDurationFrames / FPS;
    public static float JammingSpeedMult => D.jammingSpeedMult;

    //  敌舰配置
    public struct EnemyStats
    {
        public int hp;
        public float speed;
        public int dmg;
        public float fireRate;
        public int sz;
        public int bulletSize;
        public float bulletSpeed;
        public int armor;      // 护甲：伤害减算（dmg - armor）
        public Color32 color;
    }

    // 由 GameConfigData 的敌舰表构建（帧单位在构建时换算为秒/每秒）
    public static Dictionary<string, EnemyStats> ETYPES => D.GetETypes();

    //  生存模式敌军成长
    public static int WaveStageLength => D.waveStageLength;
    public static float WaveHpPerWave => D.waveHpPerWave;
    public static float WaveHpStageBonus => D.waveHpStageBonus;
    public static int WaveCountPerWave => D.waveCountPerWave;
    public static int WaveCountStageBonus => D.waveCountStageBonus;

    // 精英怪
    // 海怪：潜伏->逼近->近战
    public static float SeaRevealDistance => D.seaRevealDistance;   // 到这个距离才会出水并进入可攻击状态
    public static float SeaMeleeRange => D.seaMeleeRange;        // 近战弧形区域半径
    public static float SeaMeleeArcHalfAngle => D.seaMeleeArcHalfAngle; // 面前弧形区域半角（度）

    public static float SeaMeleeWindup => D.seaMeleeWindup;      // 攻击前摇（更大便于躲）
    public static float SeaMeleeCooldown => D.seaMeleeCooldown;    // 攻击冷却（包括后摇）
    public static float SeaMeleeWarnRadius => D.seaMeleeWarnRadius;
    public static float SeaMeleeDamageMult => D.seaMeleeDamageMult;

    // 海怪：出水/攻击阶段持续一段时间后再次潜伏
    public static float SeaAttackDuration => D.seaAttackDuration;

    // 海怪潜伏期行为
    public static float SeaMaxHiddenTime => D.seaMaxHiddenTime;         // 最长潜伏时间
    public static float SeaMinHiddenTime => D.seaMinHiddenTime;          // 潜伏至少持续这么久，不能一生成立刻出水
    public static float SeaHiddenMoveSpeedMult => D.seaHiddenMoveSpeedMult;    // 潜伏时移速
    public static float SeaHiddenAlpha => D.seaHiddenAlpha;            // 潜伏透明度

    // Boss 预置（每 10 波一个 Boss + 击杀后 10 波状态加成）
    public static int BossWaveInterval => D.bossWaveInterval;
    public static int BossPostKillBoostWaves => D.bossPostKillBoostWaves;
    public static float BossPostKillStatBoostMult => D.bossPostKillStatBoostMult;

    // Boss 波次的“Boss + 更少小怪”（minions）
    public static float BossMinionRatio => D.bossMinionRatio;

    // 航母（boss_carrier）召唤参数
    public static float CarrierSummonRadiusMin => D.carrierSummonRadiusMin;
    public static float CarrierSummonRadiusMax => D.carrierSummonRadiusMax;

    public static float CarrierSummonInterval => D.carrierSummonInterval;
    public static int CarrierAircraftPerSummonMin => D.carrierAircraftPerSummonMin;
    public static int CarrierAircraftPerSummonMax => D.carrierAircraftPerSummonMax;

    public static int CarrierNormalShipsPerSummonMin => D.carrierNormalShipsPerSummonMin;
    public static int CarrierNormalShipsPerSummonMax => D.carrierNormalShipsPerSummonMax;

    public static int CarrierSupplyPerSummonMin => D.carrierSupplyPerSummonMin;
    public static int CarrierSupplyPerSummonMax => D.carrierSupplyPerSummonMax;

    // 航母召唤物上限与倍率（防止刷满导致战斗失衡）
    public static int CarrierMaxMinions => D.carrierMaxMinions;                 // 单个航母存活召唤物最大数量
    public static float CarrierMinionRadiusMult => D.carrierMinionRadiusMult;    // 召唤物碰撞半径放大
    public static float CarrierMinionVisualSizeMult => D.carrierMinionVisualSizeMult; // 召唤物贴图缩放放大

    // 航母（boss_carrier）碰撞半径倍率（避免碰撞圈大于贴图）
    public static float CarrierBossRadiusMult => D.carrierBossRadiusMult;

    // 航母技能【战斗动员】：召唤时强化本批召唤物的移动/弹幕速度
    public static float CarrierMinionSpeedBuffMult => D.carrierMinionSpeedBuffMult;
    public static float CarrierMinionBulletSpeedBuffMult => D.carrierMinionBulletSpeedBuffMult;

    // 航母（boss_carrier）血条显示/战斗提示用
    public const string CarrierBossTypeKey = "boss_carrier";

    // 潜水艇（boss_submarine）攻击参数
    public static float SubMinOrbitDist => D.subMinOrbitDist;             // 环绕玩家最小距离
    public static float SubMaxOrbitDist => D.subMaxOrbitDist;             // 环绕玩家最大距离
    public static float SubOrbitDirChangeInterval => D.subOrbitDirChangeInterval; // 环绕换向平均间隔（秒）

    public static float SubSubmergeDuration => D.subSubmergeDuration;     // 潜伏持续时间（不可被攻击）
    public static float SubSurfaceWarnDuration => D.subSurfaceWarnDuration; // 上浮激光预警时长（可被攻击）
    public static float SubAttackDuration => D.subAttackDuration;         // 上浮攻击窗口（可被攻击）
    public static float SubHiddenAlpha => D.subHiddenAlpha;               // 潜伏透明度
    public static float SubHiddenMoveSpeedMult => D.subHiddenMoveSpeedMult; // 潜伏时移速倍率

    public static float SubLaserRange => D.subLaserRange;                 // 激光射程（贯穿全图）
    public static float SubLaserThickness => D.subLaserThickness;         // 激光粗细
    public static float SubLaserDmgMult => D.subLaserDmgMult;             // 激光伤害倍率（低频率高伤害）
    public static float SubLaserFireVisualDur => D.subLaserFireVisualDur; // 激光发射后视觉残留时长

    public static float SubTorpedoInterval => D.subTorpedoInterval;       // 上浮时鱼雷间隔（秒）
    public static float SubTorpedoHiddenInterval => D.subTorpedoHiddenInterval; // 潜伏时鱼雷间隔（秒）
    public static float SubTorpedoDmgMult => D.subTorpedoDmgMult;         // 鱼雷伤害倍率（低伤害）
    public static float SubTorpedoSpeedMult => D.subTorpedoSpeedMult;     // 鱼雷速度倍率
    public static float SubTorpedoTurnRate => D.subTorpedoTurnRate;       // 鱼雷追踪转向（度/秒）
    public static int SubTorpedoHp => D.subTorpedoHp;                     // 鱼雷基础血量（可被摧毁）
    public static float SubTorpedoRadius => D.subTorpedoRadius;           // 鱼雷碰撞半径
    public static float SubTorpedoLife => D.subTorpedoLife;               // 鱼雷寿命（秒）
    public static float SubTorpedoVisualScaleMult => D.subTorpedoVisualScaleMult; // 鱼雷视觉尺寸倍率

    public static float SubBarrageInterval => D.subBarrageInterval;       // 环形弹幕间隔（秒，上浮时）
    public static int SubBarrageCount => D.subBarrageCount;               // 环形弹幕数量
    public static float SubBarrageDmgMult => D.subBarrageDmgMult;         // 弹幕伤害倍率

    // 潜水艇（boss_submarine）血条显示/战斗提示用
    public const string SubmarineBossTypeKey = "boss_submarine";

    // Boss 存在时的燃料消耗降低（可同时搭配随机补给）
    public static float BossFuelCostMult => D.bossFuelCostMult;
    public static float BossFuelDropInterval => D.bossFuelDropInterval; // Boss 存在期间，每隔多久随机刷新一次燃料
    public static int BossFuelDropCount => D.bossFuelDropCount;           // 每次刷新数量（简单起见先固定 1）

    // 武装军舰（boss_gunship）攻击参数
    public static float BossGunshipMinOrbitDist => D.bossGunshipMinOrbitDist;
    public static float BossGunshipMaxOrbitDist => D.bossGunshipMaxOrbitDist;
    public static float BossGunshipSideFacingSpeed => D.bossGunshipSideFacingSpeed;

    public static float BossGunshipBulletPhaseDur => D.bossGunshipBulletPhaseDur;
    public static float BossGunshipLaserWarnDur => D.bossGunshipLaserWarnDur;
    public static float BossGunshipLaserFireDur => D.bossGunshipLaserFireDur;
    public static float BossGunshipLaserCooldown => D.bossGunshipLaserCooldown;

    public static float BossGunshipRingInterval => D.bossGunshipRingInterval;       // 环形弹幕间隔
    public static int BossGunshipRingCount => D.bossGunshipRingCount;
    public static float BossGunshipHorizontalInterval => D.bossGunshipHorizontalInterval; // 横向弹幕间隔
    public static float BossGunshipContinuousInterval => D.bossGunshipContinuousInterval; // 连续弹幕间隔

    public static float BossGunshipLaserRange => D.bossGunshipLaserRange;
    public static float BossGunshipLaserThickness => D.bossGunshipLaserThickness;

    public static float BossGunshipBulletDmgMult => D.bossGunshipBulletDmgMult;  // 子弹伤害倍率（乘以 boss dmg 基值）
    public static float BossGunshipLaserDmgMult => D.bossGunshipLaserDmgMult;     // 激光伤害倍率（乘以 boss dmg 基值）

    public static float BossGunshipBulletSpeedMult => D.bossGunshipBulletSpeedMult;

    // 装甲舰：减少受到的伤害
    public static float ArmoredDamageTakenMult => D.armoredDamageTakenMult;

    // 补给舰：回血 + 解除燃烧
    public static float SupplyHealRadius => D.supplyHealRadius;
    public static float SupplyHealInterval => D.supplyHealInterval;
    public static float SupplyHealDmgMult => D.supplyHealDmgMult; // 治疗量 ~ supply.dmg * mult

    //  卡牌强化系统
    public static int CardWaveInterval => D.cardWaveInterval;
    public const string UpgradeQualityCommon = "common";
    public const string UpgradeQualityRare = "rare";
    public const string UpgradeQualityEpic = "epic";
    public const string UpgradeQualityGold = "gold";
    public static float UpgradeRareChance => D.upgradeRareChance;
    public static float UpgradeEpicChance => D.upgradeEpicChance;
    public static float UpgradeGoldChance => D.upgradeGoldChance;

    //  新强化：巨舰弱点 / 碎盾反击 / 烈焰增幅 / 烈焰扩散
    public static int BossWeakenMaxStack => D.bossWeakenMaxStack;         // 巨舰弱点满层（不再进入卡池）
    public static float BossWeakenHpPerStack => D.bossWeakenHpPerStack;   // 每层 Boss 初始血量降低比例
    public static float BossWeakenHpCap => D.bossWeakenHpCap;             // 降低上限

    public static float ShieldReflectRadius => D.shieldReflectRadius;     // 碎盾反击：反弹范围
    public static int ShieldReflectDmgBase => D.shieldReflectDmgBase;     // 反弹子弹基础伤害
    public static int ShieldReflectDmgPerStack => D.shieldReflectDmgPerStack; // 每层增加反弹伤害
    public static float ShieldReflectDamageTakenPerStack => D.shieldReflectDamageTakenPerStack; // 每层受伤加深（副作用）

    public static float FireBreathDmgMultPerStack => D.fireBreathDmgMultPerStack; // 烈焰增幅：每层伤害提升

    public static float FireBreathSpreadCdReducePerStack => D.fireBreathSpreadCdReducePerStack; // 烈焰扩散：每层冷却缩短
    public static float FireBreathSpreadCdMin => D.fireBreathSpreadCdMin; // 冷却下限（秒）
    public static float FireBreathSpreadRangePerStack => D.fireBreathSpreadRangePerStack; // 每层范围增加
    public static float FireBreathSpreadAnglePerStack => D.fireBreathSpreadAnglePerStack; // 每层半角增加（度）
    public static float FireBreathSpreadDmgPenaltyPerStack => D.fireBreathSpreadDmgPenaltyPerStack; // 每层伤害降低
    public static float FireBreathSpreadDmgMinMult => D.fireBreathSpreadDmgMinMult; // 伤害倍率下限

    //  燃烧子弹 DoT
    public static float BurnBaseDps => D.burnBaseDps;
    public static float BurnBaseDuration => D.burnBaseDuration;
    public static float BurnDpsPerStack => D.burnDpsPerStack;
    public static float BurnDurPerStack => D.burnDurPerStack;
    public static float BurnTickRate => D.burnTickRate;

    //  连锁闪电
    public static int ChainLightningBaseRadius => D.chainLightningBaseRadius;
    public static int ChainLightningBaseDamage => D.chainLightningBaseDamage;
    public static int ChainLightningRadiusPerStack => D.chainLightningRadiusPerStack;
    public static int ChainLightningDmgPerStack => D.chainLightningDmgPerStack;
    public static int ChainLightningMaxTarget => D.chainLightningMaxTarget;

    //  导弹偏转

    public static float MissileShuntPlayerDamageReducePerStack => D.missileShuntPlayerDamageReducePerStack;
    public static float MissileShuntEnemyDamageBonusPerStack => D.missileShuntEnemyDamageBonusPerStack;
    public static float MissileShuntPlayerMinMult => D.missileShuntPlayerMinMult;

    //  反击 / 浴血 / 满盈
    public static int CounterStrikeDamage => D.counterStrikeDamage;
    public static int LifestealBaseHeal => D.lifestealBaseHeal;
    public static int LifestealPerStack => D.lifestealPerStack;
    public static int FullHpBonusDmgPerStack => D.fullHpBonusDmgPerStack;

    //  重型装甲 / 钢铁碰撞
    public static int HeavyArmorPlayerSizePerStack => D.heavyArmorPlayerSizePerStack;
    public static int HeavyArmorDefPerStack => D.heavyArmorDefPerStack;
    public static float HeavyArmorSpdPenaltyPerStack => D.heavyArmorSpdPenaltyPerStack;
    public static int CollisionDamagePerStack => D.collisionDamagePerStack;
    public static int CollisionArmorPenaltyPerStack => D.collisionArmorPenaltyPerStack;

    //  自动瞄准
    public static float AutoAimFireRateMultPerStack => D.autoAimFireRateMultPerStack;
    public static float AutoAimFireRateMultMin => D.autoAimFireRateMultMin;
    public static float AutoAimDmgMultPerStack => D.autoAimDmgMultPerStack;
    public static float AutoAimDmgMultMin => D.autoAimDmgMultMin;

    //  强化轰炸
    public static float BombardmentDmgMultPerStack => D.bombardmentDmgMultPerStack;
    public static float BombardmentSpacingMultPerStack => D.bombardmentSpacingMultPerStack;
    public static float BombardmentSpacingMultMin => D.bombardmentSpacingMultMin;
    public static float BombardmentSpacingFloor => D.bombardmentSpacingFloorFrames / FPS;
    public static int MissileCountPerStack => D.missileCountPerStack;
    public static int MissileCountCap => D.missileCountCap;

    //  血祭 / 杀戮契约
    public static int BloodPactMaxDurPerStack => D.bloodPactMaxDurPerStack;
    public static float BloodPactDurMult => D.bloodPactDurMult;
    public static int BloodPactMinDur => D.bloodPactMinDur;
    public static int BloodOathDmgPenalty => D.bloodOathDmgPenalty;
    public static int BloodOathKillTarget => D.bloodOathKillTarget;
    public static int BloodOathDmgReward => D.bloodOathDmgReward;

    //  超载反应
    public static float OverloadBaseMult => D.overloadBaseMult;
    public static float OverloadChainBonus => D.overloadChainBonus;
    public static float OverloadBurnBonus => D.overloadBurnBonus;

    //  轰炸协议 / 齐射协议
    public static float BombardmentModeSpacing => D.bombardmentModeSpacingFrames / FPS;
    public static float BombardmentModeDmgMult => D.bombardmentModeDmgMult;
    public static int BombardmentModeCountBonus => D.bombardmentModeCountBonus;
    public static float VolleyProtocolDmgMult => D.volleyProtocolDmgMult;

    //  血怒 / 静海协议
    public static float BloodlustBaseMult => D.bloodlustBaseMult;
    public static float BloodlustMaxMult => D.bloodlustMaxMult;
    public static float BloodlustTriggerRatio => D.bloodlustTriggerRatio;
    public static float ShieldChargeDuration => D.shieldChargeDurationFrames / FPS;

    //  不屈意志 / 死亡回响
    public static float ReviveHealRatio => D.reviveHealRatio;
    public static float ReviveInvincibleDuration => D.reviveInvincibleDurationFrames / FPS;
    public static int DeathRingBulletCount => D.deathRingBulletCount;
    public static float DeathRingDmgRatio => D.deathRingDmgRatio;
    public static float DeathRingBulletSpeed => D.deathRingBulletSpeedPerFrame * FPS;
    public static int DeathRingBulletRadius => D.deathRingBulletRadius;

    //  烈焰喷射
    public static float FireBreathCooldown => D.fireBreathCooldownFrames / FPS;

    // 烈焰吐息：伤害基于当前子弹伤害（GetFinalDamage），再乘倍率
    public static float FireBreathBulletDmgMult => D.fireBreathBulletDmgMult;        // 基础倍率
    public static float FireBreathCloseRangeExtraMult => D.fireBreathCloseRangeExtraMult; // 近距离额外倍率（越近越高）

    public static int FireBreathRange => D.fireBreathRange;
    public static int FireBreathHalfAngle => D.fireBreathHalfAngle;
    public static float FireBreathVisualDuration => D.fireBreathVisualDurationFrames / FPS;

    //  工具函数
    public static float Clamp(float v, float lo, float hi) => Mathf.Clamp(v, lo, hi);
    public static float Dst(Vector2 a, Vector2 b) => Vector2.Distance(a, b);
    public static float Ang(Vector2 from, Vector2 to)
        => Mathf.Atan2(to.y - from.y, to.x - from.x);
}
