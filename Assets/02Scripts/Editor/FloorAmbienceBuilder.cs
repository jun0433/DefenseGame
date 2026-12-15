#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

/// <summary>
/// 메뉴: Tools > DefenseGame > Apply Animated Floor & Spawn Portal
/// 1) Tools/ArtGen/Ambience/data/*.b64 를 Assets/Textures/Ambience/ 의 PNG 로 풀고 Sprite(Single) 로 가져옵니다.
/// 2) Assets/04Prefabs/Tile_Wall.prefab 에 TileSway 를 붙여 풀잎이 바람에 흔들리게 합니다 (모든 풀밭 칸에 적용).
/// 3) 열린 씬에 "Ambience" 오브젝트를 만듭니다.
///    - SpawnPortal: 시작 타일(Tile_02_Start) 위에 타이틀 화면과 같은 보라 소용돌이 블랙홀
///    - FloorFog: 맵 위를 천천히 흐르는 낮은 안개 두 줄
/// 여러 번 실행해도 됩니다 (이전 Ambience 를 지우고 다시 만듦). 실행 후 씬을 저장하고
/// Assets/Textures/Ambience 의 PNG 들을 커밋하세요.
/// </summary>
public static class FloorAmbienceBuilder
{
    const string DataDir = "Tools/ArtGen/Ambience/data";
    const string TexRoot = "Assets/Textures/Ambience/";
    const string WallPrefab = "Assets/04Prefabs/Tile_Wall.prefab";
    const string StartTileSprite = "Assets/Textures/Tile/Tile_02_Start.png";
    const string RootName = "Ambience";
    const float Flatten = 0.89f;            // 바닥에 눕힌 원판 (3/4 시점, 시작 타일 그림과 같은 비율)
    const int MoteCount = 7;

    [Serializable] class Item { public string path; public string file; public string data; public float ppu; public string wrap; public int w; public int h; }
    [Serializable] class Manifest { public Item[] items; public string[] wallFrames; public int wallStillFrame; }

    [MenuItem("Tools/DefenseGame/Apply Animated Floor & Spawn Portal")]
    public static void Apply()
    {
        string root = Path.GetDirectoryName(Application.dataPath);
        string manifestPath = Path.Combine(root, DataDir, "manifest.json");
        if (!File.Exists(manifestPath)) { Debug.LogError("[Ambience] manifest.json 을 찾지 못했습니다: " + manifestPath); return; }
        var man = JsonUtility.FromJson<Manifest>(File.ReadAllText(manifestPath));

        WriteTextures(root, man);
        bool wallOk = SetupWallPrefab(man);

        var spawner = UnityEngine.Object.FindFirstObjectByType<EnemySpawner>(FindObjectsInactive.Include);
        if (!FindStart(spawner, out Vector3 start))
        {
            EditorUtility.DisplayDialog("Animated Floor", "그림은 Assets/Textures/Ambience 에 풀었고" + (wallOk ? " 풀밭 타일 흔들림도 적용했습니다." : ".") +
                "\n씬에서 시작 타일(Tile_02_Start)을 찾지 못해 블랙홀과 안개는 만들지 않았습니다.\nMainScene 을 열고 다시 실행하세요.", "OK");
            return;
        }

        var scene = spawner != null ? spawner.gameObject.scene : EditorSceneManager.GetActiveScene();
        foreach (var go in scene.GetRootGameObjects())
            if (go.name == RootName) Undo.DestroyObjectImmediate(go);

        var rootGO = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(rootGO, "Apply Animated Floor");
        MoveTo(rootGO, scene);

        BuildPortal(rootGO.transform, start);
        BuildFog(rootGO.transform, MapBounds(start));

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = rootGO;
        Debug.Log("[Ambience] 블랙홀/풀밭/안개 애니메이션을 적용했습니다. 씬을 저장하고 Assets/Textures/Ambience 의 PNG 를 커밋하세요.");
    }

