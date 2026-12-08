using UnityEngine;
using System.Collections;
using TMPro;

public class TMPAlpha : MonoBehaviour
{
    [SerializeField]
    private float duration = 0.5f;

    private TextMeshProUGUI text;

    private void Awake()
    {
        text = GetComponent<TextMeshProUGUI>();
    }

    public void FadeOut() => FadeOut(0f);

    /// <summary>hold 초 동안 보여준 뒤 사라짐</summary>
    public void FadeOut(float hold)
    {
        StopAllCoroutines();
        StartCoroutine(HoldThenFade(hold));
    }

    private IEnumerator HoldThenFade(float hold)
    {
        SetAlpha(1f);
        if (hold > 0f) yield return new WaitForSecondsRealtime(hold);
        yield return OnFade(1, 0);
    }

    // 사라지지 않고 계속 표시
    public void Show()
    {
        StopAllCoroutines();
        SetAlpha(1f);
    }

    private IEnumerator OnFade(float start, float end)
    {
        float percent = 0f;

        while (percent < 1f)
        {
            // duration 시간 동안 start에서 end로 투명도 변경
            percent += Time.deltaTime / duration;
            SetAlpha(Mathf.Lerp(start, end, percent));

            yield return null;
        }
    }

    private void SetAlpha(float alpha)
    {
        Color color = text.color;
        color.a = alpha;
        text.color = color;
    }
}
