using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 공식으로 만드는 웨이브 데이터 (기본 40웨이브).
/// - 인스펙터에서 공식 값을 바꾸고 우클릭 메뉴(또는 컴포넌트 ⋮ 메뉴) "Generate Waves"를 누르면 waves 목록이 다시 만들어짐
/// - 만들어진 waves 목록의 특정 웨이브는 인스펙터에서 직접 고쳐도 됨 (다시 Generate 하면 덮어씀)
/// - 수치는 시뮬레이션으로 맞춤: 무난한 운영이면 40웨이브 클리어, 업그레이드 없이 타워만 늘리면 25웨이브 전후에서 막힘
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
    public GameObject bossPrefab;

    [Header("Formula")]
    public int waveCount = 40;
    [Tooltip("웨이브마다 적 체력 배율 (1.10 = 웨이브당 +10%, 복리)")]
    public float hpGrowth = 1.10f;
    public float startEnemyCount = 8f;
    public float enemyCountPerWave = 0.9f;
    public int maxEnemyCount = 45;
    public float startSpawnTime = 1.1f;
    public float spawnTimeDecreasePerWave = 0.015f;
    public float minSpawnTime = 0.45f;
    [Tooltip("웨이브마다 처치 골드 증가 비율 (0.03 = 웨이브당 +3%)")]
    public float goldGrowthPerWave = 0.03f;
    public int clearBonusBase = 20;
    public int clearBonusPerWave = 3;

    [Header("Boss (bossEvery 웨이브마다)")]
    public int bossEvery = 10;
    [Tooltip("일반 웨이브 체력 배율에 곱하는 값")]
    public float bossHpMultiplier = 12f;
    public float bossSpeedMultiplier = 0.7f;
    public float bossGoldMultiplier = 4f;
    public float bossScale = 1.5f;
    public float bossSpawnTime = 1.5f;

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

            bool boss = bossEvery > 0 && w % bossEvery == 0 && bossPrefab != null;
            if (boss)
            {
                waves.Add(new Wave
                {
                    spawnTime = bossSpawnTime,
                    maxEnemyCount = 1 + 2 * (w / bossEvery),
                    enemyPrefabs = new[] { bossPrefab },
                    hpMultiplier = hp * bossHpMultiplier,
                    speedMultiplier = bossSpeedMultiplier,
                    goldMultiplier = gold * bossGoldMultiplier,
                    scale = bossScale,
                    clearBonus = bonus,
                    isBoss = true,
                });
                continue;
            }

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

            waves.Add(new Wave
            {
                spawnTime = Mathf.Max(minSpawnTime, startSpawnTime - spawnTimeDecreasePerWave * (w - 1)),
                maxEnemyCount = Mathf.Min(maxEnemyCount, Mathf.FloorToInt(startEnemyCount + enemyCountPerWave * (w - 1))),
                enemyPrefabs = list.ToArray(),
                hpMultiplier = hp,
                speedMultiplier = 1f,
                goldMultiplier = gold,
                scale = 1f,
                clearBonus = bonus,
                isBoss = false,
            });
        }

        cache = null;
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }
}
