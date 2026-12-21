using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using System.Collections;

/// <summary>
/// 환경설정 창: 배경음/효과음 볼륨, 음소거, 진동, 화면 흔들림, 진동 세기.
/// 값은 GameSettings(PlayerPrefs)에 저장됩니다. 창이 열려 있는 동안 게임은 일시정지됩니다.
/// UI 는 Tools > DefenseGame > Add Settings & Hit Feedback 메뉴로 씬에 만들어집니다.
/// </summary>
public class UISettingsPanel : MonoBehaviour
{
    [Header("Window")]
    [SerializeField] private GameObject window;             // 열고 닫을 루트 (어두운 배경 포함)
    [SerializeField] private CanvasGroup windowGroup;
    [SerializeField] private RectTransform windowFrame;     // 등장 애니메이션용
    [SerializeField] private Button openButton;             // 톱니바퀴 버튼
    [SerializeField] private Button closeButton;            // X 버튼
    [SerializeField] private Button okButton;               // 아래쪽 OK 버튼
    [SerializeField] private Button dimButton;              // 창 바깥 클릭 시 닫기
    [SerializeField] private Button resetButton;
    [SerializeField] private bool pauseWhileOpen = true;

    [Header("Sound")]
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private TextMeshProUGUI bgmValueText;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private TextMeshProUGUI sfxValueText;
    [SerializeField] private UIOnOffSwitch muteSwitch;
    [SerializeField] private CanvasGroup volumeRows;        // 음소거 중에는 흐리게

    [Header("Vibration")]
    [SerializeField] private UIOnOffSwitch vibrationSwitch;
    [SerializeField] private UIOnOffSwitch shakeSwitch;
    [SerializeField] private Slider strengthSlider;
    [SerializeField] private TextMeshProUGUI strengthValueText;

    [Header("Language")]
    [SerializeField] private Button languageButton;          // 누를 때마다 한국어 ↔ English
    [SerializeField] private TextMeshProUGUI languageValueText;

    public static bool IsOpen { get; private set; }

    private float savedTimeScale = 1f;
    private float lastSfxPreview, lastFeedbackPreview;
    private bool refreshing;
    private Coroutine animRoutine;

    private void Awake()
    {
        FixMissingIcons();
        EnsureLanguageRow();

        if (openButton != null) openButton.onClick.AddListener(Open);
        if (closeButton != null) closeButton.onClick.AddListener(Close);
        if (okButton != null) okButton.onClick.AddListener(Close);
        if (dimButton != null) dimButton.onClick.AddListener(Close);
        if (resetButton != null) resetButton.onClick.AddListener(() => { GameSettings.ResetToDefault(); AudioManager.Play(SFX.Build); });

        if (bgmSlider != null) bgmSlider.onValueChanged.AddListener(v => { if (!refreshing) GameSettings.BgmVolume = v; });
        if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        if (strengthSlider != null) strengthSlider.onValueChanged.AddListener(OnStrengthChanged);
        if (muteSwitch != null) muteSwitch.OnValueChanged += v => GameSettings.Muted = v;
        if (vibrationSwitch != null) vibrationSwitch.OnValueChanged += v => { GameSettings.Vibration = v; if (v) PreviewFeedback(true); };
        if (shakeSwitch != null) shakeSwitch.OnValueChanged += v => { GameSettings.ScreenShake = v; if (v) PreviewFeedback(true); };

        if (languageButton != null) languageButton.onClick.AddListener(() => { Loc.Toggle(); AudioManager.Play(SFX.Build); });

        IsOpen = false;
        if (window != null) window.SetActive(false);
    }

    private void OnEnable()
    {
        GameSettings.Changed += Refresh;
        Loc.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        GameSettings.Changed -= Refresh;
        Loc.Changed -= Refresh;
    }

    private void OnDestroy()
    {
        if (IsOpen) Time.timeScale = savedTimeScale;
        IsOpen = false;
    }

