using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 타이틀 화면 연출 (Tools > DefenseGame > Apply Title Screen 이 만들어 연결함).
/// - 배경 레이어 패럴랙스: 천천히 좌우로 흔들리며 깊이마다 다른 속도로 움직임
/// - 아치 속 보라색 소용돌이 회전 + 맥동, 안개 2겹 흐름, 불씨 파티클 상승
/// - 로고: 커졌다가 툭 떨어지며 등장 → 둥실둥실 + 살짝 기울기, 뒤에서 금빛 광선 회전
/// - 메뉴(버튼): 로고 다음에 아래에서 올라오며 나타남. 처음엔 검은 화면에서 밝아짐
/// - 언어 설정(Loc)에 따라 영문/한글 로고 교체
/// 게임은 타이틀에서 timeScale 0 일 수 있으므로 unscaled 시간을 씀.
/// </summary>
public class UITitleAnimator : MonoBehaviour
{
    [Header("Stage (1920x1080 기준, 화면을 꽉 채우도록 확대)")]
    public RectTransform stage;
    public RectTransform[] parallaxLayers;
    public float[] parallaxDepth;            // 0 = 고정, 1 = 가장 많이 움직임
    public float parallaxAmount = 90f;
    public float parallaxSpeed = 0.35f;

    [Header("Portal / Fog / Embers")]
    public RectTransform portal;
    public float portalSpin = -40f;
    public RawImage[] fogs;
    public float[] fogSpeeds;                // uv / 초
    public RectTransform emberRoot;
    public Sprite emberSprite;
    public int emberCount = 26;

    [Header("Logo")]
    public RectTransform logo;
    public Image logoImage;
    public Sprite logoEnglish;
    public Sprite logoKorean;
    public RectTransform rays;
    public Image raysImage;
    public float logoDelay = 0.15f;
    public float logoDuration = 0.7f;

    [Header("Menu / Fade")]
    public CanvasGroup menu;
    public float menuDelay = 0.7f;
    public Image fade;
    public float fadeDuration = 0.5f;

    [Header("Exit (게임 시작을 눌렀을 때)")]
    public float exitZoom = 3.2f;            // 소용돌이 쪽으로 확대되는 배율

    private float t, exit;
    private Vector2 logoBase, menuBase, stageBase;
    private bool basesCached;
    private Vector2[] layerBase;
    private RectTransform[] embers;
    private Image[] emberImages;
    private Vector4[] emberState;            // x, y, speed, phase
    private float raysAlpha;

    private void Awake()
    {
        CacheBases();
        if (raysImage != null) raysAlpha = raysImage.color.a;
        BuildEmbers();
    }

    private void CacheBases()
    {
        if (basesCached) return;
        basesCached = true;
        if (stage != null) stageBase = stage.anchoredPosition;
        if (logo != null) logoBase = logo.anchoredPosition;
        if (menu != null) menuBase = ((RectTransform)menu.transform).anchoredPosition;
        if (parallaxLayers != null)
        {
            layerBase = new Vector2[parallaxLayers.Length];
            for (int i = 0; i < parallaxLayers.Length; i++)
                if (parallaxLayers[i] != null) layerBase[i] = parallaxLayers[i].anchoredPosition;
        }
    }

    private void OnEnable()
    {
        CacheBases();
        t = 0f;
        exit = 0f;
        if (stage != null) stage.anchoredPosition = stageBase;
        Loc.Changed += ApplyLanguage;
        ApplyLanguage();
        Tick(0f);
    }

    private void OnDisable()
    {
        Loc.Changed -= ApplyLanguage;
    }

    /// <summary>퇴장 연출 진행도 (0 = 평소, 1 = 소용돌이 속으로 들어감). GameIntro 가 매 프레임 호출</summary>
    public void SetExit(float progress)
    {
        exit = Mathf.Clamp01(progress);
        Tick(0f);
    }

    private void ApplyLanguage()
    {
        if (logoImage == null) return;
        var s = Loc.IsKorean && logoKorean != null ? logoKorean : logoEnglish;
        if (s != null) logoImage.sprite = s;
    }

