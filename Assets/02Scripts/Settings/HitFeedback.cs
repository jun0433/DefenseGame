using UnityEngine;

/// <summary>
/// 피격 연출: 플레이어(기지)가 피해를 입으면 카메라를 흔들고 기기를 진동시킵니다.
/// Main Camera 에 붙여서 사용 (Tools > DefenseGame > Add Settings & Hit Feedback 메뉴가 자동으로 붙여줌).
/// 플레이 중에도 Inspector 값을 바꾸면 바로 반영됩니다.
/// 다른 곳에서도 HitFeedback.Play(0.5f) 처럼 호출해서 쓸 수 있습니다.
/// </summary>
public class HitFeedback : Singleton<HitFeedback>
{
    [Header("Camera Shake")]
    [SerializeField, Tooltip("최대 흔들림 거리 (월드 단위)")]
    private float shakeMagnitude = 0.22f;
    [SerializeField, Tooltip("최대 회전 흔들림 (도)")]
    private float shakeRotation = 1.2f;
    [SerializeField, Tooltip("흔들림 속도")]
    private float shakeFrequency = 28f;
    [SerializeField, Tooltip("흔들림이 사라지는 속도 (클수록 빨리 멈춤)")]
    private float shakeDecay = 2.6f;

    [Header("Vibration (모바일 / 게임패드)")]
    [SerializeField, Tooltip("진동 길이 (밀리초)")]
    private int vibrationMs = 70;
    [SerializeField, Range(0f, 1f), Tooltip("기본 진동 세기 (환경설정 세기가 추가로 곱해짐)")]
    private float vibrationStrength = 0.8f;

    [Header("Hit")]
    [SerializeField, Range(0f, 1f), Tooltip("기지가 1번 맞았을 때 연출 세기")]
    private float hitIntensity = 0.6f;
    [SerializeField, Tooltip("체력이 0이 되었을 때 연출 세기")]
    private float deathIntensity = 1f;

    private Vector3 basePosition;
    private Quaternion baseRotation;
    private float trauma;           // 0~1, 흔들림 양 (제곱해서 사용)
    private float noiseSeed;
    private float lastHP = -1f;

    protected override void Awake()
    {
        base.Awake();
        basePosition = transform.localPosition;
        baseRotation = transform.localRotation;
        noiseSeed = Random.value * 100f;
    }

    private void OnEnable()
    {
        if (PlayerHP.Instance != null) PlayerHP.Instance.OnHPChanged += HandleHPChanged;
    }

    private void Start()
    {
        if (PlayerHP.Instance != null) lastHP = PlayerHP.Instance.CurrentHP;
    }

    private void OnDisable()
    {
        if (PlayerHP.HasInstance) PlayerHP.Instance.OnHPChanged -= HandleHPChanged;
        trauma = 0f;
        transform.localPosition = basePosition;
        transform.localRotation = baseRotation;
    }

    private void HandleHPChanged(float current, float max)
    {
        // 체력이 줄었을 때만 (회복 시에는 연출 없음)
        if (lastHP >= 0f && current >= lastHP) { lastHP = current; return; }
        lastHP = current;
        Play(current <= 0f ? deathIntensity : hitIntensity);
    }

    /// <summary>화면 흔들림 + 진동 (intensity 0~1)</summary>
    public static void Play(float intensity)
    {
        var inst = Instance;
        if (inst != null) inst.Trigger(intensity);
    }

    private void Trigger(float intensity)
    {
        intensity = Mathf.Clamp01(intensity);
        if (GameSettings.ScreenShake) trauma = Mathf.Clamp01(trauma + intensity);
        Haptics.Vibrate(Mathf.RoundToInt(vibrationMs * Mathf.Lerp(0.7f, 1.6f, intensity)), vibrationStrength * intensity);
    }

    private void LateUpdate()
    {
        if (trauma <= 0f) return;

        // 게임오버로 timeScale 이 0 이어도 흔들림이 끝나도록 unscaled 시간 사용
        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime * shakeFrequency;
        float amount = trauma * trauma * GameSettings.FeedbackStrength;
        if (!GameSettings.ScreenShake) amount = 0f;

        float x = (Mathf.PerlinNoise(noiseSeed, t) * 2f - 1f) * shakeMagnitude * amount;
        float y = (Mathf.PerlinNoise(noiseSeed + 10f, t) * 2f - 1f) * shakeMagnitude * amount;
        float r = (Mathf.PerlinNoise(noiseSeed + 20f, t) * 2f - 1f) * shakeRotation * amount;
        transform.localPosition = basePosition + new Vector3(x, y, 0f);
        transform.localRotation = baseRotation * Quaternion.Euler(0f, 0f, r);

        trauma = Mathf.Max(0f, trauma - shakeDecay * dt);
        if (trauma <= 0f)
        {
            transform.localPosition = basePosition;
            transform.localRotation = baseRotation;
        }
    }
}
