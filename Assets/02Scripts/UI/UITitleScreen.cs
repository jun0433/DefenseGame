using UnityEngine;
using TMPro;

/// <summary>
/// 타이틀 화면. 씬에 이 컴포넌트가 있으면 게임은 타이틀 상태로 시작함 (GameManager 참고).
/// PLAY → 게임 준비 상태, QUIT → 종료. 최고 기록(도달 웨이브) 표시.
/// </summary>
public class UITitleScreen : MonoBehaviour
{
    [SerializeField] private GameObject root;               // 타이틀 패널 (비워두면 자기 자신)
    [SerializeField] private TextMeshProUGUI bestWaveText;  // "BEST: WAVE 12"


    private void Awake()
    {
        if (root == null) root = gameObject;
    }

    private void OnEnable()
    {
        GameManager.Instance.OnStateChanged += HandleStateChanged;
        Loc.Changed += HandleLanguageChanged;
    }

    private void HandleLanguageChanged()
    {
        if (GameManager.HasInstance) Refresh(GameManager.Instance.State);
    }

    private void OnDisable()
    {
        if (GameManager.HasInstance) GameManager.Instance.OnStateChanged -= HandleStateChanged;
        Loc.Changed -= HandleLanguageChanged;
    }

    private void Start()
    {
        Refresh(GameManager.Instance.State);
    }

    private void HandleStateChanged(GameState state) => Refresh(state);

    private void Refresh(GameState state)
    {
        bool show = state == GameState.Title;
        if (root.activeSelf != show) root.SetActive(show);

        if (show && bestWaveText != null)
        {
            int best = GameManager.Instance.BestWave;
            int max = WaveSystem.Instance.MaxWave;
            bestWaveText.text = best > 0 ? Loc.F("BEST: WAVE {0} / {1}", best, max) : Loc.F("SURVIVE {0} WAVES", max);
        }
    }

    // 버튼 OnClick
    public void OnClickPlay() => GameManager.Instance.StartGame();
    public void OnClickQuit() => GameManager.Instance.QuitGame();
}
