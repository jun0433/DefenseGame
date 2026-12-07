using System;
using UnityEngine;

public class PlayerGold : Singleton<PlayerGold>
{
    [SerializeField]
    private int currentGold = 100;

    // 골드가 바뀔 때마다 현재 골드를 알림 (UI 갱신용)
    public event Action<int> OnGoldChanged;

    public int CurrentGold
    {
        get => currentGold;
        set
        {
            int newGold = Mathf.Max(0, value);
            if (newGold == currentGold) return;

            currentGold = newGold;
            OnGoldChanged?.Invoke(currentGold);
        }
    }

    public void Add(int amount) => CurrentGold += amount;

    // 골드가 충분하면 차감하고 true, 부족하면 false
    public bool TrySpend(int amount)
    {
        if (currentGold < amount) return false;

        CurrentGold -= amount;
        return true;
    }
}
