#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 메뉴: Tools > DefenseGame > Import Boss Sprites
/// 보스 전용 이미지 4종을 Tools/ArtGen/boss/*.png.b64 에서 풀어 Assets/Textures/Enemy/ 에 PNG로 만들고,
/// 스프라이트로 가져온 뒤 Boss_01~04 프리팹의 SpriteRenderer 에 연결합니다. (색 입히기는 흰색으로 되돌림)
/// 이미지는 Kenney Tower Defense (CC0) 타일을 조합해서 만든 것 (Tools/ArtGen/build_boss.py).
/// 여러 번 실행해도 안전합니다. 실행 후 새 PNG 파일을 커밋하세요.
/// </summary>
public static class BossSpriteImporter
{
    static readonly string[] Bosses = { "Boss_01_Brute", "Boss_02_Summoner", "Boss_03_HiveQueen", "Boss_04_Overlord" };
    const string SourceDir = "Tools/ArtGen/boss";        // 프로젝트 폴더 기준 (Assets 밖이라 Unity가 가져오지 않음)
    const string TextureDir = "Assets/Textures/Enemy";
    const string PrefabDir = "Assets/04Prefabs";
    const float PixelsPerUnit = 96f;    // 128px 이미지 → 일반 적(64px, 48ppu)보다 조금 큰 기준 크기, 프리팹 크기 배율로 더 커짐

    [MenuItem("Tools/DefenseGame/Import Boss Sprites")]
    public static void Import()
    {
        string projectRoot = Path.GetDirectoryName(Application.dataPath);
        int done = 0;

        foreach (var name in Bosses)
        {
            string src = Path.Combine(projectRoot, SourceDir, name + ".png.b64");
            if (!File.Exists(src)) { Debug.LogError("[Boss] 원본을 찾지 못했습니다: " + src); continue; }

            // 1) PNG 파일 만들기
            string texPath = $"{TextureDir}/{name}.png";
            byte[] png = Convert.FromBase64String(File.ReadAllText(src).Trim());
            File.WriteAllBytes(Path.Combine(projectRoot, texPath), png);
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);

            // 2) 스프라이트 설정
            var importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = PixelsPerUnit;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(texPath);
            if (sprite == null) { Debug.LogError("[Boss] 스프라이트로 가져오지 못했습니다: " + texPath); continue; }

            // 3) 보스 프리팹에 연결
            string prefabPath = $"{PrefabDir}/{name}.prefab";
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) { Debug.LogError("[Boss] 프리팹을 찾지 못했습니다: " + prefabPath); continue; }
            try
            {
                var sr = root.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null)
                {
                    sr.sprite = sprite;
                    sr.color = Color.white;     // 예전 색 입히기 제거 (새 이미지 자체 색 사용)
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                done++;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[Boss] 보스 이미지 {done}/{Bosses.Length}개 적용 완료. Assets/Textures/Enemy/Boss_*.png 를 커밋하세요.");
    }
}
#endif
