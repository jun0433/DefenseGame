using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState
{
    Ready = 0,          // 웨이브 사이 (타워 건설, 다음 웨이브 시작 가능)
    WaveInProgress,     // 웨이브 진행 중
    GameOver,           // 플레이어 체력 0
    Victory             // 모든 웨이브 클리어
}

/// <summary>
/// 게임 전체 흐름(상태) 관리.
/// 다른 매니저의 이벤트를 구독해서 상태를 바꾸고, 상태가 바뀌면 OnStateChanged로 알림.
/// 씬에 배치하지 않아도 WaveSystem이 시작될 때 자동 생성됨.
/// </summary>
[AutoCreate]
public class GameManager : Singleton<GameManager>
{
    public GameState State { get; private set; } = GameState.Ready;
    public bool IsPlaying => State == GameState.Ready || State == GameState.WaveInProgress;

    public event Action<GameState> OnStateChanged;

    private void Start()
    {
        Time.timeScale = 1f;

        PlayerHP.Instance.OnDied += HandlePlayerDied;
        WaveSystem.Instance.OnWaveStarted += HandleWaveStarted;
        WaveSystem.Instance.OnWaveCleared += HandleWaveCleared;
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
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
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
        Time.timeScale = 0f;    // 게임 정지
    }

    private void ChangeState(GameState newState)
    {
        if (State == newState) return;
        State = newState;
        OnStateChanged?.Invoke(State);
    }
}
