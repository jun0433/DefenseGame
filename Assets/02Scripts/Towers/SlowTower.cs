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

    public float Dot => Stat.dot * PowerMultiplier;

    public override string MainStatText => Dot > 0f
        ? Loc.F("Slow {0}%", (Slow * 100).ToString("F0")) + " " + Loc.F("Dmg {0}/s", Dot.ToString("F0"))
        : Loc.F("Slow {0}%", (Slow * 100).ToString("F0"));

    protected override void OnBuilt()
    {
        if (slowArea == null)
        {
            var slow = GetComponentInChildren<Slow>(true);
            if (slow != null) slowArea = slow.transform;
        }
        if (slowArea != null) baseAreaScale = slowArea.localScale;
        baseRange = Stat.range;   // 프리팹 감속 영역은 성격 보정 전 기본 사거리 기준
        ApplyAreaScale();
    }

    protected override void OnUpgraded() => ApplyAreaScale();

    // 범위가 늘어나면 감속 영역(트리거)도 같이 키움
    private void ApplyAreaScale()
    {
        if (slowArea != null && baseRange > 0f) slowArea.localScale = baseAreaScale * (Range / baseRange);
    }

    [SerializeField]
    private float dotInterval = 1f; // 동상 피해 간격 (초). 초당 피해량은 같고, 이 간격마다 한 번에 줌

    private float dotTimer;

    /// <summary>동상 피해를 실제로 준 순간 (적이 하나 이상 맞았을 때). FrostNova 가 듣고 가시 고리를 퍼뜨림</summary>
    public event System.Action FrostbiteTick;

    private void Update()
    {
        if (Dot <= 0f) { dotTimer = 0f; return; }

        dotTimer += Time.deltaTime;
        if (dotTimer < dotInterval) return;
        dotTimer -= dotInterval;

        float rangeSqr = Range * Range;
        float damage = Dot * dotInterval;
        var enemies = EnemySpawner.Instance.EnemyList;
        bool hit = false;

        // 피해로 적이 죽으면 목록에서 빠지므로 뒤에서부터 순회
        for (int i = enemies.Count - 1; i >= 0; --i)
        {
            if (i >= enemies.Count) continue;
            var enemy = enemies[i];
            if (!enemy.IsAlive) continue;
            if ((enemy.transform.position - transform.position).sqrMagnitude > rangeSqr) continue;
            enemy.HP.TakeDamage(damage);
            hit = true;
        }

        if (hit) FrostbiteTick?.Invoke();
    }
}
