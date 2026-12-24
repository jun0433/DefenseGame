using UnityEngine;

/// <summary>
/// 모든 타워의 공통 기능 (레벨, 업그레이드, 갈래 선택, 판매, 능력치 조회).
/// 타워별 동작은 하위 클래스에서 구현:
///   TowerWeapon ─┬─ AttackTower ─┬─ CannonTower (발사체, 갈래: 폭발탄 / 속사)
///                │               └─ LaserTower  (레이저, 갈래: 과충전 / 번개 폭풍)
///                ├─ SlowTower  (범위 감속, 갈래: 빙결 / 동상 피해)
///                └─ BuffTower  (주변 공격 타워 강화, 갈래: 공격력 / 공격 속도)
/// 레벨: Lv1~3은 기본, Lv3 → Lv4로 올릴 때 갈래를 하나 고르고 Lv5까지 강화.
/// 강화 도박: Lv4/Lv5 와 그 뒤의 ★ 강화는 확률로 성공 (실패하면 골드 소실, 가끔 레벨/★ 하락).
/// 성격: 지을 때 무작위로 정해짐 (TowerPersonality.cs)
/// </summary>
public enum UpgradeResult { Invalid, NoGold, Success, GreatSuccess, Failed, FailedDowngrade, FailedStarLost, FailedRefund }

public abstract class TowerWeapon : MonoBehaviour
{
    // ---- 강화 도박 수치
    public const int MaxStars = 5;                       // Lv5 이후 ★ 강화 최대 개수
    private const float StarPower = 0.12f;              // ★ 하나당 위력 +12%
    private static readonly float[] LevelChance = { 0.75f, 0.55f };          // Lv4, Lv5 성공률
    private static readonly float[] StarChance = { 0.5f, 0.4f, 0.3f, 0.25f, 0.2f };
    private const float GreatChance = 0.1f;             // 성공 중 대성공(★ +1) 확률
    private const float DowngradeChance = 0.25f;        // Lv5 실패 시 Lv3 으로 떨어질 확률
    private const float StarLossChance = 0.35f;         // ★ 강화 실패 시 ★ 하나 잃을 확률
    private const float StarCostRate = 0.4f;            // ★ 비용 = Lv5 비용 x 0.4 x (★+1)

    [Header("Commons")]
    [SerializeField]
    protected TowerTemplateSO towerTemplate;  // 타워 정보

    protected int level;  // 타워 레벨 (0부터)
    protected int branch = -1;  // 선택한 갈래 (-1이면 아직 선택 전)
    protected int stars;        // Lv5 이후 ★ 강화 수
    private Personality personality;
    private SpriteRenderer spriteRenderer;
    private Color baseColor = Color.white;
    private Sprite currentSprite;
    private Tile ownerTile; // 현재 타워가 배치된 타일

    protected TowerTemplateSO.Weapon Stat => towerTemplate.GetLevel(level, branch);

    public TowerTemplateSO Template => towerTemplate;
    public Sprite TowerSprite => currentSprite;

    // ---- 성격
    public Personality Personality => personality;
    public PersonalityInfo PersonalityInfo => TowerPersonality.Get(personality);

    /// <summary>성격 + ★ 를 반영한 위력 배율 (공격력, 버프량, 감속, 지속 피해)</summary>
    public float PowerMultiplier => PersonalityInfo.power * (1f + StarPower * stars);

    public float Damage => Stat.damage * PowerMultiplier;
    public float Rate => Stat.rate * PersonalityInfo.rate;
    public float Range => Stat.range * PersonalityInfo.range;
    public float Slow => Mathf.Min(0.85f, Stat.slow * PowerMultiplier);
    public float Buff => Stat.buff * PowerMultiplier;
    public int Level => level + 1;
    public int MaxLevel => towerTemplate.MaxLevelCount;
    public bool IsMaxLevel => Level >= MaxLevel;
    public int Stars => stars;
    /// <summary>더 강화할 수 있는지 (최대 레벨이어도 ★ 강화 가능)</summary>
    public bool CanUpgrade => !IsMaxLevel || stars < MaxStars;
    public int SellCost => Stat.sell;

    // ---- 갈래
    public int BranchIndex => branch;
    public bool HasBranch => branch >= 0;
    public string BranchName => HasBranch ? towerTemplate.branches[branch].name : "";

    /// <summary>다음 업그레이드에서 갈래를 골라야 하는지 (Lv3 → Lv4)</summary>
    public bool NeedsBranchChoice => !IsMaxLevel && !HasBranch && towerTemplate.HasBranches
                                     && level + 1 >= towerTemplate.BaseLevelCount;

    public int UpgradeCost
    {
        get
        {
            if (!CanUpgrade) return 0;
            if (IsMaxLevel) return ApplyCost(Stat.cost * StarCostRate * (stars + 1));
            return ApplyCost(towerTemplate.GetLevel(level + 1, Mathf.Max(branch, 0)).cost);
        }
    }
    public int BranchUpgradeCost(int branchIndex) => ApplyCost(towerTemplate.GetLevel(level + 1, branchIndex).cost);
    private int ApplyCost(float cost) => Mathf.Max(1, Mathf.RoundToInt(cost * PersonalityInfo.cost));

