using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 번개 폭풍 (비전 마법사의 Thunderstorm 갈래).
/// Cast() 한 번에 번개 여러 줄기가 시간차로 떨어지고, 땅에 닿는 순간 반경 안의 모든 적에게 피해를 줌.
/// - 첫 줄기는 현재 목표, 나머지는 아직 폭발에 덮이지 않은 다른 적 (없으면 목표 주변 빈 땅)
/// - 떨어지기 전 예고 표시가 적을 따라가므로 움직이는 적도 빗나가지 않음
/// - 폭발이 겹쳐도 같은 적은 한 번의 Cast 에서 한 번만 피해를 받음
/// LaserTower 가 필요할 때 자동으로 붙임. 그림은 코드로 만들어서 별도 이미지 파일이 필요 없음.
/// </summary>
public class LightningStorm : MonoBehaviour
{
    public const float WarnTime = 0.42f;        // 예고 표시 ~ 낙뢰 (지팡이를 들었다 내려찍는 시간)
    private const float BeamLead = 0.19f;       // 낙뢰 몇 초 전에 지팡이에서 하늘로 번개를 쏘는지
    private const float BeamTime = 0.12f;
    private const float Stagger = 0.08f;        // 줄기 사이 시간차
    private const float BoltTime = 0.26f;       // 번개 줄기가 보이는 시간
    private const float AfterTime = 0.5f;       // 충격파와 잔광이 사라지는 시간
    private const float JitterInterval = 0.045f;// 번개 모양이 바뀌는 간격
    private const float BoltHeight = 5f;
    private const int MainPoints = 14;
    private const int ForkPoints = 6;
    private const int ForkCount = 2;
    private const int SortingOrder = 12;        // 적(1), 성문 파편(10~11)보다 위

    private static readonly Color GlowColor = new Color(0.52f, 0.42f, 1f);
    private static readonly Color CoreColor = new Color(0.93f, 0.95f, 1f);

    /// <summary>한 번의 Cast. 같은 적이 겹친 폭발에 여러 번 맞지 않도록 맞은 적을 기억</summary>
    private class Volley
    {
        public float damage;
        public float radius;
        public readonly HashSet<(Enemy, int)> hit = new HashSet<(Enemy, int)>();
    }

    private class Strike
    {
        public GameObject root;
        public LineRenderer glow, core;
        public LineRenderer[] forks;
        public SpriteRenderer mark, flash, ring;

        public bool active, landed;
        public float time;          // 0 에서 낙뢰. 그 전은 음수
        public float jitterTimer;
        public Vector3 position;
        public Enemy target;        // 예고 중 따라갈 적 (없으면 고정 위치)
        public int targetVersion;
        public Volley volley;
    }

    private readonly List<Strike> strikes = new List<Strike>();
    private readonly List<Enemy> candidates = new List<Enemy>();
    private readonly List<Vector3> aimed = new List<Vector3>();
    private readonly Vector3[] mainPath = new Vector3[MainPoints];
    private readonly Vector3[] forkPath = new Vector3[ForkPoints];

    // 지팡이 끝에 모이는 힘
    private Transform staffTip;
    private SpriteRenderer charge;
    private LineRenderer beam;
    private float castTime = -1f;

    private Material boltMaterial;
    private Material spriteMaterial;

    /// <param name="beamMaterial">레이저 선 머티리얼 (번개 줄기용으로 복사해서 사용)</param>
    /// <param name="staffTip">지팡이 끝 (HeroAnimator 가 매 프레임 옮김)</param>
    public void Init(Material beamMaterial, Material spriteMaterial, Transform staffTip)
    {
        this.staffTip = staffTip;
        this.spriteMaterial = spriteMaterial;
        boltMaterial = new Material(beamMaterial) { mainTexture = StormArt.Bolt };
        // 어두운 배경에서 빛나 보이도록 더하기 혼합
        if (boltMaterial.HasProperty("_DstBlend")) boltMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);

