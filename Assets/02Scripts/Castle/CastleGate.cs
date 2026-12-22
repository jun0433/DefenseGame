using System;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

/// <summary>
/// 도착 지점의 성문. 플레이어 체력(PlayerHP)이 줄어들수록 점점 부서진 그림으로 바뀌고, 0이 되면 무너져 폐허가 됩니다.
/// - 맞을 때마다: 덜컹 흔들리고 붉게 번쩍이며 돌 조각과 먼지가 튐
/// - 체력을 일정량 잃을 때마다: 다음 손상 그림으로 교체 (stages 개수로 똑같이 나눔. 5장이고 체력 20이면 4 잃을 때마다)
/// - 많이 부서지면: 연기가 나고, 마지막 단계에서는 불이 붙음
/// - 체력 0: 크게 흔들리다가 조각조각 무너지고 먼지가 걷히면 폐허만 남음 (결과 화면은 그 뒤에 나옴, UIGameFlow 참고)
/// 메뉴 Tools > DefenseGame > Apply Breakable Castle Gate 가 만들고 연결합니다.
/// 최상위 Transform 은 건드리지 않고 자식(Body 등)만 움직입니다.
/// </summary>
public class CastleGate : MonoBehaviour
{
    [Serializable]
    public class Piece
    {
        public Sprite sprite;
        public Vector2 offset;      // Body 중심에서 조각 중심까지 (유닛)
    }

    [Header("Parts")]
    public SpriteRenderer body;
    public SortingGroup sortingGroup;

    [Header("Sprites")]
    [Tooltip("멀쩡한 성문부터 무너지기 직전까지 순서대로")]
    public Sprite[] stages;
    public Sprite ruin;
    [Tooltip("무너질 때 흩어지는 조각 (마지막 단계 그림을 쪼갠 것)")]
    public Piece[] pieces;
    public Sprite[] chips;
    public Sprite dust;
    public Sprite[] flames;

    [Header("Hit (맞을 때마다)")]
    public float hitShake = 0.045f;
    public float hitShakeTime = 0.28f;
    public Color hitColor = new Color(1f, 0.55f, 0.5f, 1f);
    public int hitChips = 3;
    [Tooltip("손상 단계가 바뀔 때 튀는 돌 조각 수")]
    public int stageChips = 9;

    [Header("Smoke / Fire")]
    [Tooltip("이 단계부터 연기 (0 = 멀쩡)")]
    public int smokeFromStage = 3;
    public int fireFromStage = 4;
    public float smokeInterval = 0.45f;
    public Color smokeColor = new Color(0.32f, 0.3f, 0.34f, 0.75f);
    public Vector2[] firePoints = { new Vector2(-0.36f, -0.06f), new Vector2(0.4f, -0.2f) };
    public float fireScale = 0.8f;

    [Header("Collapse (체력 0)")]
    public float rumbleTime = 0.6f;             // 무너지기 전에 흔들리는 시간
    public float fallTime = 1.3f;               // 조각이 떨어지고 먼지가 걷히는 시간
    public float gravity = 5f;
    [Tooltip("무너지는 동안 적보다 앞에 그려지도록")]
    public int collapseSortingOrder = 3;

    /// <summary>체력이 0이 된 뒤 무너지는 연출이 끝날 때까지의 시간(초, timeScale 과 무관)</summary>
    public float CollapseDuration => rumbleTime + fallTime;

    /// <summary>현재 손상 단계 (0 = 멀쩡, stages.Length = 폐허)</summary>
    public int Stage { get; private set; }

    // 돌 조각, 먼지, 무너지는 조각을 모두 같은 방식으로 움직임
    private class Particle
    {
        public Transform transform;
        public SpriteRenderer renderer;
        public bool active;
        public Vector2 velocity;
        public float delay, age, life, startScale, endScale, spin, gravity, groundY;
        public Color color;
    }

    private const int ParticleCount = 72;
    private const float GroundY = -0.5f;        // 성문 아래쪽 바닥 (칸 중심 기준)

    private Particle[] particles;
    private int nextParticle;
    private SpriteRenderer[] fires;
    private Vector3 bodyPosition;
    private float lastHP = -1f;
    private float shakeLeft, smokeTimer, collapseTimer;
    private bool collapsing, fallen;

    private void Awake()
    {
        bodyPosition = body.transform.localPosition;
        body.sprite = stages[0];

        particles = new Particle[ParticleCount];
        for (int i = 0; i < particles.Length; i++)
        {
            var sr = CreateRenderer("FX" + i, 10);
            particles[i] = new Particle { transform = sr.transform, renderer = sr };
        }

        fires = new SpriteRenderer[flames != null && flames.Length > 0 ? firePoints.Length : 0];
        for (int i = 0; i < fires.Length; i++)
        {
            fires[i] = CreateRenderer("Fire" + i, 5);
            fires[i].transform.localPosition = bodyPosition + (Vector3)firePoints[i];
            fires[i].transform.localScale = Vector3.one * fireScale;
        }
    }

