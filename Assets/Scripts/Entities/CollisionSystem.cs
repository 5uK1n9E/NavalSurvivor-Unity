// CollisionSystem.cs
using System.Collections.Generic;
using UnityEngine;

public class CollisionSystem : MonoBehaviour
{
    // 遍历安全性说明：
    // - Bullet.All：子弹命中后会被 BulletPool.Recycle 立即从列表移除（SetActive→OnDisable），
    //   因此对子弹列表采用「倒序按下标遍历」，删除当前下标不影响未访问元素。
    // - Enemy.All / Drop.All：Hurt→Die→Destroy 与拾取 Destroy 都是帧末才生效，
    //   遍历期间列表不会被修改，可直接遍历。
    // - 死亡回响等效果会往 Bullet.All 末尾追加新子弹，倒序遍历不会访问到它们（下一帧处理）。

    void Update()
    {
        if (GameManager.I == null) return;
        if (GameManager.I.state != GameState.Playing) return;
        if (Time.timeScale == 0f) return;

        HandlePlayerBulletVsEnemy();
        HandleEnemyBulletVsPlayer();
        HandleEnemyContactVsPlayer();
        HandleTorpedoVsPlayer();
        HandleDrops();
    }

    void HandleDrops()
    {
        Player p = GameManager.I.player;
        if (p == null) return;

        var drops = Drop.All;
        Vector2 ppos = p.transform.position;

        foreach (var d in drops)
        {
            if (!d.gameObject.activeInHierarchy) continue;

            Vector2 dpos = d.transform.position;
            float rr = d.radius + p.radius;
            if ((dpos - ppos).sqrMagnitude < rr * rr)
            {
                // 拾取
                p.Pickup(d.dropType);
                Destroy(d.gameObject); // 帧末销毁（或者做对象池）
            }
        }
    }

    // 玩家子弹 → 敌人
    void HandlePlayerBulletVsEnemy()
    {
        var bullets = Bullet.All;
        var enemies = Enemy.All;
        Player p = GameManager.I.player;

        // 倒序遍历：回收当前子弹（All.Remove）只影响已访问过的尾部元素
        for (int bi = bullets.Count - 1; bi >= 0; bi--)
        {
            var b = bullets[bi];
            if (!b.isPlayerBullet || !b.gameObject.activeInHierarchy) continue;

            Vector2 bpos = b.transform.position;
            float br = b.radius;

            foreach (var e in enemies)
            {
                if (!e.alive || !e.gameObject.activeInHierarchy) continue;
                if (e.isHidden) continue;

                Vector2 epos = e.transform.position;
                float rr = br + e.radius;

                if ((bpos - epos).sqrMagnitude < rr * rr)
                {
                    // 如果这颗子弹已经打过这个敌人了，直接跳过（穿透防重复伤害）
                    if (b.hitIds.Contains(e.uid)) continue;
                    b.hitIds.Add(e.uid);

                    // 计算超载反应
                    int finalDmg = (int)b.damage;
                    if (p.overloadReactionStack > 0 && p.chainStack > 0 && e.burnTimer > 0f)
                    {
                        float mult = 1.5f + p.chainStack * 0.2f + p.burnStack * 0.2f;
                        finalDmg = Mathf.RoundToInt(b.damage * mult);

                        // 超载的特效
                        for (int i = 0; i < 3; i++)
                        {
                            Vector2 randomOffset = Random.insideUnitCircle * 30f;
                            LightningEffect.Draw(e.transform.position, (Vector2)e.transform.position + randomOffset);
                        }
                    }

                    // 造成基础伤害
                    e.killedByRing = b.isRingBullet;
                    e.Hurt(finalDmg);

                    // 附加燃烧状态
                    if (p != null && p.burnStack > 0)
                    {
                        float dur = GameConfig.BurnBaseDuration + p.burnStack * GameConfig.BurnDurPerStack;
                        e.burnTimer = dur;
                        e.burnTickAcc = 0f; // 刷新燃烧时间并重置计时
                    }

                    // 触发连锁闪电
                    if (p != null && p.chainStack > 0)
                    {
                        int chainRadius = GameConfig.ChainLightningBaseRadius + p.chainStack * GameConfig.ChainLightningRadiusPerStack;
                        int chainDmg = GameConfig.ChainLightningBaseDamage + p.chainStack * GameConfig.ChainLightningDmgPerStack;

                        int chainedCount = 0;
                        foreach (var other in Enemy.All)
                        {
                            if (other == e || !other.alive) continue;
                            if (other.isHidden) continue;
                            if (chainedCount >= GameConfig.ChainLightningMaxTarget) break;

                            if (Vector2.Distance(epos, (Vector2)other.transform.position) <= chainRadius)
                            {
                                other.Hurt(chainDmg);
                                chainedCount++;
                                // 画一条闪电
                                LightningEffect.Draw(epos, (Vector2)other.transform.position);
                            }
                        }
                    }

                    // 穿透处理
                    if (b.infinitePierce) { }
                    else if (b.pierce > 0)
                    {
                        b.pierce--;
                    }
                    else
                    {
                        if (BulletPool.I != null) BulletPool.I.Recycle(b);
                        break;
                    }
                }
            }

            // 玩家子弹 → 鱼雷（可摧毁的敌方单位，不附加燃烧/连锁等状态）
            // 子弹可能已在上方命中敌人后被回收，回收后跳过
            if (b.gameObject.activeInHierarchy)
            {
                var torps = Torpedo.All;
                for (int ti = torps.Count - 1; ti >= 0; ti--)
                {
                    var t = torps[ti];
                    if (!t.alive || !t.gameObject.activeInHierarchy) continue;

                    Vector2 tpos = t.transform.position;
                    float trr = br + t.radius;
                    if ((bpos - tpos).sqrMagnitude < trr * trr)
                    {
                        int tid = t.GetInstanceID();
                        if (b.hitIds.Contains(tid)) continue;
                        b.hitIds.Add(tid);

                        t.Hurt((int)b.damage);

                        // 穿透处理（与命中敌人一致）
                        if (b.infinitePierce) { }
                        else if (b.pierce > 0)
                        {
                            b.pierce--;
                        }
                        else
                        {
                            if (BulletPool.I != null) BulletPool.I.Recycle(b);
                            break;
                        }
                    }
                }
            }
        }
    }