    static void MoveTo(GameObject go, UnityEngine.SceneManagement.Scene scene)
    {
        if (go.scene != scene) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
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
                EditorUtility.DisplayProgressBar("Animated Floor", it.path, (float)i / man.items.Length);
                string src = Path.Combine(root, DataDir, it.data);
                if (!File.Exists(src)) { Debug.LogError("[Ambience] 원본이 없습니다: " + src); continue; }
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
            ti.spritePixelsPerUnit = it.ppu > 0 ? it.ppu : 100f;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = it.wrap == "repeat" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;  // 안개 Tiled 모드에 필요
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            ti.SetTextureSettings(settings);
            ti.SaveAndReimport();
        }
    }

    static Sprite S(string file) => AssetDatabase.LoadAssetAtPath<Sprite>(TexRoot + file);

    // ------------------------------------------------------------------ ground tiles
    static bool SetupWallPrefab(Manifest man)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(WallPrefab) == null) { Debug.LogWarning("[Ambience] 프리팹이 없습니다: " + WallPrefab); return false; }
        var frames = new Sprite[man.wallFrames.Length];
        for (int i = 0; i < frames.Length; i++)
        {
            frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(man.wallFrames[i]);
            if (frames[i] == null) { Debug.LogError("[Ambience] 풀밭 프레임을 읽지 못했습니다: " + man.wallFrames[i]); return false; }
        }
        var go = PrefabUtility.LoadPrefabContents(WallPrefab);
        try
        {
            var sway = go.GetComponent<TileSway>();
            if (sway == null) sway = go.AddComponent<TileSway>();
            sway.frames = frames;
            sway.stillFrame = Mathf.Clamp(man.wallStillFrame, 0, frames.Length - 1);
            var sr = go.GetComponent<SpriteRenderer>();
            if (sr != null) sr.sprite = frames[sway.stillFrame];   // 에디터에서도 같은 그림으로 보이게
            PrefabUtility.SaveAsPrefabAsset(go, WallPrefab);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(go);
        }
        return true;
    }

    // ------------------------------------------------------------------ where
    static bool FindStart(EnemySpawner spawner, out Vector3 pos)
    {
        var startSprite = AssetDatabase.LoadAssetAtPath<Sprite>(StartTileSprite);
        if (startSprite != null)
        {
            foreach (var tm in UnityEngine.Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                foreach (var cell in tm.cellBounds.allPositionsWithin)
                {
                    if (tm.GetSprite(cell) != startSprite) continue;
                    pos = tm.GetCellCenterWorld(cell);
                    pos.z = 0f;
                    return true;
                }
            }
        }
        // 타일을 못 찾으면 적이 나오는 첫 웨이포인트
        if (spawner != null)
        {
            var so = new SerializedObject(spawner);
            var wp = so.FindProperty("wayPoints");
            if (wp != null && wp.isArray && wp.arraySize > 0 && wp.GetArrayElementAtIndex(0).objectReferenceValue is Transform t0)
            {
                pos = t0.position;
                pos.z = 0f;
                return true;
            }
        }
        pos = Vector3.zero;
        return false;
    }

    static Bounds MapBounds(Vector3 fallbackCenter)
    {
        bool has = false;
        var b = new Bounds(fallbackCenter, Vector3.one);
        foreach (var tr in UnityEngine.Object.FindObjectsByType<TilemapRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (tr.bounds.size.sqrMagnitude < 0.01f) continue;
            if (!has) { b = tr.bounds; has = true; } else b.Encapsulate(tr.bounds);
        }
        foreach (var go in GameObject.FindGameObjectsWithTag("Tile"))
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) continue;
            if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
        }
        return b;
    }

    // ------------------------------------------------------------------ portal
    static GameObject Part(string name, Transform parent, Sprite sprite, int order, Vector3 localPos = default, float alpha = 1f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        if (sprite != null)
        {
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.color = new Color(1f, 1f, 1f, alpha);
        }
        return go;
    }

    static void BuildPortal(Transform root, Vector3 center)
    {
        var portalGO = Part("SpawnPortal", root, null, 0, center);
        var group = portalGO.AddComponent<SortingGroup>();
        group.sortingOrder = 0;                              // 타일(-2, -1) 위, 적/타워(1) 아래

        var disc = Part("Disc", portalGO.transform, null, 0);
        disc.transform.localScale = new Vector3(1f, Flatten, 1f);

        var swirl = Part("Swirl", disc.transform, S("Portal_Swirl.png"), 0);
        var veil = Part("Veil", disc.transform, S("Portal_Veil.png"), 1, default, 0.55f);
        var ring = Part("Ring", disc.transform, S("Portal_Ring.png"), 2, default, 0.7f);
        var shards = new Transform[3];
        var shardRs = new SpriteRenderer[3];
        for (int i = 0; i < 3; i++)
        {
            var s = Part("Shard" + i, disc.transform, S("Portal_Shard" + i + ".png"), 3);
            shards[i] = s.transform; shardRs[i] = s.GetComponent<SpriteRenderer>();
        }
        Part("Core", disc.transform, S("Portal_Core.png"), 4);
        var eyes = Part("Eyes", portalGO.transform, S("Portal_Eyes.png"), 5, new Vector3(0f, 0.01f, 0f));
        eyes.transform.localScale = new Vector3(0.55f, 0.55f, 1f);

        var motesRoot = Part("Motes", portalGO.transform, null, 0);
        var motes = new Transform[MoteCount];
        var moteRs = new SpriteRenderer[MoteCount];
        for (int i = 0; i < MoteCount; i++)
        {
            var m = Part("Mote" + i, motesRoot.transform, S("Portal_Mote.png"), 6);
            motes[i] = m.transform; moteRs[i] = m.GetComponent<SpriteRenderer>();
        }

        var sp = portalGO.AddComponent<SpawnPortal>();
        sp.swirl = swirl.transform;
        sp.veil = veil.transform; sp.veilRenderer = veil.GetComponent<SpriteRenderer>();
        sp.ring = ring.transform; sp.ringRenderer = ring.GetComponent<SpriteRenderer>();
        sp.shards = shards; sp.shardRenderers = shardRs;
        sp.eyes = eyes.GetComponent<SpriteRenderer>();
        sp.motes = motes; sp.moteRenderers = moteRs;
    }

    // ------------------------------------------------------------------ fog
    static void BuildFog(Transform root, Bounds map)
    {
        var sprite = S("Floor_Fog.png");
        if (sprite == null) { Debug.LogWarning("[Ambience] Floor_Fog.png 를 찾지 못했습니다."); return; }
        float period = sprite.bounds.size.x;
        float width = map.size.x + 4f;                       // 맵 양옆으로 조금 더
        var fogGO = Part("FloorFog", root, null, 0, new Vector3(map.center.x, map.center.y, 0f));
        var fog = fogGO.AddComponent<FloorFog>();
        fog.period = period;

        var specs = new[]
        {
            (y: -0.22f, speed: 0.22f, alpha: 0.13f),
            (y: 0.2f, speed: -0.15f, alpha: 0.10f),
        };
        fog.bands = new FloorFog.Band[specs.Length];
        for (int i = 0; i < specs.Length; i++)
        {
            var band = Part("Band" + i, fogGO.transform, sprite, -1, new Vector3(0f, specs[i].y * map.size.y, -0.5f), specs[i].alpha);
            var sr = band.GetComponent<SpriteRenderer>();
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = new Vector2(width + period, sprite.bounds.size.y);
            sr.color = new Color(1f, 1f, 1f, specs[i].alpha);
            fog.bands[i] = new FloorFog.Band { renderer = sr, speed = specs[i].speed, alpha = specs[i].alpha, bob = 0.1f };
        }
    }
}
#endif
