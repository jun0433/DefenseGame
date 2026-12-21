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
    [SerializeField] private Image icon;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI priceText;
    [SerializeField] private Color priceOk = new Color(1f, 0.9f, 0.43f);
    [SerializeField] private Color priceNo = new Color(0.92f, 0.36f, 0.36f);
    [SerializeField] private Color dimColor = new Color(0.55f, 0.6f, 0.62f, 0.75f);

    public int Cost => towerTemplate != null && towerTemplate.weapon != null && towerTemplate.weapon.Length > 0
        ? towerTemplate.weapon[0].cost : 0;

    private void Awake()
    {
        // 이름/설명 칸이 카드 오른쪽 테두리까지 닿아 있어서, 오른쪽에 여백을 줘 글자가 테두리 안에서 줄어들게 함
        foreach (var t in GetComponentsInChildren<TMP_Text>(true))
        {
            if (t == priceText) continue;
            var m = t.margin;
            t.margin = new Vector4(m.x, m.y, Mathf.Max(m.z, 16f), m.w);
            if (!t.enableAutoSizing)
            {
                t.fontSizeMax = t.fontSize;
                t.fontSizeMin = Mathf.Max(10f, t.fontSize * 0.5f);
                t.enableAutoSizing = true;
            }
        }
    }

    private void OnEnable()
    {
        PlayerGold.Instance.OnGoldChanged += Refresh;
    }

    private void OnDisable()
    {
        if (PlayerGold.HasInstance) PlayerGold.Instance.OnGoldChanged -= Refresh;
    }

    private void Start()
    {
        if (priceText != null) priceText.text = Cost.ToString();
        Refresh(PlayerGold.Instance.CurrentGold);
    }

    private void Refresh(int gold)
    {
        bool ok = gold >= Cost;
        if (icon != null) icon.color = ok ? Color.white : dimColor;
        if (nameText != null) nameText.color = ok ? Color.white : dimColor;
        if (priceText != null) priceText.color = ok ? priceOk : priceNo;
    }
}
