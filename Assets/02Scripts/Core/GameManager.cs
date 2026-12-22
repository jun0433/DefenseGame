using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState
{
    Ready = 0,          // 웨이브 사이 (타워 건설, 다음 웨이브 시작 가능)
    WaveInProgress,     // 웨이브 진행 중
    GameOver,           // 플레이어 체력 0
    Victory,            // 모든 웨이브 클리어
    Title               // 타이틀 화면 (게임 시작 전)
}

/// <summary>
/// 게임 전체 흐름(상태), 게임 속도(1x/2x), 일시정지, 재시작/타이틀 이동, 이번 판 기록 관리.
/// 다른 매니저의 이벤트를 구독해서 상태를 바꾸고, 상태가 바뀌면 OnStateChanged로 알림.
/// 씬에 배치하지 않아도 WaveSystem이 시작될 때 자동 생성됨.
/// </summary>
[AutoCreate]
public class GameManager : Singleton<GameManager>
{
    private const string BestWaveKey = "DefenseGame.BestWave";

    // 재시작(Retry)으로 씬을 다시 불러올 때는 타이틀을 건너뜀
    private static bool skipTitleOnNextLoad;

    public GameState State { get; private set; } = GameState.Ready;
    public bool IsPlaying => State == GameState.Ready || State == GameState.WaveInProgress;
    public bool IsGameEnded => State == GameState.GameOver || State == GameState.Victory;

    // ---- 게임 속도 / 일시정지
    public float GameSpeed { get; private set; } = 1f;
    public bool IsPaused { get; private set; }

    // ---- 이번 판 기록
    public int Kills { get; private set; }
    public int GoldEarned { get; private set; }
    public float PlayTime { get; private set; }
    public int BestWave => PlayerPrefs.GetInt(BestWaveKey, 0);
    public bool IsNewBest { get; private set; }

    public event Action<GameState> OnStateChanged;
    public event Action<float> OnSpeedChanged;
    public event Action<bool> OnPauseChanged;

    protected override void Awake()
    {
        base.Awake();

        // 타이틀 화면 UI가 씬에 있으면 타이틀부터 시작 (없으면 바로 게임 준비 상태)
        bool hasTitle = FindAnyObjectByType<UITitleScreen>(FindObjectsInactive.Include) != null;
        State = hasTitle && !skipTitleOnNextLoad ? GameState.Title : GameState.Ready;
        skipTitleOnNextLoad = false;

        ApplyTimeScale();
    }

    private void Start()
    {
        PlayerHP.Instance.OnDied += HandlePlayerDied;
        WaveSystem.Instance.OnWaveStarted += HandleWaveStarted;
        WaveSystem.Instance.OnWaveCleared += HandleWaveCleared;
        EnemySpawner.Instance.OnEnemyKilled += HandleEnemyKilled;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();

        if (PlayerHP.HasInstance) PlayerHP.Instance.OnDied -= HandlePlayerDied;
        if (WaveSystem.HasInstance)
        {
            WaveSystem.Instance.OnWaveStarted -= HandleWaveStarted;
            WaveSystem.Instance.OnWaveCleared -= HandleWaveCleared;
        }
        if (EnemySpawner.HasInstance) EnemySpawner.Instance.OnEnemyKilled -= HandleEnemyKilled;
    }

    private void Update()
    {
        if (IsPlaying && !IsPaused && WaveSystem.Instance.CurrentWave > 0) PlayTime += Time.unscaledDeltaTime;
    }

    // ---------------------------------------------------------------- 흐름

    /// <summary>타이틀 화면의 PLAY 버튼</summary>
    public void StartGame()
    {
        if (State != GameState.Title || GameIntro.IsPlaying) return;
        // 타이틀 퇴장 → (화면이 가려진 순간 상태 변경) → 바닥/UI 등장
        GameIntro.Instance.Play(() => ChangeState(GameState.Ready));
    }

    /// <summary>같은 판을 처음부터 다시 (타이틀 건너뜀)</summary>
    public void Restart()
    {
        skipTitleOnNextLoad = true;
        ReloadScene();
    }

    /// <summary>타이틀 화면으로</summary>
    public void GoToTitle()
    {
        skipTitleOnNextLoad = false;
        ReloadScene();
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void ReloadScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ---------------------------------------------------------------- 속도 / 일시정지

    public void ToggleSpeed() => SetSpeed(GameSpeed > 1f ? 1f : 2f);

    public void SetSpeed(float speed)
    {
        GameSpeed = Mathf.Max(0.1f, speed);
        ApplyTimeScale();
        OnSpeedChanged?.Invoke(GameSpeed);
    }

    public void TogglePause() => SetPaused(!IsPaused);

    public void SetPaused(bool paused)
    {
        if (paused && !IsPlaying) return;   // 타이틀/결과 화면에서는 일시정지 없음
        if (IsPaused == paused) return;

        IsPaused = paused;
        ApplyTimeScale();
        OnPauseChanged?.Invoke(IsPaused);
    }

    // 게임 중이고 일시정지가 아닐 때만 시간이 흐름
    private void ApplyTimeScale()
    {
        Time.timeScale = IsPlaying && !IsPaused ? GameSpeed : 0f;
    }

    // ---------------------------------------------------------------- 이벤트 처리

    private void HandleEnemyKilled(Enemy enemy, int gold)
    {
        Kills++;
        GoldEarned += gold;
    }

    private void HandleWaveStarted(int wave)
    {
        if (IsPlaying) ChangeState(GameState.WaveInProgress);
    }

    private void HandleWaveCleared(int wave)
    {
        if (!IsPlaying) return;
        ChangeState(WaveSystem.Instance.IsLastWave ? GameState.Victory : GameState.Ready);
    }

    private void HandlePlayerDied()
    {
        if (!IsPlaying) return;
        ChangeState(GameState.GameOver);
    }

    private void ChangeState(GameState newState)
    {
        if (State == newState) return;
        State = newState;

        if (IsGameEnded) SaveBestWave();
        if (!IsPlaying) IsPaused = false;

        ApplyTimeScale();   // 게임 오버/클리어/타이틀이면 정지
        OnStateChanged?.Invoke(State);
    }

    private void SaveBestWave()
    {
        // 게임 오버면 마지막으로 버틴 웨이브, 클리어면 전체 웨이브
        int reached = State == GameState.Victory ? WaveSystem.Instance.MaxWave : Mathf.Max(0, WaveSystem.Instance.CurrentWave - 1);
        IsNewBest = reached > BestWave;
        if (IsNewBest)
        {
            PlayerPrefs.SetInt(BestWaveKey, reached);
            PlayerPrefs.Save();
        }
    }

    /// <summary>결과 화면용: 이번 판에 클리어한 웨이브 수</summary>
    public int WavesCleared => State == GameState.Victory ? WaveSystem.Instance.MaxWave : Mathf.Max(0, WaveSystem.Instance.CurrentWave - 1);
}
