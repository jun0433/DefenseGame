#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 메뉴: Tools > DefenseGame > Apply Dark Fantasy Art
/// 다크 판타지 화풍 이미지(캐릭터 타워 프레임, 적 9종, 보스 4종, 타일, 배경, 이펙트, UI)를
/// Tools/ArtGen/DarkFantasy/data/*.b64 에서 풀어 Assets/Textures/ 의 같은 이름 PNG로 덮어씁니다.
/// - 기존 .meta(GUID, 9-slice 테두리)는 그대로 두고, 타워/적은 크기(PPU)와 기준점(pivot)만 바꿉니다.
/// - Enemy_06~09 는 전용 이미지를 새로 만들어 프리팹에 연결하고, 예전 색 입히기를 흰색으로 되돌립니다.
/// - 보스 프리팹도 색을 흰색으로 맞춥니다.
/// - 타워는 캐릭터(중화기병/마법사/서리 마녀/사제): 그림 묶음(Assets/06Database/Heroes)을 만들고
///   Tower_01~04 프리팹에 Weapon 오브젝트와 HeroAnimator를 붙입니다. 서리 마녀(Tower_03)에는 FrostNova도 붙입니다.
/// - Tools > DefenseGame > Apply Frost Witch (Tower 03 only): 서리 마녀 그림과 Tower_03 설정만 다시 적용합니다
///   (다른 타워의 HeroSpriteSet 에서 손으로 맞춘 attach/tip 값은 건드리지 않음).
/// 그림은 전부 코드로 그린 것 (Tools/ArtGen/DarkFantasy/build_darkfantasy.py). 여러 번 실행해도 안전합니다.
/// 실행 후 바뀐 PNG 파일들을 커밋하세요.
/// </summary>
public static class DarkFantasyArtImporter
{
    const string DataDir = "Tools/ArtGen/DarkFantasy/data";
    const string PrefabDir = "Assets/04Prefabs";

    [Serializable] class Item { public string path; public string data; public float ppu; public float[] pivot; }
    [Serializable] class Manifest { public Item[] items; }
    [Serializable] class HeroLevelJson { public string[] idle; public string[] attack; public string weapon; public string weaponFire; public Vector2 attach; public Vector2 tip; public float[] idleDy; public float[] attackDx; public float[] attackDy; }
    [Serializable] class HeroJson { public string tower; public bool aims; public float cosmeticInterval; public bool cosmeticNeedsTarget; public string nova; public HeroLevelJson[] levels; }
    [Serializable] class HeroesJson { public HeroJson[] heroes; }
    const string HeroSetDir = "Assets/06Database/Heroes";

    // 전용 이미지로 바꿀 프리팹 (예전에는 다른 적 이미지에 색만 입혀서 썼음)
    static readonly string[] OwnSprite =
    {
        "Enemy_06_Armored", "Enemy_07_Healer", "Enemy_08_Splitter", "Enemy_09_Dasher",
        "Boss_01_Brute", "Boss_02_Summoner", "Boss_03_HiveQueen", "Boss_04_Overlord",
    };

    [MenuItem("Tools/DefenseGame/Apply Dark Fantasy Art")]
    public static void Apply() => Apply(null, null);

    /// <summary>서리 마녀(Tower_03) 그림 + 서리 고리 이펙트만 적용하고 Tower_03 프리팹만 설정</summary>
    [MenuItem("Tools/DefenseGame/Apply Frost Witch (Tower 03 only)")]
    public static void ApplyFrostWitch() =>
        Apply(new[] { "Assets/Textures/Hero/Tower03/", "Assets/Textures/Tower/Tower03_", "Assets/Textures/Effect/FrostNova" }, "Tower03");

    /// <param name="pathPrefix">이 경로로 시작하는 이미지만 적용 (null이면 전부). 예: "Assets/Textures/Enemy/Boss_"</param>
    public static void Apply(string pathPrefix) => Apply(string.IsNullOrEmpty(pathPrefix) ? null : new[] { pathPrefix }, null);

