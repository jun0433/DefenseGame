using System.Collections;
using UnityEngine;

/// <summary>
/// 목표에게 레이저를 계속 쏴서 초당 Damage만큼 피해를 주는 타워.
/// - 과충전 갈래(ramp > 0): 같은 적을 계속 쏘면 피해가 점점 증가 (최대 +200%)
/// - 번개 폭풍 갈래(strike > 0): 레이저 대신 일정 주기(Rate)로 번개를 떨어뜨려 광역 피해 (LightningStorm)
/// - 버프 타워의 공격 속도 증가(Haste)는 레이저에서는 피해 증가, 번개에서는 주기 단축으로 적용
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

    private LightningStorm storm;    // 번개 폭풍 갈래에서 처음 공격할 때 생성
    private float nextStormTime;     // 목표가 바뀌어도 공격 간격 유지

    private bool IsStorm => Stat.strike > 0f;

    public override string MainStatText
    {
        get
        {
            if (IsStorm) return base.MainStatText + " " + Loc.T("Storm");

            string text = base.MainStatText + "/s";
            if (Stat.ramp > 0f) text += " " + Loc.T("Ramp");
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

    // 강화나 레벨 하락으로 공격 방식이 바뀌면 루틴이 끝나고 다음 탐색 때 새 방식으로 시작
    protected override IEnumerator AttackRoutine() => IsStorm ? StormRoutine() : LaserRoutine();

    private IEnumerator StormRoutine()
    {
        while (IsStorm && IsTargetValid())
        {
            if (!IsSulking && Time.time >= nextStormTime)
            {
                nextStormTime = Time.time + Rate / (1f + HasteRate);
                CastStorm();
            }
            yield return null;
        }
    }

    private void CastStorm()
    {
        if (storm == null)
        {
            storm = gameObject.AddComponent<LightningStorm>();
            storm.Init(lineRenderer.sharedMaterial, GetComponentInChildren<SpriteRenderer>().sharedMaterial, spawnPoint);
        }
        storm.Cast(attackTarget, Range, TotalDamage, Stat.strike, Stat.bolts);
        Hero?.PlayCast(LightningStorm.WarnTime);   // 내려찍는 순간 첫 번개가 떨어짐
    }

    private IEnumerator LaserRoutine()
    {
        SetLaserActive(true);
        rampBonus = 0f;     // 새 목표마다 과충전 초기화

        while (!IsStorm && IsTargetValid())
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

            attackTarget.HP.TakeDamage(dps * (1f + rampBonus) * Time.deltaTime);
            break;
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