    private void BuildEmbers()
    {
        if (emberRoot == null || emberSprite == null || emberCount <= 0) return;
        embers = new RectTransform[emberCount];
        emberImages = new Image[emberCount];
        emberState = new Vector4[emberCount];
        for (int i = 0; i < emberCount; i++)
        {
            var go = new GameObject("Ember", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(emberRoot, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            float size = Random.Range(12f, 26f);
            rt.sizeDelta = new Vector2(size, size);
            var img = go.GetComponent<Image>();
            img.sprite = emberSprite;
            img.raycastTarget = false;
            embers[i] = rt; emberImages[i] = img;
            emberState[i] = new Vector4(Random.Range(0f, 1920f), Random.Range(0f, 1150f), Random.Range(40f, 95f), Random.Range(0f, 6.28f));
        }
    }

    private void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        t += dt;
        Tick(dt);
    }

    private void Tick(float dt)
    {
        // 무대 확대: 어떤 화면비에서도 1920x1080 그림이 화면을 꽉 채우게
        if (stage != null && stage.parent is RectTransform parent)
        {
            var size = parent.rect.size;
            if (size.x > 1f && size.y > 1f)
            {
                float k = Mathf.Max(size.x / 1920f, size.y / 1080f);
                stage.localScale = new Vector3(k, k, 1f);
            }
        }

        // 패럴랙스
        float drift = Mathf.Sin(t * parallaxSpeed);
        float bob = Mathf.Sin(t * parallaxSpeed * 0.7f + 1f);
        if (parallaxLayers != null && layerBase != null)
        {
            for (int i = 0; i < parallaxLayers.Length; i++)
            {
                if (parallaxLayers[i] == null) continue;
                float d = parallaxDepth != null && i < parallaxDepth.Length ? parallaxDepth[i] : 0f;
                parallaxLayers[i].anchoredPosition = layerBase[i] + new Vector2(drift * parallaxAmount * d, bob * 6f * d);
            }
        }

        // 소용돌이
        if (portal != null)
        {
            portal.localEulerAngles = new Vector3(0f, 0f, t * portalSpin);
            float s = 1f + 0.03f * Mathf.Sin(t * 2.2f);
            portal.localScale = new Vector3(s, s, 1f);
        }

        // 안개
        if (fogs != null)
        {
            for (int i = 0; i < fogs.Length; i++)
            {
                if (fogs[i] == null) continue;
                float sp = fogSpeeds != null && i < fogSpeeds.Length ? fogSpeeds[i] : 0.02f;
                var r = fogs[i].uvRect;
                r.x = Mathf.Repeat(t * sp, 1f);
                fogs[i].uvRect = r;
            }
        }

        // 불씨
        if (embers != null)
        {
            for (int i = 0; i < embers.Length; i++)
            {
                var e = emberState[i];
                e.y += e.z * dt;
                if (e.y > 1150f) { e.y = -20f; e.x = Random.Range(0f, 1920f); }
                emberState[i] = e;
                float x = e.x + Mathf.Sin(t * 1.3f + e.w) * 18f;
                embers[i].anchoredPosition = new Vector2(x, e.y);
                embers[i].localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 2f + e.w) * 25f);
                float a = Mathf.Clamp01(e.y / 200f) * Mathf.Clamp01((1080f - e.y) / 300f);
                a *= 0.75f + 0.25f * Mathf.Sin(t * 7f + e.w * 3f);
                var c = emberImages[i].color; c.a = a; emberImages[i].color = c;
            }
        }

        // 로고: 커진 상태에서 튕기듯 내려앉음 → 둥실
        float k01 = logoDuration > 0f ? (t - logoDelay) / logoDuration : 1f;
        float appear = Mathf.Clamp01(k01);
        if (logo != null)
        {
            float scale = Mathf.LerpUnclamped(1.5f, 1f, EaseOutBack(appear));
            // 몇 초마다 주사위를 탁 내려놓듯 살짝 커졌다 돌아옴
            float beat = Mathf.Repeat(t - logoDelay - logoDuration, 4f);
            if (t > logoDelay + logoDuration && beat < 0.25f) scale *= 1f + 0.035f * Mathf.Sin(beat / 0.25f * Mathf.PI);
            logo.localScale = new Vector3(scale, scale, 1f);
            logo.anchoredPosition = logoBase + new Vector2(0f, Mathf.Sin(t * 1.9f) * 8f);
            logo.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 1.1f) * 0.8f);
            if (logoImage != null) { var c = logoImage.color; c.a = appear; logoImage.color = c; }
        }
        if (rays != null)
        {
            rays.localEulerAngles = new Vector3(0f, 0f, -t * 8f);
            rays.anchoredPosition = logoBase + new Vector2(0f, Mathf.Sin(t * 1.9f) * 8f);
            if (raysImage != null)
            {
                var c = raysImage.color;
                c.a = appear * raysAlpha * (1f + 0.3f * Mathf.Sin(t * 1.5f));
                raysImage.color = c;
            }
        }

        // 메뉴
        if (menu != null)
        {
            float m = Mathf.Clamp01((t - menuDelay) / 0.5f);
            float e = 1f - (1f - m) * (1f - m);
            menu.alpha = e;
            menu.interactable = menu.blocksRaycasts = m > 0.5f;
            ((RectTransform)menu.transform).anchoredPosition = menuBase + new Vector2(0f, (1f - e) * -60f);
        }

        // 검은 화면에서 밝아짐
        if (fade != null)
        {
            float f = fadeDuration > 0f ? 1f - Mathf.Clamp01(t / fadeDuration) : 0f;
            var c = fade.color; c.a = f; fade.color = c;
            if (fade.gameObject.activeSelf != f > 0f) fade.gameObject.SetActive(f > 0f);
        }

        if (exit > 0f) ApplyExit();
    }

    // 퇴장: 무대는 소용돌이를 중심으로 빨려 들어가듯 확대, 로고는 위로, 메뉴는 아래로 사라짐
    private void ApplyExit()
    {
        float e = exit * exit;
        if (stage != null)
        {
            Vector2 focus = portal != null ? (Vector2)stage.InverseTransformPoint(portal.position) : Vector2.zero;
            float k = stage.localScale.x;
            float zoom = Mathf.Lerp(1f, exitZoom, e * exit);
            stage.localScale = new Vector3(k * zoom, k * zoom, 1f);
            stage.anchoredPosition = stageBase - focus * (k * (zoom - 1f));
        }

        float visible = 1f - Mathf.Clamp01(exit * 1.6f);
        Vector2 up = new Vector2(0f, 520f * e);
        if (logo != null) logo.anchoredPosition += up;
        if (rays != null) rays.anchoredPosition += up;
        if (logoImage != null) { var c = logoImage.color; c.a *= visible; logoImage.color = c; }
        if (raysImage != null) { var c = raysImage.color; c.a *= visible; raysImage.color = c; }
        if (menu != null)
        {
            menu.alpha *= visible;
            menu.interactable = false;
            ((RectTransform)menu.transform).anchoredPosition += new Vector2(0f, -260f * e);
        }
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        x = Mathf.Clamp01(x) - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }
}
