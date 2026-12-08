using System.Collections;
using UnityEngine;

/// <summary>
/// 적을 탐색해서 공격하는 타워의 공통 동작 (목표 탐색, 회전, 버프 적용).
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
        ? $"Dmg {Damage:0.#} <color=red>+{AddedDamage:0.#}</color>"
        : $"Dmg {Damage:0.#}";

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

    private void Update()
    {
        if (IsTargetValid()) RotateToTarget();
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

    private void RotateToTarget()
    {
        Vector3 direction = attackTarget.transform.position - transform.position;
        float degree = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, degree);
    }
}
