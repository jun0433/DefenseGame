using System;
using UnityEngine;

/// <summary>
/// 웨이브 진행.
/// - 첫 웨이브만 START 버튼으로 시작하고, 이후에는 웨이브가 끝나면 autoStartDelay초 뒤 자동으로 다음 웨이브 시작
/// - 카운트다운 중에 START(NEXT) 버튼을 누르면 바로 시작
/// - 웨이브 데이터는 WaveDatabaseSO가 있으면 그것을, 없으면 인스펙터의 waves 배열을 사용
/// </summary>
public class WaveSystem : Singleton<WaveSystem>
{
    [SerializeField]
    private WaveDatabaseSO waveDatabase;    // 40웨이브 데이터 (비어 있으면 아래 waves 사용)

    [SerializeField]
    private Wave[] waves;       // (예전 방식) 현재 스테이지의 모든 웨이브 정보

    [Header("Auto Start")]
    [SerializeField]
    private bool autoStartNextWave = true;  // 첫 웨이브 이후 자동 진행
    [SerializeField]
    private float autoStartDelay = 5f;      // 웨이브 사이 대기 시간 (게임 시간 기준, 2배속이면 빨리 지나감)

    private int currentWaveIndex = -1;  // 현재 웨이브 인덱스
    private float countdown = -1f;      // 다음 웨이브까지 남은 시간 (-1이면 카운트다운 없음)

    private Wave[] ActiveWaves => waveDatabase != null && waveDatabase.Waves.Count > 0 ? waveDatabase.WaveArray : waves;

    // 웨이브 정보 출력
    public int CurrentWave => currentWaveIndex + 1;
    public int MaxWave => ActiveWaves.Length;
    public bool IsLastWave => CurrentWave >= MaxWave;
    public Wave[] Waves => ActiveWaves;   // UI: 다음 웨이브 미리보기용
    public bool HasStarted => currentWaveIndex >= 0;

    // 카운트다운 (UI 표시용)
    public bool IsCountingDown => countdown >= 0f;
    public float Countdown => Mathf.Max(0f, countdown);

    // 대기 상태이고, 이전 웨이브가 완전히 끝났고, 웨이브가 남아있을 때만 시작 가능
    public bool CanStartWave => GameManager.Instance.State == GameState.Ready
                                && !EnemySpawner.Instance.IsWaveRunning
                                && !IsLastWave;

    public event Action<int> OnWaveStarted;     // 웨이브 번호 (1부터)
    public event Action<int> OnWaveCleared;     // 웨이브의 적이 모두 사라졌을 때
    public event Action<int, int> OnWaveBonus;  // (웨이브 번호, 클리어 보너스 골드)

    protected override void Awake()
    {
        base.Awake();

        if (waveDatabase != null) waveDatabase.EnsureGenerated();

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

    private void Update()
    {
        if (!IsCountingDown) return;

        if (!CanStartWave)
        {
            // 게임 오버 등으로 진행할 수 없으면 카운트다운 취소
            if (!GameManager.Instance.IsPlaying) countdown = -1f;
            return;
        }

        countdown -= Time.deltaTime;   // 일시정지(timeScale 0)면 멈추고, 2배속이면 빨리 줄어듦
        if (countdown <= 0f) StartWave();
    }

    // 웨이브 시작 버튼에서 호출 (카운트다운 중이면 바로 시작)
    public void StartWave()
    {
        if (!CanStartWave) return;

        countdown = -1f;
        currentWaveIndex++;
        EnemySpawner.Instance.StartWave(ActiveWaves[currentWaveIndex]);
        AudioManager.Play(SFX.WaveStart);

        OnWaveStarted?.Invoke(CurrentWave);
    }

    private void HandleWaveFinished()
    {
        if (currentWaveIndex < 0) return;

        // 웨이브 클리어 보너스 골드 (체력이 남아 있을 때만)
        int bonus = ActiveWaves[currentWaveIndex].clearBonus;
        if (bonus > 0 && !PlayerHP.Instance.IsDead)
        {
            PlayerGold.Instance.Add(bonus);
            OnWaveBonus?.Invoke(CurrentWave, bonus);
        }

        OnWaveCleared?.Invoke(CurrentWave);

        // 다음 웨이브 자동 시작 카운트다운
        if (autoStartNextWave && !IsLastWave && GameManager.Instance.IsPlaying)
        {
            countdown = autoStartDelay;
        }
    }
}

[System.Serializable]
public struct Wave
{
    public float spawnTime;     // 현재 웨이브 적 생성 주기
    public int maxEnemyCount;   // 현재 웨이브 적 등장 숫자
    public GameObject[] enemyPrefabs;   // 현재 웨이브 적 등장 종류

    [Header("Scaling (0이면 1배로 취급)")]
    public float hpMultiplier;      // 적 체력 배율
    public float speedMultiplier;   // 적 이동 속도 배율
    public float goldMultiplier;    // 처치 골드 배율
    public float scale;             // 적 크기 배율 (보스는 크게)
    public int clearBonus;          // 웨이브 클리어 보너스 골드
    public bool isBoss;             // 보스 웨이브 (배너/미리보기 표시용)

    [Header("Boss (호위 적이 다 나온 뒤 마지막에 등장)")]
    public GameObject bossPrefab;
    public float bossHpMultiplier;  // 보스 체력 배율 (0이면 hpMultiplier)

    public float HP => hpMultiplier > 0f ? hpMultiplier : 1f;
    public float Speed => speedMultiplier > 0f ? speedMultiplier : 1f;
    public float Gold => goldMultiplier > 0f ? goldMultiplier : 1f;
    public float Scale => scale > 0f ? scale : 1f;
    public float BossHP => bossHpMultiplier > 0f ? bossHpMultiplier : HP;
}
