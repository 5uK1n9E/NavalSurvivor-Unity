using UnityEngine;

public class BurnEffect : MonoBehaviour
{
    private Enemy enemy;
    private float spawnTimer = 0f;

    void Start() { enemy = GetComponent<Enemy>(); }

    void Update()
    {
        if (enemy == null || !enemy.alive || enemy.burnTimer <= 0f) return;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            spawnTimer = 0.06f;

            ParticlePool.Spawn(
                transform.position + (Vector3)(Random.insideUnitCircle * enemy.radius),
                new Vector2(Random.Range(-20f, 20f), Random.Range(50f, 100f)),
                0.9f, Random.Range(0.3f, 0.6f),
                Random.Range(10f, 20f), 0f,
                new Color(1f, Random.Range(0.4f, 0.8f), 0f, 1f),
                new Color(1f, 0.1f, 0f, 0f),
                50);
        }
    }
}