using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

// 효과음 종류 (Resources/Audio/SFX_<이름>.wav 파일과 이름이 같아야 함)
public enum SFX
{
    CannonShoot = 0, LaserStart, SlowFrost, Buff, Hit, EnemyDie, Coin,
    Build, Upgrade, Sell, WaveStart, BaseDamage, Error
}

// 게임 전체 사운드 관리
// 씬에 따로 배치하지 않아도 게임 시작 시 자동으로 생성됨
// 씬에 직접 배치하면 Inspector에서 볼륨을 조절할 수 있음
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Volume")]
    [SerializeField, Range(0, 1)]
    private float bgmVolume = 0.45f;    // 배경음 볼륨
    [SerializeField, Range(0, 1)]
    private float sfxVolume = 0.8f;     // 효과음 볼륨
    [SerializeField]
    private int sfxChannelCount = 16;   // 동시에 재생 가능한 효과음 수

    [Header("BGM")]
    [SerializeField]
    private string bgmName = "BGM_Main";

    // 효과음별 세부 설정 (볼륨, 같은 소리의 최소 재생 간격, 피치 랜덤 범위)
    private struct SfxSetting
    {
        public float volume, minInterval, pitchRandom;
        public SfxSetting(float volume, float minInterval, float pitchRandom)
        {
            this.volume = volume; this.minInterval = minInterval; this.pitchRandom = pitchRandom;
        }
    }

    private static readonly Dictionary<SFX, SfxSetting> settings = new Dictionary<SFX, SfxSetting>
    {
        { SFX.CannonShoot, new SfxSetting(0.55f, 0.05f, 0.08f) },
        { SFX.LaserStart,  new SfxSetting(0.45f, 0.10f, 0.05f) },
        { SFX.SlowFrost,   new SfxSetting(0.45f, 0.30f, 0.06f) },
        { SFX.Buff,        new SfxSetting(0.70f, 0.20f, 0.00f) },
        { SFX.Hit,         new SfxSetting(0.50f, 0.04f, 0.12f) },
        { SFX.EnemyDie,    new SfxSetting(0.60f, 0.05f, 0.10f) },
        { SFX.Coin,        new SfxSetting(0.35f, 0.06f, 0.04f) },
        { SFX.Build,       new SfxSetting(0.80f, 0.05f, 0.03f) },
        { SFX.Upgrade,     new SfxSetting(0.75f, 0.05f, 0.00f) },
        { SFX.Sell,        new SfxSetting(0.65f, 0.05f, 0.00f) },
        { SFX.WaveStart,   new SfxSetting(0.80f, 0.50f, 0.00f) },
        { SFX.BaseDamage,  new SfxSetting(0.85f, 0.15f, 0.05f) },
        { SFX.Error,       new SfxSetting(0.55f, 0.15f, 0.00f) },
    };

    private readonly Dictionary<SFX, AudioClip> clips = new Dictionary<SFX, AudioClip>();
    private readonly Dictionary<SFX, float> lastPlayTime = new Dictionary<SFX, float>();
    private AudioSource[] sfxSources;
    private AudioSource bgmSource;
    private int nextChannel;
    private bool isMuted;

    public float BgmVolume
    {
        get => bgmVolume;
        set { bgmVolume = Mathf.Clamp01(value); ApplyVolume(); PlayerPrefs.SetFloat("BgmVolume", bgmVolume); }
    }
    public float SfxVolume
    {
        get => sfxVolume;
        set { sfxVolume = Mathf.Clamp01(value); ApplyVolume(); PlayerPrefs.SetFloat("SfxVolume", sfxVolume); }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (Instance == null && FindAnyObjectByType<AudioManager>() == null)
        {
            new GameObject("AudioManager").AddComponent<AudioManager>();
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        bgmVolume = PlayerPrefs.GetFloat("BgmVolume", bgmVolume);
        sfxVolume = PlayerPrefs.GetFloat("SfxVolume", sfxVolume);

        // 효과음 로드
        foreach (SFX type in System.Enum.GetValues(typeof(SFX)))
        {
            var clip = Resources.Load<AudioClip>("Audio/SFX_" + type);
            if (clip != null) clips[type] = clip;
            else Debug.LogWarning($"[AudioManager] Missing Resources/Audio/SFX_{type}");
        }

        // 효과음 채널 생성
        sfxSources = new AudioSource[sfxChannelCount];
        for (int i = 0; i < sfxChannelCount; ++i)
        {
            sfxSources[i] = gameObject.AddComponent<AudioSource>();
            sfxSources[i].playOnAwake = false;
        }

        // 배경음 재생
        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        bgmSource.priority = 0;
        bgmSource.clip = Resources.Load<AudioClip>("Audio/" + bgmName);
        bgmSource.volume = bgmVolume;
        if (bgmSource.clip != null) bgmSource.Play();
    }

    private void Update()
    {
        // M 키로 전체 음소거 토글
        if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
        {
            isMuted = !isMuted;
            AudioListener.volume = isMuted ? 0f : 1f;
        }
    }

    // 어디서든 AudioManager.Play(SFX.Hit) 형태로 호출
    public static void Play(SFX type)
    {
        if (Instance != null) Instance.PlaySFX(type);
    }

    public void PlaySFX(SFX type)
    {
        if (!clips.TryGetValue(type, out var clip)) return;

        var setting = settings[type];

        // 같은 소리가 너무 자주 겹치지 않도록 제한
        float now = Time.unscaledTime;
        if (lastPlayTime.TryGetValue(type, out float last) && now - last < setting.minInterval) return;
        lastPlayTime[type] = now;

        // 비어있는 채널 찾기 (없으면 가장 오래된 채널 사용)
        AudioSource source = null;
        for (int i = 0; i < sfxSources.Length; ++i)
        {
            var s = sfxSources[(nextChannel + i) % sfxSources.Length];
            if (!s.isPlaying) { source = s; break; }
        }
        if (source == null) source = sfxSources[nextChannel];
        nextChannel = (nextChannel + 1) % sfxSources.Length;

        source.clip = clip;
        source.volume = setting.volume * sfxVolume;
        source.pitch = 1f + Random.Range(-setting.pitchRandom, setting.pitchRandom);
        source.Play();
    }

    // 레이저처럼 계속 재생되는 소리를 위한 AudioSource 생성 (owner 오브젝트에 붙음)
    public static AudioSource CreateLoopSource(GameObject owner, string clipName, float volume)
    {
        var clip = Resources.Load<AudioClip>("Audio/" + clipName);
        if (clip == null) return null;

        var source = owner.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = volume * (Instance != null ? Instance.sfxVolume : 1f);
        return source;
    }

    private void ApplyVolume()
    {
        if (bgmSource != null) bgmSource.volume = bgmVolume;
    }
}
