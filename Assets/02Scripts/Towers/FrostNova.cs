using UnityEngine;

/// <summary>
/// 서리 마녀(감속 타워)가 지팡이를 내려찍을 때 발밑에서 얼음 고리가 감속 범위 끝까지 퍼지며 사라지는 연출.
/// SlowTower.FrostbiteTick(동상 갈래가 피해를 준 순간)을 듣고 재생. 기본 감속 모션에서는 나오지 않음.
/// 메뉴 Tools > DefenseGame > Apply Dark Fantasy Art (또는 Apply Frost Witch) 가 Tower_03 에 붙여줌.
/// </summary>
public class FrostNova : MonoBehaviour
{
    [SerializeField] private Sprite sprite;                     // Assets/Textures/Effect/FrostNova.png
    [SerializeField] private float delay = 0.14f;               // 공격 시작 ~ 내려찍는 프레임까지 (공격 2프레임 / 14fps)
    [SerializeField] private float duration = 0.6f;             // 퍼지는 시간
    [SerializeField, Range(0f, 1f)] private float startSize = 0.15f;   // 시작 크기 (사거리 비율)
    [SerializeField] private Color color = new Color(1f, 1f, 1f, 0.9f);
    [SerializeField] private float spin = 25f;                  // 퍼지며 도는 각도

    private const int PoolSize = 3;
    private HeroAnimator hero;
    private TowerWeapon tower;
    private SpriteRenderer body;
    private SpriteRenderer[] pool;
    private float[] age;
    private float pending = -1f;

    private SlowTower slowTower;

    private void Awake()
    {
        hero = GetComponent<HeroAnimator>();
        tower = GetComponent<TowerWeapon>();
        slowTower = tower as SlowTower;
        body = GetComponentInChildren<SpriteRenderer>();
    }

    // 가시 고리는 동상 갈래로 피해를 줄 때만 (기본 감속 모션에서는 나오지 않음)
    private void OnEnable() { if (slowTower != null) slowTower.FrostbiteTick += OnFrostbite; }
    private void OnDisable() { if (slowTower != null) slowTower.FrostbiteTick -= OnFrostbite; }

    private void OnFrostbite()
    {
        pending = delay;                         // 내려찍는 프레임에 맞춰 퍼짐
        if (hero != null) hero.PlayAttack();   // 피해 순간에 맞춰 지팡이 내려찍기 모션도 같이
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (pending >= 0f)
        {
            pending -= dt;
            if (pending < 0f) Spawn();
        }
        if (pool == null) return;

        float range = tower != null ? tower.Range : 1f;
        float size = sprite != null && sprite.bounds.size.x > 0f ? sprite.bounds.size.x : 1f;
        float parentScale = Mathf.Max(0.0001f, transform.lossyScale.x);
        for (int i = 0; i < pool.Length; i++)
        {
            if (age[i] < 0f) continue;
            age[i] += dt;
            float t = age[i] / duration;
            var sr = pool[i];
            if (t >= 1f) { age[i] = -1f; sr.enabled = false; continue; }

            float grow = 1f - (1f - t) * (1f - t) * (1f - t);           // 빠르게 퍼졌다 느려짐
            float diameter = range * 2f * Mathf.Lerp(startSize, 1f, grow);
            sr.transform.localScale = Vector3.one * (diameter / size / parentScale);
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, spin * grow);
            var c = color;
            c.a *= t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;              // 끝에서 사라짐
            sr.color = c;
        }
    }

    private void Spawn()
    {
        if (sprite == null) return;
        if (pool == null) CreatePool();
        int slot = -1;
        for (int i = 0; i < pool.Length && slot < 0; i++) if (age[i] < 0f) slot = i;      // 빈 칸
        if (slot < 0) { slot = 0; for (int i = 1; i < pool.Length; i++) if (age[i] > age[slot]) slot = i; }   // 없으면 가장 오래된 것
        age[slot] = 0f;
        var sr = pool[slot];
        sr.enabled = true;
        if (body != null)
        {
            sr.sortingLayerID = body.sortingLayerID;
            sr.sortingOrder = body.sortingOrder - 1;     // 캐릭터 발밑
        }
    }

    private void CreatePool()
    {
        pool = new SpriteRenderer[PoolSize];
        age = new float[PoolSize];
        for (int i = 0; i < PoolSize; i++)
        {
            var go = new GameObject("FrostNova");
            go.transform.SetParent(transform, false);
            go.layer = gameObject.layer;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (body != null) sr.sharedMaterial = body.sharedMaterial;
            sr.enabled = false;
            pool[i] = sr;
            age[i] = -1f;
        }
    }
}
