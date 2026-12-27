#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// 메뉴: Tools > DefenseGame > Apply App Icon, Cursor, Splash
/// 1) Tools/ArtGen/AppIcon/data/*.b64 를 Assets/Textures/App 과 Assets/WebGLTemplates/GamblerDefense 에 풉니다.
/// 2) Player Settings 의 아이콘, 기본 커서, 스플래시 화면, WebGL 템플릿을 연결합니다.
/// 회사 이름, 제품 이름, 캔버스 크기는 바꾸지 않습니다. 여러 번 실행해도 됩니다.
/// 실행 후 Assets/Textures/App, Assets/WebGLTemplates, ProjectSettings/ProjectSettings.asset 을 커밋하세요.
/// </summary>
public static class AppIconBuilder
{
    const string DataDir = "Tools/ArtGen/AppIcon/data";
    const string Folder = "Assets/Textures/App/";
    const string LogoPath = "Assets/Textures/Title/Logo_EN.png";
    const string WebTemplate = "GamblerDefense";
    const float LogoSeconds = 2.5f;

    [Serializable] class Item { public string path; public string data; public string kind; }
    [Serializable] class Manifest { public Item[] items; }

    [MenuItem("Tools/DefenseGame/Apply App Icon, Cursor, Splash")]
    public static void Apply()
    {
        string root = Path.GetDirectoryName(Application.dataPath);
        string manifestPath = Path.Combine(root, DataDir, "manifest.json");
        if (!File.Exists(manifestPath)) { Debug.LogError("[AppIcon] manifest.json 을 찾지 못했습니다: " + manifestPath); return; }
        var man = JsonUtility.FromJson<Manifest>(File.ReadAllText(manifestPath));
        if (!WriteFiles(root, man)) return;

        ApplyIcons();
        PlayerSettings.defaultCursor = Tex("Cursor.png");
        PlayerSettings.cursorHotspot = new Vector2(1f, 1f);     // 화살 끝
        ApplySplash();
        PlayerSettings.WebGL.template = "PROJECT:" + WebTemplate;

        AssetDatabase.SaveAssets();
        Debug.Log("[AppIcon] 아이콘, 커서, 스플래시, WebGL 템플릿을 적용했습니다. Assets/Textures/App, Assets/WebGLTemplates, ProjectSettings 를 커밋하세요.");
    }

    static void ApplyIcons()
    {
        // 기본 아이콘: 따로 지정하지 않은 모든 플랫폼에 쓰임
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { Tex("Icon_Desktop.png") }, IconKind.Any);
        var set = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
        if (set == null || set.Length == 0 || set[0] == null)
            Debug.LogWarning("[AppIcon] 기본 아이콘이 연결되지 않았습니다. Player Settings > Default Icon 에 " + Folder + "Icon_Desktop.png 을 넣어 주세요.");

        // 휴대폰은 모서리를 OS 가 자르므로 꽉 찬 그림을 씀. 빌드 모듈이 없으면 종류가 비어 있어 건너뜀
        var square = Tex("Icon_Square.png");
        var layers = new[] { Tex("Icon_Adaptive_BG.png"), Tex("Icon_Adaptive_FG.png"), Tex("Icon_Adaptive_Mono.png") };
        foreach (var target in new[] { NamedBuildTarget.Android, NamedBuildTarget.iOS })
        {
            var kinds = PlayerSettings.GetSupportedIconKinds(target);
            if (kinds == null) continue;
            foreach (var kind in kinds)
            {
                var icons = PlayerSettings.GetPlatformIcons(target, kind);
                if (icons == null || icons.Length == 0) continue;
                foreach (var icon in icons)
                {
                    if (icon.maxLayerCount < 2) { icon.SetTextures(square); continue; }
                    var used = new Texture2D[Mathf.Min(icon.maxLayerCount, layers.Length)];     // 배경, 전경, (단색)
                    Array.Copy(layers, used, used.Length);
                    icon.SetTextures(used);
                }
                PlayerSettings.SetPlatformIcons(target, kind, icons);
            }
        }
    }

    static void ApplySplash()
    {
        PlayerSettings.SplashScreen.show = true;
        PlayerSettings.SplashScreen.background = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + "Splash_Background.png");
        PlayerSettings.SplashScreen.blurBackgroundImage = false;
        PlayerSettings.SplashScreen.overlayOpacity = 0f;        // 로고에 외곽선이 있어 배경을 어둡게 할 필요가 없음
        PlayerSettings.SplashScreen.backgroundColor = new Color32(0x12, 0x0c, 0x1e, 0xff);
        PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Static;   // 로딩 화면과 배경이 이어지게

        var logo = AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);
        if (logo == null)
        {
            Debug.LogWarning("[AppIcon] " + LogoPath + " 가 없어 스플래시 로고를 비워 둡니다. Apply Title Screen 메뉴를 먼저 실행하세요.");
            return;
        }
        var logos = new List<PlayerSettings.SplashScreenLogo> { PlayerSettings.SplashScreenLogo.Create(LogoSeconds, logo) };
        PlayerSettings.SplashScreen.logos = logos.ToArray();
    }

    static Texture2D Tex(string file)
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + file);
        if (tex == null) Debug.LogError("[AppIcon] 그림을 읽지 못했습니다: " + Folder + file);
        return tex;
    }

    static bool WriteFiles(string root, Manifest man)
    {
        foreach (var it in man.items)
        {
            string src = Path.Combine(root, DataDir, it.data);
            if (!File.Exists(src)) { Debug.LogError("[AppIcon] 원본이 없습니다: " + src); return false; }
            string dst = Path.Combine(root, it.path);
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            File.WriteAllBytes(dst, Convert.FromBase64String(File.ReadAllText(src).Trim()));
        }
        AssetDatabase.Refresh();

        foreach (var it in man.items)
        {
            if (it.kind == "web") continue;                     // 템플릿 파일은 그대로 복사만 됨
            var ti = AssetImporter.GetAtPath(it.path) as TextureImporter;
            if (ti == null) continue;
            ti.textureType = it.kind == "cursor" ? TextureImporterType.Cursor
                           : it.kind == "sprite" ? TextureImporterType.Sprite
                           : TextureImporterType.Default;
            if (it.kind == "sprite") ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.isReadable = it.kind == "cursor";
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }
        return true;
    }
}
#endif