    private SpriteRenderer CreateRenderer(string objectName, int order)
    {
        var go = new GameObject(objectName);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = order;
        sr.enabled = false;
        return sr;
    }

    private void OnEnable()
    {
        if (PlayerHP.Instance != null) PlayerHP.Instance.OnHPChanged += HandleHPChanged;
    }

    private void Start()
    {
        var hp = PlayerHP.Instance;
        if (hp == null) return;
        lastHP = hp.CurrentHP;
        SetStage(StageFor(hp.CurrentHP, hp.MaxHP));
    }

    private void OnDisable()
    {
        if (PlayerHP.HasInstance) PlayerHP.Instance.OnHPChanged -= HandleHPChanged;
    }

    // ---------------------------------------------------------------- 체력 → 손상 단계

    /// <summary>잃은 체력 비율을 단계 수로 똑같이 나눔. 살아 있는 동안에는 마지막 단계까지만.</summary>
    private int StageFor(float current, float max)
    {
        if (max <= 0f) return 0;
        float lost = 1f - current / max;
        return Mathf.Clamp(Mathf.FloorToInt(lost * stages.Length + 0.0001f), 0, stages.Length - 1);
    }

    private void HandleHPChanged(float current, float max)
    {
        if (collapsing) return;

        bool damaged = lastHP < 0f || current < lastHP;
        lastHP = current;

        if (current <= 0f)
        {
            StartCollapse();
            return;
        }

        int previous = Stage;
        SetStage(StageFor(current, max));
        if (!damaged) return;

        shakeLeft = hitShakeTime;
        bool broke = Stage > previous;
        ThrowChips(broke ? stageChips : hitChips);
        Puff(broke ? 7 : 2, broke ? 0.45f : 0.3f, 0.35f);
    }

    private void SetStage(int stage)
    {
        Stage = stage;
        body.sprite = stage < stages.Length ? stages[stage] : ruin;
        bool burning = stage >= fireFromStage && stage < stages.Length;
        foreach (var fire in fires) fire.enabled = burning;
    }

    // ---------------------------------------------------------------- 매 프레임

    private void Update()
    {
        // 게임 오버가 되면 timeScale 이 0 이므로 무너지는 연출은 실제 시간으로 진행
        float dt = collapsing ? Mathf.Min(Time.unscaledDeltaTime, 0.05f) : Time.deltaTime;
        if (dt <= 0f) return;

        if (collapsing && !fallen) UpdateRumble(dt);
        else UpdateHit(dt);

        UpdateSmokeAndFire(dt);
        UpdateParticles(dt);
    }

    private void UpdateHit(float dt)
    {
        if (shakeLeft <= 0f) return;
        shakeLeft = Mathf.Max(0f, shakeLeft - dt);
        float k = shakeLeft / hitShakeTime;
        body.transform.localPosition = bodyPosition + new Vector3(Mathf.Sin(shakeLeft * 70f) * hitShake * k, 0f, 0f);
        body.color = Color.Lerp(Color.white, hitColor, k);
    }

    private void UpdateSmokeAndFire(float dt)
    {
        if (Stage < smokeFromStage) return;

        smokeTimer -= dt;
        if (smokeTimer <= 0f)
        {
            smokeTimer = smokeInterval * Random.Range(0.7f, 1.3f);
            var from = new Vector2(Random.Range(-0.35f, 0.35f), fallen ? -0.25f : 0.1f);
            Emit(dust, from, new Vector2(Random.Range(0.02f, 0.14f), Random.Range(0.25f, 0.4f)), 1.5f, 0.25f, 0.8f, smokeColor, 20f);
        }

        for (int i = 0; i < fires.Length; i++)
        {
            if (!fires[i].enabled) continue;
            int frame = (int)(Time.unscaledTime * 9f + i * 1.7f) % flames.Length;
            fires[i].sprite = flames[frame];
        }
    }

    // ---------------------------------------------------------------- 붕괴

    private void StartCollapse()
    {
        collapsing = true;
        collapseTimer = 0f;
        smokeTimer = 0f;
        if (sortingGroup != null) sortingGroup.sortingOrder = collapseSortingOrder;
        ThrowChips(stageChips);
    }

    private void UpdateRumble(float dt)
    {
        float before = collapseTimer;
        collapseTimer += dt;
        float k = Mathf.Clamp01(collapseTimer / Mathf.Max(0.01f, rumbleTime));

        // 보스가 도착해 한 번에 죽은 경우에도 남은 손상 단계를 빠르게 거쳐서 무너짐
        int stage = Mathf.Min(stages.Length - 1, Mathf.FloorToInt(k * stages.Length));
        if (stage > Stage)
        {
            SetStage(stage);
            ThrowChips(hitChips);
        }

        float shake = hitShake * (0.5f + k);
        body.transform.localPosition = bodyPosition + new Vector3(Random.Range(-shake, shake), Random.Range(-shake, shake) * 0.4f, 0f);
        body.color = Color.white;

        // 0.12초마다 바닥에서 먼지
        if ((int)(before / 0.12f) != (int)(collapseTimer / 0.12f)) Puff(2, 0.5f, 0.35f);

        if (collapseTimer >= rumbleTime) Fall();
    }