    /// <param name="prefixes">이 경로들 중 하나로 시작하는 이미지만 적용 (null이면 전부)</param>
    /// <param name="heroOnly">prefixes 가 있을 때 이 타워(예: "Tower03")의 캐릭터 설정만 다시 함 (null이면 캐릭터 설정 안 함)</param>
    static void Apply(string[] prefixes, string heroOnly)
    {
        bool Included(string path) => prefixes == null || Array.Exists(prefixes, p => path.StartsWith(p, StringComparison.Ordinal));
        string root = Path.GetDirectoryName(Application.dataPath);
        string manifestPath = Path.Combine(root, DataDir, "manifest.json");
        if (!File.Exists(manifestPath)) { Debug.LogError("[Art] manifest.json 을 찾지 못했습니다: " + manifestPath); return; }
        var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(manifestPath));
        if (prefixes != null)
            manifest.items = Array.FindAll(manifest.items, it => Included(it.path));

        int written = 0;
        try
        {
            AssetDatabase.StartAssetEditing();
            for (int i = 0; i < manifest.items.Length; i++)
            {
                var it = manifest.items[i];
                EditorUtility.DisplayProgressBar("Dark Fantasy Art", it.path, (float)i / manifest.items.Length);
                string src = Path.Combine(root, DataDir, it.data);
                if (!File.Exists(src)) { Debug.LogError("[Art] 원본이 없습니다: " + src); continue; }
                string dst = Path.Combine(root, it.path);
                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                File.WriteAllBytes(dst, Convert.FromBase64String(File.ReadAllText(src).Trim()));
                written++;
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            EditorUtility.ClearProgressBar();
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

        // 가져오기 설정: 새 파일은 스프라이트로, 타워/적은 크기와 기준점 지정
        foreach (var it in manifest.items)
        {
            var importer = AssetImporter.GetAtPath(it.path) as TextureImporter;
            if (importer == null) continue;
            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                changed = true;
            }
            // 새 PNG는 Unity가 Multiple(투명 부분을 잘라낸 조각)로 가져올 수 있음. 그러면 그림이 바뀌어도 예전 조각 크기로
            // 잘리고 기준점도 무시되므로 항상 Single(그림 전체 + 지정한 기준점)로 맞춤
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }
            if (it.ppu > 0f && !Mathf.Approximately(importer.spritePixelsPerUnit, it.ppu))
            {
                importer.spritePixelsPerUnit = it.ppu;
                changed = true;
            }
            if (it.pivot != null && it.pivot.Length == 2)
            {
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                var pivot = new Vector2(it.pivot[0], it.pivot[1]);
                if (settings.spriteAlignment != (int)SpriteAlignment.Custom || settings.spritePivot != pivot)
                {
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = pivot;
                    importer.SetTextureSettings(settings);
                    changed = true;
                }
            }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                changed = true;
            }
            if (changed) importer.SaveAndReimport();
        }

        // 전용 이미지 연결 + 색 입히기 제거
        int linked = 0;
        foreach (var name in OwnSprite)
        {
            if (!Included($"Assets/Textures/Enemy/{name}.png")) continue;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Textures/Enemy/{name}.png");
            string prefabPath = $"{PrefabDir}/{name}.prefab";
            if (sprite == null || !File.Exists(Path.Combine(root, prefabPath))) { Debug.LogWarning("[Art] 건너뜀: " + name); continue; }
            var go = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var sr = go.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null)
                {
                    sr.sprite = sprite;
                    sr.color = Color.white;
                    linked++;
                }
                PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(go); }
        }

        int heroes = prefixes == null ? SetupHeroes(root, null) : heroOnly != null ? SetupHeroes(root, heroOnly) : 0;

        AssetDatabase.SaveAssets();
        Debug.Log($"[Art] 캐릭터 타워 {heroes}개 설정.");
        Debug.Log($"[Art] 다크 판타지 이미지 {written}/{manifest.items.Length}장 적용, 프리팹 {linked}개 연결 완료. Assets/Textures 의 PNG를 커밋하세요.");
    }

    /// <summary>캐릭터 그림 묶음(HeroSpriteSet)을 만들고 Tower_01~04 프리팹에 무기 오브젝트 + HeroAnimator를 붙임</summary>
    static int SetupHeroes(string root, string only)
    {
        string path = Path.Combine(root, DataDir, "heroes.json");
        if (!File.Exists(path)) { Debug.LogWarning("[Art] heroes.json 이 없어 캐릭터 설정을 건너뜁니다."); return 0; }
        var data = JsonUtility.FromJson<HeroesJson>(File.ReadAllText(path));
        if (!AssetDatabase.IsValidFolder(HeroSetDir)) AssetDatabase.CreateFolder("Assets/06Database", "Heroes");

        int done = 0;
        foreach (var h in data.heroes)
        {
            if (only != null && h.tower != only) continue;
            // 1) 그림 묶음
            string setPath = $"{HeroSetDir}/Hero_{h.tower}.asset";
            var set = AssetDatabase.LoadAssetAtPath<HeroSpriteSet>(setPath);
            if (set == null) { set = ScriptableObject.CreateInstance<HeroSpriteSet>(); AssetDatabase.CreateAsset(set, setPath); }
            set.aims = h.aims;
            set.cosmeticInterval = h.cosmeticInterval;
            set.cosmeticNeedsTarget = h.cosmeticNeedsTarget;
            set.levels = new HeroSpriteSet.Level[h.levels.Length];
            for (int i = 0; i < h.levels.Length; i++)
            {
                var j = h.levels[i];
                set.levels[i] = new HeroSpriteSet.Level
                {
                    idle = Array.ConvertAll(j.idle, AssetDatabase.LoadAssetAtPath<Sprite>),
                    attack = Array.ConvertAll(j.attack, AssetDatabase.LoadAssetAtPath<Sprite>),
                    weapon = AssetDatabase.LoadAssetAtPath<Sprite>(j.weapon),
                    weaponFire = AssetDatabase.LoadAssetAtPath<Sprite>(j.weaponFire),
                    attach = j.attach, tip = j.tip, idleDy = j.idleDy, attackDx = j.attackDx, attackDy = j.attackDy,
                };
            }
            EditorUtility.SetDirty(set);

            // 2) 프리팹: Tower01 -> Tower_01
            string prefabPath = $"{PrefabDir}/Tower_{h.tower.Substring(5)}.prefab";
            if (!File.Exists(Path.Combine(root, prefabPath))) { Debug.LogWarning("[Art] 프리팹이 없습니다: " + prefabPath); continue; }
            var go = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var body = go.GetComponentInChildren<SpriteRenderer>(true);
                if (body == null) { Debug.LogWarning("[Art] SpriteRenderer가 없습니다: " + prefabPath); continue; }
                var weaponTr = body.transform.Find("Weapon");
                if (weaponTr == null)
                {
                    weaponTr = new GameObject("Weapon").transform;
                    weaponTr.SetParent(body.transform, false);
                    weaponTr.gameObject.layer = body.gameObject.layer;
                }
                var weaponSr = weaponTr.GetComponent<SpriteRenderer>();
                if (weaponSr == null) weaponSr = weaponTr.gameObject.AddComponent<SpriteRenderer>();
                weaponSr.sprite = set.levels[0].weapon;
                weaponSr.sortingLayerID = body.sortingLayerID;
                weaponSr.sortingOrder = body.sortingOrder + 1;
                weaponSr.sharedMaterial = body.sharedMaterial;
                weaponTr.localPosition = set.levels[0].attach;

                var anim = go.GetComponent<HeroAnimator>();
                if (anim == null) anim = go.AddComponent<HeroAnimator>();
                Transform spawn = null;
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name == "SpawnPoint") { spawn = t; break; }

                var so = new SerializedObject(anim);
                so.FindProperty("set").objectReferenceValue = set;
                so.FindProperty("body").objectReferenceValue = body;
                so.FindProperty("weaponPivot").objectReferenceValue = weaponTr;
                so.FindProperty("weapon").objectReferenceValue = weaponSr;
                so.FindProperty("spawnPoint").objectReferenceValue = spawn;
                so.ApplyModifiedPropertiesWithoutUndo();

                // 3) 공격할 때 발밑에서 퍼지는 고리 (서리 마녀)
                if (!string.IsNullOrEmpty(h.nova))
                {
                    var novaSprite = AssetDatabase.LoadAssetAtPath<Sprite>(h.nova);
                    if (novaSprite == null) Debug.LogWarning("[Art] 이펙트 그림이 없습니다: " + h.nova);
                    var nova = go.GetComponent<FrostNova>();
                    if (nova == null) nova = go.AddComponent<FrostNova>();
                    var nso = new SerializedObject(nova);
                    nso.FindProperty("sprite").objectReferenceValue = novaSprite;
                    nso.ApplyModifiedPropertiesWithoutUndo();
                }

                if (set.levels[0].idle.Length > 0) body.sprite = set.levels[0].idle[0];
                PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
                done++;
            }
            finally { PrefabUtility.UnloadPrefabContents(go); }
        }
        return done;
    }
}
#endif
