// Enemy.BossSeamonster.cs
// Boss：海怪boss（typeKey == "boss_seamonster"）
// 行为：嘴部发射弹幕 + 召唤触手（蓄力红框拍击、命中给boss回血）+ 海浪（自上而下横向扫过）+ 定期召唤精英海怪
using System.Collections.Generic;
using UnityEngine;

public partial class Enemy
{
    [Header("boss_seamonster：嘴部发射点")]
    public Transform mouthOrigin;

    [Header("boss_seamonster：触手召唤物")]
    public GameObject tentaclePrefab;

    // ====================== 常量（可后续在 GameConfigData 里抽出来调参） ======================
    // 嘴部：每次喷射 4 发扩散；连喷 3 次，然后进入较长冷却
    const int SeaBossMouthBarrageCount = 4;
    const float SeaBossMouthBurstBetweenInterval = 0.22f; // 连喷之间间隔（秒）
    const int SeaBossMouthBurstTimes = 3;                  // 连喷次数
    const float SeaBossMouthCycleCooldown = 3.8f;         // 三连喷后的冷却（秒）
    const float SeaBossMouthSpreadAngle = 70f;
    const float SeaBossMouthBulletDmgMult = 0.28f;
    const float SeaBossMouthBulletSpeedMult = 1.05f;

    // 嘴部扇形提示（填充红色 + 蓄力动画）
    const float SeaBossMouthConeChargeDuration = 0.22f;
    const float SeaBossMouthConeLength = 560f;
    const int SeaBossMouthConeSegments = 16;

    const float SeaBossTentacleSummonInterval = 10.5f;
    const int SeaBossTentacleSummonMin = 2;
    const int SeaBossTentacleSummonMax = 4;
    const float SeaBossTentacleSpawnRadiusMin = 220f;
    const float SeaBossTentacleSpawnRadiusMax = 460f;

    const float SeaBossEliteSeaSummonInterval = 11.5f;
    const int SeaBossEliteSeaSummonMin = 2;
    const int SeaBossEliteSeaSummonMax = 5;
    const float SeaBossEliteSeaSpawnRadiusMin = 260f;
    const float SeaBossEliteSeaSpawnRadiusMax = 560f;

    const float SeaBossWaveInterval = 14.0f;
    // 海浪：更明显的粗线 + 更慢速度（通过拉长持续时间实现），线段长度限制在屏幕 1/3~1/2 范围
    const float SeaBossWaveActiveDuration = 7.0f;
    const float SeaBossWaveThickness = 190f;
    const float SeaBossWaveDamageMult = 0.55f;
    const float SeaBossWaveSlowDuration = 2.5f;
    const float SeaBossWaveSlowMult = 0.70f;

    const float SeaBossWaveLineHalfLenMin = GameConfig.W / 12f; // 对应可见长度约 1/3 屏
    const float SeaBossWaveLineHalfLenMax = GameConfig.W / 8f;  // 对应可见长度约 1/2 屏

    const float SeaBossWaveLineParallelOffset = 24f; // 多条线的平行偏移

    // 海怪boss：允许移动，但速度较慢
    const float SeaBossMoveSpeed = 55f;

    // 触手逻辑
    const float TentacleLifeDuration = 14.0f;
    const float TentacleChargeDuration = 0.85f;
    const float TentacleCooldown = 2.2f;
    const float TentacleSlapRange = 190f;
    const float TentacleChargeBoxLen = 290f;
    const float TentacleChargeBoxWidth = 72f;
    const float TentacleSlapDmgMult = 1.05f;
    const float TentacleHealRatio = 0.12f; // 治疗海怪boss的最大耐久比例

    // ====================== 运行时计时器/状态 ======================
    private float seaBossMouthCd = 0f;
    private int seaBossMouthBurstRemain = 0;
    private float seaBossMouthBurstTimer = 0f;

    private float seaBossMouthConeTimer = 0f;
    private Vector2 seaBossMouthConeForward = Vector2.up;
    private GameObject seaBossMouthConeFillGo;
    private Mesh seaBossMouthConeMesh;
    private MeshFilter seaBossMouthConeMeshFilter;
    private MeshRenderer seaBossMouthConeMeshRenderer;

    private float seaBossTentacleCd = 0f;
    private float seaBossEliteSeaCd = 0f;

    private float seaBossWaveCd = 0f;
    private float seaBossWaveActiveTimer = 0f;

    private LineRenderer seaBossWaveLine;
    private LineRenderer seaBossWaveLineSide1;
    private LineRenderer seaBossWaveLineSide2;

