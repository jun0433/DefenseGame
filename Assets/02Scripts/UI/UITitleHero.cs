using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 타이틀 화면의 영웅 한 명. 숨쉬기(idle) 프레임을 돌리다가 몇 초마다 공격 동작을 한 번 보여줌.
/// 오른쪽에 선 영웅은 RectTransform scale.x = -1 로 뒤집어 가운데(포탈)를 보게 함 (에디터 메뉴가 설정).
/// </summary>
[RequireComponent(typeof(Image))]
public class UITitleHero : MonoBehaviour
{
    public Sprite[] idle;
    public Sprite[] attack;
    public float idleFps = 6f;
    public float attackFps = 10f;
    public Vector2 attackInterval = new Vector2(2.5f, 6f);
    public float firstAttackDelay = 1.5f;
    [Tooltip("공격 순간 살짝 앞으로 튀어나가는 거리(px)")]
    public float lunge = 10f;

    private Image image;
    private RectTransform rt;
    private Vector2 basePos;
    private float clock, nextAttack, attackT = -1f, phase;

    private void Awake()
    {
        image = GetComponent<Image>();
        rt = (RectTransform)transform;
        basePos = rt.anchoredPosition;
        phase = Random.Range(0f, 4f);
    }

    private void OnEnable()
    {
        clock = 0f;
        attackT = -1f;
        nextAttack = firstAttackDelay + Random.Range(0f, 1.5f);
    }

    private void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        clock += dt;
        float push = 0f;

        if (attackT < 0f && clock >= nextAttack && attack != null && attack.Length > 0)
            attackT = 0f;

        if (attackT >= 0f)
        {
            attackT += dt;
            int f = Mathf.FloorToInt(attackT * attackFps);
            if (f >= attack.Length)
            {
                attackT = -1f;
                nextAttack = clock + Random.Range(attackInterval.x, attackInterval.y);
            }
            else
            {
                image.sprite = attack[f];
                push = f == 1 ? lunge : f == 2 ? lunge * 0.4f : 0f;
            }
        }
        if (attackT < 0f && idle != null && idle.Length > 0)
            image.sprite = idle[Mathf.FloorToInt((clock + phase) * idleFps) % idle.Length];

        float facing = rt.localScale.x < 0f ? -1f : 1f;
        rt.anchoredPosition = basePos + new Vector2(push * facing, 0f);
    }
}
