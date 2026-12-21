#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 메뉴: Tools > DefenseGame > Apply Title Screen (Gambler Defense)
/// 1) Tools/ArtGen/TitleScreen/data/*.b64 를 Assets/Textures/Title/ 의 PNG로 풀고
///    Sprite(Single), 밉맵 없음, 무압축으로 가져옵니다 (안개만 Repeat).
/// 2) 열린 씬의 Canvas/UI_Title 을 바꿉니다.
///    - 반투명 검은 배경 대신: 하늘/산/폐허 아치(보라색 소용돌이)/절벽 배경 + 안개 + 불씨
///    - 영웅 4명 (중화기병, 마법사 / 서리 마녀, 사제) 이 양쪽에 서서 숨쉬다 가끔 공격 동작
///    - 글자 제목(GameTitle) 은 숨기고 로고 이미지 (영문/한글, 언어 설정 따라 바뀜) + 뒤 광선
///    - BestWave / PLAY / QUIT 은 Title_Menu 로 묶어 아래쪽으로 옮김 (OnClick 연결은 그대로)
///    - UITitleAnimator 가 움직임을 담당
/// 여러 번 실행해도 됩니다 (이전에 만든 Title_* 오브젝트를 지우고 다시 만듦). 실행 후 씬을 저장하고
/// Assets/Textures/Title 의 PNG 들을 커밋하세요.
/// </summary>
public static class TitleScreenBuilder
{
    const string DataDir = "Tools/ArtGen/TitleScreen/data";
    const string TexRoot = "Assets/Textures/Title/";
    static readonly string[] HeroOrder = { "Tower01", "Tower02", "Tower03", "Tower04" };
    static readonly float[] HeroX = { -770f, -500f, 500f, 770f };   // 무대 가운데 기준
    const float HeroFeetY = 215f;                                   // 무대 바닥에서 발까지

    [Serializable] class Item { public string path; public string file; public string data; public int w; public int h; public float footX; public string wrap; }
    [Serializable] class Portal { public float x; public float y; public float size; }
    [Serializable] class Manifest { public Item[] items; public Portal portal; public float pad; }

    [MenuItem("Tools/DefenseGame/Apply Title Screen (Gambler Defense)")]
    public static void Apply()
    {
        string root = Path.GetDirectoryName(Application.dataPath);
        string manifestPath = Path.Combine(root, DataDir, "manifest.json");
        if (!File.Exists(manifestPath)) { Debug.LogError("[Title] manifest.json 을 찾지 못했습니다: " + manifestPath); return; }
        var man = JsonUtility.FromJson<Manifest>(File.ReadAllText(manifestPath));

        // UI_Title 먼저 찾기 (그림만 풀고 씬이 없으면 안내)
        var canvasGO = GameObject.Find("Canvas");
        var title = canvasGO != null ? Find(canvasGO.transform, "UI_Title") as RectTransform : null;

        WriteTextures(root, man);

        if (title == null)
        {
            EditorUtility.DisplayDialog("Title Screen", "그림은 Assets/Textures/Title 에 풀었습니다.\n씬에서 Canvas/UI_Title 을 찾지 못해 화면은 바꾸지 않았습니다.\nMainScene 을 열고 다시 실행하세요.", "OK");
            return;
        }
        Build(title, man);
        EditorSceneManager.MarkSceneDirty(title.gameObject.scene);
        Debug.Log("[Title] 타이틀 화면을 적용했습니다. 씬을 저장하고 Assets/Textures/Title 의 PNG 를 커밋하세요.");
    }

