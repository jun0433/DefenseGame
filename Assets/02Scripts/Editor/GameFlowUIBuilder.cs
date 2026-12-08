#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// 메뉴: Tools > DefenseGame > Add Game Loop UI
/// 열려 있는 MainScene 의 Canvas 에 반복 플레이용 UI 를 추가하고 스크립트 참조/버튼 OnClick 까지 연결합니다.
///   - 타이틀 화면 (PLAY / QUIT, 최고 기록)
///   - 상단 가운데 일시정지 / 2배속 버튼, 다음 웨이브 카운트다운
///   - 일시정지 메뉴 (RESUME / RESTART / TITLE)
///   - 결과 화면 (VICTORY / GAME OVER, 기록, RETRY / TITLE)
///   - Lv3 → Lv4 강화 갈래 선택 창 (UIPopupTower 에 연결)
/// 기존 오브젝트는 지우지 않습니다. 실행 후 Ctrl+Z 한 번으로 되돌릴 수 있고, 씬을 저장해야 반영됩니다.
/// </summary>
public static class GameFlowUIBuilder
{
    const string HUD = "Assets/Textures/UI/HUD/";
    const string UI = "Assets/Textures/UI/";
    const string MARK = "GameFlowUI";

    static readonly Color Yellow = new Color32(255, 226, 90, 255);
    static readonly Color GoldCol = new Color32(255, 230, 110, 255);
    static readonly Color LabelCol = new Color32(185, 200, 210, 255);

    static TMP_FontAsset font;
    static Sprite sCard, sGreen, sRed, sFrame, sGold;

    [MenuItem("Tools/DefenseGame/Add Game Loop UI (Title, Pause, Speed, Result, Upgrade Choice)")]
    public static void Apply()
    {
        var canvasGO = GameObject.Find("Canvas");
        if (canvasGO == null) { Debug.LogError("[GameLoop] Canvas 를 찾지 못했습니다. MainScene 을 열고 실행하세요."); return; }
        var canvas = canvasGO.transform;
        if (Find(canvas, MARK) != null)
        {
            EditorUtility.DisplayDialog("Game Loop UI", "이미 추가된 씬입니다.\n다시 만들려면 Canvas 아래 GameFlowUI, UI_Title, UI_Pause, UI_Result, UI_BranchChoice 를 지운 뒤 실행하세요.", "OK");
            return;
        }

        sCard = Load(HUD + "UI_Card.png"); sGreen = Load(HUD + "UI_Button_Green.png"); sRed = Load(HUD + "UI_Button_Red.png");
        sFrame = Load(UI + "UI_Frame_Empty.png"); sGold = Load(UI + "UI_Gold.png");

        var anyText = canvasGO.GetComponentInChildren<TextMeshProUGUI>(true);
        font = anyText != null ? anyText.font : TMP_Settings.defaultFontAsset;

        Undo.SetCurrentGroupName("Add Game Loop UI");
        int group = Undo.GetCurrentGroup();

        // ================================================================ HUD 추가 (상단 버튼 + 카운트다운)
        var flowRT = NewUI(MARK, canvas);
        Stretch(flowRT);
        var flow = flowRT.gameObject.AddComponent<UIGameFlow>();

        // 일시정지는 버튼 없이 P 키로만 (플레이 테스트 피드백)
        var topBar = NewUI("GameFlow_TopBar", flowRT);
        SetRT(topBar, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(150, 90));
        var speedBtn = MakeButton(topBar, "Btn_Speed", "x1", sCard, Vector2.zero, new Vector2(130, 90), 40);
        var speedLabel = speedBtn.GetComponentInChildren<TextMeshProUGUI>();
        UnityEditor.Events.UnityEventTools.AddPersistentListener(speedBtn.onClick, new UnityAction(flow.OnClickSpeed));

        var countdown = NewUI("GameFlow_Countdown", flowRT);
        SetRT(countdown, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -132), new Vector2(560, 84));
        Img(countdown, sCard, Color.white, false);
        var countdownText = Text(countdown, "Text", "NEXT WAVE IN 5", 44, Yellow, TextAlignmentOptions.Center, true);
        Stretch(countdownText.rectTransform);
        countdown.gameObject.SetActive(false);

