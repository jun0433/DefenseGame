using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 공식으로 만드는 웨이브 데이터 (기본 40웨이브).
/// - 인스펙터에서 공식 값을 바꾸고 우클릭 메뉴(또는 컴포넌트 ⋮ 메뉴) "Generate Waves"를 누르면 waves 목록이 다시 만들어짐
/// - 만들어진 waves 목록의 특정 웨이브는 인스펙터에서 직접 고쳐도 됨 (다시 Generate 하면 덮어씀)
/// - 수치는 시뮬레이션으로 맞춤 (v2, 더 어렵게): 단순한 업그레이드 운영은 20~30웨이브 보스에서 막히고, 업그레이드 없이 타워만 늘리면 15웨이브 전후에서 막힘
/// </summary>
[CreateAssetMenu(fileName = "WaveDatabase", menuName = "DefenseGame/Wave Database")]
public class WaveDatabaseSO : ScriptableObject
{
    [System.Serializable]
    public struct EnemyUnlock
    {
        public GameObject prefab;
        public int fromWave;    // 이 웨이브부터 등장
        public int untilWave;   // 이 웨이브까지 등장 (0이면 끝까지)
    }

    [Header("Enemies")]
    public EnemyUnlock[] enemies;
    [Tooltip("보스 웨이브마다 순서대로 등장 (10웨이브 = 0번, 20웨이브 = 1번 ...)")]
    public GameObject[] bossPrefabs;

    [Header("Formula")]
    public int waveCount = 40;
    [Tooltip("웨이브마다 적 체력 배율 (1.12 = 웨이브당 +12%, 복리)")]
    public float hpGrowth = 1.12f;
    public float startEnemyCount = 8f;
    public float enemyCountPerWave = 1.0f;
    public int maxEnemyCount = 50;
    public float startSpawnTime = 1.1f;
    public float spawnTimeDecreasePerWave = 0.015f;
    public float minSpawnTime = 0.45f;
    [Tooltip("웨이브마다 처치 골드 증가 비율 (0.03 = 웨이브당 +3%)")]
    public float goldGrowthPerWave = 0.025f;
    public int clearBonusBase = 20;
    public int clearBonusPerWave = 3;

    [Header("Boss (bossEvery 웨이브마다 보스 1마리, 도착하면 게임 오버)")]
    public int bossEvery = 10;
    [Tooltip("보스 체력 = 보스 프리팹 체력 x 웨이브 체력 배율 x 이 값")]
    public float bossHpMultiplier = 7f;
    [Tooltip("보스 웨이브 호위 적 수 = 일반 웨이브 적 수 x 이 값 (0이면 보스만)")]
    public float bossEscortRatio = 0f;

    [Header("Generated Waves (직접 수정 가능)")]
    [SerializeField]
    private List<Wave> waves = new List<Wave>();

    private Wave[] cache;

    public IReadOnlyList<Wave> Waves => waves;
    public Wave[] WaveArray => cache != null && cache.Length == waves.Count ? cache : (cache = waves.ToArray());

    private void OnValidate() => cache = null;

    /// <summary>목록이 비어 있으면 공식으로 생성 (런타임 안전장치)</summary>
    public void EnsureGenerated()
    {
        if (waves.Count == 0) Generate();
        cache = null;
    }

    [ContextMenu("Generate Waves")]
    public void Generate()
    {
        waves.Clear();

        for (int w = 1; w <= waveCount; ++w)
        {
            float hp = Mathf.Pow(hpGrowth, w - 1);
            float gold = 1f + goldGrowthPerWave * (w - 1);
            int bonus = clearBonusBase + clearBonusPerWave * w;

            var list = new List<GameObject>();
            if (enemies != null)
            {
                foreach (var e in enemies)
                {
                    if (e.prefab == null) continue;
                    if (w < e.fromWave) continue;
                    if (e.untilWave > 0 && w > e.untilWave) continue;
                    list.Add(e.prefab);
                }
            }
            if (list.Count == 0 && enemies != null && enemies.Length > 0 && enemies[0].prefab != null) list.Add(enemies[0].prefab);

            int count = Mathf.Min(maxEnemyCount, Mathf.FloorToInt(startEnemyCount + enemyCountPerWave * (w - 1)));

            // 보스 웨이브: 호위 적을 줄이고 마지막에 보스 등장
            GameObject boss = null;
            if (bossEvery > 0 && w % bossEvery == 0 && bossPrefabs != null && bossPrefabs.Length > 0)
            {
                boss = bossPrefabs[Mathf.Clamp(w / bossEvery - 1, 0, bossPrefabs.Length - 1)];
                if (boss != null) count = Mathf.Max(0, Mathf.RoundToInt(count * bossEscortRatio));
            }

            waves.Add(new Wave
            {
                spawnTime = Mathf.Max(minSpawnTime, startSpawnTime - spawnTimeDecreasePerWave * (w - 1)),
                maxEnemyCount = count,
                enemyPrefabs = list.ToArray(),
                hpMultiplier = hp,
                speedMultiplier = 1f,
                goldMultiplier = gold,
                scale = 1f,
                clearBonus = boss != null ? bonus * 2 : bonus,
                isBoss = boss != null,
                bossPrefab = boss,
                bossHpMultiplier = boss != null ? hp * bossHpMultiplier : 0f,
            });
        }

        cache = null;
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }
}
