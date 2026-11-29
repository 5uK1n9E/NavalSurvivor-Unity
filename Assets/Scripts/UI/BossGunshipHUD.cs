using UnityEngine;
using UnityEngine.UI;

public class BossGunshipHUD : MonoBehaviour
{
    // 根据 WaveManager 的“预告”锁定本轮应显示的 boss 类型，避免同时存在/残留对象导致错读
    private string expectedBossTypeKey = null;

    public static BossGunshipHUD I { get; private set; }

    [Header("Boss 预告提示（屏幕上）")]
    public Text bossIncomingText;
    public float bossIncomingDuration = 2.2f;

    [Header("Boss 血条（屏幕下方）")]
    public GameObject bossHpPanel;
    public Image bossHpFill;
    public Text bossHpText;

    private float incomingTimer = 0f;

    // Boss 血条数值缓存：仅变化时更新，避免每帧字符串分配
    private int lastBossHp = -1;
    private int lastBossMaxHp = -1;
    private float lastBossFill = -1f;

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;
    }

    void Update()
    {
        UpdateIncomingTip();
        UpdateBossHpBar();
    }

    void UpdateIncomingTip()
    {
        if (bossIncomingText == null) return;

        bool shouldShow = incomingTimer > 0f;
        if (bossIncomingText.gameObject.activeSelf != shouldShow)
            bossIncomingText.gameObject.SetActive(shouldShow);

        if (shouldShow)
            incomingTimer -= Time.deltaTime;

        if (incomingTimer <= 0f)
        {
            incomingTimer = 0f;
        }
    }

    void UpdateBossHpBar()
    {
        Enemy boss = FindActiveBoss();

        bool hasBoss = boss != null && boss.alive;
        if (bossHpPanel != null && bossHpPanel.activeSelf != hasBoss)
            bossHpPanel.SetActive(hasBoss);

        if (!hasBoss)
        {
            // 没有 boss 了就清空锁定，下一次由 ShowBossIncoming 再赋值
            expectedBossTypeKey = null;

            if (bossHpFill != null && lastBossFill != 0f) { bossHpFill.fillAmount = 0f; lastBossFill = 0f; }
            if (bossHpText != null && lastBossHp != -2)
            {
                bossHpText.text = "Boss";
                lastBossHp = -2; // 标记已设置过空状态
            }
            lastBossMaxHp = -1;
            return;
        }

        if (bossHpFill != null)
        {
            float max = Mathf.Max(1f, boss.maxHp);
            float f = Mathf.Clamp01((float)boss.hp / max);
            if (f != lastBossFill) { bossHpFill.fillAmount = f; lastBossFill = f; }
        }

        if (bossHpText != null && (boss.hp != lastBossHp || boss.maxHp != lastBossMaxHp))
        {
            bossHpText.text = $"Boss {boss.hp}/{boss.maxHp}";
            lastBossHp = boss.hp;
            lastBossMaxHp = boss.maxHp;
        }
    }

    Enemy FindActiveBoss()
    {
        // 单次遍历同时完成：优先匹配本轮预告的 expected boss，同时记录兜底候选
        Enemy expected = null;
        Enemy gunship = null;
        Enemy carrier = null;
        Enemy submarine = null;
        Enemy seaMonster = null;

        foreach (var e in Enemy.All)
        {
            if (e == null) continue;
            if (!e.alive) continue;

            if (!string.IsNullOrEmpty(expectedBossTypeKey) && e.typeKey == expectedBossTypeKey)
                expected = e;
            if (e.typeKey == "boss_gunship") gunship = e;
            else if (e.typeKey == "boss_carrier") carrier = e;
            else if (e.typeKey == "boss_submarine") submarine = e;
            else if (e.typeKey == "boss_seamonster") seaMonster = e;
        }

        // 1) 优先返回本轮预告的 expected boss（最稳）；2) 兜底：武装军舰 > 航母 > 潜水艇 > 海怪boss
        if (expected != null) return expected;
        if (gunship != null) return gunship;
        if (carrier != null) return carrier;
        if (submarine != null) return submarine;
        return seaMonster;
    }

    public void ShowBossIncoming(int waveNum, string bossName)
    {
        if (bossIncomingText == null) return;
        if (string.IsNullOrEmpty(bossName)) bossName = "Boss";

        // 锁定本轮要显示的 boss 类型
        if (bossName.Contains("航母")) expectedBossTypeKey = "boss_carrier";
        else if (bossName.Contains("潜水艇")) expectedBossTypeKey = "boss_submarine";
        else if (bossName.Contains("海怪")) expectedBossTypeKey = "boss_seamonster";
        else expectedBossTypeKey = "boss_gunship";

        bossIncomingText.gameObject.SetActive(true);
        bossIncomingText.text = $"{bossName}将于第 {waveNum} 波出现！";
        incomingTimer = bossIncomingDuration;
    }
}