    /// <summary>다음 강화 성공 확률 (1 이면 도박 아님)</summary>
    public float SuccessChance
    {
        get
        {
            float chance;
            if (IsMaxLevel) chance = StarChance[Mathf.Clamp(stars, 0, StarChance.Length - 1)];
            else
            {
                int gambleIndex = level + 1 - towerTemplate.BaseLevelCount;   // Lv4 → 0, Lv5 → 1
                if (gambleIndex < 0) return 1f;
                chance = LevelChance[Mathf.Clamp(gambleIndex, 0, LevelChance.Length - 1)];
            }
            return Mathf.Min(0.95f, chance + PersonalityInfo.successBonus);
        }
    }

    public bool IsGamble => SuccessChance < 1f;

    // 타워 정보 UI에 출력할 대표 능력치 (예: "Damage: 10", "Slow: 30%")
    public abstract string MainStatText { get; }

    // TowerSpawner에서 타워를 건설한 직후 호출
    public void Setup(Tile ownerTile)
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        baseColor = spriteRenderer.color;
        currentSprite = Stat.sprite != null ? Stat.sprite : spriteRenderer.sprite;
        this.ownerTile = ownerTile;
        personality = TowerPersonality.Roll(this is AttackTower);

        OnBuilt();
    }

    /// <summary>예전 방식 호환용: 강화 시도 후 골드를 썼으면 true</summary>
    public bool Upgrade(int branchIndex = -1)
    {
        var r = TryUpgrade(branchIndex);
        return r != UpgradeResult.Invalid && r != UpgradeResult.NoGold;
    }

    /// <summary>
    /// 강화 시도. 갈래를 골라야 하는 레벨이면 branchIndex 필수 (UI에서 선택).
    /// Lv4 부터는 확률로 성공하며, 실패해도 골드는 사라집니다.
    /// </summary>
    public UpgradeResult TryUpgrade(int branchIndex = -1)
    {
        if (!CanUpgrade) return UpgradeResult.Invalid;

        bool starUp = IsMaxLevel;
        bool choosing = !starUp && NeedsBranchChoice;
        if (choosing && (branchIndex < 0 || branchIndex >= towerTemplate.branches.Length)) return UpgradeResult.Invalid;

        int cost = choosing ? BranchUpgradeCost(branchIndex) : UpgradeCost;
        float chance = SuccessChance;
        if (!PlayerGold.Instance.TrySpend(cost)) return UpgradeResult.NoGold;

        UpgradeResult result;
        if (chance < 1f && Random.value >= chance)
        {
            result = Fail(cost, starUp);
        }
        else
        {
            if (starUp) stars++;
            else
            {
                if (choosing)
                {
                    branch = branchIndex;
                    Color tint = towerTemplate.branches[branch].tint;
                    if (tint.a > 0f) baseColor = tint;
                }
                level++;
            }

            result = UpgradeResult.Success;
            if (chance < 1f && stars < MaxStars && Random.value < GreatChance * PersonalityInfo.greatMultiplier)
            {
                stars++;
                result = UpgradeResult.GreatSuccess;
            }
        }

        RefreshVisual();
        OnUpgraded();
        AudioManager.Play(result == UpgradeResult.Success || result == UpgradeResult.GreatSuccess ? SFX.Upgrade : SFX.Error);

        // 공격 타워는 공격력이, 버프 타워는 버프량이 바뀌었으므로 버프 다시 계산
        TowerSpawner.Instance.RefreshBuffs();

        return result;
    }

    private UpgradeResult Fail(int cost, bool starUp)
    {
        if (PersonalityInfo.safeFail)
        {
            PlayerGold.Instance.Add(cost / 2);
            return UpgradeResult.FailedRefund;
        }
        if (starUp && stars > 0 && Random.value < StarLossChance)
        {
            stars--;
            return UpgradeResult.FailedStarLost;
        }
        // Lv4 → Lv5 실패: 가끔 Lv3 으로 떨어짐 (갈래는 유지, 다시 Lv4 부터 도전)
        if (!starUp && HasBranch && level >= towerTemplate.BaseLevelCount && Random.value < DowngradeChance)
        {
            level--;
            return UpgradeResult.FailedDowngrade;
        }
        return UpgradeResult.Failed;
    }

    private void RefreshVisual()
    {
        if (Stat.sprite != null) currentSprite = Stat.sprite;
        spriteRenderer.sprite = currentSprite;
        spriteRenderer.color = baseColor;
    }

    /// <summary>다혈질 타워가 삐졌을 때 붉게 표시</summary>
    protected void SetSulkTint(bool sulking)
    {
        if (spriteRenderer == null) return;
        spriteRenderer.color = sulking ? Color.Lerp(baseColor, new Color(1f, 0.3f, 0.25f), 0.6f) : baseColor;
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

    // ---- 결과 메시지 (현재 언어)
    public static string ResultMessage(UpgradeResult r)
    {
        switch (r)
        {
            case UpgradeResult.Success: return Loc.T("UPGRADE SUCCESS!");
            case UpgradeResult.GreatSuccess: return Loc.T("GREAT SUCCESS! +1 STAR");
            case UpgradeResult.Failed: return Loc.T("UPGRADE FAILED... gold lost");
            case UpgradeResult.FailedDowngrade: return Loc.T("UPGRADE FAILED! Level dropped");
            case UpgradeResult.FailedStarLost: return Loc.T("UPGRADE FAILED! Star lost");
            case UpgradeResult.FailedRefund: return Loc.T("UPGRADE FAILED... half refunded");
            default: return "";
        }
    }
}
