using UnityEngine;

/// <summary>
/// 모든 타워의 공통 기능 (레벨, 업그레이드, 판매, 능력치 조회).
/// 타워별 동작은 하위 클래스에서 구현:
///   TowerWeapon ─┬─ AttackTower ─┬─ CannonTower (발사체)
///                │               └─ LaserTower  (레이저)
///                ├─ SlowTower  (범위 감속)
///                └─ BuffTower  (주변 공격 타워 공격력 증가)
/// </summary>
public abstract class TowerWeapon : MonoBehaviour
{
    [Header("Commons")]
    [SerializeField]
    protected TowerTemplateSO towerTemplate;  // 타워 정보

    protected int level;  // 타워 레벨 (0부터)
    private SpriteRenderer spriteRenderer;
    private Tile ownerTile; // 현재 타워가 배치된 타일

    protected TowerTemplateSO.Weapon Stat => towerTemplate.weapon[level];

    public Sprite TowerSprite => Stat.sprite;
    public float Damage => Stat.damage;
    public float Rate => Stat.rate;
    public float Range => Stat.range;
    public float Slow => Stat.slow;
    public float Buff => Stat.buff;
    public int Level => level + 1;
    public int MaxLevel => towerTemplate.weapon.Length;
    public bool IsMaxLevel => Level >= MaxLevel;
    public int UpgradeCost => IsMaxLevel ? 0 : towerTemplate.weapon[level + 1].cost;
    public int SellCost => Stat.sell;

    // 타워 정보 UI에 출력할 대표 능력치 (예: "Damage: 10", "Slow: 30%")
    public abstract string MainStatText { get; }

    // TowerSpawner에서 타워를 건설한 직후 호출
    public void Setup(Tile ownerTile)
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        this.ownerTile = ownerTile;

        OnBuilt();
    }

    public bool Upgrade()
    {
        if (IsMaxLevel) return false;
        if (!PlayerGold.Instance.TrySpend(UpgradeCost)) return false;

        level++;
        spriteRenderer.sprite = TowerSprite;

        OnUpgraded();
        AudioManager.Play(SFX.Upgrade);

        // 공격 타워는 공격력이, 버프 타워는 버프량이 바뀌었으므로 버프 다시 계산
        TowerSpawner.Instance.RefreshBuffs();

        return true;
    }

    public void Sell()
    {
        PlayerGold.Instance.Add(SellCost);
        AudioManager.Play(SFX.Sell);

        // 현재 타일에 다시 건설 가능하도록 설정
        ownerTile.isBuildTower = false;

        // 목록에서 먼저 제거한 뒤 파괴 (버프 재계산에서 제외)
        TowerSpawner.Instance.RemoveTower(this);
        Destroy(gameObject);
    }

    protected virtual void OnBuilt() { }
    protected virtual void OnUpgraded() { }
}