    private Vector2 seaBossWaveOrigin = Vector2.zero;
    private Vector2 seaBossWaveDir = Vector2.up;
    private Vector2 seaBossWavePerp = Vector2.left;
    private float seaBossWaveHalfLen = 0f;
    private float seaBossWaveTravelDist = 0f;
    private float seaBossWaveFxTimer = 0f;

    private bool waveHitPlayer = false;
    private HashSet<int> waveHitEnemyUids = new HashSet<int>();

    void SetupBossSeaMonsterState()
    {
        if (typeKey != "boss_seamonster") return;

        if (!countedAsBossSeaMonster)
        {
            ActiveBossSeaMonsters++;
            countedAsBossSeaMonster = true;
        }

        seaBossMouthCd = Random.Range(0.1f, 0.55f);
        seaBossMouthBurstRemain = 0;
        seaBossMouthBurstTimer = 0f;

        seaBossTentacleCd = Random.Range(2.0f, 4.0f);
        seaBossEliteSeaCd = Random.Range(3.0f, 5.0f);
        seaBossWaveCd = Random.Range(6.0f, 9.0f);

        seaBossWaveActiveTimer = 0f;
        waveHitPlayer = false;
        waveHitEnemyUids.Clear();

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

        seaBossMouthConeTimer = 0f;
        if (seaBossMouthConeMeshRenderer != null)
            seaBossMouthConeMeshRenderer.enabled = false;
    }

    void BossSeaMonsterUpdate(Vector2 playerPos, Vector2 dirToPlayer, float dist, float jammingMult)
    {
        // 站桩：主要做朝向与技能
        float angleRadW = Mathf.Atan2(dirToPlayer.y, dirToPlayer.x);
        transform.rotation = Quaternion.Euler(0f, 0f, angleRadW * Mathf.Rad2Deg + spriteForwardOffsetDegrees);

        float dt = Time.deltaTime;

        // 海怪boss：允许移动，但速度较慢（向玩家靠拢）
        {
            Vector2 moveDir = dirToPlayer;
            if (moveDir.sqrMagnitude > 0.0001f) moveDir.Normalize();
            else moveDir = Vector2.up;

            Vector2 curPos = transform.position;
            Vector2 desired = curPos + moveDir * (SeaBossMoveSpeed * jammingMult) * dt;

            desired.x = Mathf.Clamp(desired.x, -GameConfig.W / 2f + radius, GameConfig.W / 2f - radius);
            desired.y = Mathf.Clamp(desired.y, -GameConfig.H / 2f + radius, GameConfig.H / 2f - radius);

            transform.position = desired;
        }

        // 嘴部弹幕：4发扩散连喷3次，然后长冷却
        if (seaBossMouthBurstRemain > 0)
        {
            seaBossMouthBurstTimer -= dt;
            if (seaBossMouthBurstTimer <= 0f)
            {
                // 发射下一次
                FireSeaBossMouthBarrage(dirToPlayer);

                seaBossMouthBurstRemain--;
                if (seaBossMouthBurstRemain > 0)
                {
                    seaBossMouthBurstTimer = SeaBossMouthBurstBetweenInterval;
                }
                else
                {
                    // 三连喷结束：进入长冷却
                    seaBossMouthCd = SeaBossMouthCycleCooldown;
                }
            }
        }
        else
        {
            seaBossMouthCd -= dt;
            if (seaBossMouthCd <= 0f)
            {
                // 触发三连喷：立即发射一次（剩余连喷通过 BurstTimer 完成）
                FireSeaBossMouthBarrage(dirToPlayer);
                seaBossMouthBurstRemain = SeaBossMouthBurstTimes - 1;
                seaBossMouthBurstTimer = SeaBossMouthBurstBetweenInterval;
            }
        }

        // 触手召唤
        seaBossTentacleCd -= dt;
        if (seaBossTentacleCd <= 0f)
        {
            seaBossTentacleCd = SeaBossTentacleSummonInterval;
            SummonTentacles(playerPos);
        }

        // 精英海怪召唤
        seaBossEliteSeaCd -= dt;
        if (seaBossEliteSeaCd <= 0f)
        {
            seaBossEliteSeaCd = SeaBossEliteSeaSummonInterval;
            SummonEliteSeaMonsters();
        }

        // 海浪（自上而下扫过）
        if (seaBossWaveActiveTimer > 0f)
        {
            UpdateSeaWave();
        }
        else
        {
            seaBossWaveCd -= dt;
            if (seaBossWaveCd <= 0f)
            {
                seaBossWaveCd = SeaBossWaveInterval;
                StartSeaWaveAttack();
            }
        }


    }