        charge = CreateSprite(transform, StormArt.Glow, 1);
        beam = CreateLine(transform, ForkPoints, 3);
        charge.enabled = beam.enabled = false;
    }

    private void OnDestroy()
    {
        if (boltMaterial != null) Destroy(boltMaterial);
    }

    public void Cast(Enemy mainTarget, float range, float damage, float radius, int boltCount)
    {
        var volley = new Volley { damage = damage, radius = radius };
        castTime = 0f;
        aimed.Clear();
        CollectCandidates(mainTarget, range);

        Vector3 center = mainTarget.transform.position;
        Launch(volley, mainTarget, center, 0);

        for (int i = 1; i < boltCount; ++i)
        {
            var enemy = TakeUncovered(radius);
            if (enemy != null)
            {
                Launch(volley, enemy, enemy.transform.position, i);
            }
            else
            {
                // 남은 적이 없으면 목표 주변 땅에 떨어짐
                Vector2 dir = Random.insideUnitCircle.normalized * (radius * Random.Range(0.6f, 1.1f));
                Launch(volley, null, center + (Vector3)dir, i);
            }
        }
    }

    // 사거리 안의 목표가 아닌 적
    private void CollectCandidates(Enemy mainTarget, float range)
    {
        candidates.Clear();
        float rangeSqr = range * range;
        var enemies = EnemySpawner.Instance.EnemyList;
        for (int i = 0; i < enemies.Count; ++i)
        {
            var e = enemies[i];
            if (e == mainTarget || !e.IsAlive) continue;
            if ((e.transform.position - transform.position).sqrMagnitude <= rangeSqr) candidates.Add(e);
        }
    }

    // 이미 노린 자리의 폭발에 덮이지 않는 적을 무작위로 하나 꺼냄
    private Enemy TakeUncovered(float radius)
    {
        while (candidates.Count > 0)
        {
            int index = Random.Range(0, candidates.Count);
            var e = candidates[index];
            candidates.RemoveAt(index);

            bool covered = false;
            for (int i = 0; i < aimed.Count && !covered; ++i)
                covered = InRadius(e.transform.position, aimed[i], radius);
            if (!covered) return e;
        }
        return null;
    }

    private void Launch(Volley volley, Enemy target, Vector3 position, int order)
    {
        aimed.Add(position);

        var s = GetStrike();
        s.active = true;
        s.landed = false;
        s.time = -(WarnTime + order * Stagger);
        s.volley = volley;
        s.target = target;
        s.targetVersion = target != null ? target.SpawnVersion : 0;
        s.position = position;
        s.root.SetActive(true);
        SetBoltVisible(s, false);
        s.flash.enabled = s.ring.enabled = s.mark.enabled = false;
    }

    // HeroAnimator 가 LateUpdate 에서 지팡이 끝을 옮기므로 한 프레임 전 위치를 따라감 (눈에 띄지 않음)
    private void DrawCharge(float dt)
    {
        if (castTime < 0f) return;
        castTime += dt;
        if (castTime >= WarnTime)
        {
            castTime = -1f;
            charge.enabled = beam.enabled = false;
            return;
        }

        float t = castTime / WarnTime;
        float flicker = Random.Range(0.85f, 1.15f);
        charge.enabled = true;
        Place(charge, staffTip.position, Mathf.Lerp(0.3f, 1.4f, t) * flicker);
        charge.color = WithAlpha(Color.Lerp(GlowColor, CoreColor, t), 0.4f + 0.6f * t);

        // 내려찍기 직전 하늘로 쏘아 올림
        float beamAge = castTime - (WarnTime - BeamLead);
        beam.enabled = beamAge >= 0f && beamAge < BeamTime;
        if (!beam.enabled) return;
        Vector3 from = staffTip.position;
        Jagged(forkPath, from, from + new Vector3(0f, BoltHeight * 0.7f, 0f), 0.14f);
        beam.SetPositions(forkPath);
        SetLine(beam, 0.34f, CoreColor, 0f, 1f - beamAge / BeamTime);
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        DrawCharge(dt);
        for (int i = 0; i < strikes.Count; ++i)
        {
            var s = strikes[i];
            if (!s.active) continue;

            s.time += dt;
            if (s.time < 0f)
            {
                FollowTarget(s);
                DrawWarning(s);
                continue;
            }
            if (!s.landed) Land(s);
            DrawImpact(s, dt);

            if (s.time >= AfterTime)
            {
                s.active = false;
                s.target = null;
                s.volley = null;
                s.root.SetActive(false);
            }
        }
    }

    private static void FollowTarget(Strike s)
    {
        if (s.target == null) return;
        // 떨어지기 전에 죽었으면 마지막 위치에 그대로 떨어짐
        if (!s.target.IsAlive || s.target.SpawnVersion != s.targetVersion) { s.target = null; return; }
        s.position = s.target.transform.position;
    }

    // 번개가 땅에 닿는 순간: 반경 안의 모든 적에게 피해
    private void Land(Strike s)
    {
        s.landed = true;
        s.jitterTimer = 0f;
        s.mark.enabled = false;
        SetBoltVisible(s, true);
        AudioManager.Play(SFX.Lightning);

        // 피해로 적이 죽으면 목록에서 빠지므로 뒤에서부터 순회
        var enemies = EnemySpawner.Instance.EnemyList;
        for (int i = enemies.Count - 1; i >= 0; --i)
        {
            if (i >= enemies.Count) continue;
            var e = enemies[i];
            if (!e.IsAlive || !InRadius(e.transform.position, s.position, s.volley.radius)) continue;
            if (s.volley.hit.Add((e, e.SpawnVersion))) e.HP.TakeDamage(s.volley.damage);
        }
    }

    private static bool InRadius(Vector3 a, Vector3 b, float radius)
    {
        return ((Vector2)(a - b)).sqrMagnitude <= radius * radius;
    }

    // ---- 그리기

    private void DrawWarning(Strike s)
    {
        if (s.time < -WarnTime) return;     // 아직 차례가 아닌 줄기
        float t = 1f + s.time / WarnTime;   // 0 → 1
        s.mark.enabled = true;
        // 큰 고리가 떨어질 자리로 오므라듦
        Place(s.mark, s.position, s.volley.radius * 2f * Mathf.Lerp(1f, 0.3f, t * t));
        s.mark.color = WithAlpha(GlowColor, 0.75f * t);
    }

    private void DrawImpact(Strike s, float dt)
    {
        // 번개 줄기: 짧은 간격으로 모양이 바뀌며 깜빡이다 사라짐
        if (s.time < BoltTime)
        {
            s.jitterTimer -= dt;
            if (s.jitterTimer <= 0f)
            {
                s.jitterTimer = JitterInterval;
                ShapeBolt(s);
            }
            float fade = 1f - s.time / BoltTime;
            SetLine(s.glow, 0.6f * fade + 0.12f, GlowColor, fade * 0.8f, 0f);
            SetLine(s.core, 0.2f * fade + 0.05f, CoreColor, Mathf.Min(1f, fade * 1.6f), 0f);
            for (int i = 0; i < s.forks.Length; ++i) SetLine(s.forks[i], 0.13f * fade + 0.03f, CoreColor, 0f, fade * 0.85f);
        }
        else
        {
            SetBoltVisible(s, false);
        }

        // 섬광
        float after = Mathf.Clamp01(s.time / AfterTime);
        float dim = (1f - after) * (1f - after);
        s.flash.enabled = true;
        Place(s.flash, s.position, s.volley.radius * Mathf.Lerp(2.2f, 1.4f, after));
        s.flash.color = WithAlpha(Color.Lerp(CoreColor, GlowColor, after * 3f), dim * 0.9f);

        // 충격파: 실제 피해 반경까지 퍼짐
        float grow = 1f - Mathf.Pow(1f - Mathf.Clamp01(after * 1.5f), 3f);
        s.ring.enabled = true;
        Place(s.ring, s.position, s.volley.radius * 2f * Mathf.Lerp(0.2f, 1f, grow));
        s.ring.color = WithAlpha(Color.Lerp(CoreColor, GlowColor, grow), 1f - after);
    }

    private void ShapeBolt(Strike s)
    {
        Vector3 ground = s.position;
        Vector3 sky = ground + new Vector3(Random.Range(-1.6f, 1.6f), BoltHeight, 0f);
        Jagged(mainPath, sky, ground, 0.24f);
        s.glow.SetPositions(mainPath);
        s.core.SetPositions(mainPath);

        for (int i = 0; i < s.forks.Length; ++i)
        {
            Vector3 from = mainPath[Random.Range(MainPoints / 3, MainPoints - 3)];
            float side = i % 2 == 0 ? -1f : 1f;
            Vector3 to = from + new Vector3(side * Random.Range(0.4f, 1f), -Random.Range(0.5f, 1.2f), 0f);
            Jagged(forkPath, from, to, 0.1f);
            s.forks[i].SetPositions(forkPath);
        }
    }

    // 양 끝은 고정하고 중간만 들쭉날쭉하게
    private static void Jagged(Vector3[] path, Vector3 from, Vector3 to, float amount)
    {
        int last = path.Length - 1;
        Vector3 side = Vector3.Cross((to - from).normalized, Vector3.forward);
        for (int i = 0; i <= last; ++i)
        {
            float offset = i == 0 || i == last ? 0f : Random.Range(-amount, amount);
            path[i] = Vector3.Lerp(from, to, (float)i / last) + side * offset;
        }
    }

    // 줄기는 하늘 쪽이 투명(startAlpha 0), 가지는 끝이 투명
    private static void SetLine(LineRenderer line, float width, Color color, float endAlpha, float startAlpha)
    {
        line.widthMultiplier = width;
        line.startColor = WithAlpha(color, startAlpha);
        line.endColor = WithAlpha(color, endAlpha);
    }

    private static Color WithAlpha(Color c, float a) { c.a = a; return c; }

    private static void Place(SpriteRenderer sr, Vector3 position, float diameter)
    {
        sr.transform.position = position;
        // StormArt 의 그림은 지름 1 유닛. 부모(타워) 크기의 영향은 빼줌
        float parentScale = Mathf.Max(0.0001f, sr.transform.parent.lossyScale.x);
        sr.transform.localScale = Vector3.one * (diameter / parentScale);
    }

    private static void SetBoltVisible(Strike s, bool visible)
    {
        s.glow.enabled = visible;
        s.core.enabled = visible;
        for (int i = 0; i < s.forks.Length; ++i) s.forks[i].enabled = visible;
    }

    // ---- 재사용

    private Strike GetStrike()
    {
        for (int i = 0; i < strikes.Count; ++i) if (!strikes[i].active) return strikes[i];

        var s = new Strike { root = new GameObject("LightningStrike") };
        s.root.transform.SetParent(transform, false);
        s.mark = CreateSprite(s.root.transform, StormArt.Ring, 0);
        s.flash = CreateSprite(s.root.transform, StormArt.Glow, 0);
        s.ring = CreateSprite(s.root.transform, StormArt.Ring, 1);
        s.glow = CreateLine(s.root.transform, MainPoints, 2);
        s.core = CreateLine(s.root.transform, MainPoints, 3);
        s.forks = new LineRenderer[ForkCount];
        for (int i = 0; i < ForkCount; ++i) s.forks[i] = CreateLine(s.root.transform, ForkPoints, 3);
        strikes.Add(s);
        return s;
    }

    private SpriteRenderer CreateSprite(Transform parent, Sprite sprite, int order)
    {
        var go = new GameObject(sprite.name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        sr.sortingOrder = SortingOrder + order;
        return sr;
    }

    private LineRenderer CreateLine(Transform parent, int points, int order)
    {
        var go = new GameObject("Bolt");
        go.transform.SetParent(parent, false);
        var line = go.AddComponent<LineRenderer>();
        line.sharedMaterial = boltMaterial;
        line.useWorldSpace = true;
        line.positionCount = points;
        line.numCornerVertices = 2;
        line.sortingOrder = SortingOrder + order;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        return line;
    }

    /// <summary>번개에 쓰는 그림 (코드로 한 번만 생성해서 모든 타워가 공유)</summary>
    private static class StormArt
    {
        private const int Size = 128;
        private static Texture2D bolt;
        private static Sprite glow, ring;

        // 선의 두께 방향으로 부드럽게 옅어지는 띠
        public static Texture2D Bolt
        {
            get
            {
                if (bolt == null) bolt = Create(4, 32, (x, y) => Mathf.Pow(1f - Mathf.Abs(y), 1.5f));
                return bolt;
            }
        }

        public static Sprite Glow
        {
            get
            {
                if (glow == null) glow = ToSprite("Glow", (x, y) =>
                {
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y));
                    return d * d;
                });
                return glow;
            }
        }

        // 가장자리가 밝고 안쪽으로 옅어지는 고리
        public static Sprite Ring
        {
            get
            {
                if (ring == null) ring = ToSprite("Ring", (x, y) =>
                {
                    float r = Mathf.Sqrt(x * x + y * y);
                    float edge = Mathf.Clamp01(1f - Mathf.Abs(r - 0.93f) / 0.06f);
                    float inner = r < 0.93f ? 0.35f * Mathf.Pow(r / 0.93f, 4f) : 0f;
                    return Mathf.Max(edge, inner);
                });
                return ring;
            }
        }

        private static Sprite ToSprite(string name, System.Func<float, float, float> alpha)
        {
            var sprite = Sprite.Create(Create(Size, Size, alpha), new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        // alpha(x, y): 가운데가 0, 가장자리가 ±1
        private static Texture2D Create(int width, int height, System.Func<float, float, float> alpha)
        {
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; ++y)
            {
                for (int x = 0; x < width; ++x)
                {
                    float a = alpha((x + 0.5f) / width * 2f - 1f, (y + 0.5f) / height * 2f - 1f);
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                }
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }
    }
}
