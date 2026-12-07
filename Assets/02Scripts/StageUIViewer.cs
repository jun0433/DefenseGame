using UnityEngine;
using TMPro;

// 체력/골드/웨이브/적 숫자 텍스트. 값이 바뀔 때만 이벤트로 갱신
public class StageUIViewer : MonoBehaviour
{
    [SerializeField]
    private TextMeshProUGUI textPlayerHP;   // 플레이어 체력 UI
    [SerializeField]
    private TextMeshProUGUI textPlayerGold;   // 플레이어 Gold UI
    [SerializeField]
    private TextMeshProUGUI textWave;       // 현재 웨이브
    [SerializeField]
    private TextMeshProUGUI textEnemyCount; // 적 숫자

    private void OnEnable()
    {
        PlayerHP.Instance.OnHPChanged += UpdateHP;
        PlayerGold.Instance.OnGoldChanged += UpdateGold;
        WaveSystem.Instance.OnWaveStarted += UpdateWave;
        EnemySpawner.Instance.OnEnemyCountChanged += UpdateEnemyCount;
    }

    private void OnDisable()
    {
        if (PlayerHP.HasInstance) PlayerHP.Instance.OnHPChanged -= UpdateHP;
        if (PlayerGold.HasInstance) PlayerGold.Instance.OnGoldChanged -= UpdateGold;
        if (WaveSystem.HasInstance) WaveSystem.Instance.OnWaveStarted -= UpdateWave;
        if (EnemySpawner.HasInstance) EnemySpawner.Instance.OnEnemyCountChanged -= UpdateEnemyCount;
    }

    private void Start()
    {
        // 시작 값 표시 (모든 Awake 이후)
        UpdateHP(PlayerHP.Instance.CurrentHP, PlayerHP.Instance.MaxHP);
        UpdateGold(PlayerGold.Instance.CurrentGold);
        UpdateWave(WaveSystem.Instance.CurrentWave);
        UpdateEnemyCount(EnemySpawner.Instance.CurrentEnemyCount, EnemySpawner.Instance.MaxEnemyCount);
    }

    private void UpdateHP(float current, float max) => textPlayerHP.text = $"{current}/{max}";
    private void UpdateGold(int gold) => textPlayerGold.text = $"{gold}";
    private void UpdateWave(int wave) => textWave.text = $"{wave}/{WaveSystem.Instance.MaxWave}";
    private void UpdateEnemyCount(int current, int max) => textEnemyCount.text = $"{current}/{max}";
}
