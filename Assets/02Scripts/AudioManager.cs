using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

// 효과음 종류
public enum SFX
{
    CannonShoot = 0, LaserStart, SlowFrost, Buff, Hit, EnemyDie, Coin,
    Build, Upgrade, Sell, WaveStart, BaseDamage, Error, Lightning
}

// 효과음 하나의 설정 (Inspector에서 오디오 파일과 볼륨을 직접 지정)
[System.Serializable]
public class SoundSetting
{
    public AudioClip clip;                  // 재생할 오디오 파일
    [Range(0f, 1f)]
    public float volume = 0.7f;             // 볼륨
    [Range(0f, 1f)]
    public float minInterval = 0.05f;       // 같은 소리 최소 재생 간격(초), 너무 자주 겹치는 것 방지
    [Range(0f, 0.3f)]
    public float pitchRandom = 0.05f;       // 재생할 때마다 피치를 +-이 값만큼 랜덤 변경

    [System.NonSerialized]
    public float lastPlayTime = -100f;
}

// 게임 전체 사운드 관리
// 04Prefabs/AudioManager 프리팹을 씬에 배치하고 Inspector에서 오디오/볼륨을 조절
// 플레이 중에도 Inspector 값을 바꾸면 바로 반영됨
// Inspector 볼륨은 기본 믹스, 플레이어가 환경설정에서 조절한 볼륨(GameSettings)이 그 위에 곱해짐
public class AudioManager : Singleton<AudioManager>
{
    [Header("Master")]
    [SerializeField, Range(0f, 1f)]
    private float masterVolume = 1f;        // 전체 볼륨
    [SerializeField, Range(0f, 1f)]
    private float sfxVolume = 0.8f;         // 효과음 전체 볼륨 (각 효과음 볼륨에 곱해짐)
    [SerializeField]
    private bool muteKeyEnabled = true;     // M 키로 음소거 토글 (환경설정의 음소거와 같은 값)
    [SerializeField]
    private int sfxChannelCount = 16;       // 동시에 재생 가능한 효과음 수

    [Header("BGM")]
    [SerializeField]
    private AudioClip bgmClip;
    [SerializeField, Range(0f, 1f)]
    private float bgmVolume = 0.45f;
    [SerializeField]
    private bool playBgmOnStart = true;

    [Header("Tower")]
    [SerializeField]
    private SoundSetting cannonShoot = new SoundSetting();
    [SerializeField]
    private SoundSetting laserStart = new SoundSetting();
    [SerializeField]
    private AudioClip laserLoopClip;        // 레이저가 나가는 동안 반복 재생
    [SerializeField, Range(0f, 1f)]
    private float laserLoopVolume = 0.25f;
    [SerializeField]
    private SoundSetting lightning = new SoundSetting { volume = 0.5f, minInterval = 0.06f, pitchRandom = 0.12f };  // 비워 두면 기본 천둥 소리(ThunderSound)
    [SerializeField]
    private SoundSetting slowFrost = new SoundSetting();
    [SerializeField]
    private SoundSetting buff = new SoundSetting();
    [SerializeField]
    private SoundSetting build = new SoundSetting();
    [SerializeField]
    private SoundSetting upgrade = new SoundSetting();
    [SerializeField]
    private SoundSetting sell = new SoundSetting();

    [Header("Enemy")]
    [SerializeField]
    private SoundSetting hit = new SoundSetting();
    [SerializeField]
    private SoundSetting enemyDie = new SoundSetting();
    [SerializeField]
    private SoundSetting coin = new SoundSetting();

    [Header("System")]
    [SerializeField]
    private SoundSetting waveStart = new SoundSetting();
    [SerializeField]
    private SoundSetting baseDamage = new SoundSetting();
    [SerializeField]
    private SoundSetting error = new SoundSetting();

    private AudioSource[] sfxSources;
    private AudioSource bgmSource;
    private readonly List<AudioSource> loopSources = new List<AudioSource>();
    private int nextChannel;
    private static bool warnedMissing;

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;

        // 효과음 채널 생성
        sfxSources = new AudioSource[Mathf.Max(1, sfxChannelCount)];
        for (int i = 0; i < sfxSources.Length; ++i)
        {
            sfxSources[i] = gameObject.AddComponent<AudioSource>();
            sfxSources[i].playOnAwake = false;
        }

