using System.Collections;
using UnityEngine;

public class EnemyHP : MonoBehaviour, IPoolable
{
    [SerializeField]
    private float maxHP;    // 최대 체력

    private float baseMaxHP; // 프리팹에 설정된 최대 체력
    private float currentHP; // 현재 체력
    private bool isDie = false; // 적 사망 여부
    private Enemy enemy;
    private SpriteRenderer spriteRenderer;

    public float MaxHP => maxHP;
    public float CurrentHP => currentHP;

    private void Awake()
    {
        enemy = GetComponent<Enemy>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        baseMaxHP = maxHP;
        currentHP = maxHP;
    }

    /// <summary>웨이브 체력 배율 적용 (체력을 가득 채움)</summary>
    public void SetHPMultiplier(float multiplier)
    {
        maxHP = baseMaxHP * Mathf.Max(0.01f, multiplier);
        currentHP = maxHP;
    }

    public void TakeDamage(float damage)
    {
        // 여러 타워의 공격을 동시에 받아도 OnDie()가 한 번만 실행되도록
        if (isDie) return;

        // 방어구: 받는 피해 감소
        if (enemy.Traits != null) damage *= enemy.Traits.DamageTakenMultiplier;
        currentHP -= damage;

        StopCoroutine(nameof(HitAlphaAnimation));
        StartCoroutine(nameof(HitAlphaAnimation));

        if (currentHP <= 0)
        {
            isDie = true;
            enemy.OnDie(EnemyDestroyType.Kill);
        }
    }

    /// <summary>체력 회복 (최대 체력을 넘지 않음)</summary>
    public void Heal(float amount)
    {
        if (isDie || amount <= 0f) return;
        currentHP = Mathf.Min(maxHP, currentHP + amount);
    }

    private IEnumerator HitAlphaAnimation()
    {
        // 피격 시 잠깐 투명도 40%
        SetAlpha(0.4f);
        yield return new WaitForSeconds(0.05f);
        SetAlpha(1.0f);
    }

    private void SetAlpha(float alpha)
    {
        Color color = spriteRenderer.color;
        color.a = alpha;
        spriteRenderer.color = color;
    }

    public void OnSpawned()
    {
        // 재사용될 때 체력, 상태 초기화 (웨이브 배율은 EnemySpawner가 다시 적용)
        maxHP = baseMaxHP;
        currentHP = maxHP;
        isDie = false;
        SetAlpha(1.0f);
    }

    public void OnDespawned() { }
}
