#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 메뉴: Tools > DefenseGame > Apply HUD Layout
/// 열려 있는 MainScene 의 Canvas 를 새 HUD 레이아웃으로 재배치합니다.
/// - 기존 오브젝트(PanelStage, PanelBuildTower, PanelTower, StartWaveBtn ...)는 지우지 않고 옮기기만 하므로
///   Inspector 에 연결된 참조와 버튼 OnClick 은 그대로 유지됩니다.
/// - 실행 후 Ctrl+Z 한 번으로 되돌릴 수 있습니다. (씬을 저장해야 반영)
/// </summary>
public static class UILayoutBuilder
{
    const string HUD = "Assets/Textures/UI/HUD/";
    const string UI = "Assets/Textures/UI/";
    const string MARK = "HUD_Background";

    static readonly Color LabelCol = new Color32(185, 200, 210, 255);
    static readonly Color Yellow = new Color32(255, 226, 90, 255);
    static readonly Color GoldCol = new Color32(255, 230, 110, 255);

    static TMP_FontAsset font;
    static Sprite sCard, sBarBg, sBarFill, sGreen, sRed, sRing, sFrameEmpty, sTowerBorder, sGold, sBG;

    [MenuItem("Tools/DefenseGame/Apply HUD Layout")]
    public static void Apply()
    {
        if (GameObject.Find(MARK) != null)
        {
            EditorUtility.DisplayDialog("HUD Layout", "이미 적용된 씬입니다.\n다시 적용하려면 씬을 이전 상태로 되돌린 뒤 실행하세요.", "OK");
            return;
        }
        var canvasGO = GameObject.Find("Canvas");
        if (canvasGO == null) { Debug.LogError("[HUD] Canvas 를 찾지 못했습니다. MainScene 을 열고 실행하세요."); return; }

        if (!LoadSprites()) return;

        Undo.SetCurrentGroupName("Apply HUD Layout");
        int group = Undo.GetCurrentGroup();

        var canvas = canvasGO.transform;
        var panelStage = Find(canvas, "PanelStage");
        var panelBuild = Find(canvas, "PanelBuildTower");
        var panelTower = Find(canvas, "PanelTower");
        var startBtn = Find(canvas, "StartWaveBtn");
        if (panelStage == null || panelBuild == null || panelTower == null || startBtn == null)
        {
            Debug.LogError("[HUD] PanelStage / PanelBuildTower / PanelTower / StartWaveBtn 중 하나를 찾지 못했습니다.");
            return;
        }
        var anyText = canvasGO.GetComponentInChildren<TextMeshProUGUI>(true);
        font = anyText != null ? anyText.font : TMP_Settings.defaultFontAsset;

        var playerHP = Object.FindAnyObjectByType<PlayerHP>(FindObjectsInactive.Include);
        var playerGold = Object.FindAnyObjectByType<PlayerGold>(FindObjectsInactive.Include);
        var waveSystem = Object.FindAnyObjectByType<WaveSystem>(FindObjectsInactive.Include);
        var enemySpawner = Object.FindAnyObjectByType<EnemySpawner>(FindObjectsInactive.Include);

        // ---------------------------------------------------------------- Camera + Background
        var cam = Camera.main;
        if (cam != null)
        {
            Undo.RecordObject(cam.transform, "cam"); Undo.RecordObject(cam, "cam");
            var p = cam.transform.position; p.x = 0.5f; p.y = 0f; cam.transform.position = p;  // 맵 중앙 (x -5~6, y -5~5)
            cam.orthographicSize = 5.4f;                                                       // 위아래 테두리 여유
        }
        var bg = new GameObject(MARK);
        Undo.RegisterCreatedObjectUndo(bg, "bg");
        bg.transform.position = new Vector3(0.5f, 0f, 5f);
        var bgsr = bg.AddComponent<SpriteRenderer>();
        bgsr.sprite = sBG; bgsr.sortingOrder = -100;

        // ---------------------------------------------------------------- Left panel (status)
        var ls = (RectTransform)panelStage;
        Undo.RecordObject(ls, "ls");
        SetRT(ls, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -24), new Vector2(362, -48));
        StyleImage(ls.GetComponent<Image>(), sFrameEmpty, Color.white);

