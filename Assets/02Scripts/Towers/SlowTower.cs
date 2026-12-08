using UnityEngine;

/// <summary>
/// 범위 안의 적을 감속시키는 타워.
/// 실제 감속 등록은 자식 오브젝트의 Slow(트리거 콜라이더)가 담당.
/// 동상 갈래(dot > 0)를 고르면 범위 안의 모든 적에게 초당 피해를 줌.
/// </summary>
public class SlowTower : TowerWeapon
{
    [SerializeField]
    private Transform slowArea;     // 감속 범위 (비워두면 Slow 컴포넌트가 붙은 자식)

    private float baseRange;        // 프리팹 기준 범위 (크기 조절용)
    private Vector3 baseAreaScale;

    public float Dot => Stat.dot;

    public override string MainStatText => Dot > 0f
        ? $"Slow: {Slow * 100:F0}%  Frost: {Dot:F0}/s"
        : $"Slow: {Slow * 100:F0}%";

    protected override void OnBuilt()
    {
        if (slowArea == null)
        {
            var slow = GetComponentInChildren<Slow>(true);
            if (slow != null) slowArea = slow.transform;
        }
        if (slowArea != null) baseAreaScale = slowArea.localScale;
        baseRange = Range;
    }

    protected override void OnUpgraded()
    {
        // 범위가 늘어나면 감속 영역(트리거)도 같이 키움
        if (slowArea != null && baseRange > 0f) slowArea.localScale = baseAreaScale * (Range / baseRange);
    }

    private void Update()
    {
        if (Dot <= 0f) return;

        float rangeSqr = Range * Range;
        float damage = Dot * Time.deltaTime;
        var enemies = EnemySpawner.Instance.EnemyList;

        // 피해로 적이 죽으면 목록에서 빠지므로 뒤에서부터 순회
        for (int i = enemies.Count - 1; i >= 0; --i)
        {
            if (i >= enemies.Count) continue;
            var enemy = enemies[i];
            if (!enemy.IsAlive) continue;
            if ((enemy.transform.position - transform.position).sqrMagnitude > rangeSqr) continue;
            enemy.HP.TakeDamage(damage);
        }
    }
}
