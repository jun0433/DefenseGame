using UnityEngine;
using TMPro;

public enum MESSAGE { MONEY = 0, BUILD, GAMEOVER, VICTORY }

public class SystemTextViwer : Singleton<SystemTextViwer>
{
    private TextMeshProUGUI textSystem;
    private TMPAlpha tmpAlpha;

    protected override void Awake()
    {
        base.Awake();
        textSystem = GetComponent<TextMeshProUGUI>();
        tmpAlpha = GetComponent<TMPAlpha>();
    }

    private void OnEnable()
    {
        GameManager.Instance.OnStateChanged += HandleGameStateChanged;
    }

    private void OnDisable()
    {
        if (GameManager.HasInstance) GameManager.Instance.OnStateChanged -= HandleGameStateChanged;
    }

    private Color defaultColor;
    private bool colorSaved;

    /// <summary>원하는 문구를 색을 지정해 잠깐 표시 (강화 결과 등)</summary>
    public void PrintCustom(string message, Color color)
    {
        SaveColor();
        textSystem.text = message;
        textSystem.color = new Color(color.r, color.g, color.b, 1f);
        tmpAlpha.FadeOut(0.9f);
    }

    private void SaveColor()
    {
        if (colorSaved) return;
        colorSaved = true;
        defaultColor = textSystem.color;
    }

    public void PrintText(MESSAGE type)
    {
        SaveColor();
        textSystem.color = new Color(defaultColor.r, defaultColor.g, defaultColor.b, textSystem.color.a);
        switch (type)
        {
            case MESSAGE.MONEY:
                textSystem.text = Loc.T("System : Not enough money");
                break;
            case MESSAGE.BUILD:
                textSystem.text = Loc.T("System : Invalid build tower");
                break;
            case MESSAGE.GAMEOVER:
                textSystem.text = Loc.T("GAME OVER");
                break;
            case MESSAGE.VICTORY:
                textSystem.text = Loc.T("STAGE CLEAR!");
                break;
        }

        // 게임 결과 메시지는 사라지지 않고 계속 표시
        if (type == MESSAGE.GAMEOVER || type == MESSAGE.VICTORY)
        {
            tmpAlpha.Show();
        }
        else
        {
            tmpAlpha.FadeOut();
            AudioManager.Play(SFX.Error);
        }
    }

    private void HandleGameStateChanged(GameState state)
    {
        if (state == GameState.GameOver) PrintText(MESSAGE.GAMEOVER);
        else if (state == GameState.Victory) PrintText(MESSAGE.VICTORY);
    }
}