        Title(ls, "STATUS");

        var hpCard = Card(ls, "HUD_Card_HP", -100, 128);
        var hpFill = StatCard(hpCard, "HP", Find(panelStage, "PlayerHP"), Find(panelStage, "PlayerHP_Text"), true, new Color32(232, 72, 72, 255), 0);
        var goldCard = Card(ls, "HUD_Card_Gold", -242, 100);
        StatCard(goldCard, "GOLD", Find(panelStage, "PlayerGold"), Find(panelStage, "PlayerGold_Text"), false, Color.white, 0);
        var goldText = Find(goldCard, "PlayerGold_Text").GetComponent<TextMeshProUGUI>();
        goldText.color = GoldCol;
        int waveCount = 0;
        if (waveSystem != null) { var so = new SerializedObject(waveSystem); var w = so.FindProperty("waves"); if (w != null) waveCount = w.arraySize; }
        var waveCard = Card(ls, "HUD_Card_Wave", -356, 128);
        var waveFill = StatCard(waveCard, "WAVE", Find(panelStage, "Wave"), Find(panelStage, "Wave_Text"), true, new Color32(90, 200, 110, 255), waveCount);
        var enemyCard = Card(ls, "HUD_Card_Enemy", -498, 128);
        var enemyFill = StatCard(enemyCard, "ENEMY", Find(panelStage, "Enemy"), Find(panelStage, "Enemy_Text"), true, new Color32(240, 160, 60, 255), 0);

