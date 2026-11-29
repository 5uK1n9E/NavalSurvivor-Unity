// Enemy.Sea.cs
// 精英：海怪（typeKey == "sea"）—— 潜伏接近 / 近战前摇 / 弧形范围预警
using UnityEngine;

public partial class Enemy
{
    // 精英：海怪潜伏状态（潜伏时不可被子弹命中）
    public bool isHidden = false;
    private float seaHiddenTimer = 0f;

    // 海怪：一次近战后，持续一段时间再重新潜伏
    private float seaAttackTimer = 0f;

    // 海怪近战状态
    private float seaMeleeCd = 0f;
    private float seaWindupTimer = 0f;
    private bool seaIsWindup = false;

    // 用于弧形攻击：记录出招时“面前”的朝向
    private Vector2 seaWindupForwardDir = Vector2.up;

    // SetupStats 调用：海怪精英特定初始状态
    private GameObject seaMeleeWarnFillGo;
    private Mesh seaMeleeWarnMesh;
    private MeshFilter seaMeleeWarnMeshFilter;
    private MeshRenderer seaMeleeWarnMeshRenderer;
    private Vector2 seaMeleeWarnCenter;
    private Vector2 seaMeleeWarnForward;
    private float seaMeleeWarnRange;
    private float seaMeleeWarnHalfRad;

    private const int SeaMeleeWarnFillSegments = 24;

    void SetupSeaState()
    {
        if (typeKey == "sea")
        {
            isHidden = true;
            seaHiddenTimer = 0f;
            seaMeleeCd = 0f;
            seaWindupTimer = 0f;
            seaIsWindup = false;
            seaAttackTimer = 0f;

            // 清理海怪近战提示填充物
            DestroySeaMeleeWarnFill();
        }
        else
        {
            isHidden = false;
            seaHiddenTimer = 0f;
        }
    }

    void ApplySeaHiddenVisual()
    {
        if (typeKey != "sea") return;

        var sr = GetComponent<SpriteRenderer>();
        if (sr == null) return;

        Color c = sr.color;
        c.a = isHidden ? GameConfig.SeaHiddenAlpha : 1f;
        sr.color = c;
    }