    void FireSeaBossMouthBarrage(Vector2 dirToPlayer)
    {
        Vector2 origin = mouthOrigin != null ? (Vector2)mouthOrigin.position : (Vector2)transform.position;

        Vector2 forward = dirToPlayer.sqrMagnitude < 0.0001f ? Vector2.up : dirToPlayer.normalized;


        float baseAng = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;

        if (BulletPool.I == null) return;

        float half = SeaBossMouthSpreadAngle * 0.5f;
        for (int i = 0; i < SeaBossMouthBarrageCount; i++)
        {
            float t = (SeaBossMouthBarrageCount == 1) ? 0f : i / (float)(SeaBossMouthBarrageCount - 1);
            float ang = baseAng - half + t * SeaBossMouthSpreadAngle;
            Vector2 dir = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));

            int bDmg = Mathf.Max(1, Mathf.RoundToInt(dmg * SeaBossMouthBulletDmgMult));
            float bSpd = bulletSpeed * SeaBossMouthBulletSpeedMult;

            BulletPool.I.Spawn(
                origin,
                dir,
                bSpd,
                bDmg,
                isPlayer: false,
                radius: bulletSize
            );
        }
    }

    void StartMouthConeCharge(Vector2 forward)
    {
        // 海怪boss：不再显示嘴部蓄力动画（红色扇形提示）
        seaBossMouthConeForward = forward.sqrMagnitude < 0.0001f ? Vector2.up : forward.normalized;
        seaBossMouthConeTimer = 0f;
        if (seaBossMouthConeMeshRenderer != null)
            seaBossMouthConeMeshRenderer.enabled = false;
    }

    void UpdateMouthConeMesh(float progress)
    {
        if (seaBossMouthConeMesh == null || seaBossMouthConeMeshRenderer == null) return;

        // 0~1
        progress = Mathf.Clamp01(progress);

        Vector2 origin = mouthOrigin != null ? (Vector2)mouthOrigin.position : (Vector2)transform.position;

        float halfAngDeg = (SeaBossMouthSpreadAngle * 0.5f) * progress;
        float halfAngRad = halfAngDeg * Mathf.Deg2Rad;

        float len = SeaBossMouthConeLength * progress;

        float baseAng = Mathf.Atan2(seaBossMouthConeForward.y, seaBossMouthConeForward.x);
        float leftAng = baseAng - halfAngRad;
        float rightAng = baseAng + halfAngRad;

        int seg = Mathf.Max(6, SeaBossMouthConeSegments);
        int vertCount = 1 + (seg + 1);
        Vector3[] verts = new Vector3[vertCount];

        int[] tris = new int[seg * 6];

        verts[0] = transform.InverseTransformPoint(new Vector3(origin.x, origin.y, 0f));

        for (int i = 0; i <= seg; i++)
        {
            float t = (seg == 0) ? 0f : i / (float)seg;
            float ang = Mathf.Lerp(leftAng, rightAng, t);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            Vector2 p = origin + dir * len;
            verts[i + 1] = transform.InverseTransformPoint(new Vector3(p.x, p.y, 0f));
        }

        for (int i = 0; i < seg; i++)
        {
            int v0 = 0;
            int v1 = i + 1;
            int v2 = i + 2;

            int triIndex = i * 6;
            // 正面
            tris[triIndex] = v0;
            tris[triIndex + 1] = v1;
            tris[triIndex + 2] = v2;
            // 反面
            tris[triIndex + 3] = v0;
            tris[triIndex + 4] = v2;
            tris[triIndex + 5] = v1;
        }

        seaBossMouthConeMesh.Clear();
        seaBossMouthConeMesh.vertices = verts;
        seaBossMouthConeMesh.triangles = tris;
        seaBossMouthConeMesh.RecalculateBounds();
    }

    void SummonTentacles(Vector2 playerPos)
    {
        if (tentaclePrefab == null) return;

        int n = Random.Range(SeaBossTentacleSummonMin, SeaBossTentacleSummonMax + 1);
        Vector2 bossPos = transform.position;

        // 以“boss→玩家”方向为主，将触手生成到玩家附近的几片区域
        Vector2 forward = playerPos - bossPos;
        if (forward.sqrMagnitude < 0.0001f) forward = Vector2.up;
        forward.Normalize();
        Vector2 perp = new Vector2(-forward.y, forward.x);

        // 选几片区域（2~3块），每块召唤若干根
        int patchCount = Mathf.Min(n, Random.Range(2, 4)); // 2 or 3

        Vector2[] patchOptions = new Vector2[]
        {
            playerPos + forward * 220f + perp * 120f,
            playerPos + forward * 220f - perp * 120f,
            playerPos + perp * 240f,
            playerPos - forward * 120f
        };

        Vector2[] patchCenters = new Vector2[patchCount];
        for (int i = 0; i < patchCount; i++)
        {
            patchCenters[i] = patchOptions[Random.Range(0, patchOptions.Length)];
        }

        for (int i = 0; i < n; i++)
        {
            Vector2 chosenCenter = patchCenters[Random.Range(0, patchCount)];
            Vector2 pos = chosenCenter + Random.insideUnitCircle * 85f;

            // 粗略限制在逻辑世界边界内
            pos.x = Mathf.Clamp(pos.x, -GameConfig.W / 2f + 60f, GameConfig.W / 2f - 60f);
            pos.y = Mathf.Clamp(pos.y, -GameConfig.H / 2f + 60f, GameConfig.H / 2f - 60f);

            GameObject obj = Instantiate(tentaclePrefab, new Vector3(pos.x, pos.y, 0f), Quaternion.identity);
            Enemy e = obj.GetComponent<Enemy>();
            if (e == null) continue;

            e.typeKey = "boss_tentacle";
            e.isTentacleMinion = true;
            e.tentacleOwnerUid = this.uid;
            e.SetupStats(spawnedWave, cachedPostBossHpMult, cachedPostBossDmgMult);

            // 登场特效（橙色蓄力火花）
            ParticlePool.Spawn(
                pos,
                Random.insideUnitCircle * 90f,
                0.88f, 0.45f,
                14f, 4f,
                new Color(1f, 0.65f, 0.15f, 1f),
                new Color(1f, 0.35f, 0.05f, 0f),
                60);
        }
    }

    void SummonEliteSeaMonsters()
    {
        var wm = WaveManager.I;
        if (wm == null || wm.eliteSeaPrefab == null) return;

        int n = Random.Range(SeaBossEliteSeaSummonMin, SeaBossEliteSeaSummonMax + 1);

        for (int i = 0; i < n; i++)
        {
            Vector2 center = transform.position;
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float rr = Random.Range(SeaBossEliteSeaSpawnRadiusMin, SeaBossEliteSeaSpawnRadiusMax);
            Vector2 pos = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * rr;

            pos.x = Mathf.Clamp(pos.x, -GameConfig.W / 2f + 60f, GameConfig.W / 2f - 60f);
            pos.y = Mathf.Clamp(pos.y, -GameConfig.H / 2f + 60f, GameConfig.H / 2f - 60f);

            GameObject obj = Instantiate(wm.eliteSeaPrefab, new Vector3(pos.x, pos.y, 0f), Quaternion.identity);
            Enemy e = obj.GetComponent<Enemy>();
            if (e == null) continue;

            e.typeKey = "sea";
            e.SetupStats(spawnedWave, cachedPostBossHpMult, cachedPostBossDmgMult);
        }
    }

    void StartSeaWaveAttack()
    {
        seaBossWaveActiveTimer = SeaBossWaveActiveDuration;
        waveHitPlayer = false;
        waveHitEnemyUids.Clear();

        Player p = GameManager.I != null ? GameManager.I.player : null;
        if (p == null) return;

        seaBossWaveOrigin = transform.position;

        Vector2 dir = (Vector2)p.transform.position - seaBossWaveOrigin;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;
        seaBossWaveDir = dir.normalized;
        seaBossWavePerp = new Vector2(-seaBossWaveDir.y, seaBossWaveDir.x);

        // 波浪向玩家方向推进的距离（相对屏幕慢慢推出）
        seaBossWaveTravelDist = GameConfig.H * 0.55f;

        // 线段长度限制：屏幕三分之一到一半
        seaBossWaveHalfLen = Random.Range(SeaBossWaveLineHalfLenMin, SeaBossWaveLineHalfLenMax);

        if (seaBossWaveLine == null)
        {
            GameObject go0 = new GameObject("SeaWaveLine_Main");
            seaBossWaveLine = go0.AddComponent<LineRenderer>();
            seaBossWaveLine.positionCount = 2;
            seaBossWaveLine.useWorldSpace = true;
            seaBossWaveLine.material = LineMat;
            seaBossWaveLine.sortingOrder = 20;

            GameObject go1 = new GameObject("SeaWaveLine_Side1");
            seaBossWaveLineSide1 = go1.AddComponent<LineRenderer>();
            seaBossWaveLineSide1.positionCount = 2;
            seaBossWaveLineSide1.useWorldSpace = true;
            seaBossWaveLineSide1.material = LineMat;
            seaBossWaveLineSide1.sortingOrder = 19;

            GameObject go2 = new GameObject("SeaWaveLine_Side2");
            seaBossWaveLineSide2 = go2.AddComponent<LineRenderer>();
            seaBossWaveLineSide2.positionCount = 2;
            seaBossWaveLineSide2.useWorldSpace = true;
            seaBossWaveLineSide2.material = LineMat;
            seaBossWaveLineSide2.sortingOrder = 19;
        }

        // 多线更丰富：主线更亮，侧线更暗
        seaBossWaveLine.startWidth = 32f;
        seaBossWaveLine.endWidth = 32f;
        seaBossWaveLine.startColor = new Color(0.15f, 0.75f, 1f, 0.75f);
        seaBossWaveLine.endColor = new Color(0.15f, 0.75f, 1f, 0.75f);

        seaBossWaveLineSide1.startWidth = 22f;
        seaBossWaveLineSide1.endWidth = 22f;
        seaBossWaveLineSide1.startColor = new Color(0.08f, 0.55f, 0.95f, 0.55f);
        seaBossWaveLineSide1.endColor = new Color(0.08f, 0.55f, 0.95f, 0.55f);

        seaBossWaveLineSide2.startWidth = 22f;
        seaBossWaveLineSide2.endWidth = 22f;
        seaBossWaveLineSide2.startColor = new Color(0.22f, 0.80f, 1f, 0.40f);
        seaBossWaveLineSide2.endColor = new Color(0.22f, 0.80f, 1f, 0.40f);

        // 初始端点（从 boss 身边发出）
        Vector2 center = seaBossWaveOrigin;
        Vector2 a = center + seaBossWavePerp * seaBossWaveHalfLen;
        Vector2 b = center - seaBossWavePerp * seaBossWaveHalfLen;

        // 主线
        if (seaBossWaveLine != null)
        {
            seaBossWaveLine.SetPosition(0, new Vector3(a.x, a.y, 0f));
            seaBossWaveLine.SetPosition(1, new Vector3(b.x, b.y, 0f));
        }

        // 侧线：平行偏移
        if (seaBossWaveLineSide1 != null)
        {
            Vector2 off = seaBossWavePerp * SeaBossWaveLineParallelOffset;
            seaBossWaveLineSide1.SetPosition(0, new Vector3((a + off).x, (a + off).y, 0f));
            seaBossWaveLineSide1.SetPosition(1, new Vector3((b + off).x, (b + off).y, 0f));
        }
        if (seaBossWaveLineSide2 != null)
        {
            Vector2 off = seaBossWavePerp * (-SeaBossWaveLineParallelOffset);
            seaBossWaveLineSide2.SetPosition(0, new Vector3((a + off).x, (a + off).y, 0f));
            seaBossWaveLineSide2.SetPosition(1, new Vector3((b + off).x, (b + off).y, 0f));
        }

        // 立刻喷出一次明显特效
        seaBossWaveFxTimer = 0f;
    }

    void UpdateSeaWave()
    {
        float dt = Time.deltaTime;
        seaBossWaveActiveTimer -= dt;

        float progress = 1f - (seaBossWaveActiveTimer / SeaBossWaveActiveDuration);
        progress = Mathf.Clamp01(progress);

        Vector2 center = seaBossWaveOrigin + seaBossWaveDir * (seaBossWaveTravelDist * progress);
        Vector2 a = center + seaBossWavePerp * seaBossWaveHalfLen;
        Vector2 b = center - seaBossWavePerp * seaBossWaveHalfLen;

        if (seaBossWaveLine != null)
        {
            seaBossWaveLine.SetPosition(0, new Vector3(a.x, a.y, 0f));
            seaBossWaveLine.SetPosition(1, new Vector3(b.x, b.y, 0f));
        }
        if (seaBossWaveLineSide1 != null)
        {
            Vector2 off = seaBossWavePerp * SeaBossWaveLineParallelOffset;
            Vector2 a1 = a + off;
            Vector2 b1 = b + off;
            seaBossWaveLineSide1.SetPosition(0, new Vector3(a1.x, a1.y, 0f));
            seaBossWaveLineSide1.SetPosition(1, new Vector3(b1.x, b1.y, 0f));
        }
        if (seaBossWaveLineSide2 != null)
        {
            Vector2 off = seaBossWavePerp * (-SeaBossWaveLineParallelOffset);
            Vector2 a2 = a + off;
            Vector2 b2 = b + off;
            seaBossWaveLineSide2.SetPosition(0, new Vector3(a2.x, a2.y, 0f));
            seaBossWaveLineSide2.SetPosition(1, new Vector3(b2.x, b2.y, 0f));
        }

        float halfTh = SeaBossWaveThickness * 0.5f;
        Player p = GameManager.I != null ? GameManager.I.player : null;
        int waveDmg = Mathf.Max(1, Mathf.RoundToInt(dmg * SeaBossWaveDamageMult));

        // 立刻/周期性特效：波浪前沿明显一些
        seaBossWaveFxTimer -= dt;
        if (seaBossWaveFxTimer <= 0f)
        {
            ParticlePool.Spawn(
                center,
                seaBossWaveDir * 40f + Random.insideUnitCircle * 10f,
                0.8f, 0.35f,
                14f, 30f,
                new Color(0.1f, 0.6f, 1f, 0.85f),
                new Color(0.1f, 0.3f, 0.9f, 0f),
                40);
            seaBossWaveFxTimer = 0.35f;
        }

        // 命中玩家（同一波只结算一次）
        if (!waveHitPlayer && p != null && p.dur > 0f)
        {
            Vector2 local = (Vector2)p.transform.position - center;
            float alongPerp = Vector2.Dot(local, seaBossWavePerp);
            float alongDir = Vector2.Dot(local, seaBossWaveDir);

            if (Mathf.Abs(alongPerp) <= seaBossWaveHalfLen && Mathf.Abs(alongDir) <= halfTh)
            {
                if (p.invincibleTimer <= 0f)
                {
                    p.Hurt(waveDmg);
                    p.playerSlowTimer = SeaBossWaveSlowDuration;
                    p.playerSlowMult = SeaBossWaveSlowMult;
                }
                waveHitPlayer = true;
            }
        }

        // 命中敌人（避免重复命中同一波）
        if (Enemy.All.Count > 0)
        {
            foreach (var e in new List<Enemy>(Enemy.All))
            {
                if (e == null || !e.alive) continue;
                if (e == this) continue;
                if (e.isHidden) continue;

                Vector2 elocal = (Vector2)e.transform.position - center;
                float eAlongPerp = Vector2.Dot(elocal, seaBossWavePerp);
                float eAlongDir = Vector2.Dot(elocal, seaBossWaveDir);

                if (Mathf.Abs(eAlongPerp) <= seaBossWaveHalfLen && Mathf.Abs(eAlongDir) <= halfTh)
                {
                    if (!waveHitEnemyUids.Contains(e.uid))
                    {
                        waveHitEnemyUids.Add(e.uid);
                        e.Hurt(waveDmg);
                    }
                }
            }
        }

        if (seaBossWaveActiveTimer <= 0f)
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
        }
    }

    // ====================== 触手：charge 蓄力红框拍击 ======================

    [Header("boss_tentacle：归属与标记（运行时）")]
    public bool isTentacleMinion = false;
    public int tentacleOwnerUid = 0;

    private float tentacleLifeTimer = 0f;
    private float tentacleCdTimer = 0f;
    private float tentacleChargeTimer = 0f;
    private bool tentacleCharging = false;
    private Vector2 tentacleChargeForward = Vector2.up;

    // 触手拍击：轻微预判玩家移动方向
    private Vector2 tentaclePrevPlayerPos = Vector2.zero;
    private bool tentacleHasPrevPlayerPos = false;
    private const float TentaclePredictTime = 0.28f;

    private LineRenderer tentacleChargeBoxLine;
    private GameObject tentacleChargeFillGo;
    private Mesh tentacleChargeMesh;
    private MeshFilter tentacleChargeMeshFilter;
    private MeshRenderer tentacleChargeMeshRenderer;

    private static readonly int TentacleFillColorId = Shader.PropertyToID("_Color");

    void SetupBossTentacleState()
    {
        if (typeKey != "boss_tentacle") return;

        isTentacleMinion = true;
        tentacleOwnerUid = tentacleOwnerUid; // 保留 boss 设置的 owner uid（如未设置则为 0）

        tentacleLifeTimer = TentacleLifeDuration * Random.Range(0.85f, 1.05f);
        tentacleCdTimer = Random.Range(0.1f, 0.6f);
        tentacleChargeTimer = 0f;
        tentacleCharging = false;
        tentacleChargeForward = Vector2.up;

        if (tentacleChargeBoxLine != null)
        {
            Destroy(tentacleChargeBoxLine.gameObject);
            tentacleChargeBoxLine = null;
        }
    }

    void TentacleUpdate(Vector2 playerPos, Vector2 dirToPlayer, float dist, float jammingMult)
    {
        float dt = Time.deltaTime;

        // 生命周期
        tentacleLifeTimer -= dt;
        if (tentacleLifeTimer <= 0f)
        {
            Die();
            return;
        }

        Player p = GameManager.I != null ? GameManager.I.player : null;
        if (p == null) return;

        // 触手拍击：轻微预判玩家移动方向（用于蓄力框朝向）
        Vector2 predictedDirToPlayer = dirToPlayer;
        if (!tentacleHasPrevPlayerPos)
        {
            tentaclePrevPlayerPos = playerPos;
            tentacleHasPrevPlayerPos = true;
        }
        else
        {
            Vector2 vel = (playerPos - tentaclePrevPlayerPos) / Mathf.Max(dt, 0.0001f);
            tentaclePrevPlayerPos = playerPos;

            Vector2 predictedPos = playerPos + vel * TentaclePredictTime;
            Vector2 toPred = predictedPos - (Vector2)transform.position;
            if (toPred.sqrMagnitude > 0.0001f)
                predictedDirToPlayer = toPred.normalized;
        }

        // 触手保持直立状态：不再跟随玩家旋转

        // 计时
        if (tentacleCdTimer > 0f) tentacleCdTimer -= dt;

        // 蓄力中：播放“空框->满框”动画；满框时发动攻击
        if (tentacleCharging)
        {
            tentacleChargeTimer -= dt;

            float progress = Mathf.Clamp01(1f - (tentacleChargeTimer / TentacleChargeDuration));
            UpdateTentacleChargeBox(progress);

            if (tentacleChargeTimer <= 0f)
            {
                // 蓄力结束：执行拍击
                tentacleCharging = false;

                // 命中判定（满框时才发动）
                if (p.invincibleTimer <= 0f)
                {
                    Vector2 origin = transform.position;
                    Vector2 right = new Vector2(-tentacleChargeForward.y, tentacleChargeForward.x);
                    Vector2 local = (Vector2)p.transform.position - origin;

                    float along = Vector2.Dot(local, tentacleChargeForward);
                    float perp = Vector2.Dot(local, right);

                    float len = TentacleChargeBoxLen;
                    float halfW = TentacleChargeBoxWidth * 0.5f;

                    // 让判定更贴近“蓄力框”区域（带少量容差）
                    bool hitByBox = along >= -40f && along <= len + 50f && Mathf.Abs(perp) <= halfW + 35f;

                    if (dist <= TentacleSlapRange + 20f && hitByBox)
                    {
                        int slapDmg = Mathf.Max(1, Mathf.RoundToInt(dmg * TentacleSlapDmgMult));
                        p.Hurt(slapDmg);

                        // 治疗 boss
                        if (tentacleOwnerUid != 0)
                        {
                            Enemy boss = FindBossByUid(tentacleOwnerUid);
                            if (boss != null && boss.alive)
                            {
                                int heal = Mathf.RoundToInt(boss.maxHp * TentacleHealRatio);
                                boss.hp = Mathf.Min(boss.maxHp, boss.hp + heal);

                                // 治疗特效
                                ParticlePool.Spawn(
                                    (Vector2)boss.transform.position,
                                    Random.insideUnitCircle * 60f,
                                    0.88f, 0.35f,
                                    10f, 3f,
                                    new Color(0.2f, 1f, 0.5f, 1f),
                                    new Color(0.1f, 0.6f, 0.2f, 0f),
                                    70);
                            }
                        }
                    }
                }

                // 冷却
                tentacleCdTimer = TentacleCooldown;

                // 销毁提示线与填充网格
                if (tentacleChargeBoxLine != null)
                {
                    Destroy(tentacleChargeBoxLine.gameObject);
                    tentacleChargeBoxLine = null;
                }
                if (tentacleChargeFillGo != null)
                {
                    Destroy(tentacleChargeFillGo);
                    tentacleChargeFillGo = null;
                    tentacleChargeMeshFilter = null;
                    tentacleChargeMeshRenderer = null;
                    tentacleChargeMesh = null;
                }
            }

            return;
        }

        // 选择：只在玩家附近进入蓄力；不移动
        if (dist <= TentacleSlapRange && tentacleCdTimer <= 0f)
        {
            StartTentacleCharge(predictedDirToPlayer);
            return;
        }

        // idle
    }

    void UpdateTentacleChargeBox(float progress)
    {
        if (tentacleChargeBoxLine == null && tentacleChargeMeshFilter == null) return;

        float len = Mathf.Lerp(0f, TentacleChargeBoxLen, progress);
        float w = Mathf.Lerp(0f, TentacleChargeBoxWidth, progress);

        Vector2 right = new Vector2(-tentacleChargeForward.y, tentacleChargeForward.x);
        Vector2 origin = transform.position;

        Vector2 p0 = origin + right * (w * 0.5f);
        Vector2 p1 = origin + tentacleChargeForward * len + right * (w * 0.5f);
        Vector2 p2 = origin + tentacleChargeForward * len - right * (w * 0.5f);
        Vector2 p3 = origin - right * (w * 0.5f);

        // 线框（可选）
        if (tentacleChargeBoxLine != null)
        {
            tentacleChargeBoxLine.SetPosition(0, new Vector3(p0.x, p0.y, 0f));
            tentacleChargeBoxLine.SetPosition(1, new Vector3(p1.x, p1.y, 0f));
            tentacleChargeBoxLine.SetPosition(2, new Vector3(p2.x, p2.y, 0f));
            tentacleChargeBoxLine.SetPosition(3, new Vector3(p3.x, p3.y, 0f));
            tentacleChargeBoxLine.SetPosition(4, new Vector3(p0.x, p0.y, 0f));
        }

        // 实心填充
        if (tentacleChargeMeshFilter != null && tentacleChargeMesh != null)
        {
            Vector3 lp0 = transform.InverseTransformPoint(new Vector3(p0.x, p0.y, 0f));
            Vector3 lp1 = transform.InverseTransformPoint(new Vector3(p1.x, p1.y, 0f));
            Vector3 lp2 = transform.InverseTransformPoint(new Vector3(p2.x, p2.y, 0f));
            Vector3 lp3 = transform.InverseTransformPoint(new Vector3(p3.x, p3.y, 0f));
            tentacleChargeMesh.vertices = new Vector3[] { lp0, lp1, lp2, lp3 };
            tentacleChargeMesh.RecalculateBounds();
        }
    }

    void StartTentacleCharge(Vector2 dirToPlayer)
    {
        tentacleCharging = true;
        tentacleChargeTimer = TentacleChargeDuration;
        tentacleChargeForward = dirToPlayer.sqrMagnitude < 0.0001f ? Vector2.up : dirToPlayer.normalized;

        // 创建红色长方框蓄力提示（LineRenderer 画矩形）
        if (tentacleChargeBoxLine != null)
        {
            Destroy(tentacleChargeBoxLine.gameObject);
            tentacleChargeBoxLine = null;
        }

        GameObject go = new GameObject("TentacleChargeBox");
        tentacleChargeBoxLine = go.AddComponent<LineRenderer>();
        tentacleChargeBoxLine.positionCount = 5;
        tentacleChargeBoxLine.useWorldSpace = true;
        tentacleChargeBoxLine.material = LineMat;
        tentacleChargeBoxLine.sortingOrder = 55;
        tentacleChargeBoxLine.startWidth = 8f;
        tentacleChargeBoxLine.endWidth = 2.5f;
        tentacleChargeBoxLine.startColor = new Color(1f, 0.15f, 0.15f, 0.35f);
        tentacleChargeBoxLine.endColor = new Color(1f, 0.15f, 0.15f, 0.35f);

        // 创建红色实心填充网格（Mesh）
        if (tentacleChargeFillGo != null) Destroy(tentacleChargeFillGo);
        tentacleChargeFillGo = new GameObject("TentacleChargeFill");
        tentacleChargeFillGo.transform.SetParent(transform, false);
        tentacleChargeFillGo.transform.localPosition = Vector3.zero;

        tentacleChargeMeshFilter = tentacleChargeFillGo.AddComponent<MeshFilter>();
        tentacleChargeMeshRenderer = tentacleChargeFillGo.AddComponent<MeshRenderer>();

        tentacleChargeMesh = new Mesh();
        tentacleChargeMeshFilter.mesh = tentacleChargeMesh;

        // 4 点矩形：0-1-2, 0-2-3
        tentacleChargeMesh.vertices = new Vector3[4];
        // 双面三角形：避免看不到填充
        tentacleChargeMesh.triangles = new int[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 };
        tentacleChargeMesh.RecalculateBounds();

        var mat = new Material(Shader.Find("Sprites/Default"));
        mat.SetColor("_Color", new Color(1f, 0.05f, 0.05f, 0.45f));
        tentacleChargeMeshRenderer.material = mat;
        tentacleChargeMeshRenderer.sortingOrder = 56;

        // 从空白框开始
        UpdateTentacleChargeBox(0f);
    }

    Enemy FindBossByUid(int ownerUid)
    {
        foreach (var e in Enemy.All)
        {
            if (e == null || !e.alive) continue;
            if (e.uid == ownerUid) return e;
        }
        return null;
    }
}
