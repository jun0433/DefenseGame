using System.Collections.Generic;

/// <summary>범위 안의 공격 타워 공격력을 Buff 비율만큼 증가시키는 타워</summary>
public class BuffTower : TowerWeapon
{
    public float Haste => Stat.haste;

    public override string MainStatText => Haste > 0f
        ? Loc.F("Buff {0}%", (Buff * 100).ToString("F0")) + " " + Loc.F("Spd {0}%", (Haste * 100).ToString("F0"))
        : Loc.F("Buff {0}%", (Buff * 100).ToString("F0"));

    protected override void OnBuilt() => AudioManager.Play(SFX.Buff);
    protected override void OnUpgraded() => AudioManager.Play(SFX.Buff);

    // TowerSpawner.RefreshBuffs()에서 호출
    public void ApplyBuff(IReadOnlyList<TowerWeapon> towers)
    {
        float rangeSqr = Range * Range;

        for (int i = 0; i < towers.Count; ++i)
        {
            if (towers[i] is not AttackTower attackTower) continue;

            if ((attackTower.transform.position - transform.position).sqrMagnitude <= rangeSqr)
            {
                attackTower.ApplyBuff(Buff, Haste);
            }
        }
    }
}
