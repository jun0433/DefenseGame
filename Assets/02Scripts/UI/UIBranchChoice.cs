using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Lv3 타워를 Lv4로 올릴 때 두 갈래 중 하나를 고르는 창.
/// UIPopupTower가 Show(tower)로 열고, 카드 버튼을 누르면 해당 갈래로 업그레이드.
/// </summary>
public class UIBranchChoice : MonoBehaviour
{
    [System.Serializable]
    public struct Card
    {
        public Button button;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI descText;
        public TextMeshProUGUI costText;
        public Image colorBar;      // 갈래 색 표시 (선택)
    }

    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private Card[] cards = new Card[2];

    private TowerWeapon tower;
    private System.Action<UpgradeResult> onDone;  // 업그레이드 성공 여부

    private void Awake()
    {
        for (int i = 0; i < cards.Length; ++i)
        {
            int index = i;
            if (cards[i].button != null) cards[i].button.onClick.AddListener(() => Choose(index));
        }
        // 처음에는 꺼진 상태로 씬에 배치 (Awake는 처음 켜질 때 실행됨)
        UITextFit.FitAll(transform);
    }

    public bool IsOpen => gameObject.activeSelf;

    public void Show(TowerWeapon tower, System.Action<UpgradeResult> onDone)
    {
        this.tower = tower;
        this.onDone = onDone;

        var template = tower.Template;
        if (titleText != null) titleText.text = Loc.F("CHOOSE UPGRADE  (Lv{0})", tower.Level + 1);

        for (int i = 0; i < cards.Length; ++i)
        {
            bool has = template.branches != null && i < template.branches.Length;
            if (cards[i].button != null) cards[i].button.gameObject.SetActive(has);
            if (!has) continue;

            var b = template.branches[i];
            int cost = tower.BranchUpgradeCost(i);
            if (cards[i].nameText != null) cards[i].nameText.text = Loc.T(b.name);
            if (cards[i].descText != null) cards[i].descText.text = Loc.T(b.description);
            if (cards[i].costText != null)
            {
                bool ok = PlayerGold.Instance.CurrentGold >= cost;
                string chance = tower.IsGamble ? $" <size=70%><color=#B9C8D2>({Mathf.RoundToInt(tower.SuccessChance * 100)}%)</color></size>" : "";
                cards[i].costText.text = (ok ? $"{cost}" : $"<color=#EB5C5C>{cost}</color>") + chance;
            }
            if (cards[i].colorBar != null && b.tint.a > 0f) cards[i].colorBar.color = b.tint;
        }

        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
        tower = null;
        onDone = null;
    }

    private void Choose(int index)
    {
        if (tower == null) { Hide(); return; }

        var result = tower.TryUpgrade(index);
        var callback = onDone;
        if (result == UpgradeResult.NoGold)
        {
            // 골드 부족: 창은 열어 둔 채 안내만
            SystemTextViwer.Instance.PrintText(MESSAGE.MONEY);
            return;
        }
        Hide();
        callback?.Invoke(result);
    }
}
