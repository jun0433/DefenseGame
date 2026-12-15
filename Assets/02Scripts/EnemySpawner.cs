using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : Singleton<EnemySpawner>
{
    [SerializeField]
    private GameObject enemyHPPrefab;   // 적 체력 출력 Slider 프리팹

    [SerializeField]
    private Transform hpUIParent;   // 적 체력 UI 부모 오브젝트

    [SerializeField]
    private Transform[] wayPoints;  // 현재 스테이지의 이동 경로

    private readonly List<Enemy> enemyList = new List<Enemy>();  // 현재 맵에 존재하는 모든 적
    private Wave currentWave;       // 현재 웨이브 정보
    private int currentEnemyCount;  // 현재 웨이브에 남아있는 적
    private int extraEnemyCount;    // 소환/분열로 추가된 적 (최대 적 수에 더함)
    private bool isSpawning;        // 적을 생성하는 중인지
    private bool isWaveActive;      // 웨이브 진행 중 (생성 중이거나 적이 남아있음)

    // 적 생성/삭제는 EnemySpawner만 하기 때문에 외부에는 읽기 전용으로 공개
    public IReadOnlyList<Enemy> EnemyList => enemyList;

    // 현재 웨이브의 남은 적, 최대 적
    public int CurrentEnemyCount => currentEnemyCount;
    public int MaxEnemyCount => currentWave.maxEnemyCount + (currentWave.bossPrefab != null ? 1 : 0) + extraEnemyCount;
    public bool IsWaveRunning => isWaveActive;

    public event Action<int, int> OnEnemyCountChanged;  // (남은 적, 최대 적)
    public event Action OnWaveFinished;                 // 웨이브의 적 생성이 끝나고 모두 사라짐
    public event Action<Enemy, int> OnEnemyKilled;      // (처치된 적, 획득 골드)

    public void StartWave(Wave wave)
    {
        if (isWaveActive) return;

        currentWave = wave;
        extraEnemyCount = 0;
        currentEnemyCount = MaxEnemyCount;
        isWaveActive = true;
        OnEnemyCountChanged?.Invoke(currentEnemyCount, MaxEnemyCount);

        StartCoroutine(SpawnEnemy());
    }

    private IEnumerator SpawnEnemy()
    {
        isSpawning = true;

        bool hasEnemies = currentWave.enemyPrefabs != null && currentWave.enemyPrefabs.Length > 0;
        int count = hasEnemies ? currentWave.maxEnemyCount : 0;

        for (int i = 0; i < count; ++i)
        {
            // 웨이브에 등장하는 적 종류 중 임의로 선택
            GameObject prefab = currentWave.enemyPrefabs[UnityEngine.Random.Range(0, currentWave.enemyPrefabs.Length)];

            // 웨이브 배율(체력, 속도, 골드, 크기) 적용 후 이동 시작
            SpawnOnPath(prefab, currentWave.HP, currentWave.Speed, currentWave.Gold, currentWave.Scale, currentWave.HP);

            // 마지막 적 이후에는 기다리지 않음 (보스가 있으면 보스 전에 한 번 더 대기)
            if (i < count - 1 || currentWave.bossPrefab != null)
            {
                yield return new WaitForSeconds(currentWave.spawnTime);
            }
        }

        // 보스는 호위 적이 모두 나온 뒤 마지막에 등장 (졸개 체력은 웨이브 기본 배율 기준)
        if (currentWave.bossPrefab != null)
        {
            yield return new WaitForSeconds(currentWave.spawnTime);
            SpawnOnPath(currentWave.bossPrefab, currentWave.BossHP, currentWave.Speed, currentWave.Gold, 1f, currentWave.HP);
        }

        isSpawning = false;
        CheckWaveFinished();
    }

    private Enemy SpawnOnPath(GameObject prefab, float hp, float speed, float gold, float scale, float childHp)
    {
        var clone = PoolManager.Instance.Spawn(prefab, wayPoints[0].position, Quaternion.identity);
        SpawnPortal.NotifySpawn(wayPoints[0].position);   // 블랙홀이 크게 일렁임
        Enemy enemy = clone.GetComponent<Enemy>();

        enemy.ApplyWaveModifiers(hp, speed, gold, scale, childHp);
        enemy.Setup(wayPoints);
        enemyList.Add(enemy);
        enemy.HPBar = SpawnEnemyHP(enemy);   // 적 체력을 출력하는 UI
        return enemy;
    }

    /// <summary>
    /// 소환/분열로 경로 중간에 적 추가 (EnemyTraits에서 호출).
    /// source 위치에서 경로 뒤쪽으로 backOffset만큼 물러난 자리에 생성. 처치 골드는 절반.
    /// </summary>
    public void SpawnExtra(GameObject prefab, Enemy source, float hpMultiplier, float backOffset)
    {
        if (prefab == null || source == null || !isWaveActive) return;

        int next = Mathf.Clamp(source.CurrentWayPointIndex, 1, wayPoints.Length - 1);
        Vector3 position = Vector3.MoveTowards(source.transform.position, wayPoints[next - 1].position, backOffset);

        var clone = PoolManager.Instance.Spawn(prefab, position, Quaternion.identity);
        Enemy enemy = clone.GetComponent<Enemy>();

        enemy.ApplyWaveModifiers(hpMultiplier, currentWave.Speed, currentWave.Gold * 0.5f, 1f, hpMultiplier);
        enemy.Setup(wayPoints, next, position);
        enemyList.Add(enemy);
        enemy.HPBar = SpawnEnemyHP(enemy);

        extraEnemyCount++;
        currentEnemyCount++;
        OnEnemyCountChanged?.Invoke(currentEnemyCount, MaxEnemyCount);
    }

    // Enemy.OnDie()에서 호출
    public void DestroyEnemy(EnemyDestroyType type, Enemy enemy)
    {
        // 이미 처리된 적 (중복 호출 방지)
        if (!enemyList.Remove(enemy)) return;

        if (type == EnemyDestroyType.Arrive)
        {
            // 적이 목표 지점까지 도착
            // 보스가 도착하면 남은 체력과 관계없이 게임 오버
            float damage = enemy.GameOverOnArrive ? PlayerHP.Instance.CurrentHP : enemy.ArriveDamage;
            PlayerHP.Instance.TakeDamage(damage);
        }
        else if (type == EnemyDestroyType.Kill)
        {
            // 플레이어의 공격에 사망
            PlayerGold.Instance.Add(enemy.Gold);
            OnEnemyKilled?.Invoke(enemy, enemy.Gold);

            // 분열하는 적은 죽은 자리에서 작은 적 생성
            if (enemy.Traits != null) enemy.Traits.OnKilled();
            AudioManager.Play(SFX.EnemyDie);
            AudioManager.Play(SFX.Coin);
        }

        currentEnemyCount--;
        OnEnemyCountChanged?.Invoke(currentEnemyCount, MaxEnemyCount);

        // 체력 UI와 적 오브젝트를 풀에 반납
        PoolManager.Instance.Despawn(enemy.HPBar);
        enemy.HPBar = null;
        PoolManager.Instance.Despawn(enemy.gameObject);

        CheckWaveFinished();
    }

    private void CheckWaveFinished()
    {
        if (!isWaveActive || isSpawning || enemyList.Count > 0) return;

        isWaveActive = false;
        OnWaveFinished?.Invoke();
    }

    private GameObject SpawnEnemyHP(Enemy enemy)
    {
        // 적 체력 UI는 Canvas의 자식으로 생성
        var clone = PoolManager.Instance.Spawn(enemyHPPrefab, hpUIParent);

        // 계층 설정으로 바뀐 크기 다시 설정
        clone.transform.localScale = Vector3.one;

        // UI가 따라다닐 대상과 체력 정보 설정
        clone.GetComponent<FollowTargetUI>().SetTarget(enemy.HUDPoint);
        clone.GetComponent<EnemyHPViewer>().Setup(enemy.HP);

        return clone;
    }
}
