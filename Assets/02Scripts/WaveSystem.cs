using System;
using UnityEngine;

public class WaveSystem : Singleton<WaveSystem>
{
    [SerializeField]
    private Wave[] waves;       // 현재 스테이지의 모든 웨이브 정보

    private int currentWaveIndex = -1;  // 현재 웨이브 인덱스

    // 웨이브 정보 출력
    public int CurrentWave => currentWaveIndex + 1;
    public int MaxWave => waves.Length;
    public bool IsLastWave => CurrentWave >= MaxWave;
    public Wave[] Waves => waves;   // UI: 다음 웨이브 미리보기용

    // 대기 상태이고, 이전 웨이브가 완전히 끝났고, 웨이브가 남아있을 때만 시작 가능
    public bool CanStartWave => GameManager.Instance.State == GameState.Ready
                                && !EnemySpawner.Instance.IsWaveRunning
                                && !IsLastWave;

    public event Action<int> OnWaveStarted;     // 웨이브 번호 (1부터)
    public event Action<int> OnWaveCleared;     // 웨이브의 적이 모두 사라졌을 때

    protected override void Awake()
    {
        base.Awake();

        // 스테이지가 시작되면 게임 흐름 관리자 생성
        _ = GameManager.Instance;
    }

    private void OnEnable()
    {
        EnemySpawner.Instance.OnWaveFinished += HandleWaveFinished;
    }

    private void OnDisable()
    {
        if (EnemySpawner.HasInstance) EnemySpawner.Instance.OnWaveFinished -= HandleWaveFinished;
    }

    // 웨이브 시작 버튼에서 호출
    public void StartWave()
    {
        if (!CanStartWave) return;

        currentWaveIndex++;
        EnemySpawner.Instance.StartWave(waves[currentWaveIndex]);
        AudioManager.Play(SFX.WaveStart);

        OnWaveStarted?.Invoke(CurrentWave);
    }

    private void HandleWaveFinished() => OnWaveCleared?.Invoke(CurrentWave);
}

[System.Serializable]
public struct Wave
{
    public float spawnTime;     // 현재 웨이브 적 생성 주기
    public int maxEnemyCount;   // 현재 웨이브 적 등장 숫자
    public GameObject[] enemyPrefabs;   // 현재 웨이브 적 등장 종류
}
