using System.Collections.Generic;
using UnityEngine;

// 闪电特效：对外只暴露静态 Draw(start, end)。
// 内部使用对象池复用 LineRenderer（外线 + 内芯一对），
// 避免每次调用都新建/销毁 GameObject 与 Material。
public class LightningEffect : MonoBehaviour
{
    private static Material cachedMaterial;
    private static readonly Queue<LightningEffect> pool = new Queue<LightningEffect>();

    private const float LifeTime = 0.08f;
    private const int PointCount = 8;

    private LineRenderer outerLr;
    private LineRenderer innerLr;
    private float timer = -1f; // <0 表示空闲

    static Material GetSharedMaterial()
    {
        if (cachedMaterial == null)
            cachedMaterial = new Material(Shader.Find("Sprites/Default"));
        return cachedMaterial;
    }

    public static void Draw(Vector2 start, Vector2 end)
    {
        // 从池中取一个（跳过场景切换后已销毁的失效引用）
        LightningEffect fx = null;
        while (pool.Count > 0)
        {
            fx = pool.Dequeue();
            if (fx != null) break;
            fx = null;
        }
        if (fx == null) fx = CreateNew();

        fx.gameObject.SetActive(true);
        fx.innerLr.gameObject.SetActive(true);

        // 外线样式
        LineRenderer lr = fx.outerLr;
        lr.sortingOrder = 100;
        lr.startWidth = 12f;
        lr.endWidth = 5f;
        lr.startColor = new Color(0.5f, 1f, 1f, 1f);
        lr.endColor = new Color(0.2f, 0.5f, 1f, 0.8f);
        lr.positionCount = PointCount;

        // 内芯样式
        LineRenderer inner = fx.innerLr;
        inner.sortingOrder = 101;
        inner.startWidth = 2f;
        inner.endWidth = 0.5f;
        inner.startColor = Color.white;
        inner.endColor = Color.white;
        inner.positionCount = PointCount;

        // 折线点位（中间点加垂直噪声）
        Vector3[] points = new Vector3[PointCount];
        points[0] = start;
        points[PointCount - 1] = end;

        Vector2 dir = (end - start).normalized;
        Vector2 perp = new Vector2(-dir.y, dir.x);

        for (int i = 1; i < PointCount - 1; i++)
        {
            float t = i / (float)(PointCount - 1);
            Vector2 midPoint = Vector2.Lerp(start, end, t);
            float noise = Random.Range(-25f, 25f);
            points[i] = midPoint + perp * noise;
        }

        lr.SetPositions(points);
        inner.SetPositions(points);

        fx.timer = LifeTime;
    }

    void Update()
    {
        if (timer < 0f) return;

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            timer = -1f;
            gameObject.SetActive(false);
            innerLr.gameObject.SetActive(false);
            pool.Enqueue(this);
        }
    }

    static LightningEffect CreateNew()
    {
        Material mat = GetSharedMaterial();

        GameObject go = new GameObject("LightningLine");
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.material = mat;
        LightningEffect fx = go.AddComponent<LightningEffect>();
        fx.outerLr = lr;

        GameObject innerGo = new GameObject("LightningInner");
        LineRenderer innerLr = innerGo.AddComponent<LineRenderer>();
        innerLr.material = mat;
        fx.innerLr = innerLr;

        return fx;
    }
}
