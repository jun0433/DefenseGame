using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 화면 HUD 연출: HP/웨이브/적 진행 바, 골드 숫자 튀기, 피격 시 HP 카드 흔들기,
/// 웨이브 시작 배너, 다음 웨이브 미리보기, START 버튼 맥박 효과.
/// 진행 바는 매 프레임 부드럽게 보간하고, 골드/피격/웨이브 연출은 이벤트로 실행합니다.
/// </summary>
public class UIHUDController : MonoBehaviour
{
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
    private Coroutine goldRoutine, shakeRoutine, bannerRoutine;
    private Vector2 hpCardBasePos;

    private void OnEnable()
    {
        PlayerHP.Instance.OnHPChanged += HandleHPChanged;
        PlayerGold.Instance.OnGoldChanged += HandleGoldChanged;
        WaveSystem.Instance.OnWaveStarted += HandleWaveStarted;
        Loc.Changed += RefreshNextWave;
    }

    private void OnDisable()
    {
        Loc.Changed -= RefreshNextWave;
        if (PlayerHP.HasInstance) PlayerHP.Instance.OnHPChanged -= HandleHPChanged;
        if (PlayerGold.HasInstance) PlayerGold.Instance.OnGoldChanged -= HandleGoldChanged;
        if (WaveSystem.HasInstance)
        {
            WaveSystem.Instance.OnWaveStarted -= HandleWaveStarted;
        }
    }

    private void Start()
    {
        if (hpCard != null) hpCardBasePos = hpCard.anchoredPosition;
        if (waveBanner != null) { waveBanner.alpha = 0f; waveBanner.gameObject.SetActive(false); }
        FitBannerText();
        RefreshNextWave();
    }

    /// <summary>긴 문구(영어 "BOSS WAVE 10" 등)가 배너 밖으로 나가지 않게, 넘칠 때만 글자를 줄임</summary>
    private void FitBannerText()
    {
        if (waveBannerText == null) return;
        waveBannerText.fontSizeMax = waveBannerText.fontSize; // 짧은 문구는 원래 크기 그대로
        waveBannerText.fontSizeMin = 24f;
        waveBannerText.margin = new Vector4(36f, 0f, 36f, 0f); // 배너 테두리와의 좌우 여백
        waveBannerText.enableAutoSizing = true;
    }

    private void HandleHPChanged(float current, float max) => Shake();
    private void HandleGoldChanged(int gold) => Punch();

    private void HandleWaveStarted(int wave)
    {
        Wave[] waves = WaveSystem.Instance.Waves;
        bool boss = waves != null && wave - 1 < waves.Length && waves[wave - 1].isBoss;
        ShowBanner(boss ? Loc.F("<color=#FF6060>BOSS</color> WAVE {0}", wave) : Loc.F("WAVE {0}", wave));
        RefreshNextWave();
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float k = 1f - Mathf.Exp(-barLerpSpeed * dt);

        var playerHP = PlayerHP.Instance;
        var waveSystem = WaveSystem.Instance;
        var enemySpawner = EnemySpawner.Instance;

        // ---- HP
        float hpFrac = playerHP.MaxHP > 0 ? Mathf.Clamp01(playerHP.CurrentHP / playerHP.MaxHP) : 0f;
        shownHP = Mathf.Lerp(shownHP, hpFrac, k);
        SetFill(hpFill, shownHP);

        // ---- Wave
        float waveFrac = waveSystem.MaxWave > 0 ? (float)waveSystem.CurrentWave / waveSystem.MaxWave : 0f;
        shownWave = Mathf.Lerp(shownWave, waveFrac, k);
        SetFill(waveFill, shownWave);

        // ---- Enemy (남은 적 / 웨이브 전체)
        if (waveSystem.CurrentWave > 0)
        {
            int max = enemySpawner.MaxEnemyCount;
            float frac = max > 0 ? Mathf.Clamp01((float)enemySpawner.CurrentEnemyCount / max) : 0f;
            shownEnemy = Mathf.Lerp(shownEnemy, frac, k);
        }
        else shownEnemy = 0f;
        SetFill(enemyFill, shownEnemy);

        // ---- Start button glow: 웨이브를 시작할 수 있을 때만
        if (startGlow != null)
        {
            float a = waveSystem.CanStartWave ? 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed)) : 0f;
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
        if (nextWaveRoot == null) return;
        Wave[] waves = WaveSystem.Instance.Waves;
        int next = WaveSystem.Instance.CurrentWave; // CurrentWave 는 1부터, 배열은 0부터 → 다음 웨이브 인덱스
        if (waves == null || next >= waves.Length)
        {
            nextWaveRoot.SetActive(false);
            return;
        }
        nextWaveRoot.SetActive(true);
        Wave w = waves[next];

        // (이미지, 색) 목록: 같은 이미지라도 색이 다르면 다른 적 (변종)
        var icons = new List<KeyValuePair<Sprite, Color>>();
        void AddIcon(GameObject prefab)
        {
            if (prefab == null) return;
            var sr = prefab.GetComponentInChildren<SpriteRenderer>();
            if (sr == null || sr.sprite == null) return;
            var pair = new KeyValuePair<Sprite, Color>(sr.sprite, sr.color);
            if (!icons.Contains(pair)) icons.Add(pair);
        }
        AddIcon(w.bossPrefab);
        if (w.enemyPrefabs != null && w.maxEnemyCount > 0) foreach (var prefab in w.enemyPrefabs) AddIcon(prefab);

        if (nextWaveIcons == null) nextWaveIcons = new Image[0];
        for (int i = 0; i < nextWaveIcons.Length; ++i)
        {
            if (nextWaveIcons[i] == null) continue;
            var slot = nextWaveIcons[i].transform.parent != null ? nextWaveIcons[i].transform.parent.gameObject : nextWaveIcons[i].gameObject;
            bool on = i < icons.Count;
            slot.SetActive(on);
            if (on)
            {
                nextWaveIcons[i].sprite = icons[i].Key;
                nextWaveIcons[i].color = icons[i].Value;
                nextWaveIcons[i].preserveAspect = true;
            }
        }
        if (nextWaveCountText != null) nextWaveCountText.text = w.bossPrefab == null ? $"x{w.maxEnemyCount}" : w.maxEnemyCount > 0 ? Loc.F("BOSS + x{0}", w.maxEnemyCount) : Loc.T("BOSS");
    }
}