    /// <summary>로고 PNG(영문/한글)만 다시 풀고 Title_Logo 크기를 새 비율에 맞춤. 나머지 타이틀 화면은 그대로.</summary>
    [MenuItem("Tools/DefenseGame/Apply Title Logo only")]
    public static void ApplyLogoOnly()
    {
        string root = Path.GetDirectoryName(Application.dataPath);
        string manifestPath = Path.Combine(root, DataDir, "manifest.json");
        if (!File.Exists(manifestPath)) { Debug.LogError("[Title] manifest.json 을 찾지 못했습니다: " + manifestPath); return; }
        var man = JsonUtility.FromJson<Manifest>(File.ReadAllText(manifestPath));
        man.items = Array.FindAll(man.items, it => it.file.StartsWith("Logo_", StringComparison.Ordinal));
        WriteTextures(root, man);

        var canvasGO = GameObject.Find("Canvas");
        var title = canvasGO != null ? Find(canvasGO.transform, "UI_Title") : null;
        var logo = title != null ? title.Find("Title_Logo") as RectTransform : null;
        var en = ItemOf(man, "Logo_EN.png");
        if (logo != null && en != null)
        {
            Undo.RecordObject(logo, "Apply Title Logo");
            logo.sizeDelta = new Vector2(logo.sizeDelta.x, logo.sizeDelta.x * en.h / en.w);
            var img = logo.GetComponent<Image>();
            if (img != null) { img.sprite = S("Logo_EN.png"); img.preserveAspect = true; EditorUtility.SetDirty(img); }
            EditorSceneManager.MarkSceneDirty(logo.gameObject.scene);
        }
        Debug.Log("[Title] 로고를 다시 적용했습니다. Assets/Textures/Title/Logo_EN.png, Logo_KO.png 를 커밋하세요" + (logo != null ? " (씬도 저장)." : "."));
    }

