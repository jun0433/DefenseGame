using System.Collections;
using UnityEngine;

/// <summary>
/// 일정 주기(Rate)로 목표를 추적하는 발사체를 쏘는 타워.
/// 폭발탄 갈래(splash > 0)는 맞은 자리 주변 적에게도 50% 피해.
/// </summary>
public class CannonTower : AttackTower
{
    [Header("Cannon")]
    [SerializeField]
    private GameObject projectilePrefab; // 발사체 프리팹

    public override string MainStatText => Stat.splash > 0f
        ? base.MainStatText + " " + Loc.T("Splash")
        : base.MainStatText;

    protected override IEnumerator AttackRoutine()
    {
        while (IsTargetValid())
        {
            // 버프 타워의 공격 속도 증가 반영
            yield return new WaitForSeconds(Rate / (1f + HasteRate));

            // 다혈질 타워가 삐졌으면 풀릴 때까지 대기
            while (IsSulking) yield return null;

            // 기다리는 동안 목표가 죽거나 범위를 벗어났을 수 있음
            if (!IsTargetValid()) yield break;

            SpawnProjectile();
        }
    }

    private void SpawnProjectile()
    {
        var clone = PoolManager.Instance.Spawn(projectilePrefab, spawnPoint.position, Quaternion.identity);
        clone.GetComponent<Projectile>().Setup(attackTarget, TotalDamage, Stat.splash);

        Hero?.PlayAttack();
        AudioManager.Play(SFX.CannonShoot);
    }
}
