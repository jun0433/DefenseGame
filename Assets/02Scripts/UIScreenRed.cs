using UnityEngine;
using UnityEngine.UI;
using System.Collections;

// 플레이어가 피해를 입으면 화면을 잠깐 붉게 깜빡임
public class UIScreenRed : MonoBehaviour
{
    private Image imageScreen;  // 전체화면 덮는 이미지

    private void Awake()
    {
        imageScreen = GetComponent<Image>();
    }

    private void OnEnable()
    {
        PlayerHP.Instance.OnHPChanged += HandleHPChanged;
    }

    private void OnDisable()
    {
        if (PlayerHP.HasInstance) PlayerHP.Instance.OnHPChanged -= HandleHPChanged;
    }

    private void HandleHPChanged(float current, float max) => OnHitAnimation();

    public void OnHitAnimation()
    {
        StopCoroutine(nameof(Process));
        StartCoroutine(nameof(Process));
    }

    private IEnumerator Process()
    {
        Color color = imageScreen.color;
        color.a = 0.4f;
        imageScreen.color = color;

        // 투명도가 0이 될 때까지 감소
        while (color.a >= 0.0f)
        {
            color.a -= Time.deltaTime;
            imageScreen.color = color;

            yield return null;
        }
    }
}