        // ================================================================ 강화 갈래 선택
        var branchRT = Overlay(canvas, "UI_BranchChoice", 0.55f);
        var branch = branchRT.gameObject.AddComponent<UIBranchChoice>();
        var bwin = Window(branchRT, new Vector2(1000, 600));
        var btitle = Text(bwin, "Title", "CHOOSE UPGRADE", 48, Yellow, TextAlignmentOptions.Center, true);
        SetRT(btitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(0, 60));
        var cards = new UIBranchChoice.Card[2];
        for (int i = 0; i < 2; ++i) cards[i] = BranchCard(bwin, i, new Vector2(i == 0 ? -235 : 235, 10));
        var cancel = MakeButton(bwin, "Btn_Cancel", "CANCEL", sRed, new Vector2(0, -238), new Vector2(260, 76), 30);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(cancel.onClick, new UnityAction(branch.Hide));

        // ================================================================ 일시정지
        var pauseRT = Overlay(canvas, "UI_Pause", 0.6f);
        var pwin = Window(pauseRT, new Vector2(580, 560));
        var ptitle = Text(pwin, "Title", "PAUSED", 64, Yellow, TextAlignmentOptions.Center, true);
        SetRT(ptitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(0, 80));
        var resume = MakeButton(pwin, "Btn_Resume", "RESUME", sGreen, new Vector2(0, 50), new Vector2(420, 100), 38);
        var restart = MakeButton(pwin, "Btn_Restart", "RESTART", sCard, new Vector2(0, -70), new Vector2(420, 100), 38);
        var ptitleBtn = MakeButton(pwin, "Btn_Title", "TITLE", sRed, new Vector2(0, -190), new Vector2(420, 100), 38);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(resume.onClick, new UnityAction(flow.OnClickResume));
        UnityEditor.Events.UnityEventTools.AddPersistentListener(restart.onClick, new UnityAction(flow.OnClickRestart));
        UnityEditor.Events.UnityEventTools.AddPersistentListener(ptitleBtn.onClick, new UnityAction(flow.OnClickTitle));

        // ================================================================ 결과 화면
        var resultRT = Overlay(canvas, "UI_Result", 0.7f);
        var rwin = Window(resultRT, new Vector2(820, 660));
        var rtitle = Text(rwin, "Title", "GAME OVER", 96, Yellow, TextAlignmentOptions.Center, true);
        SetRT(rtitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(0, 120));
        var rstats = Text(rwin, "Stats", "WAVES CLEARED  0 / 40", 34, Color.white, TextAlignmentOptions.TopLeft, false);
        SetRT(rstats.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(660, 220));
        rstats.textWrappingMode = TextWrappingModes.Normal;
        rstats.lineSpacing = 18;
        var retry = MakeButton(rwin, "Btn_Retry", "RETRY", sGreen, new Vector2(-180, -230), new Vector2(320, 110), 40);
        var rtitleBtn = MakeButton(rwin, "Btn_Title", "TITLE", sRed, new Vector2(180, -230), new Vector2(320, 110), 40);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(retry.onClick, new UnityAction(flow.OnClickRestart));
        UnityEditor.Events.UnityEventTools.AddPersistentListener(rtitleBtn.onClick, new UnityAction(flow.OnClickTitle));