    private void Fall()
    {
        fallen = true;
        shakeLeft = 0f;
        body.transform.localPosition = bodyPosition;
        SetStage(stages.Length);        // 폐허. 떨어지는 조각과 먼지가 앞을 가림

        foreach (var piece in pieces)
        {
            Vector2 start = (Vector2)bodyPosition + piece.offset;
            var p = Emit(piece.sprite, start, new Vector2(piece.offset.x * Random.Range(0.6f, 1.5f), Random.Range(0.3f, 1.1f)),
                Random.Range(0.75f, 1.05f), 1f, 0.85f, Color.white, Random.Range(-220f, 220f));
            if (p == null) continue;
            p.gravity = gravity;
            p.groundY = GroundY + Random.Range(0f, 0.12f);
            p.transform.localEulerAngles = Vector3.zero;      // 붙어 있던 모습 그대로 시작
        }
        ThrowChips(stageChips);
        Puff(10, 0.6f, 0.65f);

        HitFeedback.Play(0.9f);
        AudioManager.Play(SFX.CannonShoot);
    }

    // ---------------------------------------------------------------- 조각 / 먼지

    private void ThrowChips(int count)
    {
        if (chips == null || chips.Length == 0) return;
        for (int i = 0; i < count; i++)
        {
            var from = new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(-0.2f, 0.4f));
            var p = Emit(chips[Random.Range(0, chips.Length)], from, new Vector2(Random.Range(-0.9f, 0.9f), Random.Range(0.6f, 1.8f)),
                Random.Range(0.6f, 0.9f), Random.Range(0.6f, 1.1f), 0.5f, Color.white, Random.Range(-500f, 500f));
            if (p == null) continue;
            p.gravity = gravity;
            p.groundY = GroundY + Random.Range(-0.05f, 0.1f);
        }
    }

    /// <summary>성문 발치에서 먼지가 피어오름</summary>
    private void Puff(int count, float halfWidth, float size)
    {
        for (int i = 0; i < count; i++)
        {
            float x = Random.Range(-halfWidth, halfWidth);
            var p = Emit(dust, new Vector2(x, GroundY + Random.Range(0f, 0.25f)), new Vector2(x * 0.7f, Random.Range(0.1f, 0.45f)),
                Random.Range(0.6f, 1.1f), size, size * 2.4f, new Color(1f, 1f, 1f, 0.9f), Random.Range(-40f, 40f));
            if (p != null) p.delay = Random.Range(0f, 0.12f);
        }
    }

    private Particle Emit(Sprite sprite, Vector2 position, Vector2 velocity, float life, float startScale, float endScale, Color color, float spin)
    {
        if (sprite == null) return null;
        var p = particles[nextParticle];
        nextParticle = (nextParticle + 1) % particles.Length;

        p.active = true;
        p.velocity = velocity;
        p.delay = 0f;
        p.age = 0f;
        p.life = life;
        p.startScale = startScale;
        p.endScale = endScale;
        p.spin = spin;
        p.gravity = 0f;
        p.groundY = float.NegativeInfinity;
        p.color = color;
        p.renderer.sprite = sprite;
        p.renderer.sortingOrder = sprite == dust ? 11 : 10;    // 먼지가 조각을 가림
        p.renderer.enabled = false;                            // 다음 UpdateParticles 에서 켜짐
        p.transform.localPosition = position;
        p.transform.localEulerAngles = new Vector3(0f, 0f, Random.Range(0f, 360f));
        return p;
    }

    private void UpdateParticles(float dt)
    {
        foreach (var p in particles)
        {
            if (!p.active) continue;
            if (p.delay > 0f) { p.delay -= dt; continue; }

            p.age += dt;
            float k = p.age / p.life;
            if (k >= 1f)
            {
                p.active = false;
                p.renderer.enabled = false;
                continue;
            }

            p.velocity.y -= p.gravity * dt;
            Vector2 position = p.transform.localPosition;
            position += p.velocity * dt;
            if (position.y < p.groundY)
            {
                // 바닥에 닿으면 한 번 낮게 튀고 멈춤
                position.y = p.groundY;
                p.velocity = p.velocity.y < -1f ? new Vector2(p.velocity.x * 0.5f, -p.velocity.y * 0.25f) : Vector2.zero;
                p.spin *= 0.3f;
            }
            p.transform.localPosition = position;
            p.transform.Rotate(0f, 0f, p.spin * dt);

            // 처음에 빨리 커지고 끝에서 사라짐
            float scale = Mathf.Lerp(p.startScale, p.endScale, 1f - (1f - k) * (1f - k));
            p.transform.localScale = new Vector3(scale, scale, 1f);
            var color = p.color;
            color.a *= Mathf.Clamp01((1f - k) * 2.5f);
            p.renderer.color = color;
            p.renderer.enabled = true;
        }
    }
}
