using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 화면 HUD 연출: HP/웨이브/적 진행 바, 골드 숫자 튀기, 피격 시 HP 카드 흔들기,
/// 웨이브 시작 배너, 다음 웨이브 미리보기, START 버튼 맥박 효과.
/// 값은 기존 스크립트의 public 프로퍼티만 읽기 때문에 게임 로직은 바뀌지 않습니다.
/// </summary>
public class UIHUDController : MonoBehaviour
{
    [Header("Game References")]
    [SerializeField] private PlayerHP playerHP;
    [SerializeField] private PlayerGold playerGold;
    [SerializeField] private WaveSystem waveSystem;
    [SerializeField] private EnemySpawner enemySpawner;

    [Header("Bars (fill RectTransform, anchorMax.x 로 채움)")]
    [SerializeField] private RectTransform hpFill;
    [SerializeField] private RectTransform waveFill;
    [SerializeField] private RectTransform enemyFill;
    [SerializeField] private float barLerpSpeed = 8f;

    [Header("Punch / Shake")]
    [SerializeField] private RectTransform goldText;
    [SerializeField] private RectTransform hpCard;
    [SerializeField] private float goldPunchScale = 1.25f;
    [SerializeField] private float shakeStrength = 10f;

    [Header("Wave Banner")]
    [SerializeField] private CanvasGroup waveBanner;
    [SerializeField] private TextMeshProUGUI waveBannerText;
    [SerializeField] private float bannerHoldTime = 1.2f;

    [Header("Next Wave Preview")]
    [SerializeField] private GameObject nextWaveRoot;
    [SerializeField] private Image[] nextWaveIcons;
    [SerializeField] private TextMeshProUGUI nextWaveCountText;

    [Header("Start Button Glow (웨이브 시작 가능할 때 깜빡임)")]
    [SerializeField] private Image startGlow;
    [SerializeField] private float pulseSpeed = 4f;

    private float shownHP = 1f, shownWave = 0f, shownEnemy = 0f;
    private int lastGold = int.MinValue;
    private float lastHP = float.MinValue;
    private int lastWave = -1;
    private Coroutine goldRoutine, shakeRoutine, bannerRoutine;
    private Vector2 hpCardBasePos;

