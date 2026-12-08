using TMPro;
using UnityEngine;

/// <summary>
/// 글자가 UI 칸 밖으로 넘치지 않게 TextMeshPro 자동 크기 조절을 켜는 도구.
/// 현재 글자 크기를 최대값으로 두고, 칸에 안 들어가면 minRatio 배까지 줄임 (칸에 들어가면 크기 그대로).
/// </summary>
public static class UITextFit
{
    public static void Fit(TMP_Text text, float minRatio = 0.45f)
    {
        if (text == null) return;
        var rt = text.rectTransform;
        // 크기가 0인 칸(내용에 맞춰 늘어나는 글자)은 건드리지 않음
        if (rt.rect.width < 1f || rt.rect.height < 1f) return;
        if (text.enableAutoSizing) return;

        float size = text.fontSize;
        text.fontSizeMax = size;
        text.fontSizeMin = Mathf.Max(8f, size * minRatio);
        text.enableAutoSizing = true;
        if (text.overflowMode == TextOverflowModes.Overflow) text.overflowMode = TextOverflowModes.Truncate;
    }

    /// <summary>root 아래의 모든 글자에 적용 (꺼진 오브젝트 포함)</summary>
    public static void FitAll(Transform root, float minRatio = 0.45f)
    {
        if (root == null) return;
        foreach (var t in root.GetComponentsInChildren<TMP_Text>(true)) Fit(t, minRatio);
    }
}
