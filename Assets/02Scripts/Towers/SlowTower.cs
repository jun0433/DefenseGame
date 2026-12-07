/// <summary>
/// 범위 안의 적을 감속시키는 타워.
/// 실제 감지는 자식 오브젝트의 Slow(트리거 콜라이더)가 담당.
/// </summary>
public class SlowTower : TowerWeapon
{
    public override string MainStatText => $"Slow: {Slow * 100}%";
}
