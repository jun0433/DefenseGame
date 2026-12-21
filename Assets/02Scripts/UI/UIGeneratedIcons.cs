using UnityEngine;

/// <summary>
/// 톱니바퀴 아이콘과 슬라이더 손잡이를 코드로 그립니다.
/// - 에디터: Add Settings & Hit Feedback 메뉴가 PNG(UI_Gear / UI_Knob)로 저장할 때 사용
/// - 런타임: 씬의 스프라이트가 비어 있으면(PNG 가 없는 PC 등) 대신 만들어 넣음
/// </summary>
public static class UIGeneratedIcons
{
    private static Sprite gear, knob;

    public static Sprite Gear => gear != null ? gear : (gear = ToSprite(DrawGear(128), "UI_Gear (generated)"));
    public static Sprite Knob => knob != null ? knob : (knob = ToSprite(DrawKnob(64), "UI_Knob (generated)"));

    private static Sprite ToSprite(Texture2D tex, string name)
    {
        tex.name = name;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        s.name = name;
        return s;
    }

    static Texture2D NewTex(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var clear = new Color32[size * size];
        tex.SetPixels32(clear);
        return tex;
    }

    // 8개 톱니, 가운데 구멍, 어두운 외곽선 + 흰 몸체 + 아래쪽 그림자
    public static Texture2D DrawGear(int size)
    {
        var tex = NewTex(size);
        float c = (size - 1) * 0.5f;
        float scale = size / 128f;
        for (int y = 0; y < size; ++y)
        for (int x = 0; x < size; ++x)
        {
            float shadow = GearCoverage(x - c, y - c + 4f * scale, scale, 0f);
            float outline = GearCoverage(x - c, y - c, scale, 0f);
            float body = GearCoverage(x - c, y - c, scale, 5f * scale);
            // 위쪽이 밝은 살짝의 그라데이션
            float shade = Mathf.Lerp(0.82f, 1f, (float)y / size);
            Color col = new Color(0f, 0f, 0f, shadow * 0.35f);
            col = Over(col, new Color(0.11f, 0.13f, 0.16f, outline));
            col = Over(col, new Color(0.93f * shade, 0.95f * shade, 0.97f * shade, body));
            tex.SetPixel(x, y, col);
        }
        tex.Apply();
        return tex;
    }

    // inset: 안쪽으로 줄이는 두께 (외곽선 표현용)
    static float GearCoverage(float dx, float dy, float scale, float inset)
    {
        float r = Mathf.Sqrt(dx * dx + dy * dy);
        float a = Mathf.Atan2(dy, dx);
        const int teeth = 8;
        // 톱니 모양: 각도에 따라 바깥 반지름이 바뀜 (부드러운 사다리꼴)
        float phase = Mathf.Repeat(a / (2f * Mathf.PI) * teeth, 1f);
        float tooth = Mathf.Clamp01((0.5f - Mathf.Abs(phase - 0.5f)) * 5f - 0.6f);
        float outer = (44f + 14f * tooth) * scale - inset;
        float hole = 17f * scale + inset;
        float edge = Mathf.Clamp01(outer - r + 0.5f);
        float inner = Mathf.Clamp01(r - hole + 0.5f);
        return Mathf.Min(edge, inner);
    }

    public static Texture2D DrawKnob(int size)
    {
        var tex = NewTex(size);
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; ++y)
        for (int x = 0; x < size; ++x)
        {
            float dx = x - c, dy = y - c;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float rs = Mathf.Sqrt(dx * dx + (dy + 2f) * (dy + 2f));
            float shadow = Mathf.Clamp01(size * 0.47f - rs + 0.5f);
            float outline = Mathf.Clamp01(size * 0.44f - r + 0.5f);
            float body = Mathf.Clamp01(size * 0.36f - r + 0.5f);
            float shade = Mathf.Lerp(0.8f, 1f, (float)y / size);
            Color col = new Color(0f, 0f, 0f, shadow * 0.35f);
            col = Over(col, new Color(0.11f, 0.13f, 0.16f, outline));
            col = Over(col, new Color(shade, shade * 0.97f, shade * 0.9f, body));
            tex.SetPixel(x, y, col);
        }
        tex.Apply();
        return tex;
    }

    static Color Over(Color under, Color over)
    {
        float a = over.a + under.a * (1f - over.a);
        if (a <= 0f) return new Color(0, 0, 0, 0);
        Color c = (over * over.a + under * under.a * (1f - over.a)) / a;
        c.a = a;
        return c;
    }
}
