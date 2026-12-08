using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class UIPopupTower : Singleton<UIPopupTower>
{
    [SerializeField]
    private Image imageTower;
    [SerializeField]
    private TextMeshProUGUI textDamage;
    [SerializeField]
    private TextMeshProUGUI textRate;
    [SerializeField]
    private TextMeshProUGUI textRange;
    [SerializeField]
    private TextMeshProUGUI textLevel;
    [SerializeField]
    private TextMeshProUGUI textUpgradeCost;
    [SerializeField]
    private TextMeshProUGUI textSellCost;
    [SerializeField]
    private TowerAttackRange towerAttackRange;
    [SerializeField]
    private Button buttonUpgrade;

    [SerializeField]
    private UIBranchChoice branchChoice;    // Lv3 → Lv4 갈래 선택 창 (없으면 첫 번째 갈래로 자동 선택)

    [SerializeField]
    private float iconScale = 1f;   // 타워 이미지 크기 배율 (UI 레이아웃용)

    private TowerWeapon currentTower;

    protected override void Awake()
    {
        base.Awake();
        UITextFit.FitAll(transform);
        OffPopup();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            OffPopup();
        }
    }

    public void OnPopup(Transform towerWeapon)
    {
        if (!GameManager.Instance.IsPlaying || GameManager.Instance.IsPaused) return;
        if (branchChoice != null) branchChoice.Hide();

        currentTower = towerWeapon.GetComponent<TowerWeapon>();
        UpdateTowerData();
        gameObject.SetActive(true);
        towerAttackRange.OnAttackRange(currentTower.transform.position, currentTower.Range);
    }

    public void OffPopup()
    {
        gameObject.SetActive(false);
        towerAttackRange.OffAttackRange();
        if (branchChoice != null && branchChoice.IsOpen) branchChoice.Hide();
    }

    private void UpdateTowerData()
    {
        // 공격 타워 이미지는 가로가 더 김
        Vector2 iconSize = currentTower is AttackTower ? new Vector2(88, 59) : new Vector2(59, 59);
        imageTower.rectTransform.sizeDelta = iconSize * iconScale;
        imageTower.sprite = currentTower.TowerSprite;

        // 타워 종류별 대표 능력치는 각 타워 클래스가 결정
        textDamage.text = currentTower.MainStatText;
        textRate.text = currentTower.Rate > 0f ? $"Rate {currentTower.Rate:0.##}s" : "Rate -";
        textRange.text = $"Range {currentTower.Range:0.#}";
        textLevel.text = currentTower.HasBranch
            ? $"Lv {currentTower.Level}/{currentTower.MaxLevel} {currentTower.BranchName}"
            : $"Lv {currentTower.Level}/{currentTower.MaxLevel}";
        textUpgradeCost.text = currentTower.IsMaxLevel ? "MAX"
            : currentTower.NeedsBranchChoice ? $"{Mathf.Min(currentTower.BranchUpgradeCost(0), currentTower.BranchUpgradeCost(1 % currentTower.Template.branches.Length))}+"
            : $"{currentTower.UpgradeCost}";
        textSellCost.text = $"{currentTower.SellCost}";

        buttonUpgrade.interactable = !currentTower.IsMaxLevel;
    }

    public void OnClickEventTowerUpgrade()
    {
        if (currentTower == null || currentTower.IsMaxLevel) return;

        // Lv3 → Lv4: 갈래 선택 창 열기
        if (currentTower.NeedsBranchChoice)
        {
            if (branchChoice != null)
            {
                branchChoice.Show(currentTower, ok => { if (ok) OnUpgraded(); });
                return;
            }
            if (currentTower.Upgrade(0)) OnUpgraded();
            else SystemTextViwer.Instance.PrintText(MESSAGE.MONEY);
            return;
        }

        if (currentTower.Upgrade())
        {
            OnUpgraded();
        }
        else
        {
            SystemTextViwer.Instance.PrintText(MESSAGE.MONEY);
        }
    }

    private void OnUpgraded()
    {
        if (currentTower == null) return;
        UpdateTowerData();
        towerAttackRange.OnAttackRange(currentTower.transform.position, currentTower.Range);
    }

    public void OnClickEventTowerSell()
    {
        if (currentTower == null) return;
        currentTower.Sell();
        currentTower = null;
        OffPopup();
    }
}
