#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 메뉴: Tools > DefenseGame > Add Settings & Hit Feedback
/// 열려 있는 MainScene 에 다음을 추가합니다.
/// - 오른쪽 위 톱니바퀴 버튼 + 환경설정 창 (배경음/효과음 볼륨, 음소거, 진동, 화면 흔들림, 진동 세기)
/// - Main Camera 에 HitFeedback (피격 시 화면 흔들림 + 진동)
/// 톱니바퀴/슬라이더 손잡이 스프라이트는 Assets/Textures/UI/HUD/ 에 PNG 로 생성됩니다.
/// 실행 후 Ctrl+Z 로 되돌릴 수 있고, 씬을 저장해야 반영됩니다.
/// HUD 레이아웃(Apply HUD Layout)을 먼저 적용한 씬 기준으로 배치되어 있습니다.
/// </summary>
public static class SettingsUIBuilder
{
    const string HUD = "Assets/Textures/UI/HUD/";
    const string UI = "Assets/Textures/UI/";
    const string MARK = "HUD_Settings";
    const string GEAR_PATH = HUD + "UI_Gear.png";
    const string KNOB_PATH = HUD + "UI_Knob.png";

    static readonly Color LabelCol = new Color32(185, 200, 210, 255);
    static readonly Color Yellow = new Color32(255, 226, 90, 255);
    static readonly Color DividerCol = new Color32(110, 125, 135, 255);
    static readonly Color BgmCol = new Color32(90, 170, 240, 255);
    static readonly Color SfxCol = new Color32(90, 200, 110, 255);
    static readonly Color StrengthCol = new Color32(240, 160, 60, 255);

    static TMP_FontAsset font;
    static Sprite sCard, sBarBg, sBarFill, sGreen, sRed, sFrame, sGear, sKnob;

    [MenuItem("Tools/DefenseGame/Add Settings & Hit Feedback")]
    public static void Apply()
    {
        var canvasGO = GameObject.Find("Canvas");
        if (canvasGO == null) { Debug.LogError("[Settings] Canvas 를 찾지 못했습니다. MainScene 을 열고 실행하세요."); return; }
        if (GameObject.Find(MARK) != null || Object.FindAnyObjectByType<UISettingsPanel>(FindObjectsInactive.Include) != null)
        {
            EditorUtility.DisplayDialog("Settings", "이미 환경설정 UI 가 있습니다.\n다시 만들려면 Canvas 아래 HUD_Settings 오브젝트를 지우고 실행하세요.", "OK");
            return;
        }

        CreateGeneratedSprites();
        if (!LoadSprites()) return;

        Undo.SetCurrentGroupName("Add Settings & Hit Feedback");
        int group = Undo.GetCurrentGroup();

        var anyText = canvasGO.GetComponentInChildren<TextMeshProUGUI>(true);
        font = anyText != null ? anyText.font : TMP_Settings.defaultFontAsset;

        // ---------------------------------------------------------------- Hit feedback on camera
        var cam = Camera.main;
        if (cam != null && cam.GetComponent<HitFeedback>() == null) Undo.AddComponent<HitFeedback>(cam.gameObject);
        else if (cam == null) Debug.LogWarning("[Settings] Main Camera 를 찾지 못해 HitFeedback 을 붙이지 못했습니다.");

        // ---------------------------------------------------------------- Root (Canvas 맨 위에 그려지도록 마지막 자식)
        var root = NewUI(MARK, canvasGO.transform);
        SetRT(root, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        root.SetAsLastSibling();

        // ---------------------------------------------------------------- Gear button (오른쪽 TOWERS 패널 위 모서리)
        var gear = NewUI("HUD_SettingsButton", root);
        SetRT(gear, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-38, -34), new Vector2(60, 60));
        var gearImg = Img(gear, sGear, Color.white, true);
        gearImg.type = Image.Type.Simple; gearImg.preserveAspect = true;
        var gearBtn = gear.gameObject.AddComponent<Button>();
        gearBtn.targetGraphic = gearImg;
        SetColors(gearBtn, new Color(0.85f, 0.9f, 0.95f), Color.white, new Color(0.7f, 0.7f, 0.7f));
        gear.gameObject.AddComponent<UIButtonFX>();

        // ---------------------------------------------------------------- Window
        var window = NewUI("HUD_SettingsWindow", root);
        SetRT(window, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var group2 = window.gameObject.AddComponent<CanvasGroup>();

        var dim = NewUI("HUD_Dim", window);
        SetRT(dim, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var dimImg = Img(dim, null, new Color(0f, 0f, 0f, 0.62f), true);
        var dimBtn = dim.gameObject.AddComponent<Button>();
        dimBtn.targetGraphic = dimImg; dimBtn.transition = Selectable.Transition.None;

        var frame = NewUI("HUD_Frame", window);
        SetRT(frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780, 780));
        Img(frame, sFrame, Color.white, true);   // 창 안쪽 클릭이 dim 으로 새지 않도록 raycast

        // Title
        var title = Text(frame, "HUD_Title", "SETTINGS", 44, Yellow, TextAlignmentOptions.Center, true);
        SetRT(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(0, 60));
        var line = NewUI("HUD_Divider", frame);
        SetRT(line, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(-70, 3));
        Img(line, null, DividerCol, false);

        // Close (X)
        var close = NewUI("HUD_CloseButton", frame);
        SetRT(close, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-26, -22), new Vector2(64, 60));
        var closeImg = Img(close, sRed, Color.white, true);
        var closeBtn = close.gameObject.AddComponent<Button>(); closeBtn.targetGraphic = closeImg;
        close.gameObject.AddComponent<UIButtonFX>();
        var xt = Text(close, "HUD_Label", "X", 32, Color.white, TextAlignmentOptions.Center, true);
        SetRT(xt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0, 3), Vector2.zero);