    // ------------------------------------------------------------------ textures
    static void WriteTextures(string root, Manifest man)
    {
        try
        {
            AssetDatabase.StartAssetEditing();
            for (int i = 0; i < man.items.Length; i++)
            {
                var it = man.items[i];
                EditorUtility.DisplayProgressBar("Title Screen", it.path, (float)i / man.items.Length);
                string src = Path.Combine(root, DataDir, it.data);
                if (!File.Exists(src)) { Debug.LogError("[Title] 원본이 없습니다: " + src); continue; }
                string dst = Path.Combine(root, it.path);
                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                File.WriteAllBytes(dst, Convert.FromBase64String(File.ReadAllText(src).Trim()));
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            EditorUtility.ClearProgressBar();
        }
        AssetDatabase.Refresh();

        foreach (var it in man.items)
        {
            var ti = AssetImporter.GetAtPath(it.path) as TextureImporter;
            if (ti == null) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;      // Multiple 이면 자동으로 잘려 그림이 깎임
            ti.spritePixelsPerUnit = 100f;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 4096;                           // 배경 레이어 폭 2112px
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = it.wrap == "repeat" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            ti.SetTextureSettings(settings);
            ti.SaveAndReimport();
        }
    }

    static Sprite S(string file) => AssetDatabase.LoadAssetAtPath<Sprite>(TexRoot + file);
    static Item ItemOf(Manifest man, string file) => Array.Find(man.items, i => i.file == file);

    // ------------------------------------------------------------------ scene
    static void Build(RectTransform title, Manifest man)
    {
        Undo.RegisterFullObjectHierarchyUndo(title.gameObject, "Apply Title Screen");

        // 이전 실행 결과 정리 (메뉴 안의 버튼은 꺼내 둠)
        var oldMenu = title.Find("Title_Menu");
        if (oldMenu != null)
            for (int i = oldMenu.childCount - 1; i >= 0; i--) oldMenu.GetChild(i).SetParent(title, true);
        foreach (var n in new[] { "Title_Stage", "Title_Rays", "Title_Logo", "Title_Menu", "Title_Fade" })
        {
            var old = title.Find(n);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        }
        var oldAnim = title.GetComponent<UITitleAnimator>();
        if (oldAnim != null) Undo.DestroyObjectImmediate(oldAnim);

        // 반투명 검은 배경 → 투명 (뒤 게임 클릭은 계속 막음)
        var bgImg = title.GetComponent<Image>();
        if (bgImg != null) { bgImg.color = new Color(0, 0, 0, 0); bgImg.raycastTarget = true; }

        // ---- 무대 (1920x1080, 화면을 꽉 채우도록 UITitleAnimator 가 확대)
        var stage = NewUI("Title_Stage", title);
        SetRT(stage, Center, Center, Center, Vector2.zero, new Vector2(1920, 1080));
        stage.SetSiblingIndex(0);
        var mask = stage.gameObject.AddComponent<RectMask2D>();   // 넓은 레이어가 화면 밖으로 삐져나오지 않게
        mask.enabled = true;

        var layers = new List<RectTransform>(); var depths = new List<float>();
        var sky = Layer(stage, "Sky", "BG_Sky.png", man, 0f, 1.05f); layers.Add(sky); depths.Add(0.15f);
        sky.anchorMin = sky.anchorMax = sky.pivot = Center; sky.anchoredPosition = Vector2.zero;
        var far = Layer(stage, "Far", "BG_Far.png", man, 260f); layers.Add(far); depths.Add(0.3f);
        var fogBack = Fog(stage, "FogBack", 330f, 0.22f); layers.Add((RectTransform)fogBack.transform); depths.Add(0.4f);
        var mid = Layer(stage, "Mid", "BG_Mid.png", man, 40f); layers.Add(mid); depths.Add(0.55f);
        // 아치 속 소용돌이 (레이어 왼쪽 위 기준 좌표)
        var portal = NewUI("Portal", mid);
        SetRT(portal, new Vector2(0, 1), new Vector2(0, 1), Center, new Vector2(man.portal.x, -man.portal.y), new Vector2(man.portal.size, man.portal.size));
        Img(portal, S("Portal.png"), Color.white, false);
        var fogFront = Fog(stage, "FogFront", 120f, 0.33f); layers.Add((RectTransform)fogFront.transform); depths.Add(0.8f);
        var front = Layer(stage, "Front", "BG_Front.png", man, 0f); layers.Add(front); depths.Add(1f);

        // 영웅 4명 (절벽과 같이 움직임)
        var heroes = NewUI("Heroes", stage);
        SetRT(heroes, Vector2.zero, new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 0));
        layers.Add(heroes); depths.Add(1f);
        for (int h = 0; h < HeroOrder.Length; h++)
        {
            string name = HeroOrder[h];
            var first = ItemOf(man, $"Hero/{name}_idle0.png");
            if (first == null) { Debug.LogWarning("[Title] 영웅 그림 없음: " + name); continue; }
            bool flip = HeroX[h] > 0f;                       // 오른쪽 영웅은 가운데를 보게 뒤집음
            var hr = NewUI("Hero_" + name, heroes);
            SetRT(hr, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(first.footX, 0), new Vector2(HeroX[h], HeroFeetY), new Vector2(first.w, first.h));
            if (flip) hr.localScale = new Vector3(-1, 1, 1);
            var img = Img(hr, S($"Hero/{name}_idle0.png"), Color.white, false);
            var th = hr.gameObject.AddComponent<UITitleHero>();
            th.idle = new Sprite[4]; th.attack = new Sprite[3];
            for (int i = 0; i < 4; i++) th.idle[i] = S($"Hero/{name}_idle{i}.png");
            for (int i = 0; i < 3; i++) th.attack[i] = S($"Hero/{name}_attack{i}.png");
            th.firstAttackDelay = 1.2f + h * 0.7f;
        }

        // 불씨
        var embers = NewUI("Embers", stage);
        Stretch(embers);

        // ---- 로고 + 광선 (Canvas 기준 좌표)
        var logoItem = ItemOf(man, "Logo_EN.png");
        var logoPos = new Vector2(0, 335);
        float logoW = 1040f, logoH = logoItem != null ? logoW * logoItem.h / logoItem.w : 350f;
        var rays = NewUI("Title_Rays", title);
        SetRT(rays, Center, Center, Center, logoPos, new Vector2(1330, 1330));
        var raysImg = Img(rays, S("Rays.png"), new Color(1, 1, 1, 0.22f), false);
        var logo = NewUI("Title_Logo", title);
        SetRT(logo, Center, Center, Center, logoPos, new Vector2(logoW, logoH));
        var logoImg = Img(logo, S("Logo_EN.png"), Color.white, false);
        logoImg.preserveAspect = true;

        var oldText = title.Find("GameTitle");
        if (oldText != null) oldText.gameObject.SetActive(false);   // 글자 제목은 숨김 (지우지 않음)

        // ---- 메뉴: BestWave / PLAY / QUIT 을 아래쪽으로
        var menu = NewUI("Title_Menu", title);
        Stretch(menu);
        var group = menu.gameObject.AddComponent<CanvasGroup>();
        Move(title, menu, "BestWave", new Vector2(0, -215), new Vector2(1000, 60));
        Move(title, menu, "Btn_Play", new Vector2(0, -300), new Vector2(420, 110));
        Move(title, menu, "Btn_Quit", new Vector2(0, -410), new Vector2(420, 80));
        var hint = title.Find("Hint") as RectTransform;
        if (hint != null) { hint.anchoredPosition = new Vector2(0, 28); hint.SetAsLastSibling(); }

        // ---- 시작할 때 검은 화면에서 밝아짐
        var fade = NewUI("Title_Fade", title);
        Stretch(fade);
        var fadeImg = Img(fade, null, Color.black, false);

        // 순서: 무대 → 광선 → 로고 → 메뉴 → 힌트 → 페이드
        stage.SetSiblingIndex(0);
        rays.SetSiblingIndex(1);
        logo.SetSiblingIndex(2);
        menu.SetAsLastSibling();
        if (hint != null) hint.SetAsLastSibling();
        fade.SetAsLastSibling();

        // ---- 연출 컴포넌트
        var anim = Undo.AddComponent<UITitleAnimator>(title.gameObject);
        anim.stage = stage;
        anim.parallaxLayers = layers.ToArray();
        anim.parallaxDepth = depths.ToArray();
        anim.portal = portal;
        anim.fogs = new[] { fogBack, fogFront };
        anim.fogSpeeds = new[] { 0.015f, -0.03f };
        anim.emberRoot = embers;
        anim.emberSprite = S("Ember.png");
        anim.logo = logo; anim.logoImage = logoImg;
        anim.logoEnglish = S("Logo_EN.png"); anim.logoKorean = S("Logo_KO.png");
        anim.rays = rays; anim.raysImage = raysImg;
        anim.menu = group;
        anim.fade = fadeImg;
        EditorUtility.SetDirty(anim);
    }

