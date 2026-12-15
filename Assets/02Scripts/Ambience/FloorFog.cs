using UnityEngine;

/// <summary>
/// 맵 위를 천천히 흘러가는 낮은 안개 띠 (타이틀 화면 안개와 같은 그림).
/// 각 띠는 Tiled 모드 SpriteRenderer 이고, 그림 한 장 폭(period)만큼만 옮겼다 되돌려서 끊김 없이 흐릅니다.
/// 메뉴 Tools > DefenseGame > Apply Animated Floor & Spawn Portal 이 만듭니다.
/// </summary>
public class FloorFog : MonoBehaviour
{
    [System.Serializable]
    public class Band
    {
        public SpriteRenderer renderer;
        public float speed = 0.2f;          // 유닛/초 (음수 = 왼쪽으로)
        [Range(0f, 1f)] public float alpha = 0.12f;
        public float bob = 0.1f;            // 위아래 출렁임
        [HideInInspector] public Vector3 basePos;
    }

    public Band[] bands;
    public float period = 8f;               // 안개 그림 한 장의 폭 (유닛)

    void Start()
    {
        if (bands == null) return;
        foreach (var b in bands)
            if (b != null && b.renderer != null) b.basePos = b.renderer.transform.localPosition;
    }

    void Update()
    {
        if (bands == null) return;
        float t = Time.unscaledTime;
        for (int i = 0; i < bands.Length; i++)
        {
            var b = bands[i];
            if (b == null || b.renderer == null) continue;
            float off = Mathf.Repeat(t * b.speed, period) - period * 0.5f;
            b.renderer.transform.localPosition = b.basePos + new Vector3(off, b.bob * Mathf.Sin(t * 0.5f + i * 2f), 0f);
            var c = b.renderer.color;
            c.a = b.alpha * (0.85f + 0.15f * Mathf.Sin(t * 0.31f + i));
            b.renderer.color = c;
        }
    }
}