        // ---- SOUND
        Section(frame, "SOUND", -104);
        var volumeRows = NewUI("HUD_VolumeRows", frame);
        SetRT(volumeRows, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -144), new Vector2(700, 140));
        var volumeGroup = volumeRows.gameObject.AddComponent<CanvasGroup>();
        var bgm = SliderRow(volumeRows, "HUD_RowMusic", "MUSIC", 0, BgmCol, 0.8f, out var bgmValue);
        var sfx = SliderRow(volumeRows, "HUD_RowSfx", "SOUND FX", -72, SfxCol, 1f, out var sfxValue);
        var mute = SwitchRow(frame, "HUD_RowMute", "MUTE ALL", -288, true, false);

        // ---- VIBRATION
        Section(frame, "VIBRATION", -370);
        var vib = SwitchRow(frame, "HUD_RowVibration", "VIBRATION", -410, false, true);
        var shake = SwitchRow(frame, "HUD_RowShake", "SCREEN SHAKE", -482, false, true);
        var strengthRow = NewUI("HUD_StrengthRow", frame);
        SetRT(strengthRow, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -554), new Vector2(700, 64));
        var strength = SliderRow(strengthRow, "HUD_RowStrength", "STRENGTH", 0, StrengthCol, 0.7f, out var strengthValue);

        // ---- Bottom buttons
        var reset = ActionButton(frame, "HUD_ResetButton", "RESET", sRed, new Vector2(-185, 36), new Vector2(230, 80), 30);
        var ok = ActionButton(frame, "HUD_OkButton", "OK", sGreen, new Vector2(140, 36), new Vector2(330, 80), 36);

        // ---------------------------------------------------------------- Controller
        var panel = Undo.AddComponent<UISettingsPanel>(root.gameObject);
        var so = new SerializedObject(panel);
        so.FindProperty("window").objectReferenceValue = window.gameObject;
        so.FindProperty("windowGroup").objectReferenceValue = group2;
        so.FindProperty("windowFrame").objectReferenceValue = frame;
        so.FindProperty("openButton").objectReferenceValue = gearBtn;
        so.FindProperty("closeButton").objectReferenceValue = closeBtn;
        so.FindProperty("okButton").objectReferenceValue = ok;
        so.FindProperty("dimButton").objectReferenceValue = dimBtn;
        so.FindProperty("resetButton").objectReferenceValue = reset;
        so.FindProperty("bgmSlider").objectReferenceValue = bgm;
        so.FindProperty("bgmValueText").objectReferenceValue = bgmValue;
        so.FindProperty("sfxSlider").objectReferenceValue = sfx;
        so.FindProperty("sfxValueText").objectReferenceValue = sfxValue;
        so.FindProperty("muteSwitch").objectReferenceValue = mute;
        so.FindProperty("volumeRows").objectReferenceValue = volumeGroup;
        so.FindProperty("vibrationSwitch").objectReferenceValue = vib;
        so.FindProperty("shakeSwitch").objectReferenceValue = shake;
        so.FindProperty("strengthSlider").objectReferenceValue = strength;
        so.FindProperty("strengthValueText").objectReferenceValue = strengthValue;
        so.ApplyModifiedPropertiesWithoutUndo();

        window.gameObject.SetActive(false);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(canvasGO.scene);
        Selection.activeGameObject = root.gameObject;
        Debug.Log("[Settings] 환경설정 UI 와 HitFeedback 추가 완료. 씬을 저장(Ctrl+S)하세요. 되돌리려면 Ctrl+Z.");
    }

    /// <summary>
    /// (v5) 이미 만든 환경설정 창에 언어(한국어 / English) 줄 추가. 창을 한 줄만큼 키움. 여러 번 실행해도 안전.
    /// Update Game Loop UI (v5) 메뉴에서 호출됩니다.
    /// </summary>
    public static void AddLanguageRow()
    {
        var panel = Object.FindAnyObjectByType<UISettingsPanel>(FindObjectsInactive.Include);
        if (panel == null) { Debug.LogWarning("[Settings] 환경설정 창이 없어 언어 설정을 추가하지 못했습니다. (Add Settings & Hit Feedback 먼저 실행)"); return; }
        var so = new SerializedObject(panel);
        if (so.FindProperty("languageButton").objectReferenceValue != null) return;
        var frame = so.FindProperty("windowFrame").objectReferenceValue as RectTransform;
        if (frame == null) { Debug.LogWarning("[Settings] HUD_Frame 을 찾지 못했습니다."); return; }
        if (!LoadSprites()) return;
        var anyText = frame.GetComponentInChildren<TextMeshProUGUI>(true);
        font = anyText != null ? anyText.font : TMP_Settings.defaultFontAsset;

        // 창을 아래로 한 줄(90)만큼 키움: 위쪽 기준 줄들은 그대로, 아래 버튼은 아래에 붙어 있음
        Undo.RecordObject(frame, "frame");
        frame.sizeDelta += new Vector2(0, 90);

        var row = RowCard(frame, "HUD_RowLanguage", "LANGUAGE", -636);
        var b = NewUI("HUD_LanguageButton", row);
        SetRT(b, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(230, 54));
        var img = Img(b, sGreen, new Color(0.75f, 0.9f, 1f), true);
        var btn = b.gameObject.AddComponent<Button>(); btn.targetGraphic = img;
        b.gameObject.AddComponent<UIButtonFX>();
        var t = Text(b, "HUD_Label", "English", 26, Color.white, TextAlignmentOptions.Center, true);
        SetRT(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0, 3), Vector2.zero);

        so.FindProperty("languageButton").objectReferenceValue = btn;
        so.FindProperty("languageValueText").objectReferenceValue = t;
        so.ApplyModifiedProperties();
    }

    // ==================================================================== rows
    static void Section(RectTransform frame, string text, float y)
    {
        var t = Text(frame, "HUD_Section_" + text, text, 24, LabelCol, TextAlignmentOptions.Left, true);
        SetRT(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(690, 34));
        t.characterSpacing = 6f;
    }

    static RectTransform RowCard(RectTransform parent, string name, string label, float y)
    {
        var row = NewUI(name, parent);
        SetRT(row, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(700, 64));
        Img(row, sCard, Color.white, false);
        var t = Text(row, "HUD_Label", label, 28, Color.white, TextAlignmentOptions.Left, true);
        SetRT(t.rectTransform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(26, 2), new Vector2(240, 0));
        return row;
    }

    static Slider SliderRow(RectTransform parent, string name, string label, float y, Color fillCol, float value, out TextMeshProUGUI valueText)
    {
        var row = RowCard(parent, name, label, y);

        var sliderRT = NewUI("HUD_Slider", row);
        SetRT(sliderRT, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(250, 0), new Vector2(330, 40));

        var bg = NewUI("Background", sliderRT);
        SetRT(bg, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, 24));
        Img(bg, sBarBg, Color.white, true);

        var fillArea = NewUI("Fill Area", sliderRT);
        SetRT(fillArea, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-8, 16));
        var fill = NewUI("Fill", fillArea);
        SetRT(fill, Vector2.zero, new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(8, 0));
        Img(fill, sBarFill, fillCol, false);

        var handleArea = NewUI("Handle Slide Area", sliderRT);
        SetRT(handleArea, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-30, 0));
        var handle = NewUI("Handle", handleArea);
        SetRT(handle, Vector2.zero, new Vector2(0, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(36, 0));
        var handleImg = Img(handle, sKnob, Color.white, true);
        handleImg.type = Image.Type.Simple; handleImg.preserveAspect = true;

        var slider = sliderRT.gameObject.AddComponent<Slider>();
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handleImg;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f; slider.maxValue = 1f;
        slider.value = value;
        SetColors(slider, new Color(1f, 0.95f, 0.75f), new Color(0.85f, 0.85f, 0.85f), new Color(0.5f, 0.5f, 0.5f, 0.6f));

        valueText = Text(row, "HUD_Value", Mathf.RoundToInt(value * 100) + "%", 28, Yellow, TextAlignmentOptions.Right, true);
        SetRT(valueText.rectTransform, new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-24, 2), new Vector2(90, 0));
        return slider;
    }

    static UIOnOffSwitch SwitchRow(RectTransform parent, string name, string label, float y, bool redWhenOn, bool value)
    {
        var row = RowCard(parent, name, label, y);

        var sw = NewUI("HUD_Switch", row);
        SetRT(sw, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(150, 54));
        // 음소거는 켜졌을 때 빨강, 진동/흔들림은 켜졌을 때 초록
        Sprite onS = redWhenOn ? sRed : sGreen;
        Sprite offS = redWhenOn ? sGreen : sRed;
        var img = Img(sw, value ? onS : offS, Color.white, true);
        var btn = sw.gameObject.AddComponent<Button>(); btn.targetGraphic = img;
        sw.gameObject.AddComponent<UIButtonFX>();
        var t = Text(sw, "HUD_Label", value ? "ON" : "OFF", 26, Color.white, TextAlignmentOptions.Center, true);
        SetRT(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0, 3), Vector2.zero);

        var comp = sw.gameObject.AddComponent<UIOnOffSwitch>();
        var so = new SerializedObject(comp);
        so.FindProperty("background").objectReferenceValue = img;
        so.FindProperty("label").objectReferenceValue = t;
        so.FindProperty("onSprite").objectReferenceValue = onS;
        so.FindProperty("offSprite").objectReferenceValue = offS;
        so.ApplyModifiedPropertiesWithoutUndo();
        return comp;
    }

    static Button ActionButton(RectTransform frame, string name, string label, Sprite s, Vector2 pos, Vector2 size, float fontSize)
    {
        var b = NewUI(name, frame);
        SetRT(b, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), pos, size);
        var img = Img(b, s, Color.white, true);
        var btn = b.gameObject.AddComponent<Button>(); btn.targetGraphic = img;
        b.gameObject.AddComponent<UIButtonFX>();
        var t = Text(b, "HUD_Label", label, fontSize, Color.white, TextAlignmentOptions.Center, true);
        SetRT(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0, 4), Vector2.zero);
        return btn;
    }

    // ==================================================================== generated sprites
    // 톱니바퀴 아이콘과 슬라이더 손잡이를 코드로 그려서 PNG 로 저장 (이미 있으면 건너뜀)
    static void CreateGeneratedSprites()
    {
        bool changed = false;
        if (!File.Exists(GEAR_PATH)) { WritePng(GEAR_PATH, DrawGear(128)); changed = true; }
        if (!File.Exists(KNOB_PATH)) { WritePng(KNOB_PATH, DrawKnob(64)); changed = true; }
        if (!changed) return;

        AssetDatabase.Refresh();
        foreach (var p in new[] { GEAR_PATH, KNOB_PATH })
        {
            var imp = AssetImporter.GetAtPath(p) as TextureImporter;
            if (imp == null) continue;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
    }

    static void WritePng(string path, Texture2D tex)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    static Texture2D NewTex(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var clear = new Color32[size * size];
        tex.SetPixels32(clear);
        return tex;
    }

    // 8개 톱니, 가운데 구멍, 어두운 외곽선 + 흰 몸체 + 아래쪽 그림자
    static Texture2D DrawGear(int size)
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

    static Texture2D DrawKnob(int size)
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

    // ==================================================================== helpers
    static bool LoadSprites()
    {
        sCard = Load(HUD + "UI_Card.png"); sBarBg = Load(HUD + "UI_BarBg.png"); sBarFill = Load(HUD + "UI_BarFill.png");
        sGreen = Load(HUD + "UI_Button_Green.png"); sRed = Load(HUD + "UI_Button_Red.png");
        sFrame = Load(UI + "UI_Frame_Empty.png");
        sGear = Load(GEAR_PATH); sKnob = Load(KNOB_PATH);
        return sCard && sBarBg && sBarFill && sGreen && sRed && sFrame && sGear && sKnob;
    }

    static Sprite Load(string path)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) Debug.LogError("[Settings] 스프라이트를 찾지 못했습니다: " + path + " (Texture Type 이 Sprite 인지 확인)");
        return s;
    }

    static RectTransform NewUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, name);
        go.layer = LayerMask.NameToLayer("UI");
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    static void SetRT(RectTransform rt, Vector2 amin, Vector2 amax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = amin; rt.anchorMax = amax; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
    }

    static Image Img(RectTransform rt, Sprite s, Color c, bool raycast)
    {
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = s; im.color = c; im.raycastTarget = raycast;
        if (s != null && s.border != Vector4.zero) im.type = Image.Type.Sliced;
        return im;
    }

    static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color col, TextAlignmentOptions align, bool bold)
    {
        var rt = NewUI(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.raycastTarget = false;
        t.enableAutoSizing = false;
        t.fontSize = size; t.color = col; t.alignment = align;
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        return t;
    }

    static void SetColors(Selectable s, Color highlighted, Color pressed, Color disabled)
    {
        var cb = s.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = highlighted;
        cb.selectedColor = Color.white;
        cb.pressedColor = pressed;
        cb.disabledColor = disabled;
        cb.fadeDuration = 0.08f;
        s.colors = cb;
    }
}
#endif
