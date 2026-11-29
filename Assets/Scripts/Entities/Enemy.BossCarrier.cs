// Enemy.BossCarrier.cs
// Boss：航母（typeKey == "boss_carrier"）—— 大型高生命/防御，不射击，周期召唤随从
using UnityEngine;

public partial class Enemy
{
    [Header("boss_carrier：召唤用")]
    public GameObject carrierAircraftPrefab;   // 航母召唤飞机（typeKey 会设为 aircraft）
    public GameObject carrierNormalShipPrefab; // 航母召唤普通军舰（typeKey 会设为 cruiser）
    public GameObject carrierSupplyPrefab;     // 航母召唤补给舰（typeKey 会设为 supply）

    private float carrierSummonTimer = 0f;

    // SetupStats 调用：boss_carrier 初始状态与计数（航母不发射：只负责周期召唤）
    void SetupBossCarrierState()
    {
        if (typeKey != "boss_carrier") return;

        if (!countedAsBossCarrier)
        {
            ActiveBossCarriers++;
            countedAsBossCarrier = true;
        }

        // 先延迟一段再开始召唤，避免一生成就刷满
        carrierSummonTimer = Random.Range(0.5f, Mathf.Max(0.6f, GameConfig.CarrierSummonInterval * 0.85f));
    }

    void BossCarrierUpdate(Vector2 playerPos, Vector2 dirToPlayer, float dist, float jammingMult)
    {
        // 航母保持原地不移动；只做朝向与周期召唤
        float angleRadW = Mathf.Atan2(dirToPlayer.y, dirToPlayer.x);
        transform.rotation = Quaternion.Euler(0f, 0f, angleRadW * Mathf.Rad2Deg + spriteForwardOffsetDegrees);

        carrierSummonTimer -= Time.deltaTime;
        if (carrierSummonTimer > 0f) return;

        // 允许未完整配置时不崩溃（只是跳过召唤）
        if (carrierAircraftPrefab == null || carrierNormalShipPrefab == null || carrierSupplyPrefab == null)
        {
            carrierSummonTimer = GameConfig.CarrierSummonInterval;
            return;
        }

        int aliveMinions = CountAliveCarrierMinions();
        if (aliveMinions >= GameConfig.CarrierMaxMinions)
        {
            // 达到上限则暂不召唤，等计时到下一轮再检查
            carrierSummonTimer = GameConfig.CarrierSummonInterval;
            return;
        }

        SummonCarrierMinions();
        carrierSummonTimer = GameConfig.CarrierSummonInterval;
    }

    Vector2 PickCarrierSpawnPos(Vector2 center)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float rr = Random.Range(GameConfig.CarrierSummonRadiusMin, GameConfig.CarrierSummonRadiusMax);
        Vector2 pos = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * rr;

        pos.x = Mathf.Clamp(pos.x, -GameConfig.W / 2f + 50f, GameConfig.W / 2f - 50f);
        pos.y = Mathf.Clamp(pos.y, -GameConfig.H / 2f + 50f, GameConfig.H / 2f - 50f);
        return pos;
    }

    void SpawnMinionsOfType(GameObject prefab, string assignTypeKey, int count, Vector2 center)
    {
        if (prefab == null || count <= 0) return;

        for (int i = 0; i < count; i++)
        {
            Vector2 pos = PickCarrierSpawnPos(center);

            GameObject obj = Instantiate(prefab, new Vector3(pos.x, pos.y, 0f), Quaternion.identity);
            Enemy e = obj.GetComponent<Enemy>();
            if (e == null) continue;

            e.typeKey = assignTypeKey;
            e.SetupStats(spawnedWave, cachedPostBossHpMult, cachedPostBossDmgMult);

            // 标记并施加“更大一些”的召唤物倍率（贴图缩放 + 碰撞半径）
            e.isCarrierMinion = true;
            e.carrierOwnerUid = this.uid;

            e.radius = e.radius * GameConfig.CarrierMinionRadiusMult;
            e.visualMaxSize = e.visualMaxSize * GameConfig.CarrierMinionVisualSizeMult;
            e.AutoScaleSprite();

            // 航母技能【战斗动员】：本批召唤物移动速度 / 弹幕速度提升
            e.speed *= GameConfig.CarrierMinionSpeedBuffMult;
            e.bulletSpeed *= GameConfig.CarrierMinionBulletSpeedBuffMult;

            // 动员特效：召唤物登场时爆出橙色激励火花（提示玩家这批怪被强化）
            ParticlePool.Spawn(
                pos,
                Random.insideUnitCircle * 90f,
                0.88f, 0.45f, 14f, 4f,
                new Color(1f, 0.65f, 0.15f, 1f),
                new Color(1f, 0.35f, 0.05f, 0f),
                60);
        }
    }

    int CountAliveCarrierMinions()
    {
        int cnt = 0;
        // 只读统计，直接遍历，无需拷贝
        foreach (var e in All)
        {
            if (e == null || !e.alive) continue;
            if (!e.isCarrierMinion) continue;
            if (e.carrierOwnerUid == this.uid) cnt++;
        }
        return cnt;
    }

    void SummonCarrierMinions()
    {
        Vector2 center = transform.position;

        // 航母召唤：更多飞机、较少常规舰、少量补给舰（作为精英供给）
        int aliveMinions = CountAliveCarrierMinions();
        int remaining = GameConfig.CarrierMaxMinions - aliveMinions;
        if (remaining <= 0) return;

        int aircraftCount = Random.Range(GameConfig.CarrierAircraftPerSummonMin, GameConfig.CarrierAircraftPerSummonMax + 1);
        int normalShipsCount = Random.Range(GameConfig.CarrierNormalShipsPerSummonMin, GameConfig.CarrierNormalShipsPerSummonMax + 1);
        int supplyCount = Random.Range(GameConfig.CarrierSupplyPerSummonMin, GameConfig.CarrierSupplyPerSummonMax + 1);

        // 为了确保不超上限：优先保留飞机数量，其次普通军舰，最后补给舰
        supplyCount = Mathf.Min(supplyCount, remaining);
        remaining -= supplyCount;

        normalShipsCount = Mathf.Min(normalShipsCount, remaining);
        remaining -= normalShipsCount;

        aircraftCount = Mathf.Min(aircraftCount, remaining);

        SpawnMinionsOfType(carrierAircraftPrefab, "aircraft", aircraftCount, center);
        SpawnMinionsOfType(carrierNormalShipPrefab, "cruiser", normalShipsCount, center);
        SpawnMinionsOfType(carrierSupplyPrefab, "supply", supplyCount, center);
    }
}
