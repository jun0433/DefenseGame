#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 메뉴: Tools > DefenseGame > Apply Dark Fantasy Art
/// 다크 판타지 화풍 이미지 66장(타워, 적 9종, 보스 4종, 타일, 배경, 이펙트, UI)을
/// Tools/ArtGen/DarkFantasy/data/*.b64 에서 풀어 Assets/Textures/ 의 같은 이름 PNG로 덮어씁니다.
/// - 기존 .meta(GUID, 9-slice 테두리)는 그대로 두고, 타워/적은 크기(PPU)와 기준점(pivot)만 바꿉니다.
/// - Enemy_06~09 는 전용 이미지를 새로 만들어 프리팹에 연결하고, 예전 색 입히기를 흰색으로 되돌립니다.
/// - 보스 프리팹도 색을 흰색으로 맞춥니다.
/// 그림은 전부 코드로 그린 것 (Tools/ArtGen/DarkFantasy/build_darkfantasy.py). 여러 번 실행해도 안전합니다.
/// 실행 후 바뀐 PNG 파일들을 커밋하세요.
/// </summary>
public static class DarkFantasyArtImporter
{
    const string DataDir = "Tools/ArtGen/DarkFantasy/data";
    const string PrefabDir = "Assets/04Prefabs";

    [Serializable] class Item { public string path; public string data; public float ppu; public float[] pivot; }
    [Serializable] class Manifest { public Item[] items; }

    // 전용 이미지로 바꿀 프리팹 (예전에는 다른 적 이미지에 색만 입혀서 썼음)
    static readonly string[] OwnSprite =
    {
        "Enemy_06_Armored", "Enemy_07_Healer", "Enemy_08_Splitter", "Enemy_09_Dasher",
        "Boss_01_Brute", "Boss_02_Summoner", "Boss_03_HiveQueen", "Boss_04_Overlord",
    };

    [MenuItem("Tools/DefenseGame/Apply Dark Fantasy Art")]
    public static void Apply() => Apply(null);

    /// <param name="pathPrefix">이 경로로 시작하는 이미지만 적용 (null이면 전부). 예: "Assets/Textures/Enemy/Boss_"</param>
    public static void Apply(string pathPrefix)
    {
        string root = Path.GetDirectoryName(Application.dataPath);
        string manifestPath = Path.Combine(root, DataDir, "manifest.json");
        if (!File.Exists(manifestPath)) { Debug.LogError("[Art] manifest.json 을 찾지 못했습니다: " + manifestPath); return; }
        var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(manifestPath));
        if (!string.IsNullOrEmpty(pathPrefix))
            manifest.items = Array.FindAll(manifest.items, it => it.path.StartsWith(pathPrefix, StringComparison.Ordinal));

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
            if (!string.IsNullOrEmpty(pathPrefix) && !$"Assets/Textures/Enemy/{name}.png".StartsWith(pathPrefix, StringComparison.Ordinal)) continue;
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

        AssetDatabase.SaveAssets();
        Debug.Log($"[Art] 다크 판타지 이미지 {written}/{manifest.items.Length}장 적용, 프리팹 {linked}개 연결 완료. Assets/Textures 의 PNG를 커밋하세요.");
    }
}
#endif
