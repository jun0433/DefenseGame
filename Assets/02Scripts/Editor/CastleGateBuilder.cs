#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

/// <summary>
/// 메뉴: Tools > DefenseGame > Apply Breakable Castle Gate
/// 1) Tools/ArtGen/CastleGate/data/*.b64 를 Assets/Textures/CastleGate/ 의 PNG 로 풀고 Sprite(Single) 로 가져옵니다.
/// 2) 열린 씬의 도착 타일(Tile_03_Goal) 위에 "CastleGate" 오브젝트를 만들고 그림을 연결합니다.
/// 여러 번 실행해도 됩니다 (이전 CastleGate 를 지우고 다시 만듦. Inspector 에서 바꾼 값은 초기화됨).
/// 실행 후 씬을 저장하고 Assets/Textures/CastleGate 의 PNG 와 .meta 를 커밋하세요.
/// </summary>
public static class CastleGateBuilder
{
    const string DataDir = "Tools/ArtGen/CastleGate/data";
    const string GoalTile = "Tile_03_Goal";
    const string RootName = "CastleGate";

    [Serializable] class Item { public string path; public string data; public float ppu; }
    [Serializable] class PieceInfo { public string sprite; public float x; public float y; }
    [Serializable]
    class Manifest
    {
        public Item[] items;
        public string ground;
        public string[] stages;
        public string ruin;
        public PieceInfo[] pieces;
        public string[] chips;
        public string dust;
        public string[] flames;
        public float bodyY;
    }

    [MenuItem("Tools/DefenseGame/Apply Breakable Castle Gate")]
    public static void Apply()
    {
        string root = Path.GetDirectoryName(Application.dataPath);
        string manifestPath = Path.Combine(root, DataDir, "manifest.json");
        if (!File.Exists(manifestPath)) { Debug.LogError("[CastleGate] manifest.json 을 찾지 못했습니다: " + manifestPath); return; }
        var man = JsonUtility.FromJson<Manifest>(File.ReadAllText(manifestPath));

        if (!FindGoal(out Vector3 goal, out var scene))
        {
            EditorUtility.DisplayDialog("Castle Gate", "씬에서 도착 타일(" + GoalTile + ")을 찾지 못했습니다.\nMainScene 을 열고 다시 실행하세요.", "OK");
            return;
        }

        if (!WriteTextures(root, man)) return;

        foreach (var go in scene.GetRootGameObjects())
            if (go.name == RootName) Undo.DestroyObjectImmediate(go);
        var gate = Build(man, goal);
        Undo.RegisterCreatedObjectUndo(gate, "Apply Castle Gate");
        if (gate.scene != scene) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(gate, scene);

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = gate;
        Debug.Log("[CastleGate] 부서지는 성문을 만들었습니다. 씬을 저장하고 Assets/Textures/CastleGate 의 PNG 와 .meta 를 커밋하세요.");
    }

    static bool FindGoal(out Vector3 position, out UnityEngine.SceneManagement.Scene scene)
    {
        foreach (var tm in UnityEngine.Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            foreach (var cell in tm.cellBounds.allPositionsWithin)
            {
                var tile = tm.GetTile(cell);
                if (tile == null || tile.name != GoalTile) continue;
                position = tm.GetCellCenterWorld(cell);
                position.z = 0f;
                scene = tm.gameObject.scene;
                return true;
            }
        }
        position = Vector3.zero;
        scene = default;
        return false;
    }

    static GameObject Build(Manifest man, Vector3 goal)
    {
        var root = new GameObject(RootName);
        root.transform.position = goal;
        var group = root.AddComponent<SortingGroup>();
        group.sortingOrder = 0;                                 // 타일(-2, -1) 위, 적/타워(1) 아래

        AddSprite(root.transform, "Ground", man.ground, 0, Vector3.zero);     // 타일에 그려진 옛 성문을 가림
        var body = AddSprite(root.transform, "Body", man.stages[0], 1, new Vector3(0f, man.bodyY, 0f));

        var gate = root.AddComponent<CastleGate>();
        gate.body = body;
        gate.sortingGroup = group;
        gate.stages = Array.ConvertAll(man.stages, Load);
        gate.ruin = Load(man.ruin);
        gate.pieces = Array.ConvertAll(man.pieces, p => new CastleGate.Piece { sprite = Load(p.sprite), offset = new Vector2(p.x, p.y) });
        gate.chips = Array.ConvertAll(man.chips, Load);
        gate.dust = Load(man.dust);
        gate.flames = Array.ConvertAll(man.flames, Load);
        return root;
    }

    static SpriteRenderer AddSprite(Transform parent, string name, string path, int order, Vector3 localPosition)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Load(path);
        sr.sortingOrder = order;
        return sr;
    }

    static Sprite Load(string path)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) Debug.LogError("[CastleGate] 스프라이트를 읽지 못했습니다: " + path);
        return sprite;
    }

    static bool WriteTextures(string root, Manifest man)
    {
        foreach (var it in man.items)
        {
            string src = Path.Combine(root, DataDir, it.data);
            if (!File.Exists(src)) { Debug.LogError("[CastleGate] 원본이 없습니다: " + src); return false; }
            string dst = Path.Combine(root, it.path);
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            File.WriteAllBytes(dst, Convert.FromBase64String(File.ReadAllText(src).Trim()));
        }
        AssetDatabase.Refresh();

        foreach (var it in man.items)
        {
            var ti = AssetImporter.GetAtPath(it.path) as TextureImporter;
            if (ti == null) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;      // Multiple 이면 자동으로 잘려 그림이 깎임
            ti.spritePixelsPerUnit = it.ppu;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            ti.SetTextureSettings(settings);
            ti.SaveAndReimport();
        }
        return true;
    }
}
#endif
