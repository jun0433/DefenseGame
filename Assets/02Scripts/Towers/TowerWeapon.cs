using UnityEngine;

/// <summary>
/// 모든 타워의 공통 기능 (레벨, 업그레이드, 갈래 선택, 판매, 능력치 조회).
/// 타워별 동작은 하위 클래스에서 구현:
///   TowerWeapon ─┬─ AttackTower ─┬─ CannonTower (발사체, 갈래: 폭발탄 / 속사)
///                │               └─ LaserTower  (레이저, 갈래: 과충전 / 관통)
///                ├─ SlowTower  (범위 감속, 갈래: 빙결 / 동상 피해)
///                └─ BuffTower  (주변 공격 타워 강화, 갈래: 공격력 / 공격 속도)
/// 레벨: Lv1~3은 기본, Lv3 → Lv4로 올릴 때 갈래를 하나 고르고 Lv5까지 강화.
/// </summary>
public abstract class TowerWeapon : MonoBehaviour
{
    [Header("Commons")]
    [SerializeField]
    protected TowerTemplateSO towerTemplate;  // 타워 정보

    protected int level;  // 타워 레벨 (0부터)
    protected int branch = -1;  // 선택한 갈래 (-1이면 아직 선택 전)
    private SpriteRenderer spriteRenderer;
    private Sprite currentSprite;
    private Tile ownerTile; // 현재 타워가 배치된 타일

    protected TowerTemplateSO.Weapon Stat => towerTemplate.GetLevel(level, branch);

    public TowerTemplateSO Template => towerTemplate;
    public Sprite TowerSprite => currentSprite;
    public float Damage => Stat.damage;
    public float Rate => Stat.rate;
    public float Range => Stat.range;
    public float Slow => Stat.slow;
    public float Buff => Stat.buff;
    public int Level => level + 1;
    public int MaxLevel => towerTemplate.MaxLevelCount;
    public bool IsMaxLevel => Level >= MaxLevel;
    public int SellCost => Stat.sell;

    // ---- 갈래
    public int BranchIndex => branch;
    public bool HasBranch => branch >= 0;
    public string BranchName => HasBranch ? towerTemplate.branches[branch].name : "";

    /// <summary>다음 업그레이드에서 갈래를 골라야 하는지 (Lv3 → Lv4)</summary>
    public bool NeedsBranchChoice => !IsMaxLevel && !HasBranch && towerTemplate.HasBranches
                                     && level + 1 >= towerTemplate.BaseLevelCount;

    public int UpgradeCost => IsMaxLevel ? 0 : towerTemplate.GetLevel(level + 1, Mathf.Max(branch, 0)).cost;
    public int BranchUpgradeCost(int branchIndex) => towerTemplate.GetLevel(level + 1, branchIndex).cost;

    // 타워 정보 UI에 출력할 대표 능력치 (예: "Damage: 10", "Slow: 30%")
    public abstract string MainStatText { get; }

    // TowerSpawner에서 타워를 건설한 직후 호출
    public void Setup(Tile ownerTile)
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        currentSprite = Stat.sprite != null ? Stat.sprite : spriteRenderer.sprite;
        this.ownerTile = ownerTile;

        OnBuilt();
    }

    /// <summary>
    /// 다음 레벨로 업그레이드. 갈래를 골라야 하는 레벨이면 branchIndex 필수 (UI에서 선택).
    /// 골드가 부족하거나 갈래를 안 골랐으면 false
    /// </summary>
    public bool Upgrade(int branchIndex = -1)
    {
        if (IsMaxLevel) return false;

        bool choosing = NeedsBranchChoice;
        if (choosing && (branchIndex < 0 || branchIndex >= towerTemplate.branches.Length)) return false;

        int cost = choosing ? BranchUpgradeCost(branchIndex) : UpgradeCost;
        if (!PlayerGold.Instance.TrySpend(cost)) return false;

        if (choosing)
        {
            branch = branchIndex;
            Color tint = towerTemplate.branches[branch].tint;
            if (tint.a > 0f) spriteRenderer.color = tint;
        }

        level++;
        if (Stat.sprite != null) currentSprite = Stat.sprite;
        spriteRenderer.sprite = currentSprite;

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