    // 鱼雷 → 玩家（撞到自爆；无敌帧内鱼雷穿过继续追踪）
    void HandleTorpedoVsPlayer()
    {
        Player p = GameManager.I.player;
        if (p == null) return;
        if (p.dur <= 0f) return;
        if (p.invincibleTimer > 0f) return;

        Vector2 ppos = p.transform.position;

        foreach (var t in Torpedo.All)
        {
            if (!t.alive) continue;

            Vector2 tpos = t.transform.position;
            float rr = t.radius + p.radius;
            if ((tpos - ppos).sqrMagnitude < rr * rr)
            {
                t.ExplodeOnPlayer();
                break; // 一帧最多吃一发
            }
        }
    }

    void HandleEnemyBulletVsPlayer()
    {
        Player p = GameManager.I.player;
        if (p == null) return;
        if (p.dur <= 0f) return;

        var bullets = Bullet.All;
        Vector2 ppos = p.transform.position;

        // 倒序遍历：回收当前子弹不影响未访问元素
        for (int bi = bullets.Count - 1; bi >= 0; bi--)
        {
            var b = bullets[bi];
            if (b.isPlayerBullet) continue;
            if (!b.gameObject.activeInHierarchy) continue;

            Vector2 bpos = b.transform.position;
            float rr = b.radius + p.radius;
            if ((bpos - ppos).sqrMagnitude < rr * rr)
            {
                if (p.invincibleTimer <= 0f)
                {
                    p.Hurt(b.damage);
                    if (BulletPool.I != null) BulletPool.I.Recycle(b);
                }
                // 无敌帧内：敌弹不销毁，继续飞
            }
        }
    }

    // 敌人接触 → 玩家（20% 基础伤害）
    void HandleEnemyContactVsPlayer()
    {
        Player p = GameManager.I.player;
        if (p == null) return;
        if (p.invincibleTimer > 0f) return; // 如果正在无敌，直接跳过整个遍历

        Vector2 ppos = p.transform.position;

        foreach (var e in Enemy.All)
        {
            if (!e.alive) continue;
            if (e.isHidden) continue;
            if (e.typeKey == "boss_tentacle") continue;


            Vector2 epos = e.transform.position;
            float rr = e.radius + p.radius;
            if ((epos - ppos).sqrMagnitude < rr * rr)
            {
                // 受到一次伤害立刻 break
                p.Hurt(e.dmg * 0.2f);
                break;
            }
        }
    }
}