    private void Update()
    {
        if (IsOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
    }

    // ------------------------------------------------------------------ 씬 보정
    // 톱니바퀴 / 슬라이더 손잡이 PNG 가 없는 PC 에서도 보이도록, 비어 있으면 코드로 그린 아이콘을 넣음
    private void FixMissingIcons()
    {
        if (openButton != null)
        {
            var img = openButton.targetGraphic as Image;
            if (img == null) img = openButton.GetComponent<Image>();
            if (img != null && img.sprite == null)
            {
                img.sprite = UIGeneratedIcons.Gear;
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
            }
        }
        foreach (var slider in new[] { bgmSlider, sfxSlider, strengthSlider })
        {
            if (slider == null || slider.handleRect == null) continue;
            var img = slider.handleRect.GetComponent<Image>();
            if (img != null && img.sprite == null)
            {
                img.sprite = UIGeneratedIcons.Knob;
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
            }
        }
    }

    // 언어 줄이 없는 씬이면 화면 흔들림 줄을 복사해서 맨 아래에 언어 줄을 만듦
    private void EnsureLanguageRow()
    {
        if (languageButton != null || windowFrame == null || shakeSwitch == null) return;
        var sourceRow = shakeSwitch.transform.parent as RectTransform;
        if (sourceRow == null) return;

        // 맨 아래 줄 아래로 한 줄 추가할 자리 계산 (창 위쪽 기준 좌표)
        float lowest = 0f;
        foreach (RectTransform child in windowFrame)
        {
            bool isRow = child.name.StartsWith("HUD_Row") || child.name == "HUD_StrengthRow";
            if (child.anchorMin.y < 0.99f || !isRow) continue;
            lowest = Mathf.Min(lowest, child.anchoredPosition.y - child.rect.height);
        }
        float y = lowest - 18f;
        windowFrame.sizeDelta += new Vector2(0f, 90f);

        var row = (RectTransform)Instantiate(sourceRow.gameObject, windowFrame).transform;
        row.name = "HUD_RowLanguage";
        row.anchoredPosition = new Vector2(sourceRow.anchoredPosition.x, y);

        var label = row.Find("HUD_Label") != null ? row.Find("HUD_Label").GetComponent<TextMeshProUGUI>() : null;
        if (label != null) label.text = Loc.T("LANGUAGE");
        var localized = label != null ? label.GetComponent<LocalizedText>() : null;
        if (localized != null) localized.Init("LANGUAGE");
        else if (label != null) label.gameObject.AddComponent<LocalizedText>().Init("LANGUAGE");

        var sw = row.GetComponentInChildren<UIOnOffSwitch>(true);
        if (sw == null) return;
        var btnGO = sw.gameObject;
        var greenSprite = sw.OnSprite;      // 화면 흔들림 스위치의 ON(초록) 모양
        DestroyImmediate(sw);
        btnGO.name = "HUD_LanguageButton";
        var rt = (RectTransform)btnGO.transform;
        rt.sizeDelta = new Vector2(230f, rt.sizeDelta.y);

        languageButton = btnGO.GetComponent<Button>();
        languageButton.onClick.RemoveAllListeners();
        var img = btnGO.GetComponent<Image>();
        if (img != null)
        {
            if (greenSprite != null) img.sprite = greenSprite;
            img.color = new Color(0.75f, 0.9f, 1f);
        }
        languageValueText = btnGO.GetComponentInChildren<TextMeshProUGUI>(true);
        var valueLoc = languageValueText != null ? languageValueText.GetComponent<LocalizedText>() : null;
        if (valueLoc != null) Destroy(valueLoc);
    }

    // ------------------------------------------------------------------ Open / Close
    public void Open()
    {
        if (IsOpen || window == null) return;
        IsOpen = true;

        // 열려 있던 타워 정보창 / 건설 대기 상태는 닫아둠
        if (UIPopupTower.HasInstance) UIPopupTower.Instance.OffPopup();

        if (pauseWhileOpen)
        {
            savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }

        Refresh();
        window.SetActive(true);
        AudioManager.Play(SFX.Build);
        PlayAnim(true);
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;

        if (pauseWhileOpen) Time.timeScale = savedTimeScale;   // 열기 전 속도로 (게임오버였다면 0 유지)

        GameSettings.Save();
        AudioManager.Play(SFX.Sell);
        PlayAnim(false);
    }

    private void PlayAnim(bool show)
    {
        if (animRoutine != null) StopCoroutine(animRoutine);
        animRoutine = StartCoroutine(AnimRoutine(show));
    }

    private IEnumerator AnimRoutine(bool show)
    {
        float duration = show ? 0.22f : 0.15f, t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duration);
            float a = show ? p : 1f - p;
            if (windowGroup != null) windowGroup.alpha = a;
            if (windowFrame != null)
            {
                float s = show ? Mathf.LerpUnclamped(0.85f, 1f, EaseOutBack(p)) : Mathf.Lerp(1f, 0.92f, p);
                windowFrame.localScale = new Vector3(s, s, 1f);
            }
            yield return null;
        }
        if (windowGroup != null) windowGroup.alpha = show ? 1f : 0f;
        if (windowFrame != null) windowFrame.localScale = Vector3.one;
        if (!show) window.SetActive(false);
        animRoutine = null;
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }

    // ------------------------------------------------------------------ Values
    private void OnSfxChanged(float v)
    {
        if (refreshing) return;
        GameSettings.SfxVolume = v;
        // 효과음 크기를 바로 들을 수 있게 미리듣기
        if (Time.unscaledTime - lastSfxPreview > 0.15f)
        {
            lastSfxPreview = Time.unscaledTime;
            AudioManager.Play(SFX.Coin);
        }
    }

    private void OnStrengthChanged(float v)
    {
        if (refreshing) return;
        GameSettings.FeedbackStrength = v;
        PreviewFeedback(false);
    }

    private void PreviewFeedback(bool force)
    {
        if (!force && Time.unscaledTime - lastFeedbackPreview < 0.35f) return;
        lastFeedbackPreview = Time.unscaledTime;
        HitFeedback.Play(0.5f);
    }

    private void Refresh()
    {
        refreshing = true;
        if (bgmSlider != null) bgmSlider.SetValueWithoutNotify(GameSettings.BgmVolume);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
        if (strengthSlider != null) strengthSlider.SetValueWithoutNotify(GameSettings.FeedbackStrength);
        if (muteSwitch != null) muteSwitch.SetValue(GameSettings.Muted);
        if (vibrationSwitch != null) vibrationSwitch.SetValue(GameSettings.Vibration);
        if (shakeSwitch != null) shakeSwitch.SetValue(GameSettings.ScreenShake);

        if (languageValueText != null) languageValueText.text = Loc.CurrentName;

        SetPercent(bgmValueText, GameSettings.BgmVolume);
        SetPercent(sfxValueText, GameSettings.SfxVolume);
        SetPercent(strengthValueText, GameSettings.FeedbackStrength);

        if (volumeRows != null) volumeRows.alpha = GameSettings.Muted ? 0.45f : 1f;
        if (strengthSlider != null)
            strengthSlider.interactable = GameSettings.Vibration || GameSettings.ScreenShake;
        refreshing = false;
    }

    private static void SetPercent(TextMeshProUGUI text, float v)
    {
        if (text != null) text.text = Mathf.RoundToInt(v * 100f) + "%";
    }
}
