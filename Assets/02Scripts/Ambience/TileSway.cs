using UnityEngine;

/// <summary>
/// 바닥(풀밭) 타일의 풀잎이 바람에 흔들리게 합니다.
/// 위치에 따라 박자가 조금씩 밀려서 바람이 맵을 쓸고 지나가는 물결처럼 보입니다.
/// frames 는 왼쪽으로 기운 풀 → 똑바로 선 풀(stillFrame) → 오른쪽으로 많이 기운 풀 순서.
/// 메뉴 Tools > DefenseGame > Apply Animated Floor & Spawn Portal 이 Tile_Wall 프리팹에 붙입니다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class TileSway : MonoBehaviour
{
    public Sprite[] frames;
    public int stillFrame = 1;

    [Header("Wind")]
    public float speed = 1.7f;              // 흔들림 빠르기
    public float waveX = 0.6f;              // 칸마다 박자 밀림 (바람이 오른쪽으로 지나감)
    public float waveY = 0.25f;
    public float gustSpeed = 0.37f;         // 바람이 세졌다 약해지는 주기
    [Range(0f, 1f)] public float gustMin = 0.3f;
    [Range(0f, 1.5f)] public float strength = 1f;

    SpriteRenderer sr;

    void Awake() => sr = GetComponent<SpriteRenderer>();

    void Update()
    {
        if (frames == null || frames.Length == 0) return;
        float t = Time.unscaledTime;
        Vector3 p = transform.position;
        float gust = Mathf.Lerp(gustMin, 1f, 0.5f + 0.5f * Mathf.Sin(t * gustSpeed));
        float v = 0.5f + 0.5f * Mathf.Sin(t * speed - p.x * waveX - p.y * waveY);
        // 0 = 반대로 살짝 젖힘, stillFrame = 똑바로, 끝 = 가장 많이 기움
        float f = stillFrame - 1f + v * gust * strength * (frames.Length - stillFrame + 0.4f);
        int i = Mathf.Clamp(Mathf.RoundToInt(f), 0, frames.Length - 1);
        var s = frames[i];
        if (s != null && sr.sprite != s) sr.sprite = s;
    }
}
