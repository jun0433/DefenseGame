using System.Collections;
using UnityEngine;

/// <summary>
/// 목표에게 레이저를 계속 쏴서 초당 Damage만큼 피해를 주는 타워.
/// - 과충전 갈래(ramp > 0): 같은 적을 계속 쏘면 피해가 점점 증가 (최대 +200%)
/// - 관통 갈래(pierce > 0): 사거리 안의 다른 적에게도 50% 피해
/// - 버프 타워의 공격 속도 증가(Haste)는 레이저에서는 피해 증가로 적용
/// </summary>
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
    private float rampBonus;         // 과충전으로 쌓인 추가 피해 비율

    private const float MaxRampBonus = 2f;
    private const float PierceDamageRate = 0.5f;

    public override string MainStatText
    {
        get
        {
            string text = base.MainStatText + "/s";
            if (Stat.ramp > 0f) text += " " + Loc.T("Ramp");
            if (Stat.pierce > 0f) text += " " + Loc.T("Pierce");
            return text;
        }
    }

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
        rampBonus = 0f;     // 새 목표마다 과충전 초기화

        while (IsTargetValid())
        {
            // 다혈질 타워가 삐졌으면 레이저를 끄고 대기
            if (IsSulking)
            {
                SetLaserActive(false);
                while (IsSulking && IsTargetValid()) yield return null;
                if (!IsTargetValid()) break;
                SetLaserActive(true);
            }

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

            // 초당 TotalDamage만큼 피해 (공격 속도 버프와 과충전 반영)
            float dps = TotalDamage * (1f + HasteRate);
            if (Stat.ramp > 0f) rampBonus = Mathf.Min(MaxRampBonus, rampBonus + Stat.ramp * 0.5f * Time.deltaTime);

            // 관통: 목표가 죽어서 목록이 바뀌기 전에 먼저 처리
            if (Stat.pierce > 0f) PierceDamage(dps * PierceDamageRate * Time.deltaTime);

            attackTarget.HP.TakeDamage(dps * (1f + rampBonus) * Time.deltaTime);
            break;
        }
    }

    // 사거리 안의 목표가 아닌 모든 적에게 피해
    private void PierceDamage(float damage)
    {
        float rangeSqr = Range * Range;
        var enemies = EnemySpawner.Instance.EnemyList;
        for (int i = enemies.Count - 1; i >= 0; --i)
        {
            if (i >= enemies.Count) continue;
            var enemy = enemies[i];
            if (enemy == attackTarget || !enemy.IsAlive) continue;
            if ((enemy.transform.position - transform.position).sqrMagnitude > rangeSqr) continue;
            enemy.HP.TakeDamage(damage);
        }
    }

    private void SetLaserActive(bool active)
    {
        lineRenderer.gameObject.SetActive(active);
        hitEffect.gameObject.SetActive(active);
        Hero?.SetChanneling(active);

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
