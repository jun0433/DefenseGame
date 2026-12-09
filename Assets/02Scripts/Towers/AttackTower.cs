using System.Collections;
using UnityEngine;

/// <summary>
/// 적을 탐색해서 공격하는 타워의 공통 동작 (목표 탐색, 목표 쪽으로 몸 돌리기, 버프 적용).
/// 실제 공격 방식은 하위 클래스의 AttackRoutine()에서 구현.
/// </summary>
public abstract class AttackTower : TowerWeapon
{
    [SerializeField]
    protected Transform spawnPoint;   // 발사 위치

    protected Enemy attackTarget;      // 공격 대상

    // 버프 타워에게 받은 공격력 증가 비율 (여러 버프가 겹치면 가장 높은 값)
    public float BuffRate { get; private set; }
    // 버프 타워(공격 속도 갈래)에게 받은 공격 속도 증가 비율
    public float HasteRate { get; private set; }
    public float AddedDamage => Damage * BuffRate;
    public float TotalDamage => Damage + AddedDamage;

    public override string MainStatText => AddedDamage > 0f
        ? $"{Loc.T("Dmg")} {Damage:0.#} <color=red>+{AddedDamage:0.#}</color>"
        : $"{Loc.T("Dmg")} {Damage:0.#}";

    // ---- 다혈질: 가끔 삐져서 잠깐 공격을 멈춤
    private const float SulkCheckInterval = 3f;
    private const float SulkChance = 0.15f;
    private const float SulkDuration = 1.5f;
    private float sulkCheckTimer = SulkCheckInterval;
    private float sulkUntil;
    private bool sulkTinted;

    /// <summary>삐져서 공격을 멈춘 상태</summary>
    public bool IsSulking => Time.time < sulkUntil;

    public void ApplyBuff(float rate, float haste = 0f)
    {
        BuffRate = Mathf.Max(BuffRate, rate);
        HasteRate = Mathf.Max(HasteRate, haste);
    }

    public void ClearBuff()
    {
        BuffRate = 0f;
        HasteRate = 0f;
    }

    protected override void OnBuilt()
    {
        StartCoroutine(CombatLoop());
    }

    // 캐릭터가 목표 쪽으로 몸을 돌림 (이미지는 오른쪽을 보는 기준, 회전 대신 좌우 뒤집기)
    private SpriteRenderer body;
    private Vector3 spawnPointBase;
    private bool spawnPointCached;

    private void Update()
    {
        if (IsTargetValid()) FaceTarget();
        UpdateSulk();
    }

    private void FaceTarget()
    {
        if (body == null) body = GetComponentInChildren<SpriteRenderer>();
        if (body == null) return;
        float dx = attackTarget.transform.position.x - transform.position.x;
        if (Mathf.Abs(dx) < 0.05f) return;
        bool left = dx < 0f;
        body.flipX = left;
        if (spawnPoint != null)
        {
            if (!spawnPointCached) { spawnPointBase = spawnPoint.localPosition; spawnPointCached = true; }
            spawnPoint.localPosition = new Vector3(left ? -spawnPointBase.x : spawnPointBase.x, spawnPointBase.y, spawnPointBase.z);
        }
    }

    private void UpdateSulk()
    {
        if (Personality != Personality.Hothead) return;

        // 공격 중일 때만 가끔 삐짐
        if (attackTarget != null && !IsSulking)
        {
            sulkCheckTimer -= Time.deltaTime;
            if (sulkCheckTimer <= 0f)
            {
                sulkCheckTimer = SulkCheckInterval;
                if (Random.value < SulkChance) sulkUntil = Time.time + SulkDuration;
            }
        }

        bool sulking = IsSulking;
        if (sulking != sulkTinted)
        {
            sulkTinted = sulking;
            SetSulkTint(sulking);
        }
    }

    // 목표 탐색 -> 공격 -> (목표를 잃으면) 다시 탐색
    private IEnumerator CombatLoop()
    {
        while (true)
        {
            attackTarget = FindClosestTarget();

            if (attackTarget == null)
            {
                yield return null;
                continue;
            }

            // 목표가 유효한 동안 공격 (목표를 잃으면 끝남)
            yield return StartCoroutine(AttackRoutine());
            attackTarget = null;
        }
    }

    protected abstract IEnumerator AttackRoutine();

    protected bool IsTargetValid()
    {
        if (attackTarget == null || !attackTarget.IsAlive) return false;

        return (attackTarget.transform.position - transform.position).sqrMagnitude <= Range * Range;
    }

    private Enemy FindClosestTarget()
    {
        Enemy closest = null;
        float closestDistSqr = Range * Range;

        var enemies = EnemySpawner.Instance.EnemyList;
        for (int i = 0; i < enemies.Count; ++i)
        {
            if (!enemies[i].IsAlive) continue;

            float distSqr = (enemies[i].transform.position - transform.position).sqrMagnitude;
            if (distSqr <= closestDistSqr)
            {
                closestDistSqr = distSqr;
                closest = enemies[i];
            }
        }

        return closest;
    }
}
