// WaveManager.cs
// 对应原 waves.py 的 WaveManager
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class WaveManager : MonoBehaviour
{
    public static WaveManager I { get; private set; }
    public bool isStoryMode = false;
    public int storyBattle = 0;
    private bool isTransitioning = false;

    [Header("普通敌人预制体")]
    public GameObject scoutPrefab;
    public GameObject cruiserPrefab;
    public GameObject battleshipPrefab;

    [Header("精英怪预制体（从第5波开始）")]
    public GameObject eliteArmoredPrefab;
    public GameObject eliteAircraftPrefab;
    public GameObject eliteSeaPrefab;
    public GameObject eliteSupplyPrefab;

    [Header("状态")]
    public int wave = 1;
    public float waveTimer = 0f;
    public int targetWaves = 9999; // 生存模式无限

    // Boss 预置：每 10 波一个 Boss；击杀后接下来 10 波进入属性加成
    private bool currentWaveSpawnedBoss = false;
    private int bossBoostUntilWaveExclusive = 0;

    // Boss 期间随机补给（燃料）刷新
    private float bossFuelDropTimer = 0f;

    [Header("Boss 预制体（从第 N 波出现）")]
    public GameObject bossGunshipPrefab;
    public GameObject bossCarrierPrefab;
    public GameObject bossSubmarinePrefab;
    public GameObject bossSeaMonsterPrefab;

    // 待生成队列
    private Queue<(Vector2 pos, string type)> queue = new();
    private float spawnTimer = 0f;

    // 卡牌选择界面缓存（避免每次进卡牌界面都 FindObjectOfType）
    private CardSelectionUI cachedCardUI;

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;
    }

    void Start()
    {
        // 故事模式
        if (StoryProgress.IsStoryMode)
        {
            isStoryMode = true;
            storyBattle = StoryProgress.CurrentBattle;
            // 第一战 3 波，第二战 3 波，第三战 5 波
            if (storyBattle == 0) targetWaves = 3;
            else if (storyBattle == 1) targetWaves = 3;
            else targetWaves = 5;
        }
        else // 生存模式
        {
            isStoryMode = false;
            targetWaves = 9999;
        }

        // 默认回退：如果尚未指定预制体，就先用战舰预制体占位
        if (bossGunshipPrefab == null) bossGunshipPrefab = battleshipPrefab;
        if (bossCarrierPrefab == null) bossCarrierPrefab = battleshipPrefab;
        if (bossSubmarinePrefab == null) bossSubmarinePrefab = battleshipPrefab;
        if (bossSeaMonsterPrefab == null) bossSeaMonsterPrefab = battleshipPrefab;

        StartWave(wave);
    }

    void Update()
    {
        var gm = GameManager.I;
        if (gm == null || gm.state != GameState.Playing) return;
        if (Time.timeScale == 0f) return;

        // 波次推进
        if (Enemy.All.Count == 0 && queue.Count == 0)
        {
            waveTimer += Time.deltaTime;
            if (waveTimer >= 3f)
            {
                if (isStoryMode && wave >= targetWaves)
                {
                    isTransitioning = true;
                    // 故事模式战斗胜利
                    StoryProgress.CurrentBattle++;
                    if (StoryProgress.CurrentBattle >= 3)
                    {
                        // 三战全胜，进入胜利结局
                        StoryProgress.IsEnding = true;
                        StoryProgress.IsVictory = true;
                    }
                    else
                    {
                        // 进入下一幕
                        StoryProgress.IsEnding = false;
                    }
                    SceneManager.LoadScene("Story");
                    return;
                }

                bool bossJustKilled = (!isStoryMode && currentWaveSpawnedBoss);

                // 如果本波是 Boss 波并已成功击杀，则开启接下来 10 波的属性加成
                if (bossJustKilled)
                {
                    bossBoostUntilWaveExclusive = wave + GameConfig.BossPostKillBoostWaves + 1;
                    currentWaveSpawnedBoss = false;
                }

                wave++;
                StartWave(wave);
                waveTimer = 0f;

                if (!isStoryMode)
                {
                    // Boss 死亡后的奖励：必定紫色及以上，并保证出现金色
                    UpgradeManager.ForceBossKillGoldRewards = bossJustKilled;

                    GameManager.I.state = GameState.CardSelect;
                    Time.timeScale = 0f;
                    if (cachedCardUI == null) cachedCardUI = FindObjectOfType<CardSelectionUI>();
                    if (cachedCardUI != null) cachedCardUI.ShowCards();
                }
            }
        }

        // 按间隔生成敌人
        if (queue.Count > 0)
        {
            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f)
            {
                var item = queue.Dequeue();
                SpawnEnemy(item.pos, item.type, wave);
                spawnTimer = 0.25f;
            }
        }

        // Boss 存在时随机刷新燃料补给
        if (Enemy.HasActiveAnyBoss)
        {
            bossFuelDropTimer -= Time.deltaTime;
            if (bossFuelDropTimer <= 0f)
            {
                bossFuelDropTimer = GameConfig.BossFuelDropInterval;
                TrySpawnBossFuelDrop();
            }
        }
        else
        {
            bossFuelDropTimer = 0f;
        }
    }

    public void StartWave(int waveNum)
    {
        // Boss 预置：生存模式每 N 波生成一次 Boss（并减少本波小怪数量）
        bool isBossWave = (!isStoryMode && GameConfig.BossWaveInterval > 0 && waveNum % GameConfig.BossWaveInterval == 0);
        currentWaveSpawnedBoss = isBossWave;

        // Boss 出现前提示
        if (isBossWave)
        {
            string bossName = GetBossNameForWave(waveNum);
            BossGunshipHUD.I?.ShowBossIncoming(waveNum, bossName);
        }

        int normalCount = CalcEnemyCount(waveNum);
        int minionsCount = isBossWave
            ? Mathf.Max(1, Mathf.RoundToInt(normalCount * GameConfig.BossMinionRatio))
            : normalCount;

        int count = isBossWave ? (minionsCount + 1) : minionsCount;

        // 精英怪规则：生存模式从第 5 波开始；故事模式不出现
        bool allowElite = !isStoryMode && waveNum >= 5;
        int minElite = allowElite ? CalcMinEliteCount(waveNum) : 0;
        minElite = Mathf.Clamp(minElite, 0, minionsCount);
        float eliteChance = allowElite ? CalcEliteChance(waveNum) : 0f;

        for (int i = 0; i < count; i++)
        {
            // 以玩家为中心，350~580 像素随机位置
            Player p = GameManager.I.player;
            Vector2 center = p != null ? (Vector2)p.transform.position : Vector2.zero;

            float angle = Random.Range(0f, Mathf.PI * 2f);
            float radius = Random.Range(350f, 580f);
            Vector2 pos = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;

            // 限制在屏幕内
            pos.x = Mathf.Clamp(pos.x, -GameConfig.W / 2f + 40f, GameConfig.W / 2f - 40f);
            pos.y = Mathf.Clamp(pos.y, -GameConfig.H / 2f + 40f, GameConfig.H / 2f - 40f);

            string type;

            // Boss 波：第一个生成点固定为 Boss；其余按普通/精英规则生成（减少小怪数量）
            if (isBossWave && i == 0)
            {
                // 轮换 Boss 类型：武装军舰 -> 航母 -> 潜水艇
                type = GetBossTypeForWave(waveNum);
            }
            else
            {
                int minionIndex = isBossWave ? (i - 1) : i;

                // 先保证“至少一定数量”，剩余再按概率决定是否变精英
                if (allowElite && minionIndex < minElite)
                    type = PickEliteType(waveNum);
                else if (allowElite && Random.value < eliteChance)
                    type = PickEliteType(waveNum);
                else
                    type = PickNormalEnemyType(waveNum);
            }

            queue.Enqueue((pos, type));
        }
    }

    void SpawnEnemy(Vector2 pos, string type, int waveNum)
    {
        // 精英怪可以复用普通敌人 prefab（例如 scoutPrefab），后续由 Enemy.SetupStats 按 typeKey 改变统计与外观
        GameObject prefab = type switch
        {
            "scout" => scoutPrefab,
            "cruiser" => cruiserPrefab,
            "battleship" => battleshipPrefab,

            // Boss 预置：武装军舰（boss_gunship）
            "boss_gunship" => bossGunshipPrefab,
            "boss_carrier" => bossCarrierPrefab,
            "boss_submarine" => bossSubmarinePrefab,
            "boss_seamonster" => bossSeaMonsterPrefab,

            "armored" => eliteArmoredPrefab,
            "aircraft" => eliteAircraftPrefab,
            "sea" => eliteSeaPrefab,
            "supply" => eliteSupplyPrefab,

            _ => scoutPrefab
        };

        if (prefab == null) return;

        GameObject obj = Instantiate(prefab, new Vector3(pos.x, pos.y, 0f), Quaternion.identity);
        Enemy e = obj.GetComponent<Enemy>();
        if (e != null)
        {
            e.typeKey = type;

            float postBossMult = (!isStoryMode && bossBoostUntilWaveExclusive > 0 && waveNum < bossBoostUntilWaveExclusive)
                ? GameConfig.BossPostKillStatBoostMult
                : 1f;

            e.SetupStats(waveNum, postBossMult, postBossMult);
        }
    }

    void TrySpawnBossFuelDrop()
    {
        var gm = GameManager.I;
        if (gm == null || gm.player == null) return;

        Player p = gm.player;
        Vector2 center = p.transform.position;

        // 从场景里任意一个敌人拿到掉落 prefab 与燃料贴图（只读遍历，无需拷贝）
        GameObject dp = null;
        Sprite fuelSp = null;
        foreach (var e in Enemy.All)
        {
            if (e == null) continue;
            if (e.dropPrefab != null && e.fuelSprite != null)
            {
                dp = e.dropPrefab;
                fuelSp = e.fuelSprite;
                break;
            }
        }

        if (dp == null || fuelSp == null) return;

        float angle = Random.Range(0f, Mathf.PI * 2f);
        float rr = Random.Range(250f, 520f);
        Vector2 raw = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * rr;

        Vector2 pos = raw;
        pos.x = Mathf.Clamp(pos.x, -GameConfig.W / 2f + 40f, GameConfig.W / 2f - 40f);
        pos.y = Mathf.Clamp(pos.y, -GameConfig.H / 2f + 40f, GameConfig.H / 2f - 40f);

        int n = Mathf.Max(1, GameConfig.BossFuelDropCount);
        for (int i = 0; i < n; i++)
        {
            Vector2 off = Random.insideUnitCircle * 30f;
            Vector2 ppos = pos + off;
            ppos.x = Mathf.Clamp(ppos.x, -GameConfig.W / 2f + 40f, GameConfig.W / 2f - 40f);
            ppos.y = Mathf.Clamp(ppos.y, -GameConfig.H / 2f + 40f, GameConfig.H / 2f - 40f);

            GameObject dropObj = Instantiate(dp, new Vector3(ppos.x, ppos.y, 0f), Quaternion.identity);
            Drop d = dropObj.GetComponent<Drop>();
            if (d != null)
                d.Init("fuel", fuelSp);
        }
    }

    int CalcEnemyCount(int waveNum)
    {
        int stage = (waveNum - 1) / GameConfig.WaveStageLength;
        return 3 + waveNum * GameConfig.WaveCountPerWave + stage * GameConfig.WaveCountStageBonus;
    }

    // Boss 轮换：武装军舰 -> 航母 -> 潜水艇（每 BossWaveInterval 波一个 Boss）
    static string GetBossTypeForWave(int waveNum)
    {
        // 轮换：武装军舰 -> 航母 -> 潜水艇 -> 海怪boss（每 10 波一个 Boss）
        int idx = (waveNum / GameConfig.BossWaveInterval) % 4;
        if (idx == 1) return "boss_gunship";
        if (idx == 2) return "boss_carrier";
        if (idx == 3) return "boss_submarine";
        return "boss_seamonster";
    }

    static string GetBossNameForWave(int waveNum)
    {
        string t = GetBossTypeForWave(waveNum);
        if (t == "boss_gunship") return "武装军舰";
        if (t == "boss_carrier") return "航母";
        if (t == "boss_submarine") return "潜水艇";
        return "海怪boss";
    }

    string PickNormalEnemyType(int waveNum)
    {
        int stage = (waveNum - 1) / GameConfig.WaveStageLength;
        float r = Random.value; // 0.0 ~ 1.0

        if (stage == 0)
        {
            if (waveNum < 3) return "scout";
            if (waveNum < 6) return r < 0.6f ? "scout" : "cruiser";
            return r < 0.4f ? "scout" : (r < 0.75f ? "cruiser" : "battleship");
        }
        else if (stage == 1)
        {
            return r < 0.30f ? "scout" : (r < 0.70f ? "cruiser" : "battleship");
        }
        else if (stage == 2)
        {
            return r < 0.20f ? "scout" : (r < 0.60f ? "cruiser" : "battleship");
        }
        else
        {
            return r < 0.15f ? "scout" : (r < 0.55f ? "cruiser" : "battleship");
        }
    }

    // 精英怪：至少出现一定数量，之后再按概率额外出现
    int CalcMinEliteCount(int waveNum)
    {
        // wave=5 -> 1；之后每 3 波 +1（可随需求微调）
        int min = (waveNum - 4 + 2) / 3;
        return Mathf.Max(1, min);
    }

    float CalcEliteChance(int waveNum)
    {
        // wave=5 -> 0.08；越后面越容易出现
        float chance = 0.08f + (waveNum - 5) * 0.02f;
        return Mathf.Clamp01(chance);
    }

    string PickEliteType(int waveNum)
    {
        float armoredW = 0.30f;
        float aircraftW = 0.30f;
        float supplyW = waveNum >= 10 ? 0.20f : 0.15f;
        float seaW = 1f - armoredW - aircraftW - supplyW;

        float r = Random.value;

        if (r < armoredW) return "armored";
        if (r < armoredW + aircraftW) return "aircraft";
        if (r < armoredW + aircraftW + seaW) return "sea";
        return "supply";
    }

    // 强制进入下一波（供调试面板使用）
    public void ForceNextWave()
    {
        // 清空场上所有敌人
        var enemiesToKill = new List<Enemy>(Enemy.All);
        foreach (var e in enemiesToKill)
        {
            Destroy(e.gameObject);
        }

        // 清空还未生成的队列，重置计时器
        queue.Clear();
        spawnTimer = 0f;
        waveTimer = 0f;

        // 波次加 1，并立刻生成新波次
        wave++;
        StartWave(wave);
    }

    // 调试用：清除当前场上所有“小怪”（保留 Boss 根实体），同时清空待生成队列
    public void DebugClearSmallEnemies()
    {
        // Boss 根实体：保留这些 typeKey，其他全部当作小怪清掉
        var bossRoots = new HashSet<string> { "boss_gunship", "boss_carrier", "boss_submarine", "boss_seamonster" };

        var enemiesToKill = new List<Enemy>(Enemy.All);
        foreach (var e in enemiesToKill)
        {
            if (e == null) continue;
            if (!e.alive) continue;
            if (bossRoots.Contains(e.typeKey)) continue;
            Destroy(e.gameObject);
        }

        // 清空还未生成的队列，避免继续刷小怪
        queue.Clear();
        spawnTimer = 0f;
    }
}