    void SeaUpdate(Vector2 playerPos, Vector2 dirToPlayer, float dist, float jammingMult)
    {
        // 海怪潜伏：半透明 + 不移动 + 不远程攻击
        if (isHidden)
        {
            seaHiddenTimer += Time.deltaTime;

            // 潜伏时仍缓慢接近玩家：保证一定时间后会“出水”
            ApplySeaHiddenVisual();

            float hiddenFinalSpeed = speed * jammingMult * GameConfig.SeaHiddenMoveSpeedMult;
            transform.position += (Vector3)(dirToPlayer * hiddenFinalSpeed * Time.deltaTime);

            // 边界 clamp
            Vector3 clp = transform.position;
            clp.x = Mathf.Clamp(clp.x, -GameConfig.W / 2f + radius, GameConfig.W / 2f - radius);
            clp.y = Mathf.Clamp(clp.y, -GameConfig.H / 2f + radius, GameConfig.H / 2f - radius);
            transform.position = clp;

            // 贴图朝向
            float angleRadW = Mathf.Atan2(dirToPlayer.y, dirToPlayer.x);
            transform.rotation = Quaternion.Euler(0f, 0f,
                angleRadW * Mathf.Rad2Deg + spriteForwardOffsetDegrees);

            // 到玩家周围出现（需要至少持续一段潜伏时间）或 潜伏时间到期强制出现
            bool canReveal = seaHiddenTimer >= GameConfig.SeaMinHiddenTime && dist <= GameConfig.SeaRevealDistance;
            bool forceReveal = seaHiddenTimer >= GameConfig.SeaMaxHiddenTime;
            if (canReveal || forceReveal)
            {
                isHidden = false;
                seaMeleeCd = 0f;
                seaIsWindup = false;
                seaWindupTimer = 0f;
                seaAttackTimer = 0f;
                ApplySeaHiddenVisual();
            }
        }
        else
        {
            if (seaAttackTimer > 0f)
            {
                seaAttackTimer -= Time.deltaTime;
                if (seaAttackTimer <= 0f)
                {
                    // 攻击后到达时长：重新潜伏
                    isHidden = true;
                    seaHiddenTimer = 0f;
                    seaMeleeCd = 0f;
                    seaIsWindup = false;
                    seaWindupTimer = 0f;
                    ApplySeaHiddenVisual();
                }
            }

            if (seaMeleeCd > 0f) seaMeleeCd -= Time.deltaTime;

            // 前摇阶段：不移动，给玩家范围提示
            if (seaIsWindup)
            {
                seaWindupTimer -= Time.deltaTime;

                float angleRadW = Mathf.Atan2(dirToPlayer.y, dirToPlayer.x);
                transform.rotation = Quaternion.Euler(0f, 0f,
                    angleRadW * Mathf.Rad2Deg + spriteForwardOffsetDegrees);

                // 蓄力提示红色填充：空框->满框
                float windupProg = 0f;
                if (GameConfig.SeaMeleeWindup > 0.0001f)
                    windupProg = Mathf.Clamp01(1f - (seaWindupTimer / GameConfig.SeaMeleeWindup));
                UpdateSeaMeleeWarnFill(windupProg);

                if (seaWindupTimer <= 0f)
                {
                    // 蓄力结束：移除提示填充
                    DestroySeaMeleeWarnFill();

                    seaIsWindup = false;

                    // 开始“攻击后重新潜伏计时”（无论是否命中，都算一次近战出招完成）
                    seaAttackTimer = GameConfig.SeaAttackDuration;

                    // 弧形区域判定：使用出招时面前方向 seaWindupForwardDir
                    float angleToPlayer = Vector2.Angle(seaWindupForwardDir, dirToPlayer);
                    if (dist <= GameConfig.SeaMeleeRange && angleToPlayer <= GameConfig.SeaMeleeArcHalfAngle)
                    {
                        int meleeDmg = Mathf.RoundToInt(dmg * GameConfig.SeaMeleeDamageMult);
                        player.Hurt(meleeDmg);
                    }

                    // 攻击冷却（包括后摇）
                    seaMeleeCd = GameConfig.SeaMeleeCooldown;
                }
            }
            else
            {
                // 移动逼近玩家
                float finalSpeed = speed * jammingMult;
                transform.position += (Vector3)(dirToPlayer * finalSpeed * Time.deltaTime);

                // 边界 clamp
                Vector3 clp = transform.position;
                clp.x = Mathf.Clamp(clp.x, -GameConfig.W / 2f + radius, GameConfig.W / 2f - radius);
                clp.y = Mathf.Clamp(clp.y, -GameConfig.H / 2f + radius, GameConfig.H / 2f - radius);
                transform.position = clp;

                float angleRad = Mathf.Atan2(dirToPlayer.y, dirToPlayer.x);
                transform.rotation = Quaternion.Euler(0f, 0f,
                    angleRad * Mathf.Rad2Deg + spriteForwardOffsetDegrees);

                // 触发近战：前摇大、落点明显
                if (!isHidden && seaAttackTimer <= 0f && seaMeleeCd <= 0f && dist <= GameConfig.SeaMeleeRange)
                {
                    seaIsWindup = true;
                    seaWindupTimer = GameConfig.SeaMeleeWindup;
                    // 记录出招时面前方向（用于后续弧形判定）
                    seaWindupForwardDir = dirToPlayer;
                    SpawnSeaMeleeWarning(GameConfig.SeaMeleeRange);
                }
            }
        }
    }

    void SpawnSeaMeleeWarning(float rangeRadius)
    {
        if (player == null) return;

        // 面前弧形区域提示（以“出招时面前方向”作为弧形朝向）
        Vector2 center = transform.position;
        Vector2 toPlayer = (Vector2)player.transform.position - center;
        Vector2 forward = seaWindupForwardDir.sqrMagnitude < 0.0001f ? (toPlayer.sqrMagnitude > 0.0001f ? toPlayer.normalized : Vector2.up) : seaWindupForwardDir.normalized;

        float halfAngle = GameConfig.SeaMeleeArcHalfAngle;
        float halfRad = halfAngle * Mathf.Deg2Rad;
        float baseAngle = Mathf.Atan2(forward.y, forward.x);

        // 红色填充扇形（空->满）初始化
        seaMeleeWarnCenter = center;
        seaMeleeWarnForward = forward.normalized;
        seaMeleeWarnRange = rangeRadius;
        seaMeleeWarnHalfRad = halfRad;
        EnsureSeaMeleeWarnFillCreated();
        UpdateSeaMeleeWarnFill(0f);

        int seg = 18;

        // 1) 弧线
        GameObject warnArc = new GameObject("SeaMeleeArcWarn");
        warnArc.transform.position = Vector3.zero;

        var lrArc = warnArc.AddComponent<LineRenderer>();
        lrArc.material = LineMat;
        lrArc.positionCount = seg;
        lrArc.useWorldSpace = true;
        lrArc.sortingOrder = 30;
        lrArc.startWidth = 6f;
        lrArc.endWidth = 2f;
        lrArc.startColor = new Color(1f, 0.2f, 0.2f, 0.25f);
        lrArc.endColor = new Color(1f, 0.2f, 0.2f, 0.25f);

        for (int i = 0; i < seg; i++)
        {
            float t = (seg == 1) ? 0f : i / (float)(seg - 1);
            float ang = baseAngle + (t - 0.5f) * 2f * halfRad;
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            Vector3 pt = new Vector3(center.x + dir.x * rangeRadius, center.y + dir.y * rangeRadius, 0f);
            lrArc.SetPosition(i, pt);
        }

        // 2) 两侧射线（让“弧形区域”更直观）
        Vector2 leftDir = new Vector2(Mathf.Cos(baseAngle - halfRad), Mathf.Sin(baseAngle - halfRad));
        Vector2 rightDir = new Vector2(Mathf.Cos(baseAngle + halfRad), Mathf.Sin(baseAngle + halfRad));

        DrawSeaRay("SeaMeleeRayL", center, leftDir, rangeRadius, 30, 0.25f);
        DrawSeaRay("SeaMeleeRayR", center, rightDir, rangeRadius, 30, 0.25f);

        Destroy(warnArc, GameConfig.SeaMeleeWindup);
    }

