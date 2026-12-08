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
    private TextMeshProUGUI textPersonality;   // 타워 성격 (없으면 레벨 줄 아래에 같이 표시)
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
    private bool lastWasGamble;     // 방금 강화가 확률 강화였는지 (성공 메시지 표시용)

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
        textRate.text = currentTower.Rate > 0f ? Loc.F("Rate {0}s", currentTower.Rate.ToString("0.##")) : Loc.T("Rate -");
        textRange.text = Loc.F("Range {0}", currentTower.Range.ToString("0.#"));

        string level = $"Lv {currentTower.Level}/{currentTower.MaxLevel}";
        if (currentTower.HasBranch) level += " " + Loc.T(currentTower.BranchName);
        if (currentTower.Stars > 0) level += $" <color=#FFE25A>{new string('★', currentTower.Stars)}</color>";
        string personality = TowerPersonality.Label(currentTower.Personality);
        if (textPersonality != null)
        {
            textLevel.text = level;
            textPersonality.text = personality;
        }
        else
        {
            textLevel.text = level + "\n<size=70%>" + personality + "</size>";
        }

        if (!currentTower.CanUpgrade)
        {
            textUpgradeCost.text = Loc.T("MAX");
        }
        else
        {
            string cost = currentTower.NeedsBranchChoice
                ? $"{Mathf.Min(currentTower.BranchUpgradeCost(0), currentTower.BranchUpgradeCost(1 % currentTower.Template.branches.Length))}+"
                : $"{currentTower.UpgradeCost}";
            // 도박 강화면 성공 확률도 같이 표시
            if (currentTower.IsGamble)
            {
                float p = currentTower.SuccessChance;
                string col = p >= 0.7f ? "#7BE07B" : p >= 0.45f ? "#FFE25A" : "#FF7A6A";
                cost += $" <size=75%><color={col}>{Mathf.RoundToInt(p * 100)}%</color></size>";
            }
            textUpgradeCost.text = cost;
        }
        textSellCost.text = $"{currentTower.SellCost}";

        buttonUpgrade.interactable = currentTower.CanUpgrade;
    }

    public void OnClickEventTowerUpgrade()
    {
        if (currentTower == null || !currentTower.CanUpgrade) return;
        lastWasGamble = currentTower.IsGamble;

        // Lv3 → Lv4: 갈래 선택 창 열기
        if (currentTower.NeedsBranchChoice)
        {
            if (branchChoice != null)
            {
                branchChoice.Show(currentTower, result => OnUpgradeResult(result));
                return;
            }
            OnUpgradeResult(currentTower.TryUpgrade(0));
            return;
        }

        OnUpgradeResult(currentTower.TryUpgrade());
    }

    /// <summary>강화 결과를 화면에 알리고 정보 갱신</summary>
    public void OnUpgradeResult(UpgradeResult result)
    {
        if (result == UpgradeResult.Invalid) return;
        if (result == UpgradeResult.NoGold)
        {
            SystemTextViwer.Instance.PrintText(MESSAGE.MONEY);
            return;
        }

        // 확률 강화였거나 실패했으면 결과 메시지 표시
        bool success = result == UpgradeResult.Success || result == UpgradeResult.GreatSuccess;
        if (result != UpgradeResult.Success || lastWasGamble)
        {
            var color = result == UpgradeResult.GreatSuccess ? new Color(1f, 0.89f, 0.35f)
                      : success ? new Color(0.48f, 0.88f, 0.48f) : new Color(1f, 0.42f, 0.38f);
            SystemTextViwer.Instance.PrintCustom(TowerWeapon.ResultMessage(result), color);
            if (result == UpgradeResult.GreatSuccess) HitFeedback.Play(0.35f);
        }
        OnUpgraded();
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
