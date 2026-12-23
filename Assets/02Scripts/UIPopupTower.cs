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

    [Tooltip("시작할 때 정보창 배치를 코드로 다시 잡음 (레벨/별 줄, 성격 설명을 크게). 끄면 씬 배치 그대로 사용")]
    [SerializeField]
    private bool applyLayout = true;

    private TowerWeapon currentTower;
    private bool lastWasGamble;     // 방금 강화가 확률 강화였는지 (성공 메시지 표시용)

    protected override void Awake()
    {
        base.Awake();
        if (applyLayout) ApplyLayout();
        UITextFit.FitAll(transform);
        UITextFit.UseFontWith(textLevel, '★');   // ★ 를 보조 메쉬가 아닌 기본 폰트로 그려서 사라지지 않게
        OffPopup();
    }

    // ------------------------------------------------------------------ 배치 (창 크기 326 x 420 기준, 위에서부터 y)
    //  [TOWER INFO]                  [X]
    //  [아이콘]  Lv 5/5 ★★★☆☆
    //           갈래 이름
    //  성격 이름 + 설명 (두 줄까지, 줄바꿈)
    //  [ 공격력 / 공격 간격 / 사거리 ]
    //  [ 강화 ]              [ 판매 ]
    private void ApplyLayout()
    {
        var header = transform.Find("HUD_Label") as RectTransform;
        if (header != null)
        {
            PlaceTopLeft(header, new Vector2(16, -10), new Vector2(220, 26), new Vector2(0, 1));
            SetFont(header.GetComponent<TMP_Text>(), 20, 14, false);
        }

        var close = transform.Find("Btn_Close") as RectTransform;
        if (close != null)
        {
            close.anchorMin = close.anchorMax = close.pivot = new Vector2(1, 1);
            close.anchoredPosition = new Vector2(-8, -8);
            close.sizeDelta = new Vector2(48, 48);
            var x = close.GetComponentInChildren<TMP_Text>(true);
            if (x != null) { x.enableAutoSizing = false; x.fontSize = 28; }
        }

        // 아이콘
        var iconBg = transform.Find("HUD_IconBg") as RectTransform;
        if (iconBg != null) PlaceTopLeft(iconBg, new Vector2(60, -96), new Vector2(96, 96), new Vector2(0.5f, 0.5f));
        if (imageTower != null) PlaceTopLeft(imageTower.rectTransform, new Vector2(60, -96), imageTower.rectTransform.sizeDelta, new Vector2(0.5f, 0.5f));
        iconScale = 1f;

        // 레벨 + ★ + 갈래 : 아이콘 오른쪽, 닫기 버튼 아래
        if (textLevel != null)
        {
            PlaceTopStretch(textLevel.rectTransform, 118, 22, -58, 80);
            SetFont(textLevel, 28, 16, false);   // 줄바꿈 없이: 길면 줄 대신 글자 크기를 줄임
            textLevel.alignment = TextAlignmentOptions.Left;
            textLevel.lineSpacing = -4f;
        }

        // 성격 : 창 너비 전체, 두 줄까지
        if (textPersonality != null)
        {
            PlaceTopStretch(textPersonality.rectTransform, 16, 16, -150, 60);
            SetFont(textPersonality, 21, 14, true);
            textPersonality.alignment = TextAlignmentOptions.TopLeft;
            textPersonality.lineSpacing = -6f;
        }

        // 능력치 3줄
        var statBg = transform.Find("HUD_StatBg") as RectTransform;
        if (statBg != null) PlaceTopStretch(statBg, 14, 14, -212, 104);
        var stats = new[] { textDamage, textRate, textRange };
        for (int i = 0; i < stats.Length; ++i)
        {
            if (stats[i] == null) continue;
            PlaceTopStretch(stats[i].rectTransform, 28, 24, -214 - i * 33, 33);
            SetFont(stats[i], 23, 14, false);
        }

        // 강화 / 판매 버튼: 글자가 금색 테두리 안쪽(색칠된 면)에만 그려지도록 칸을 줄임
        // 버튼 이미지(UI_Button_*)의 테두리 두께: 좌우 14, 위 14, 아래 19 (그림자 포함). 아래는 금액이 테두리에 붙어 보이지 않게 4 더 띄움
        const float side = 16f, topEdge = 14f, bottomEdge = 23f, btnHeight = 88f;
        const float lineHeight = (btnHeight - topEdge - bottomEdge) * 0.5f;   // 이름 / 비용 한 줄씩
        foreach (var btnName in new[] { "UpgradeBtn", "SellBtn" })
        {
            var b = transform.Find(btnName) as RectTransform;
            if (b == null) continue;
            b.anchoredPosition = new Vector2(b.anchoredPosition.x, 12);
            b.sizeDelta = new Vector2(b.sizeDelta.x, btnHeight);

            foreach (var t in b.GetComponentsInChildren<TMP_Text>(true))
            {
                var rt = t.rectTransform;
                bool isCost = t.name.Contains("Cost");
                rt.pivot = new Vector2(0.5f, 0.5f);
                float bottom = isCost ? bottomEdge : bottomEdge + lineHeight;
                rt.anchorMin = new Vector2(0, 0);
                rt.anchorMax = new Vector2(1, 0);
                rt.offsetMin = new Vector2(side, bottom);
                rt.offsetMax = new Vector2(-side, bottom + lineHeight);
                SetFont(t, 18, 11, false);      // 한글/영어 모두 칸에 들어가는 크기로 통일
                t.alignment = TextAlignmentOptions.Center;
            }
        }
    }

    private static void PlaceTopLeft(RectTransform rt, Vector2 pos, Vector2 size, Vector2 pivot)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    /// <summary>창 너비로 늘어나는 줄 (left/right 여백, 위에서부터 top 위치와 높이)</summary>
    private static void PlaceTopStretch(RectTransform rt, float left, float right, float top, float height)
    {
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(left, top);
        rt.sizeDelta = new Vector2(-(left + right), height);
    }

    private static void SetFont(TMP_Text t, float max, float min, bool wrap)
    {
        if (t == null) return;
        t.fontSize = max;
        t.fontSizeMax = max;
        t.fontSizeMin = min;
        t.enableAutoSizing = true;      // UITextFit.FitAll 이 이 값을 다시 덮어쓰지 않음
        t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Truncate;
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

        // 1줄: 레벨 + 갈래 이름
        // 2줄: ★ (최대 레벨부터는 빈 별도 흐리게 보여줘서 몇 개 남았는지 알 수 있게)
        string level = $"Lv {currentTower.Level}/{currentTower.MaxLevel}";
        if (currentTower.HasBranch) level += $" <size=75%><color=#9FD4FF>{Loc.T(currentTower.BranchName)}</color></size>";
        if (currentTower.IsMaxLevel || currentTower.Stars > 0)
        {
            int filled = Mathf.Clamp(currentTower.Stars, 0, TowerWeapon.MaxStars);
            level += $"\n<color=#FFE25A>{new string('★', filled)}</color>"
                   + $"<color=#FFFFFF38>{new string('★', TowerWeapon.MaxStars - filled)}</color>";
        }
        string personality = TowerPersonality.Label(currentTower.Personality, 88);
        if (textPersonality != null)
        {
            textLevel.text = level;
            textPersonality.text = personality;
        }
        else
        {
            textLevel.text = level + "\n<size=70%>" + personality + "</size>";
        }
        textLevel.ForceMeshUpdate();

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