    private void Start()
    {
        if (hpCard != null) hpCardBasePos = hpCard.anchoredPosition;
        if (waveBanner != null) { waveBanner.alpha = 0f; waveBanner.gameObject.SetActive(false); }
        RefreshNextWave();
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        // ---- HP
        if (playerHP != null)
        {
            float frac = playerHP.MaxHP > 0 ? Mathf.Clamp01(playerHP.CurrentHP / playerHP.MaxHP) : 0f;
            shownHP = Mathf.Lerp(shownHP, frac, 1f - Mathf.Exp(-barLerpSpeed * dt));
            SetFill(hpFill, shownHP);
            if (lastHP != float.MinValue && playerHP.CurrentHP < lastHP) Shake();
            lastHP = playerHP.CurrentHP;
        }

        // ---- Gold
        if (playerGold != null)
        {
            if (lastGold != int.MinValue && playerGold.CurrentGold != lastGold) Punch();
            lastGold = playerGold.CurrentGold;
        }

        // ---- Wave
        if (waveSystem != null)
        {
            float frac = waveSystem.MaxWave > 0 ? (float)waveSystem.CurrnetWave / waveSystem.MaxWave : 0f;
            shownWave = Mathf.Lerp(shownWave, frac, 1f - Mathf.Exp(-barLerpSpeed * dt));
            SetFill(waveFill, shownWave);

            if (lastWave != -1 && waveSystem.CurrnetWave != lastWave && waveSystem.CurrnetWave > 0)
            {
                ShowBanner($"WAVE {waveSystem.CurrnetWave}");
                RefreshNextWave();
            }
            lastWave = waveSystem.CurrnetWave;
        }

        // ---- Enemy (남은 적 / 웨이브 전체)
        if (enemySpawner != null && waveSystem != null && waveSystem.CurrnetWave > 0)
        {
            int max = enemySpawner.MaxEnemyCount;
            float frac = max > 0 ? Mathf.Clamp01((float)enemySpawner.CurrentEnemyCount / max) : 0f;
            shownEnemy = Mathf.Lerp(shownEnemy, frac, 1f - Mathf.Exp(-barLerpSpeed * dt));
        }
        else shownEnemy = 0f;
        SetFill(enemyFill, shownEnemy);

        // ---- Start button glow: 웨이브를 시작할 수 있을 때만
        if (startGlow != null)
        {
            bool canStart = waveSystem != null && enemySpawner != null && enemySpawner.EnemyList != null
                            && enemySpawner.EnemyList.Count == 0 && waveSystem.CurrnetWave < waveSystem.MaxWave;
            float a = canStart ? 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed)) : 0f;
            var c = startGlow.color; c.a = Mathf.Lerp(c.a, a, 1f - Mathf.Exp(-12f * dt)); startGlow.color = c;
        }
    }

    private static void SetFill(RectTransform fill, float frac)
    {
        if (fill == null) return;
        var max = fill.anchorMax; max.x = Mathf.Clamp01(frac); fill.anchorMax = max;
        bool visible = frac > 0.02f;
        if (fill.gameObject.activeSelf != visible) fill.gameObject.SetActive(visible);
    }

    private void Punch()
    {
        if (goldText == null) return;
        if (goldRoutine != null) StopCoroutine(goldRoutine);
        goldRoutine = StartCoroutine(PunchRoutine(goldText, goldPunchScale, 0.25f));
    }

    private static IEnumerator PunchRoutine(RectTransform rt, float peak, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float p = t / duration;
            float s = 1f + (peak - 1f) * Mathf.Sin(p * Mathf.PI) * (1f - p * 0.3f);
            rt.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        rt.localScale = Vector3.one;
    }

    private void Shake()
    {
        if (hpCard == null) return;
        if (shakeRoutine != null) { StopCoroutine(shakeRoutine); hpCard.anchoredPosition = hpCardBasePos; }
        shakeRoutine = StartCoroutine(ShakeRoutine());
    }

    private IEnumerator ShakeRoutine()
    {
        float t = 0f, duration = 0.35f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = 1f - t / duration;
            hpCard.anchoredPosition = hpCardBasePos + new Vector2(Mathf.Sin(t * 70f) * shakeStrength * k, 0f);
            yield return null;
        }
        hpCard.anchoredPosition = hpCardBasePos;
    }

    private void ShowBanner(string text)
    {
        if (waveBanner == null) return;
        if (waveBannerText != null) waveBannerText.text = text;
        if (bannerRoutine != null) StopCoroutine(bannerRoutine);
        bannerRoutine = StartCoroutine(BannerRoutine());
    }

    private IEnumerator BannerRoutine()
    {
        waveBanner.gameObject.SetActive(true);
        var rt = (RectTransform)waveBanner.transform;
        float t = 0f;
        while (t < 0.3f) // 등장: 커졌다가 제자리
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / 0.3f);
            float s = Mathf.LerpUnclamped(1.6f, 1f, EaseOutBack(p));
            rt.localScale = new Vector3(s, s, 1f);
            waveBanner.alpha = p;
            yield return null;
        }
        yield return new WaitForSecondsRealtime(bannerHoldTime);
        t = 0f;
        while (t < 0.35f)
        {
            t += Time.unscaledDeltaTime;
            waveBanner.alpha = 1f - t / 0.35f;
            yield return null;
        }
        waveBanner.alpha = 0f;
        waveBanner.gameObject.SetActive(false);
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }

    /// <summary>다음 웨이브에 나오는 적 종류 아이콘과 총 마릿수 표시</summary>
    public void RefreshNextWave()
    {
        if (waveSystem == null || nextWaveRoot == null) return;
        Wave[] waves = waveSystem.Waves;
        int next = waveSystem.CurrnetWave; // CurrnetWave 는 1부터, 배열은 0부터 → 다음 웨이브 인덱스
        if (waves == null || next >= waves.Length)
        {
            nextWaveRoot.SetActive(false);
            return;
        }
        nextWaveRoot.SetActive(true);
        Wave w = waves[next];

        var sprites = new List<Sprite>();
        if (w.enemyPrefabs != null)
        {
            foreach (var prefab in w.enemyPrefabs)
            {
                if (prefab == null) continue;
                var sr = prefab.GetComponentInChildren<SpriteRenderer>();
                if (sr != null && sr.sprite != null && !sprites.Contains(sr.sprite)) sprites.Add(sr.sprite);
            }
        }
        if (nextWaveIcons == null) nextWaveIcons = new Image[0];
        for (int i = 0; i < nextWaveIcons.Length; ++i)
        {
            if (nextWaveIcons[i] == null) continue;
            var slot = nextWaveIcons[i].transform.parent != null ? nextWaveIcons[i].transform.parent.gameObject : nextWaveIcons[i].gameObject;
            bool on = i < sprites.Count;
            slot.SetActive(on);
            if (on) { nextWaveIcons[i].sprite = sprites[i]; nextWaveIcons[i].preserveAspect = true; }
        }
        if (nextWaveCountText != null) nextWaveCountText.text = $"x{w.maxEnemyCount}";
    }
}
