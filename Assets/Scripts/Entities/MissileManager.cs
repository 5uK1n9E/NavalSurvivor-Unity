using UnityEngine;

public class MissileManager : MonoBehaviour
{
    public static MissileManager I { get; private set; }

    public GameObject missilePrefab;

    private float spawnTimer = 0f;
    private float nextSpawnTime = 15f;

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;
    }

    void Update()
    {
        if (GameManager.I == null || GameManager.I.state != GameState.Playing) return;
        if (Time.timeScale == 0f) return;

        Player p = GameManager.I.player;
        if (p == null) return;

        // 轰炸协议：只有获得金色“轰炸协议”后才会生成导弹轰炸
        bool isBombardmentMode = p.bombardmentModeStack > 0;
        if (!isBombardmentMode) return;

        // 计算间隔
        // 下调轰炸协议出现频率：交给强化轰炸（bombardmentStack）提升
        float spacingMult = Mathf.Max(0.3f, 1f - p.bombardmentStack * 0.15f);
        nextSpawnTime = Mathf.Max(6f, 12f * spacingMult);

        spawnTimer += Time.deltaTime;
        if (spawnTimer >= nextSpawnTime)
        {
            spawnTimer = 0f;
            SpawnMissiles(p);
        }
    }

    void SpawnMissiles(Player p)
    {
        // 计算数量
        int count = Random.Range(1, 4); // 基础 1~3 个（下调轰炸协议数量）
        // 保留原效果：强化轰炸增加导弹数量
        if (p.bombardmentStack > 0) count += p.bombardmentStack;
        // 轰炸协议额外增加基础数量（下调）
        if (p.bombardmentModeStack > 0) count += 2;
        count = Mathf.Min(count, 12); // 上限 12 个

        for (int i = 0; i < count; i++)
        {
            // 在屏幕内随机位置生成
            float x = Random.Range(-GameConfig.W / 2f + 80f, GameConfig.W / 2f - 80f);
            float y = Random.Range(-GameConfig.H / 2f + 80f, GameConfig.H / 2f - 80f);

            if (missilePrefab != null)
            {
                Instantiate(missilePrefab, new Vector3(x, y, 0f), Quaternion.identity);
            }
            else
            {
                // 如果没有预制体，直接动态生成
                GameObject go = new GameObject("MissileStrike");
                go.transform.position = new Vector3(x, y, 0f);
                go.AddComponent<MissileStrike>();
            }
        }
    }
}