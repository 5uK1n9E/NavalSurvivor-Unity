// ParticlePool.cs
// 通用视觉粒子对象池：复用 VisualParticle，避免战斗中频繁
// new GameObject / AddComponent / Destroy 造成的 GC 分配与卡顿。
// 运行时懒创建单例：场景里不放置也能正常工作。
using System.Collections.Generic;
using UnityEngine;

public class ParticlePool : MonoBehaviour
{
    public static ParticlePool I { get; private set; }

    private readonly Queue<VisualParticle> pool = new Queue<VisualParticle>();

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;
        DontDestroyOnLoad(gameObject);
    }

    void OnDestroy()
    {
        if (I == this) I = null;
        pool.Clear();
    }

    static void EnsureInstance()
    {
        if (I != null) return;
        var go = new GameObject("ParticlePool");
        go.AddComponent<ParticlePool>(); // Awake 内会完成单例赋值
    }

    // 生成一个视觉粒子（参数与原先手动 new GameObject 的写法一一对应）
    public static VisualParticle Spawn(Vector2 pos, Vector2 velocity, float friction, float life,
        float startScale, float endScale, Color startColor, Color endColor, int sortingOrder)
    {
        EnsureInstance();

        // 从池中取一个可用粒子（跳过场景切换后已销毁的失效引用）
        VisualParticle vp = null;
        while (I.pool.Count > 0)
        {
            vp = I.pool.Dequeue();
            if (vp != null) break;
            vp = null;
        }
        if (vp == null) vp = CreateNew();

        GameObject go = vp.gameObject;
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.SetActive(true);

        vp.velocity = velocity;
        vp.friction = friction;
        vp.life = life;
        vp.startScale = startScale;
        vp.endScale = endScale;
        vp.startColor = startColor;
        vp.endColor = endColor;
        if (vp.Sr != null) vp.Sr.sortingOrder = sortingOrder;

        vp.Begin(); // 复用时 Start 不会再执行，手动重置计时/颜色/缩放
        return vp;
    }

    static VisualParticle CreateNew()
    {
        GameObject go = new GameObject("PooledParticle");
        if (I != null) go.transform.SetParent(I.transform);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Player.GetCircleSprite();

        return go.AddComponent<VisualParticle>();
    }

    // 回收粒子（由 VisualParticle 寿命结束时自动调用）
    public void Recycle(VisualParticle vp)
    {
        if (vp == null) return;
        vp.gameObject.SetActive(false);
        pool.Enqueue(vp);
    }
}
