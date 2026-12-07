using System;
using UnityEngine;

public class PlayerHP : Singleton<PlayerHP>
{
    [SerializeField]
    private float maxHP = 20;   // 최대 체력

    private float currentHP;    // 현재 체력

    public float MaxHP => maxHP;
    public float CurrentHP => currentHP;
    public bool IsDead => currentHP <= 0;

    public event Action<float, float> OnHPChanged;  // (현재 체력, 최대 체력)
    public event Action OnDied;

    protected override void Awake()
    {
        base.Awake();
        currentHP = maxHP; // 체력 초기화
    }

    public void TakeDamage(float damage)
    {
        if (IsDead) return;

        // 현재 체력을 damage만큼 감소
        currentHP = Mathf.Max(0, currentHP - damage);

        AudioManager.Play(SFX.BaseDamage);
        OnHPChanged?.Invoke(currentHP, maxHP);

        // 체력이 0이 되면 게임 오버 (GameManager가 처리)
        if (IsDead) OnDied?.Invoke();
    }
}
