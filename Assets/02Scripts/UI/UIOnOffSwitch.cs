using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// ON / OFF 스위치 버튼. 누를 때마다 값이 바뀌고 배경 스프라이트와 글자가 바뀝니다.
/// </summary>
[RequireComponent(typeof(Button))]
public class UIOnOffSwitch : MonoBehaviour
{
    [SerializeField] private Image background;
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private Sprite onSprite;
    [SerializeField] private Sprite offSprite;
    [SerializeField] private string onText = "ON";
    [SerializeField] private string offText = "OFF";

    private bool isOn;
    public bool IsOn => isOn;
    public Sprite OnSprite => onSprite;

    public event Action<bool> OnValueChanged;

    private void Awake()
    {
        if (background == null) background = GetComponent<Image>();
        GetComponent<Button>().onClick.AddListener(Toggle);
    }

    public void Toggle()
    {
        SetValue(!isOn);
        OnValueChanged?.Invoke(isOn);
    }

    /// <summary>값만 설정 (이벤트 호출 안 함, UI 갱신용)</summary>
    public void SetValue(bool value)
    {
        isOn = value;
        if (background != null)
        {
            var s = isOn ? onSprite : offSprite;
            if (s != null) background.sprite = s;
        }
        if (label != null) label.text = Loc.T(isOn ? onText : offText);
    }
}
