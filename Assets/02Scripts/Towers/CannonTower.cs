using System.Collections;
using UnityEngine;

/// <summary>일정 주기(Rate)로 목표를 추적하는 발사체를 쏘는 타워</summary>
public class CannonTower : AttackTower
{
    [Header("Cannon")]
    [SerializeField]
    private GameObject projectilePrefab; // 발사체 프리팹

    protected override IEnumerator AttackRoutine()
    {
        while (IsTargetValid())
        {
            yield return new WaitForSeconds(Rate);

            // 기다리는 동안 목표가 죽거나 범위를 벗어났을 수 있음
            if (!IsTargetValid()) yield break;

            SpawnProjectile();
        }
    }

    private void SpawnProjectile()
    {
        var clone = PoolManager.Instance.Spawn(projectilePrefab, spawnPoint.position, Quaternion.identity);
        clone.GetComponent<Projectile>().Setup(attackTarget, TotalDamage);

        AudioManager.Play(SFX.CannonShoot);
    }
}
