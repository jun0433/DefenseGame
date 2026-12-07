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
    private float iconScale = 1f;   // 타워 이미지 크기 배율 (UI 레이아웃용)

    private TowerWeapon currentTower;

    protected override void Awake()
    {
        base.Awake();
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
        currentTower = towerWeapon.GetComponent<TowerWeapon>();
        UpdateTowerData();
        gameObject.SetActive(true);
        towerAttackRange.OnAttackRange(currentTower.transform.position, currentTower.Range);
    }

    public void OffPopup()
    {
        gameObject.SetActive(false);
        towerAttackRange.OffAttackRange();
    }

    private void UpdateTowerData()
    {
        // 공격 타워 이미지는 가로가 더 김
        Vector2 iconSize = currentTower is AttackTower ? new Vector2(88, 59) : new Vector2(59, 59);
        imageTower.rectTransform.sizeDelta = iconSize * iconScale;
        imageTower.sprite = currentTower.TowerSprite;

        // 타워 종류별 대표 능력치는 각 타워 클래스가 결정
        textDamage.text = currentTower.MainStatText;
        textRate.text = $"Rate: {currentTower.Rate}";
        textRange.text = $"Range: {currentTower.Range}";
        textLevel.text = $"Level: {currentTower.Level}";
        textUpgradeCost.text = $"{currentTower.UpgradeCost}";
        textSellCost.text = $"{currentTower.SellCost}";

        buttonUpgrade.interactable = !currentTower.IsMaxLevel;
    }

    public void OnClickEventTowerUpgrade()
    {
        if (currentTower.Upgrade())
        {
            UpdateTowerData();
            towerAttackRange.OnAttackRange(currentTower.transform.position, currentTower.Range);
        }
        else
        {
            SystemTextViwer.Instance.PrintText(MESSAGE.MONEY);
        }
    }

    public void OnClickEventTowerSell()
    {
        currentTower.Sell();
        OffPopup();
    }
}
