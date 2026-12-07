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

    public void PrintText(MESSAGE type)
    {
        switch (type)
        {
            case MESSAGE.MONEY:
                textSystem.text = "System : Not enough money";
                break;
            case MESSAGE.BUILD:
                textSystem.text = "System : Invalid build tower";
                break;
            case MESSAGE.GAMEOVER:
                textSystem.text = "GAME OVER";
                break;
            case MESSAGE.VICTORY:
                textSystem.text = "STAGE CLEAR!";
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