    static RectTransform Layer(RectTransform stage, string name, string file, Manifest man, float bottom, float scale = 1f)
    {
        var it = ItemOf(man, file);
        var rt = NewUI(name, stage);
        var size = it != null ? new Vector2(it.w, it.h) * scale : new Vector2(1920, 1080);
        SetRT(rt, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, bottom), size);
        Img(rt, S(file), Color.white, false);
        return rt;
    }

    static RawImage Fog(RectTransform stage, string name, float bottom, float alpha)
    {
        var rt = NewUI(name, stage);
        SetRT(rt, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, bottom), new Vector2(2112, 256));
        var raw = rt.gameObject.AddComponent<RawImage>();
        raw.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexRoot + "Fog.png");
        raw.uvRect = new Rect(0, 0, 2112f / 1024f, 1);
        raw.color = new Color(1, 1, 1, alpha);
        raw.raycastTarget = false;
        return raw;
    }

    static void Move(RectTransform title, RectTransform menu, string name, Vector2 pos, Vector2 size)
    {
        var t = title.Find(name) as RectTransform;
        if (t == null) { Debug.LogWarning("[Title] " + name + " 을 찾지 못했습니다."); return; }
        Undo.SetTransformParent(t, menu, "Move " + name);
        t.anchorMin = t.anchorMax = t.pivot = Center;
        t.anchoredPosition = pos; t.sizeDelta = size;
    }

    // ------------------------------------------------------------------ helpers
    static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    static Transform Find(Transform root, string name)
    {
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
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = Center;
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
        return im;
    }
}
#endif