        if (lightning.clip == null) lightning.clip = ThunderSound.Create();

        // 배경음 채널 생성
        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        bgmSource.priority = 0;
    }

    private void Start()
    {
        if (playBgmOnStart) PlayBGM(bgmClip);
    }

    private void Update()
    {
        // M 키로 전체 음소거 토글
        if (muteKeyEnabled && Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
        {
            GameSettings.Muted = !GameSettings.Muted;
            GameSettings.Save();
        }

        // Inspector 볼륨 + 환경설정 볼륨을 실시간 반영
        AudioListener.volume = GameSettings.Muted ? 0f : masterVolume;
        bgmSource.volume = BgmVolumeFinal;

        loopSources.RemoveAll(s => s == null);
        for (int i = 0; i < loopSources.Count; ++i)
        {
            loopSources[i].volume = LaserLoopVolumeFinal;
        }
    }

    // 어디서든 AudioManager.Play(SFX.Hit) 형태로 호출
    public static void Play(SFX type)
    {
        if (Instance == null)
        {
            if (!warnedMissing)
            {
                Debug.LogWarning("[AudioManager] No AudioManager in scene. Drag 04Prefabs/AudioManager prefab into the scene.");
                warnedMissing = true;
            }
            return;
        }
        Instance.PlaySFX(type);
    }

    public void PlaySFX(SFX type)
    {
        var setting = GetSetting(type);
        if (setting == null || setting.clip == null) return;

        // 같은 소리가 너무 자주 겹치지 않도록 제한
        float now = Time.unscaledTime;
        if (now - setting.lastPlayTime < setting.minInterval) return;
        setting.lastPlayTime = now;

        // 비어있는 채널 찾기 (없으면 순서대로 덮어씀)
        AudioSource source = null;
        for (int i = 0; i < sfxSources.Length; ++i)
        {
            var s = sfxSources[(nextChannel + i) % sfxSources.Length];
            if (!s.isPlaying) { source = s; break; }
        }
        if (source == null) source = sfxSources[nextChannel];
        nextChannel = (nextChannel + 1) % sfxSources.Length;

        source.clip = setting.clip;
        source.volume = setting.volume * SfxVolumeFinal;
        source.pitch = 1f + Random.Range(-setting.pitchRandom, setting.pitchRandom);
        source.Play();
    }

    public void PlayBGM(AudioClip clip)
    {
        if (clip == null) return;
        bgmSource.clip = clip;
        bgmSource.volume = BgmVolumeFinal;
        bgmSource.Play();
    }

    public void StopBGM() => bgmSource.Stop();

    // Inspector 볼륨 x 환경설정 볼륨
    private float BgmVolumeFinal => bgmVolume * GameSettings.BgmVolume;
    private float SfxVolumeFinal => sfxVolume * GameSettings.SfxVolume;
    private float LaserLoopVolumeFinal => laserLoopVolume * SfxVolumeFinal;

    // 레이저 타워용 반복 재생 AudioSource 생성 (owner 오브젝트에 붙어서 같이 삭제됨)
    public static AudioSource CreateLaserLoopSource(GameObject owner)
    {
        if (Instance == null || Instance.laserLoopClip == null) return null;

        var source = owner.AddComponent<AudioSource>();
        source.clip = Instance.laserLoopClip;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = Instance.LaserLoopVolumeFinal;
        Instance.loopSources.Add(source);
        return source;
    }

    private SoundSetting GetSetting(SFX type)
    {
        switch (type)
        {
            case SFX.CannonShoot: return cannonShoot;
            case SFX.LaserStart:  return laserStart;
            case SFX.SlowFrost:   return slowFrost;
            case SFX.Buff:        return buff;
            case SFX.Hit:         return hit;
            case SFX.EnemyDie:    return enemyDie;
            case SFX.Coin:        return coin;
            case SFX.Build:       return build;
            case SFX.Upgrade:     return upgrade;
            case SFX.Sell:        return sell;
            case SFX.WaveStart:   return waveStart;
            case SFX.BaseDamage:  return baseDamage;
            case SFX.Error:       return error;
            case SFX.Lightning:   return lightning;
        }
        return null;
    }
}