        // ================================================================ 타이틀 (가장 위)
        var titleRT = Overlay(canvas, "UI_Title", 0.86f);
        var title = titleRT.gameObject.AddComponent<UITitleScreen>();
        var tname = Text(titleRT, "GameTitle", "DEFENSE GAME", 130, Yellow, TextAlignmentOptions.Center, true);
        SetRT(tname.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 230), new Vector2(1400, 170));
        var best = Text(titleRT, "BestWave", "SURVIVE 40 WAVES", 38, LabelCol, TextAlignmentOptions.Center, false);
        SetRT(best.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 110), new Vector2(1000, 60));
        var play = MakeButton(titleRT, "Btn_Play", "PLAY", sGreen, new Vector2(0, -40), new Vector2(460, 130), 56);
        var quit = MakeButton(titleRT, "Btn_Quit", "QUIT", sRed, new Vector2(0, -200), new Vector2(460, 100), 40);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(play.onClick, new UnityAction(title.OnClickPlay));
        UnityEditor.Events.UnityEventTools.AddPersistentListener(quit.onClick, new UnityAction(title.OnClickQuit));
        var hint = Text(titleRT, "Hint", "P  Pause      F  Speed x2      Space  Next wave", 28, LabelCol, TextAlignmentOptions.Center, false);
        SetRT(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(1200, 40));

        // ================================================================ 참조 연결
        var so = new SerializedObject(flow);
        so.FindProperty("speedLabel").objectReferenceValue = speedLabel;
        var startBtn = Find(canvas, "StartWaveBtn");
        var startLabel = startBtn != null ? Find(startBtn, "HUD_Label") : null;
        if (startLabel == null && startBtn != null)
        {
            var t = startBtn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (t != null) startLabel = t.transform;
        }
        so.FindProperty("startLabel").objectReferenceValue = startLabel != null ? startLabel.GetComponent<TextMeshProUGUI>() : null;
        so.FindProperty("countdownRoot").objectReferenceValue = countdown.gameObject;
        so.FindProperty("countdownText").objectReferenceValue = countdownText;
        so.FindProperty("pausePanel").objectReferenceValue = pauseRT.gameObject;
        so.FindProperty("resultPanel").objectReferenceValue = resultRT.gameObject;
        so.FindProperty("resultTitle").objectReferenceValue = rtitle;
        so.FindProperty("resultStats").objectReferenceValue = rstats;
        var hide = so.FindProperty("hideOnTitle");
        var hideList = new System.Collections.Generic.List<GameObject> { topBar.gameObject };
        foreach (var n in new[] { "PanelStage", "PanelBuildTower" })
        {
            var t = Find(canvas, n);
            if (t != null) hideList.Add(t.gameObject);
        }
        hide.arraySize = hideList.Count;
        for (int i = 0; i < hideList.Count; ++i) hide.GetArrayElementAtIndex(i).objectReferenceValue = hideList[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        var so2 = new SerializedObject(title);
        so2.FindProperty("root").objectReferenceValue = titleRT.gameObject;
        so2.FindProperty("bestWaveText").objectReferenceValue = best;
        so2.ApplyModifiedPropertiesWithoutUndo();

        var so3 = new SerializedObject(branch);
        so3.FindProperty("titleText").objectReferenceValue = btitle;
        var cardsProp = so3.FindProperty("cards");
        cardsProp.arraySize = cards.Length;
        for (int i = 0; i < cards.Length; ++i)
        {
            var c = cardsProp.GetArrayElementAtIndex(i);
            c.FindPropertyRelative("button").objectReferenceValue = cards[i].button;
            c.FindPropertyRelative("nameText").objectReferenceValue = cards[i].nameText;
            c.FindPropertyRelative("descText").objectReferenceValue = cards[i].descText;
            c.FindPropertyRelative("costText").objectReferenceValue = cards[i].costText;
            c.FindPropertyRelative("colorBar").objectReferenceValue = cards[i].colorBar;
        }
        so3.ApplyModifiedPropertiesWithoutUndo();

        var popup = Object.FindAnyObjectByType<UIPopupTower>(FindObjectsInactive.Include);
        if (popup != null)
        {
            var so4 = new SerializedObject(popup);
            so4.FindProperty("branchChoice").objectReferenceValue = branch;
            so4.ApplyModifiedProperties();
        }
        else Debug.LogWarning("[GameLoop] UIPopupTower 를 찾지 못해 갈래 선택 창을 연결하지 못했습니다. (갈래는 첫 번째로 자동 선택됨)");

        // 웨이브 바의 칸 구분선(예전 5웨이브 기준)은 40웨이브에서는 의미가 없으므로 제거
        var waveCard = Find(canvas, "HUD_Card_Wave");
        if (waveCard != null)
        {
            var segs = new System.Collections.Generic.List<GameObject>();
            foreach (var t in waveCard.GetComponentsInChildren<Transform>(true))
                if (t.name == "HUD_Seg") segs.Add(t.gameObject);
            foreach (var go in segs) Undo.DestroyObjectImmediate(go);
        }

        AddTowerPanelCloseButton(canvas);
        ApplyBalanceSetup();
        LayoutSpeedAndNextWave(canvas);

        // 처음 상태: 타이틀만 보이고 나머지 창은 꺼짐
        branchRT.gameObject.SetActive(false);
        pauseRT.gameObject.SetActive(false);
        resultRT.gameObject.SetActive(false);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(canvasGO.scene);
        Debug.Log("[GameLoop] 게임 루프 UI 추가 완료. 씬을 저장(Ctrl+S)하세요. 되돌리려면 Ctrl+Z.");
    }

    /// <summary>
    /// 메뉴: Tools > DefenseGame > Update Game Loop UI (v5)
    ///   - (v5) 타워 정보 창에 성격 줄, 환경설정에 언어(한국어/English) 줄, 한글 폰트 설치
    ///   - (v4) 보스 전용 이미지 가져오기 (Import Boss Sprites)
    /// 이미 Add Game Loop UI 를 실행한 씬에 플레이 테스트 피드백을 반영 (여러 번 실행해도 안전):
    ///   - (v3) 2배속 버튼을 START 버튼 바로 위로, 다음 웨이브 마릿수 글자를 칸 안으로
    ///   - 일시정지 버튼 제거 (P 키는 유지), 2배속 버튼 가운데로
    ///   - 타워 정보 창에 닫기(X) 버튼 추가
    ///   - WaveSystem 에 WaveDatabase 연결, 시작 골드 설정
    /// </summary>
    [MenuItem("Tools/DefenseGame/Update Game Loop UI (v5)")]
    public static void UpdateV2()
    {
        var canvasGO = GameObject.Find("Canvas");
        if (canvasGO == null) { Debug.LogError("[GameLoop] Canvas 를 찾지 못했습니다. MainScene 을 열고 실행하세요."); return; }
        var canvas = canvasGO.transform;
        if (Find(canvas, MARK) == null)
        {
            EditorUtility.DisplayDialog("Game Loop UI", "먼저 Tools > DefenseGame > Add Game Loop UI 를 실행하세요.", "OK");
            return;
        }

        sCard = Load(HUD + "UI_Card.png"); sRed = Load(HUD + "UI_Button_Red.png");
        var anyText = canvasGO.GetComponentInChildren<TextMeshProUGUI>(true);
        font = anyText != null ? anyText.font : TMP_Settings.defaultFontAsset;

        Undo.SetCurrentGroupName("Update Game Loop UI v2");
        int group = Undo.GetCurrentGroup();

        var pause = Find(canvas, "Btn_Pause");
        if (pause != null) Undo.DestroyObjectImmediate(pause.gameObject);
        var speed = Find(canvas, "Btn_Speed") as RectTransform;
        if (speed != null) { Undo.RecordObject(speed, "speed"); speed.anchoredPosition = Vector2.zero; }
        var topBar = Find(canvas, "GameFlow_TopBar") as RectTransform;
        if (topBar != null) { Undo.RecordObject(topBar, "top"); topBar.sizeDelta = new Vector2(150, 90); }

        AddTowerPanelCloseButton(canvas);
        ApplyBalanceSetup();
        LayoutSpeedAndNextWave(canvas);
        AddPersonalityText();
        SettingsUIBuilder.AddLanguageRow();

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(canvasGO.scene);
        BossSpriteImporter.Import();
        bool fontOk = KoreanFontInstaller.Install();
        Debug.Log("[GameLoop] v5 적용 완료 (타워 성격 표시, 언어 설정, 보스 이미지, 배속 버튼 위치, 타워 창 닫기 버튼, 웨이브 데이터 연결). 씬을 저장(Ctrl+S)하세요."
                  + (fontOk ? "" : "\n한글 폰트 설치는 실패했습니다. Console 의 안내를 보고 Tools > DefenseGame > Install Korean Font 를 다시 실행하세요."));
    }

    // 2배속 버튼을 왼쪽 패널의 START 버튼 바로 위로 옮기고,
    // 다음 웨이브 마릿수 글자를 아이콘 오른쪽(패널 밖으로 넘침)에서 "NEXT WAVE" 제목 줄 오른쪽으로 옮김
    static void LayoutSpeedAndNextWave(Transform canvas)
    {
        var start = Find(canvas, "StartWaveBtn") as RectTransform;
        var speed = Find(canvas, "Btn_Speed") as RectTransform;
        if (start != null && speed != null && start.parent != null)
        {
            var panel = start.parent;
            Undo.SetTransformParent(speed, panel, "speed");
            Undo.RecordObject(speed, "speed");
            float startTop = start.anchoredPosition.y + start.sizeDelta.y;   // START 버튼 위쪽 끝 (패널 아래 기준)
            SetRT(speed, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, startTop + 12), new Vector2(start.sizeDelta.x, 72));
            speed.localScale = Vector3.one;
            var label = speed.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) { Undo.RecordObject(label, "speedLabel"); label.fontSize = 36; label.enableAutoSizing = false; }

            // 비어 있는 상단 버튼 줄 제거
            var topBar = Find(canvas, "GameFlow_TopBar");
            if (topBar != null && topBar.childCount == 0) Undo.DestroyObjectImmediate(topBar.gameObject);
        }

        var count = Find(canvas, "HUD_Count") as RectTransform;
        var next = Find(canvas, "HUD_NextWave");
        if (count != null && next != null)
        {
            Undo.RecordObject(count, "count");
            // 제목 줄(높이 30) 오른쪽 끝에 오른쪽 정렬, 폭은 패널 안쪽
            SetRT(count, new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-26, 2), new Vector2(-200, 34));
            var t = count.GetComponent<TextMeshProUGUI>();
            if (t != null)
            {
                Undo.RecordObject(t, "countText");
                t.alignment = TextAlignmentOptions.Right;
                t.fontSize = 28;
                t.fontSizeMax = 28; t.fontSizeMin = 14; t.enableAutoSizing = true;
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.overflowMode = TextOverflowModes.Truncate;
            }
        }
    }

    // 타워 정보 창: 레벨 줄을 조금 올리고 그 아래에 성격 줄 추가 (UIPopupTower.textPersonality)
    static void AddPersonalityText()
    {
        var popup = Object.FindAnyObjectByType<UIPopupTower>(FindObjectsInactive.Include);
        if (popup == null) { Debug.LogWarning("[GameLoop] UIPopupTower 를 찾지 못해 성격 줄을 만들지 못했습니다."); return; }
        var so = new SerializedObject(popup);
        var prop = so.FindProperty("textPersonality");
        if (prop == null || prop.objectReferenceValue != null) return;

        var panel = (RectTransform)popup.transform;
        var lv = Find(panel, "Level_Text") as RectTransform;
        if (lv != null)
        {
            Undo.RecordObject(lv, "lv");
            // 오른쪽 끝(닫기 버튼 앞)까지 넓게
            SetRT(lv, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(150, -86), new Vector2(-214, 40));
        }

        var go = new GameObject("HUD_Personality", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "personality");
        go.layer = LayerMask.NameToLayer("UI");
        var rt = (RectTransform)go.transform;
        rt.SetParent(panel, false);
        SetRT(rt, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(150, -124), new Vector2(-164, 34));
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = "Steady";
        t.fontSize = 22; t.fontSizeMax = 22; t.fontSizeMin = 11; t.enableAutoSizing = true;
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.Left;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Truncate;
        t.raycastTarget = false;
        t.richText = true;

        prop.objectReferenceValue = t;
        so.ApplyModifiedProperties();
    }

    const string WaveDatabasePath = "Assets/06Database/WaveDatabase.asset";
    const int StartGold = 120;   // MainScene 의 PlayerGold 와 같은 값

    // 타워 정보 창 오른쪽 위에 X 버튼 (UIPopupTower.OffPopup)
    static void AddTowerPanelCloseButton(Transform canvas)
    {
        var popup = Object.FindAnyObjectByType<UIPopupTower>(FindObjectsInactive.Include);
        if (popup == null) { Debug.LogWarning("[GameLoop] UIPopupTower 를 찾지 못해 닫기 버튼을 만들지 못했습니다."); return; }
        var panel = (RectTransform)popup.transform;
        if (Find(panel, "Btn_Close") != null) return;

        var close = MakeButton(panel, "Btn_Close", "X", sRed != null ? sRed : sCard, Vector2.zero, new Vector2(64, 64), 34);
        SetRT((RectTransform)close.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-10, -10), new Vector2(64, 64));
        UnityEditor.Events.UnityEventTools.AddPersistentListener(close.onClick, new UnityAction(popup.OffPopup));
    }

    // WaveSystem 에 40웨이브 데이터 연결 + 시작 골드
    static void ApplyBalanceSetup()
    {
        var waveSystem = Object.FindAnyObjectByType<WaveSystem>(FindObjectsInactive.Include);
        var db = AssetDatabase.LoadAssetAtPath<WaveDatabaseSO>(WaveDatabasePath);
        if (waveSystem != null && db != null)
        {
            var so = new SerializedObject(waveSystem);
            so.FindProperty("waveDatabase").objectReferenceValue = db;
            so.ApplyModifiedProperties();
        }
        else Debug.LogWarning("[GameLoop] WaveSystem 또는 " + WaveDatabasePath + " 를 찾지 못했습니다.");

        var gold = Object.FindAnyObjectByType<PlayerGold>(FindObjectsInactive.Include);
        if (gold != null)
        {
            var so = new SerializedObject(gold);
            so.FindProperty("currentGold").intValue = StartGold;
            so.ApplyModifiedProperties();
        }
    }

    // ==================================================================== parts
    static UIBranchChoice.Card BranchCard(RectTransform parent, int index, Vector2 pos)
    {
        var rt = NewUI("Card" + index, parent);
        SetRT(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(440, 380));
        var img = Img(rt, sCard, Color.white, true);
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        AddFX(rt.gameObject);

        var bar = NewUI("ColorBar", rt);
        SetRT(bar, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(-40, 12));
        var barImg = Img(bar, null, Yellow, false);

        var name = Text(rt, "Name", "Branch", 42, Color.white, TextAlignmentOptions.Center, true);
        SetRT(name.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(-30, 56));

        var desc = Text(rt, "Desc", "Description", 28, LabelCol, TextAlignmentOptions.Top, false);
        SetRT(desc.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(-60, -200));
        desc.textWrappingMode = TextWrappingModes.Normal;

        var costRow = NewUI("Cost", rt);
        SetRT(costRow, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(240, 60));
        var icon = NewUI("GoldIcon", costRow);
        SetRT(icon, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(50, 50));
        var iconImg = Img(icon, sGold, Color.white, false); iconImg.preserveAspect = true;
        var cost = Text(costRow, "Value", "300", 40, GoldCol, TextAlignmentOptions.Left, true);
        SetRT(cost.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(40, 0), new Vector2(-80, 0));

        return new UIBranchChoice.Card { button = btn, nameText = name, descText = desc, costText = cost, colorBar = barImg };
    }

    // 화면 전체를 덮는 반투명 배경 (뒤쪽 UI 클릭을 막음)
    static RectTransform Overlay(Transform canvas, string name, float alpha)
    {
        var rt = NewUI(name, canvas);
        Stretch(rt);
        Img(rt, null, new Color(0.03f, 0.04f, 0.06f, alpha), true);
        return rt;
    }

    static RectTransform Window(RectTransform parent, Vector2 size)
    {
        var rt = NewUI("Window", parent);
        SetRT(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
        Img(rt, sFrame != null ? sFrame : sCard, Color.white, true);
        return rt;
    }

    static Button MakeButton(RectTransform parent, string name, string label, Sprite sprite, Vector2 pos, Vector2 size, float fontSize)
    {
        var rt = NewUI(name, parent);
        SetRT(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        var img = Img(rt, sprite, Color.white, true);
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var t = Text(rt, "Label", label, fontSize, Color.white, TextAlignmentOptions.Center, true);
        Stretch(t.rectTransform);
        t.rectTransform.anchoredPosition = new Vector2(0, 3);
        AddFX(rt.gameObject);
        return btn;
    }

    // ==================================================================== helpers
    static Sprite Load(string path)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) Debug.LogWarning("[GameLoop] 스프라이트를 찾지 못했습니다 (단색으로 대체): " + path);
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

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero; rt.sizeDelta = Vector2.zero;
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

    static void AddFX(GameObject go)
    {
        if (go.GetComponent<UIButtonFX>() == null) go.AddComponent<UIButtonFX>();
    }
}
#endif
