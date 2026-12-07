using System.Collections;
using UnityEngine;

/// <summary>목표에게 레이저를 계속 쏴서 초당 Damage만큼 피해를 주는 타워</summary>
public class LaserTower : AttackTower
{
    [Header("Laser")]
    [SerializeField]
    private LineRenderer lineRenderer;  // 레이저 선
    [SerializeField]
    private Transform hitEffect;    // 피격 효과
    [SerializeField]
    private LayerMask targetLayer;  // 광선 충돌 레이어

    private AudioSource laserAudio;  // 레이저 지속음

    protected override void OnBuilt()
    {
        // 레이저 지속음 (타워에 붙어서 같이 삭제됨)
        laserAudio = AudioManager.CreateLaserLoopSource(gameObject);
        SetLaserActive(false);

        base.OnBuilt();
    }

    protected override void OnUpgraded()
    {
        // 레벨이 오를수록 레이저가 굵어짐
        lineRenderer.startWidth = 0.15f + level * 0.06f;
        lineRenderer.endWidth = 0.12f;
    }

    protected override IEnumerator AttackRoutine()
    {
        SetLaserActive(true);

        while (IsTargetValid())
        {
            FireLaser();
            yield return null;
        }

        SetLaserActive(false);
    }

    private void FireLaser()
    {
        Vector3 direction = (attackTarget.transform.position - spawnPoint.position).normalized;
        var hits = Physics2D.RaycastAll(spawnPoint.position, direction, Range, targetLayer);

        // 같은 방향에 여러 적이 있을 수 있으므로 현재 목표와 같은 적만 처리
        for (int i = 0; i < hits.Length; ++i)
        {
            if (hits[i].transform != attackTarget.transform) continue;

            lineRenderer.SetPosition(0, spawnPoint.position);
            lineRenderer.SetPosition(1, new Vector3(hits[i].point.x, hits[i].point.y, 0) + Vector3.back);
            hitEffect.position = hits[i].point;

            // 초당 TotalDamage만큼 피해
            attackTarget.HP.TakeDamage(TotalDamage * Time.deltaTime);
            break;
        }
    }

    private void SetLaserActive(bool active)
    {
        lineRenderer.gameObject.SetActive(active);
        hitEffect.gameObject.SetActive(active);

        if (active)
        {
            AudioManager.Play(SFX.LaserStart);
            if (laserAudio != null && !laserAudio.isPlaying) laserAudio.Play();
        }
        else if (laserAudio != null)
        {
            laserAudio.Stop();
        }
    }
}