        // Next wave preview
        var next = NewUI("HUD_NextWave", ls);
        SetRT(next, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -642), new Vector2(0, 130));
        var nl = Text(next, "HUD_Label", "NEXT WAVE", 22, LabelCol, TextAlignmentOptions.Left, false);
        SetRT(nl.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, 0), new Vector2(300, 30));
        var icons = new List<Image>();
        for (int i = 0; i < 3; ++i)
        {
            var slot = NewUI("HUD_Slot" + i, next);
            SetRT(slot, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(22 + i * 90, -38), new Vector2(82, 82));
            Img(slot, sTowerBorder, Color.white, false);
            var ic = NewUI("Icon", slot);
            SetRT(ic, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24, -24));
            var im = Img(ic, null, Color.white, false); im.preserveAspect = true;
            icons.Add(im);
        }
        var nc = Text(next, "HUD_Count", "x10", 34, Color.white, TextAlignmentOptions.Left, true);
        SetRT(nc.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(22 + 3 * 90, -79), new Vector2(80, 50));

        // Start wave button -> bottom of left panel
        var sb = (RectTransform)startBtn;
        Undo.SetTransformParent(sb, ls, "sb");
        Undo.RecordObject(sb, "sb");
        SetRT(sb, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(-56, 110));
        sb.localScale = Vector3.one;
        StyleImage(sb.GetComponent<Image>(), sGreen, Color.white);
        var sbIcon = Find(sb, "Icon");
        if (sbIcon != null)
        {
            Undo.RecordObject(sbIcon, "sbi");
            SetRT((RectTransform)sbIcon, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(54, 2), new Vector2(62, 62));
            var ii = sbIcon.GetComponent<Image>(); if (ii != null) { Undo.RecordObject(ii, "ii"); ii.preserveAspect = true; ii.raycastTarget = false; }
        }
        var sbl = Text(sb, "HUD_Label", "START WAVE", 34, Color.white, TextAlignmentOptions.Center, true);
        SetRT(sbl.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(40, 4), new Vector2(-80, 0));
        var glowRT = NewUI("HUD_Glow", sb);
        SetRT(glowRT, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18, 18));
        var glow = Img(glowRT, sRing, new Color(1, 1, 1, 0), false); glow.type = Image.Type.Sliced;
        AddFX(sb.gameObject);

        // ---------------------------------------------------------------- Right panel (shop + info)
        var rs = (RectTransform)panelBuild;
        foreach (var lg in rs.GetComponents<LayoutGroup>()) Undo.DestroyObjectImmediate(lg);
        foreach (var f in rs.GetComponents<ContentSizeFitter>()) Undo.DestroyObjectImmediate(f);
        Undo.RecordObject(rs, "rs");
        SetRT(rs, new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(362, -48));
        StyleImage(rs.GetComponent<Image>(), sFrameEmpty, Color.white);
        Title(rs, "TOWERS");

        string[] btnNames = { "Tower01CannonBtn", "Tower02LaserBtn", "Tower03SlowBtn", "Tower04BuffBtn" };
        string[] names = { "CANNON", "LASER", "SLOW", "BUFF" };
        string[] descs = { "Single target", "Piercing beam", "Slows enemies", "Boosts nearby towers" };
        string[] assets = { "Tower_01_Cannon", "Tower_02_Laser", "Tower_03_Slow", "Tower_04_Buff" };
        for (int i = 0; i < 4; ++i)
        {
            var b = Find(rs, btnNames[i]) as RectTransform;
            if (b == null) { Debug.LogWarning("[HUD] " + btnNames[i] + " 없음"); continue; }
            Undo.RecordObject(b, "b");
            SetRT(b, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -100 - i * 116), new Vector2(326, 104));
            StyleImage(b.GetComponent<Image>(), sCard, Color.white);

            var iconBg = NewUI("HUD_IconBg", b);
            iconBg.SetSiblingIndex(0);
            SetRT(iconBg, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(54, 2), new Vector2(84, 84));
            Img(iconBg, sTowerBorder, Color.white, false);

            var icon = Find(b, "Icon") as RectTransform;
            Image iconImg = null;
            if (icon != null)
            {
                Undo.RecordObject(icon, "ic");
                SetRT(icon, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(54, 2), new Vector2(64, 64));
                iconImg = icon.GetComponent<Image>();
                if (iconImg != null) { Undo.RecordObject(iconImg, "ici"); iconImg.preserveAspect = true; iconImg.raycastTarget = false; }
            }
            var nm = Text(b, "HUD_Name", names[i], 28, Color.white, TextAlignmentOptions.Left, true);
            SetRT(nm.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(110, -10), new Vector2(206, 36));
            var ds = Text(b, "HUD_Desc", descs[i], 18, LabelCol, TextAlignmentOptions.Left, false);
            SetRT(ds.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(110, -46), new Vector2(206, 24));

            var coin = NewUI("HUD_Coin", b);
            SetRT(coin, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-94, 12), new Vector2(28, 28));
            var ci = Img(coin, sGold, Color.white, false); ci.preserveAspect = true;

            var price = Find(b, "Price");
            TextMeshProUGUI priceT = null;
            if (price != null)
            {
                priceT = price.GetComponent<TextMeshProUGUI>();
                Undo.RecordObject(price, "p");
                SetRT((RectTransform)price, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(-88, 8), new Vector2(80, 36));
                if (priceT != null) StyleText(priceT, 26, GoldCol, TextAlignmentOptions.Left, true);
            }

            var card = Undo.AddComponent<UITowerShopCard>(b.gameObject);
            var cso = new SerializedObject(card);
            cso.FindProperty("towerTemplate").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TowerTemplateSO>("Assets/06Database/" + assets[i] + ".asset");
            cso.FindProperty("playerGold").objectReferenceValue = playerGold;
            cso.FindProperty("icon").objectReferenceValue = iconImg;
            cso.FindProperty("nameText").objectReferenceValue = nm;
            cso.FindProperty("priceText").objectReferenceValue = priceT;
            cso.ApplyModifiedPropertiesWithoutUndo();
            AddFX(b.gameObject);
        }

        // Hint (보이는 건 PanelTower 가 꺼져 있을 때)
        var hint = NewUI("HUD_TowerHint", rs);
        SetRT(hint, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(-36, 420));
        Img(hint, sCard, new Color(1, 1, 1, 0.45f), false).type = Image.Type.Sliced;
        var ht = Text(hint, "HUD_Text", "Click a tower on the map\nto see its stats", 24, LabelCol, TextAlignmentOptions.Center, false);
        SetRT(ht.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        // Tower info (기존 팝업을 오른쪽 아래에 고정)
        var pt = (RectTransform)panelTower;
        Undo.SetTransformParent(pt, rs, "pt");
        Undo.RecordObject(pt, "pt");
        pt.SetAsLastSibling();
        SetRT(pt, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(-36, 420));
        pt.localScale = Vector3.one;
        StyleImage(pt.GetComponent<Image>(), sCard, Color.white);

        var stl = Text(pt, "HUD_Label", "TOWER INFO", 20, LabelCol, TextAlignmentOptions.Left, false);
        SetRT(stl.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -12), new Vector2(280, 28));
        stl.transform.SetSiblingIndex(0);

        var tIconBg = NewUI("HUD_IconBg", pt);
        tIconBg.SetSiblingIndex(1);
        SetRT(tIconBg, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(76, -104), new Vector2(116, 116));
        Img(tIconBg, sTowerBorder, Color.white, false);
        var tImg = Find(pt, "Tower") as RectTransform;
        if (tImg != null)
        {
            Undo.RecordObject(tImg, "ti");
            SetRT(tImg, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(76, -104), new Vector2(88, 59) * 1.3f);
            var tii = tImg.GetComponent<Image>(); if (tii != null) { Undo.RecordObject(tii, "tii"); tii.preserveAspect = true; tii.raycastTarget = false; }
        }
        var popup = panelTower.GetComponent<UIPopupTower>();
        if (popup != null)
        {
            var pso = new SerializedObject(popup);
            var ip = pso.FindProperty("iconScale"); if (ip != null) { ip.floatValue = 1.3f; pso.ApplyModifiedProperties(); }
        }
        var lv = Find(pt, "Level_Text");
        if (lv != null)
        {
            Undo.RecordObject(lv, "lv");
            SetRT((RectTransform)lv, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(150, -104), new Vector2(170, 44));
            StyleText(lv.GetComponent<TextMeshProUGUI>(), 30, Yellow, TextAlignmentOptions.Left, true);
        }
        var statBg = NewUI("HUD_StatBg", pt);
        statBg.SetSiblingIndex(2);
        SetRT(statBg, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -176), new Vector2(-28, 138));
        Img(statBg, sBarBg, new Color(1, 1, 1, 0.7f), false).type = Image.Type.Sliced;
        string[] stats = { "Damage_Text", "Rate_Text", "Range_Text" };
        for (int i = 0; i < stats.Length; ++i)
        {
            var st = Find(pt, stats[i]);
            if (st == null) continue;
            Undo.RecordObject(st, "st");
            SetRT((RectTransform)st, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(30, -200 - i * 42), new Vector2(270, 40));
            StyleText(st.GetComponent<TextMeshProUGUI>(), 24, Color.white, TextAlignmentOptions.Left, false);
        }
        StyleActionButton(Find(pt, "UpgradeBtn") as RectTransform, sGreen, true, "UPGRADE", "UpgradeCostText");
        StyleActionButton(Find(pt, "SellBtn") as RectTransform, sRed, false, "SELL", "SellCostText");

        var hintComp = Undo.AddComponent<UITowerPanelHint>(rs.gameObject);
        var hso = new SerializedObject(hintComp);
        hso.FindProperty("towerPanel").objectReferenceValue = panelTower.gameObject;
        hso.FindProperty("hint").objectReferenceValue = hint.gameObject;
        hso.ApplyModifiedPropertiesWithoutUndo();

        // ---------------------------------------------------------------- Wave banner
        var banner = NewUI("HUD_WaveBanner", canvas);
        SetRT(banner, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(560, 130));
        Img(banner, sFrameEmpty, Color.white, false).type = Image.Type.Sliced;
        var cg = Undo.AddComponent<CanvasGroup>(banner.gameObject);
        cg.blocksRaycasts = false; cg.interactable = false; cg.alpha = 0f;
        var bt = Text(banner, "HUD_Text", "WAVE 1", 72, Yellow, TextAlignmentOptions.Center, true);
        SetRT(bt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0, 4), Vector2.zero);
        banner.gameObject.SetActive(false);

        // System text 를 맵 위쪽 안쪽으로
        var sys = Find(canvas, "TextSystem");
        if (sys != null) { Undo.RecordObject(sys, "sys"); ((RectTransform)sys).anchoredPosition = new Vector2(0, -60); }

        // ---------------------------------------------------------------- Controller
        var hud = Undo.AddComponent<UIHUDController>(canvasGO);
        var so2 = new SerializedObject(hud);
        so2.FindProperty("playerHP").objectReferenceValue = playerHP;
        so2.FindProperty("playerGold").objectReferenceValue = playerGold;
        so2.FindProperty("waveSystem").objectReferenceValue = waveSystem;
        so2.FindProperty("enemySpawner").objectReferenceValue = enemySpawner;
        so2.FindProperty("hpFill").objectReferenceValue = hpFill;
        so2.FindProperty("waveFill").objectReferenceValue = waveFill;
        so2.FindProperty("enemyFill").objectReferenceValue = enemyFill;
        so2.FindProperty("goldText").objectReferenceValue = goldText.rectTransform;
        so2.FindProperty("hpCard").objectReferenceValue = hpCard;
        so2.FindProperty("waveBanner").objectReferenceValue = cg;
        so2.FindProperty("waveBannerText").objectReferenceValue = bt;
        so2.FindProperty("nextWaveRoot").objectReferenceValue = next.gameObject;
        var arr = so2.FindProperty("nextWaveIcons");
        arr.arraySize = icons.Count;
        for (int i = 0; i < icons.Count; ++i) arr.GetArrayElementAtIndex(i).objectReferenceValue = icons[i];
        so2.FindProperty("nextWaveCountText").objectReferenceValue = nc;
        so2.FindProperty("startGlow").objectReferenceValue = glow;
        so2.ApplyModifiedPropertiesWithoutUndo();

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(canvasGO.scene);
        Debug.Log("[HUD] 레이아웃 적용 완료. 씬을 저장(Ctrl+S)하세요. 되돌리려면 Ctrl+Z.");
    }

    // ==================================================================== helpers
    static bool LoadSprites()
    {
        sCard = Load(HUD + "UI_Card.png"); sBarBg = Load(HUD + "UI_BarBg.png"); sBarFill = Load(HUD + "UI_BarFill.png");
        sGreen = Load(HUD + "UI_Button_Green.png"); sRed = Load(HUD + "UI_Button_Red.png"); sRing = Load(HUD + "UI_Ring.png");
        sFrameEmpty = Load(UI + "UI_Frame_Empty.png"); sTowerBorder = Load(UI + "UI_TowerBorder.png"); sGold = Load(UI + "UI_Gold.png");
        sBG = Load("Assets/Textures/Background/BG_Battlefield.png");
        return sCard && sBarBg && sBarFill && sGreen && sRed && sRing && sFrameEmpty && sTowerBorder && sGold && sBG;
    }

    static Sprite Load(string path)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) Debug.LogError("[HUD] 스프라이트를 찾지 못했습니다: " + path + " (Texture Type 이 Sprite 인지 확인)");
        return s;
    }

    static Transform Find(Transform root, string name)
    {
        if (root == null) return null;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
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

    static void StyleImage(Image im, Sprite s, Color c)
    {
        if (im == null) return;
        Undo.RecordObject(im, "img");
        im.sprite = s; im.color = c; im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 1f;
    }

    static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color col, TextAlignmentOptions align, bool bold)
    {
        var rt = NewUI(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.raycastTarget = false;
        StyleText(t, size, col, align, bold, false);
        return t;
    }

    static void StyleText(TextMeshProUGUI t, float size, Color col, TextAlignmentOptions align, bool bold, bool record = true)
    {
        if (t == null) return;
        if (record) Undo.RecordObject(t, "txt");
        t.enableAutoSizing = false;
        t.fontSize = size; t.color = col; t.alignment = align;
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
    }

    static void Title(RectTransform panel, string text)
    {
        var t = Text(panel, "HUD_Title", text, 40, Yellow, TextAlignmentOptions.Center, true);
        SetRT(t.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(0, 56));
        var line = NewUI("HUD_Divider", panel);
        SetRT(line, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -82), new Vector2(-60, 3));
        Img(line, null, new Color32(110, 125, 135, 255), false);
    }

    static RectTransform Card(RectTransform panel, string name, float y, float h)
    {
        var c = NewUI(name, panel);
        SetRT(c, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, y), new Vector2(326, h));
        Img(c, sCard, Color.white, false);
        return c;
    }

    /// <returns>bar fill RectTransform (bar 없으면 null)</returns>
    static RectTransform StatCard(RectTransform card, string label, Transform icon, Transform value, bool bar, Color barCol, int segments)
    {
        if (icon != null)
        {
            Undo.SetTransformParent(icon, card, "icon");
            Undo.RecordObject(icon, "icon");
            SetRT((RectTransform)icon, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(52, -50), new Vector2(66, 66));
            icon.localScale = Vector3.one;
            var im = icon.GetComponent<Image>();
            if (im != null) { Undo.RecordObject(im, "im"); im.preserveAspect = true; im.color = Color.white; im.raycastTarget = false; }
        }
        var l = Text(card, "HUD_Label", label, 20, LabelCol, TextAlignmentOptions.Left, false);
        SetRT(l.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(100, -24), new Vector2(210, 24));
        if (value != null)
        {
            Undo.SetTransformParent(value, card, "val");
            Undo.RecordObject(value, "val");
            SetRT((RectTransform)value, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(100, -58), new Vector2(216, 46));
            value.localScale = Vector3.one;
            StyleText(value.GetComponent<TextMeshProUGUI>(), 38, Color.white, TextAlignmentOptions.Left, true);
        }
        if (!bar) return null;
        var bg = NewUI("HUD_BarBg", card);
        SetRT(bg, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(100, -100), new Vector2(208, 24));
        Img(bg, sBarBg, Color.white, false);
        var fill = NewUI("HUD_BarFill", bg);
        fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(1, 1); fill.pivot = new Vector2(0, 0.5f);
        fill.offsetMin = new Vector2(3, 3); fill.offsetMax = new Vector2(-3, -3);
        Img(fill, sBarFill, barCol, false);
        for (int i = 1; i < segments; ++i)
        {
            var d = NewUI("HUD_Seg", bg);
            float x = (float)i / segments;
            SetRT(d, new Vector2(x, 0), new Vector2(x, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(3, -6));
            Img(d, null, new Color32(15, 18, 22, 255), false);
        }
        return fill;
    }

    static void StyleActionButton(RectTransform b, Sprite s, bool left, string title, string costName)
    {
        if (b == null) return;
        Undo.RecordObject(b, "ab");
        if (left) SetRT(b, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 16), new Vector2(178, 84));
        else SetRT(b, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-14, 16), new Vector2(114, 84));
        StyleImage(b.GetComponent<Image>(), s, Color.white);
        foreach (var t in b.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            Undo.RecordObject(t.rectTransform, "abt");
            if (t.name == costName)
            {
                SetRT(t.rectTransform, new Vector2(0, 0), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 8), Vector2.zero);
                StyleText(t, 24, GoldCol, TextAlignmentOptions.Center, true);
            }
            else
            {
                SetRT(t.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -4), Vector2.zero);
                StyleText(t, 24, Color.white, TextAlignmentOptions.Center, true);
                t.text = title;
            }
        }
        AddFX(b.gameObject);
    }

    static void AddFX(GameObject go)
    {
        if (go.GetComponent<UIButtonFX>() == null) Undo.AddComponent<UIButtonFX>(go);
    }
}
#endif
