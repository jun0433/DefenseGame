using UnityEngine;

/// <summary>
/// 적의 특수 능력 (모두 선택 사항, 0이나 빈 값이면 없음).
/// 적 프리팹 루트(Enemy가 있는 오브젝트)에 붙여서 인스펙터에서 조합:
///   - 방어구: 받는 피해 감소
///   - 감속 면역 / 체력 재생
///   - 치유 오라: 주변 적 체력 회복
///   - 돌진: 일정 주기로 잠깐 빨라짐
///   - 소환: 일정 주기로 졸개 소환 (보스)
///   - 분열: 죽으면 작은 적 여러 마리로 나뉨
/// </summary>
[RequireComponent(typeof(Enemy))]
public class EnemyTraits : MonoBehaviour, IPoolable
{
    [Header("Defense")]
    [Range(0f, 0.9f)]
    public float armor;                 // 받는 피해 감소 비율 (0.5 = 절반만 받음)
    public bool slowImmune;             // 감속 타워 무시
    public float regenPerSecond;        // 초당 최대 체력 대비 회복 비율 (0.01 = 1%/s)

    [Header("Heal Aura")]
    public float healRadius;            // 치유 범위 (0이면 없음)
    public float healPercent = 0.06f;   // 한 번에 회복하는 최대 체력 비율
    public float healInterval = 2f;

    [Header("Dash")]
    public float dashInterval;          // 돌진 주기 (0이면 없음)
    public float dashDuration = 0.8f;
    public float dashSpeedMultiplier = 3f;

    [Header("Summon")]
    public GameObject summonPrefab;     // 소환할 적
    public int summonCount = 2;
    public float summonInterval = 4f;
    public float summonHpScale = 0.6f;  // 웨이브 기본 체력 배율 대비 졸개 체력

    [Header("Split On Death")]
    public GameObject splitPrefab;      // 죽으면 나오는 적
    public int splitCount = 2;
    public float splitHpScale = 0.5f;

    private Enemy enemy;
    private float healTimer, dashTimer, dashTime, summonTimer;
    private float childHpMultiplier = 1f;   // 졸개/분열체 체력 배율 (웨이브 기본 배율)

    public bool IsDashing => dashTime > 0f;
    public float DamageTakenMultiplier => 1f - Mathf.Clamp(armor, 0f, 0.9f);

    private void Awake()
    {
        enemy = GetComponent<Enemy>();
    }

    /// <summary>Enemy.ApplyWaveModifiers에서 호출 (보스는 자기 체력 배율이 커도 졸개는 웨이브 기본 배율 사용)</summary>
    public void SetChildHpMultiplier(float multiplier) => childHpMultiplier = Mathf.Max(0.01f, multiplier);

    public void OnSpawned()
    {
        healTimer = healInterval;
        dashTimer = dashInterval;
        dashTime = 0f;
        summonTimer = summonInterval;
    }

    public void OnDespawned() { }

    private void Update()
    {
        if (enemy == null || !enemy.IsAlive) return;
        float dt = Time.deltaTime;

        if (regenPerSecond > 0f) enemy.HP.Heal(enemy.HP.MaxHP * regenPerSecond * dt);

        if (healRadius > 0f)
        {
            healTimer -= dt;
            if (healTimer <= 0f)
            {
                healTimer = healInterval;
                HealNearby();
            }
        }

        if (dashInterval > 0f)
        {
            if (dashTime > 0f) dashTime -= dt;
            dashTimer -= dt;
            if (dashTimer <= 0f)
            {
                dashTimer = dashInterval;
                dashTime = dashDuration;
            }
        }

        if (summonPrefab != null && summonCount > 0)
        {
            summonTimer -= dt;
            if (summonTimer <= 0f)
            {
                summonTimer = summonInterval;
                for (int i = 0; i < summonCount; ++i)
                {
                    EnemySpawner.Instance.SpawnExtra(summonPrefab, enemy, childHpMultiplier * summonHpScale, i * 0.15f);
                }
            }
        }
    }

    private void HealNearby()
    {
        float radiusSqr = healRadius * healRadius;
        var enemies = EnemySpawner.Instance.EnemyList;
        for (int i = 0; i < enemies.Count; ++i)
        {
            var e = enemies[i];
            if (!e.IsAlive) continue;
            if ((e.transform.position - transform.position).sqrMagnitude > radiusSqr) continue;
            e.HP.Heal(e.HP.MaxHP * healPercent);
        }
    }

    /// <summary>EnemySpawner가 처치 시 호출: 분열체 생성</summary>
    public void OnKilled()
    {
        if (splitPrefab == null || splitCount <= 0) return;
        for (int i = 0; i < splitCount; ++i)
        {
            EnemySpawner.Instance.SpawnExtra(splitPrefab, enemy, childHpMultiplier * splitHpScale, i * 0.2f);
        }
    }
}
