#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// 메뉴: Tools > DefenseGame > Install Korean Font
/// 한글 표시용 폰트를 설치합니다.
///   1) Noto Sans KR Bold (Google, SIL Open Font License 1.1: 상업적 사용/수정/배포 자유, 폰트 단독 판매만 금지)
///      를 Assets/Fonts/NotoSansKR/ 에 내려받음 (이미 있으면 건너뜀)
///   2) 그 폰트로 Dynamic TMP 폰트 에셋을 만들고 (쓰인 글자만 그때그때 아틀라스에 추가)
///   3) 기존 영어 폰트(LiberationSans SDF)와 TMP 기본 설정의 Fallback 에 추가
/// → 기존 글자 모양은 그대로, 한글만 Noto Sans KR 로 표시됩니다.
/// 인터넷이 안 되면: NotoSansKR-Bold.otf 를 직접 받아 Assets/Fonts/NotoSansKR/ 에 넣고 다시 실행하세요.
/// 라이선스 원문: Assets/Fonts/NotoSansKR/OFL.txt (게임과 함께 배포할 때 같이 두면 됩니다)
/// </summary>
public static class KoreanFontInstaller
{
    const string Dir = "Assets/Fonts/NotoSansKR";
    const string FontPath = Dir + "/NotoSansKR-Bold.otf";
    const string AssetPath = Dir + "/NotoSansKR-Bold SDF.asset";
    const string Url = "https://raw.githubusercontent.com/notofonts/noto-cjk/main/Sans/SubsetOTF/KR/NotoSansKR-Bold.otf";
    const string MainFontGuid = "8f586378b4e144a9851e7b34d9b748ee";   // LiberationSans SDF (씬 기본 폰트)

    [MenuItem("Tools/DefenseGame/Install Korean Font")]
    public static void InstallMenu()
    {
        if (Install()) EditorUtility.DisplayDialog("Korean Font", "한글 폰트(Noto Sans KR) 설치 완료.\n설정 창에서 언어를 한국어로 바꿔 확인하세요.", "OK");
    }

    public static bool Install()
    {
        Directory.CreateDirectory(Dir);
        if (!File.Exists(FontPath) && !Download()) return false;

        AssetDatabase.ImportAsset(FontPath);
        var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        if (font == null) { Debug.LogError("[KoreanFont] 폰트 파일을 불러오지 못했습니다: " + FontPath); return false; }

        var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
        if (fontAsset == null) fontAsset = CreateFontAsset(font);
        if (fontAsset == null) return false;

        AddFallbacks(fontAsset);
        AssetDatabase.SaveAssets();
        Debug.Log("[KoreanFont] 한글 폰트 설치 완료: " + AssetPath + " (Fallback 연결됨)");
        return true;
    }

    static bool Download()
    {
        try
        {
            using (var req = UnityWebRequest.Get(Url))
            {
                var op = req.SendWebRequest();
                while (!op.isDone)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("Korean Font", "Noto Sans KR 내려받는 중... (약 5MB)", req.downloadProgress))
                    {
                        req.Abort();
                        break;
                    }
                    System.Threading.Thread.Sleep(50);
                }
                EditorUtility.ClearProgressBar();

                if (req.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError("[KoreanFont] 내려받기 실패: " + req.error + "\n직접 받아서 " + FontPath + " 에 넣고 다시 실행하세요: " + Url);
                    return false;
                }
                var bytes = req.downloadHandler.data;
                // OpenType(CFF) 파일은 "OTTO" 로 시작
                if (bytes == null || bytes.Length < 1000000 || bytes[0] != 'O' || bytes[1] != 'T' || bytes[2] != 'T' || bytes[3] != 'O')
                {
                    Debug.LogError("[KoreanFont] 받은 파일이 폰트가 아닙니다. 직접 받아서 " + FontPath + " 에 넣어 주세요: " + Url);
                    return false;
                }
                File.WriteAllBytes(FontPath, bytes);
                return true;
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    static TMP_FontAsset CreateFontAsset(Font font)
    {
        // Dynamic: 게임에서 실제로 쓰는 글자만 아틀라스에 그려 넣음 (한글 1만여 자를 미리 굽지 않음)
        var fa = TMP_FontAsset.CreateFontAsset(font, 64, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        if (fa == null) { Debug.LogError("[KoreanFont] TMP 폰트 에셋을 만들지 못했습니다."); return null; }
        fa.name = Path.GetFileNameWithoutExtension(AssetPath);

        AssetDatabase.CreateAsset(fa, AssetPath);
        if (fa.atlasTextures != null && fa.atlasTextures.Length > 0 && fa.atlasTextures[0] != null)
        {
            fa.atlasTextures[0].name = fa.name + " Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        }
        if (fa.material != null)
        {
            fa.material.name = fa.name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
        }
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(AssetPath);
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
    }

    static void AddFallbacks(TMP_FontAsset korean)
    {
        // 1) 씬 기본 폰트의 Fallback
        var mainPath = AssetDatabase.GUIDToAssetPath(MainFontGuid);
        var main = string.IsNullOrEmpty(mainPath) ? null : AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(mainPath);
        if (main == null) main = TMP_Settings.defaultFontAsset;
        if (main != null && main != korean)
        {
            if (main.fallbackFontAssetTable == null) main.fallbackFontAssetTable = new List<TMP_FontAsset>();
            if (!main.fallbackFontAssetTable.Contains(korean))
            {
                main.fallbackFontAssetTable.Add(korean);
                EditorUtility.SetDirty(main);
            }
        }

        // 2) TMP 전체 기본 Fallback (다른 폰트를 쓰는 글자도 한글이 보이도록)
        var settings = TMP_Settings.instance;
        if (settings != null)
        {
            var list = TMP_Settings.fallbackFontAssets;
            if (list != null && !list.Contains(korean))
            {
                list.Add(korean);
                EditorUtility.SetDirty(settings);
            }
        }
    }
}
#endif
