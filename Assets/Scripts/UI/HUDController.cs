// HUDController.cs
// 用 uGUI 显示 HUD：耐久条、燃料条、击杀/得分、鼠标准星
using UnityEngine;
using UnityEngine.UI;

public class HUDController : MonoBehaviour
{
    [Header("拖入对应 UI 元素")]
    public Image durFill;
    public Image fuelFill;
    public Text killScoreText;
    public RectTransform crosshair;
    public Text durText;
    public Text fuelText;

    // 数值缓存：仅当数值变化时才重建字符串 / 刷新 fillAmount，避免每帧 GC 与 UI 重绘
    private float lastDurFill = -1f;
    private float lastFuelFill = -1f;
    private int lastDurCur = -1, lastDurMax = -1;
    private int lastFuelCur = -1;
    private int lastWave = -1, lastKills = -1, lastScore = -1, lastBattle = -1, lastTarget = -1;
    private bool lastStoryMode = false;

    void Update()
    {
        var gm = GameManager.I;
        if (gm == null) return;

        var p = gm.player;
        if (p == null)
        {
            if (durFill != null && lastDurFill != 0f) { durFill.fillAmount = 0f; lastDurFill = 0f; }
            if (fuelFill != null && lastFuelFill != 0f) { fuelFill.fillAmount = 0f; lastFuelFill = 0f; }
            if (killScoreText != null && lastKills != -2)
            {
                killScoreText.text = "击杀: 0   得分: 0";
                lastKills = -2; // 标记已设置过空状态
            }
        }
        else
        {
            if (durFill != null)
            {
                float f = Mathf.Clamp01(p.dur / (GameConfig.MaxDur + p.maxDurBonus));
                if (f != lastDurFill) { durFill.fillAmount = f; lastDurFill = f; }
            }
            if (fuelFill != null)
            {
                float f = Mathf.Clamp01(p.fuel / GameConfig.MaxFuel);
                if (f != lastFuelFill) { fuelFill.fillAmount = f; lastFuelFill = f; }
            }
            if (durText != null)
            {
                int cur = Mathf.CeilToInt(p.dur);
                int max = GameConfig.MaxDur + p.maxDurBonus;
                if (cur != lastDurCur || max != lastDurMax)
                {
                    durText.text = $"{cur} / {max}";
                    lastDurCur = cur; lastDurMax = max;
                }
            }
            if (fuelText != null)
            {
                int cur = Mathf.FloorToInt(p.fuel);
                if (cur != lastFuelCur)
                {
                    fuelText.text = $"{cur} / {GameConfig.MaxFuel}";
                    lastFuelCur = cur;
                }
            }
            if (killScoreText != null)
            {
                int waveNum = WaveManager.I != null ? WaveManager.I.wave : 1;
                int target = WaveManager.I != null ? WaveManager.I.targetWaves : 9999;

                if (StoryProgress.IsStoryMode)
                {
                    int battle = StoryProgress.CurrentBattle;
                    if (battle != lastBattle || waveNum != lastWave || target != lastTarget || !lastStoryMode)
                    {
                        killScoreText.text = $"故事模式 第{battle + 1}战 | 波次: {waveNum}/{target}";
                        lastBattle = battle; lastWave = waveNum; lastTarget = target;
                        lastStoryMode = true;
                    }
                }
                else
                {
                    if (waveNum != lastWave || p.kills != lastKills || p.score != lastScore || lastStoryMode)
                    {
                        killScoreText.text = $"波次: {waveNum}   击杀: {p.kills}   得分: {p.score}";
                        lastWave = waveNum; lastKills = p.kills; lastScore = p.score;
                        lastStoryMode = false;
                    }
                }
            }
        }

        // 准星跟随鼠标
        if (crosshair != null)
            crosshair.position = Input.mousePosition;

        // 游戏结束时隐藏准星
        if (crosshair != null)
            crosshair.gameObject.SetActive(gm.state == GameState.Playing);
    }
}
