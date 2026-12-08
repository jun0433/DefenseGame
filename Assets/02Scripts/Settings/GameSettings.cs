using System;
using UnityEngine;

/// <summary>
/// 플레이어 환경설정 (볼륨, 음소거, 진동, 화면 흔들림).
/// PlayerPrefs 에 저장되어 게임을 껐다 켜도 유지됩니다.
/// 어디서든 GameSettings.BgmVolume 처럼 읽고, 값을 바꾸면 Changed 이벤트가 호출됩니다.
/// </summary>
public static class GameSettings
{
    private const string KeyBgm = "Settings.BgmVolume";
    private const string KeySfx = "Settings.SfxVolume";
    private const string KeyMute = "Settings.Muted";
    private const string KeyVibration = "Settings.Vibration";
    private const string KeyShake = "Settings.ScreenShake";
    private const string KeyStrength = "Settings.FeedbackStrength";

    private static bool loaded;
    private static float bgmVolume, sfxVolume, feedbackStrength;
    private static bool muted, vibration, screenShake;

    /// <summary>설정 값이 바뀌면 호출 (UI 갱신, 오디오 반영 등)</summary>
    public static event Action Changed;

    /// <summary>배경음 볼륨 0~1</summary>
    public static float BgmVolume
    {
        get { Load(); return bgmVolume; }
        set { Load(); Set(ref bgmVolume, Mathf.Clamp01(value), KeyBgm); }
    }

    /// <summary>효과음 볼륨 0~1</summary>
    public static float SfxVolume
    {
        get { Load(); return sfxVolume; }
        set { Load(); Set(ref sfxVolume, Mathf.Clamp01(value), KeySfx); }
    }

    /// <summary>전체 음소거</summary>
    public static bool Muted
    {
        get { Load(); return muted; }
        set { Load(); Set(ref muted, value, KeyMute); }
    }

    /// <summary>기기 진동 (모바일 햅틱 / 게임패드 진동)</summary>
    public static bool Vibration
    {
        get { Load(); return vibration; }
        set { Load(); Set(ref vibration, value, KeyVibration); }
    }

    /// <summary>피격 시 화면 흔들림</summary>
    public static bool ScreenShake
    {
        get { Load(); return screenShake; }
        set { Load(); Set(ref screenShake, value, KeyShake); }
    }

    /// <summary>진동/화면 흔들림 세기 0~1</summary>
    public static float FeedbackStrength
    {
        get { Load(); return feedbackStrength; }
        set { Load(); Set(ref feedbackStrength, Mathf.Clamp01(value), KeyStrength); }
    }

    /// <summary>PlayerPrefs 를 디스크에 기록 (설정창 닫을 때 호출)</summary>
    public static void Save() => PlayerPrefs.Save();

    /// <summary>모든 설정을 기본값으로</summary>
    public static void ResetToDefault()
    {
        Load();
        bgmVolume = 0.8f; sfxVolume = 1f; muted = false;
        vibration = true; screenShake = true; feedbackStrength = 0.7f;
        PlayerPrefs.SetFloat(KeyBgm, bgmVolume);
        PlayerPrefs.SetFloat(KeySfx, sfxVolume);
        PlayerPrefs.SetInt(KeyMute, 0);
        PlayerPrefs.SetInt(KeyVibration, 1);
        PlayerPrefs.SetInt(KeyShake, 1);
        PlayerPrefs.SetFloat(KeyStrength, feedbackStrength);
        Changed?.Invoke();
    }

    private static void Load()
    {
        if (loaded) return;
        loaded = true;
        bgmVolume = PlayerPrefs.GetFloat(KeyBgm, 0.8f);
        sfxVolume = PlayerPrefs.GetFloat(KeySfx, 1f);
        muted = PlayerPrefs.GetInt(KeyMute, 0) == 1;
        vibration = PlayerPrefs.GetInt(KeyVibration, 1) == 1;
        screenShake = PlayerPrefs.GetInt(KeyShake, 1) == 1;
        feedbackStrength = PlayerPrefs.GetFloat(KeyStrength, 0.7f);
    }

    private static void Set(ref float field, float value, string key)
    {
        if (Mathf.Approximately(field, value)) return;
        field = value;
        PlayerPrefs.SetFloat(key, value);
        Changed?.Invoke();
    }

    private static void Set(ref bool field, bool value, string key)
    {
        if (field == value) return;
        field = value;
        PlayerPrefs.SetInt(key, value ? 1 : 0);
        Changed?.Invoke();
    }

    // 에디터에서 Domain Reload 를 꺼도 플레이할 때마다 다시 읽도록
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        loaded = false;
        Changed = null;
    }
}
