using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// 판 진행 UI: 2배속 버튼, 일시정지 버튼/메뉴, 다음 웨이브 카운트다운, START 버튼 문구, 결과 화면.
/// 단축키: P = 일시정지, F = 배속 전환, Space = 웨이브 시작/카운트다운 건너뛰기
/// </summary>
public class UIGameFlow : MonoBehaviour
{
    [Header("Speed")]
    [SerializeField] private TextMeshProUGUI speedLabel;    // "x1" / "x2"

    [Header("Start Button")]
    [SerializeField] private TextMeshProUGUI startLabel;    // START WAVE / NEXT 3 / WAVE 5

    [Header("Countdown (화면 가운데)")]
    [SerializeField] private GameObject countdownRoot;
    [SerializeField] private TextMeshProUGUI countdownText;

    [Header("Pause Menu")]
    [SerializeField] private GameObject pausePanel;

    [Header("Result")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TextMeshProUGUI resultTitle;   // VICTORY / GAME OVER
    [SerializeField] private TextMeshProUGUI resultStats;   // 웨이브, 처치, 시간 ...
    [SerializeField] private Color victoryColor = new Color32(255, 226, 90, 255);
    [SerializeField] private Color defeatColor = new Color32(232, 72, 72, 255);

    [Header("Hide while not playing (HUD 패널 등)")]
    [SerializeField] private GameObject[] hideOnTitle;

    [Header("Text")]
    [Tooltip("시작할 때 Canvas의 모든 글자에 자동 크기 조절을 켜서 칸 밖으로 넘치지 않게 함")]
    [SerializeField] private bool autoFitTexts = true;

    /// <summary>게임 중에만 보이는 HUD 패널들 (등장 연출용)</summary>
    public GameObject[] HudPanels => hideOnTitle ?? System.Array.Empty<GameObject>();

    private int lastCountdownSecond = -1;

    private void OnEnable()
    {
        GameManager.Instance.OnStateChanged += HandleStateChanged;
        GameManager.Instance.OnSpeedChanged += HandleSpeedChanged;
        GameManager.Instance.OnPauseChanged += HandlePauseChanged;
    }

    private void OnDisable()
    {
        if (!GameManager.HasInstance) return;
        GameManager.Instance.OnStateChanged -= HandleStateChanged;
        GameManager.Instance.OnSpeedChanged -= HandleSpeedChanged;
        GameManager.Instance.OnPauseChanged -= HandlePauseChanged;
    }

    private void Start()
    {
        if (autoFitTexts)
        {
            var canvas = GetComponentInParent<Canvas>();
            UITextFit.FitAll(canvas != null ? canvas.rootCanvas.transform : transform.parent);
        }
        // START WAVE 글자가 버튼 오른쪽 테두리를 넘지 않게 여백
        if (startLabel != null)
        {
            var m = startLabel.margin;
            startLabel.margin = new Vector4(m.x, m.y, Mathf.Max(m.z, 18f), m.w);
        }

        var gm = GameManager.Instance;
        HandleSpeedChanged(gm.GameSpeed);
        HandlePauseChanged(gm.IsPaused);
        HandleStateChanged(gm.State);
    }

    private void Update()
    {
        HandleKeys();
        UpdateCountdown();
        UpdateStartLabel();
    }

    private void HandleKeys()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        var gm = GameManager.Instance;
        if (!gm.IsPlaying || GameIntro.IsPlaying) return;   // 등장 연출 중에는 단축키 막기

        if (kb.pKey.wasPressedThisFrame) gm.TogglePause();
        if (gm.IsPaused) return;
        if (kb.fKey.wasPressedThisFrame) gm.ToggleSpeed();
        if (kb.spaceKey.wasPressedThisFrame) WaveSystem.Instance.StartWave();
    }

    private void UpdateCountdown()
    {
        var waves = WaveSystem.Instance;
        bool show = waves.IsCountingDown && GameManager.Instance.IsPlaying;

        if (countdownRoot != null && countdownRoot.activeSelf != show) countdownRoot.SetActive(show);
        if (!show) { lastCountdownSecond = -1; return; }

        int sec = Mathf.CeilToInt(waves.Countdown);
        if (sec == lastCountdownSecond) return;
        lastCountdownSecond = sec;
        if (countdownText != null) countdownText.text = Loc.F("NEXT WAVE IN {0}", sec);
    }

    private void UpdateStartLabel()
    {
        if (startLabel == null) return;
        var waves = WaveSystem.Instance;

        string text;
        if (!waves.HasStarted) text = Loc.T("START WAVE");
        else if (waves.IsCountingDown) text = Loc.F("NEXT  {0}", Mathf.CeilToInt(waves.Countdown));
        else text = Loc.F("WAVE {0}", waves.CurrentWave);

        if (startLabel.text != text) startLabel.text = text;
    }

    // ---------------------------------------------------------------- 이벤트

    private void HandleSpeedChanged(float speed)
    {
        if (speedLabel != null) speedLabel.text = speed > 1f ? "x2" : "x1";
    }

    private void HandlePauseChanged(bool paused)
    {
        if (pausePanel != null) pausePanel.SetActive(paused);
    }

    private void HandleStateChanged(GameState state)
    {
        bool onTitle = state == GameState.Title;
        if (hideOnTitle != null)
        {
            foreach (var go in hideOnTitle) if (go != null) go.SetActive(!onTitle);
        }

        bool ended = state == GameState.GameOver || state == GameState.Victory;
        if (state == GameState.GameOver)
        {
            // 성이 무너지는 모습을 다 보여준 뒤에 결과 화면을 띄움 (성문이 없으면 바로)
            var gate = FindAnyObjectByType<CastleGate>();
            if (gate != null)
            {
                StartCoroutine(ShowResultAfter(gate.CollapseDuration));
                return;
            }
        }
        if (resultPanel != null) resultPanel.SetActive(ended);
        if (ended) ShowResult(state == GameState.Victory);
    }

    private IEnumerator ShowResultAfter(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);   // 게임 오버면 timeScale 이 0
        if (resultPanel != null) resultPanel.SetActive(true);
        ShowResult(false);
    }

    private void ShowResult(bool victory)
    {
        var gm = GameManager.Instance;
        if (resultTitle != null)
        {
            resultTitle.text = Loc.T(victory ? "VICTORY!" : "GAME OVER");
            resultTitle.color = victory ? victoryColor : defeatColor;
        }

        if (resultStats != null)
        {
            int t = Mathf.FloorToInt(gm.PlayTime);
            string best = gm.IsNewBest ? $"  <color=#FFE25A>{Loc.T("NEW BEST!")}</color>" : $"  ({Loc.F("BEST {0}", gm.BestWave)})";
            resultStats.text =
                $"{Loc.T("WAVES CLEARED")}   {gm.WavesCleared} / {WaveSystem.Instance.MaxWave}{best}\n" +
                $"{Loc.T("ENEMIES KILLED")}  {gm.Kills}\n" +
                $"{Loc.T("GOLD EARNED")}     {gm.GoldEarned}\n" +
                $"{Loc.T("PLAY TIME")}       {t / 60:00}:{t % 60:00}";
        }
    }

    // ---------------------------------------------------------------- 버튼 OnClick

    public void OnClickSpeed() => GameManager.Instance.ToggleSpeed();
    public void OnClickPause() => GameManager.Instance.SetPaused(true);
    public void OnClickResume() => GameManager.Instance.SetPaused(false);
    public void OnClickRestart() => GameManager.Instance.Restart();
    public void OnClickTitle() => GameManager.Instance.GoToTitle();
}