    void DrawSeaRay(string name, Vector2 center, Vector2 dir, float len, int sortingOrder, float alpha)
    {
        GameObject ray = new GameObject(name);
        ray.transform.position = Vector3.zero;

        var lr = ray.AddComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.useWorldSpace = true;
        lr.sortingOrder = sortingOrder;
        lr.startWidth = 4f;
        lr.endWidth = 4f;
        lr.startColor = new Color(1f, 0.2f, 0.2f, alpha);
        lr.endColor = new Color(1f, 0.2f, 0.2f, alpha);

        lr.SetPosition(0, new Vector3(center.x, center.y, 0f));
        lr.SetPosition(1, new Vector3(center.x + dir.x * len, center.y + dir.y * len, 0f));

        Destroy(ray, GameConfig.SeaMeleeWindup);
    }

    void EnsureSeaMeleeWarnFillCreated()
    {
        if (seaMeleeWarnFillGo != null) return;

        seaMeleeWarnFillGo = new GameObject("SeaMeleeWarnFill");
        seaMeleeWarnFillGo.transform.position = new Vector3(seaMeleeWarnCenter.x, seaMeleeWarnCenter.y, 0f);
        seaMeleeWarnFillGo.transform.rotation = Quaternion.identity;

        seaMeleeWarnMeshFilter = seaMeleeWarnFillGo.AddComponent<MeshFilter>();
        seaMeleeWarnMeshRenderer = seaMeleeWarnFillGo.AddComponent<MeshRenderer>();

        seaMeleeWarnMesh = new Mesh();
        seaMeleeWarnMeshFilter.mesh = seaMeleeWarnMesh;

        var mat = new Material(Shader.Find("Sprites/Default"));
        mat.SetColor("_Color", new Color(1f, 0.05f, 0.05f, 0.35f));
        seaMeleeWarnMeshRenderer.material = mat;
        seaMeleeWarnMeshRenderer.sortingOrder = 29;
    }

    void UpdateSeaMeleeWarnFill(float progress)
    {
        if (seaMeleeWarnMesh == null) return;
        progress = Mathf.Clamp01(progress);

        float r = seaMeleeWarnRange * progress;
        int seg = SeaMeleeWarnFillSegments;

        // 顶点：中心 + 扇形边界
        // 顶点数组长度：1(中心) + (seg+1)（左右端点都包含）
        Vector3[] verts = new Vector3[1 + (seg + 1)];
        // 双面三角形：避免 MeshRenderer 背面剔除导致“看不到填充”
        int[] tris = new int[seg * 6];

        // center(局部坐标) = (0,0)
        verts[0] = Vector3.zero;

        float baseAngle = Mathf.Atan2(seaMeleeWarnForward.y, seaMeleeWarnForward.x);
        float halfRad = seaMeleeWarnHalfRad;

        for (int i = 0; i <= seg; i++)
        {
            float t = (seg == 0) ? 0f : i / (float)seg;
            float ang = baseAngle - halfRad + t * (2f * halfRad);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            verts[i + 1] = new Vector3(dir.x * r, dir.y * r, 0f);
        }

        for (int i = 0; i < seg; i++)
        {
            int v0 = 0;
            int v1 = i + 1;
            int v2 = i + 2;

            int ti = i * 6;
            // 正面
            tris[ti] = v0;
            tris[ti + 1] = v1;
            tris[ti + 2] = v2;
            // 反面（对称三角形）
            tris[ti + 3] = v0;
            tris[ti + 4] = v2;
            tris[ti + 5] = v1;
        }

        seaMeleeWarnMesh.Clear();
        seaMeleeWarnMesh.vertices = verts;
        seaMeleeWarnMesh.triangles = tris;
        seaMeleeWarnMesh.RecalculateBounds();
    }

    void DestroySeaMeleeWarnFill()
    {
        if (seaMeleeWarnFillGo != null)
        {
            Destroy(seaMeleeWarnFillGo);
            seaMeleeWarnFillGo = null;
        }
        seaMeleeWarnMesh = null;
        seaMeleeWarnMeshFilter = null;
        seaMeleeWarnMeshRenderer = null;
    }
}
