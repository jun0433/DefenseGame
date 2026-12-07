using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 오른쪽 타워 상점 카드. 골드가 부족하면 아이콘/이름을 어둡게, 가격을 빨갛게 표시.
/// 가격은 TowerTemplateSO 의 1레벨 cost 를 그대로 사용합니다.
/// </summary>
public class UITowerShopCard : MonoBehaviour
{
    [SerializeField] private TowerTemplateSO towerTemplate;
    [SerializeField] private PlayerGold playerGold;
    [SerializeField] private Image icon;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI priceText;
    [SerializeField] private Color priceOk = new Color(1f, 0.9f, 0.43f);
    [SerializeField] private Color priceNo = new Color(0.92f, 0.36f, 0.36f);
    [SerializeField] private Color dimColor = new Color(0.55f, 0.6f, 0.62f, 0.75f);

    private int lastState = -1;

    public int Cost => towerTemplate != null && towerTemplate.weapon != null && towerTemplate.weapon.Length > 0
        ? towerTemplate.weapon[0].cost : 0;

    private void Start()
    {
        if (priceText != null) priceText.text = Cost.ToString();
        Refresh(true);
    }

    private void Update() => Refresh(false);

    private void Refresh(bool force)
    {
        if (playerGold == null) return;
        int state = playerGold.CurrentGold >= Cost ? 1 : 0;
        if (!force && state == lastState) return;
        lastState = state;
        bool ok = state == 1;
        if (icon != null) icon.color = ok ? Color.white : dimColor;
        if (nameText != null) nameText.color = ok ? Color.white : dimColor;
        if (priceText != null) priceText.color = ok ? priceOk : priceNo;
    }
}
