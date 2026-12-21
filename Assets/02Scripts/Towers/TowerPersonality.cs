using UnityEngine;

/// <summary>
/// 타워 성격. 타워를 지을 때 무작위로 하나 정해지고, 능력치와 강화 도박에 영향을 줍니다.
/// 이름/설명은 영어로 적고 Loc 번역표에 한국어를 넣습니다.
/// </summary>
public enum Personality { Steady, Hothead, Lucky, EagleEye, Fierce, Thrifty, Timid }

public struct PersonalityInfo
{
    public string name;
    public string description;
    public Color color;
    public float weight;          // 뽑힐 확률 가중치
    public bool attackOnly;       // 공격 타워에만 나오는 성격
    public float power;           // 공격력 / 버프량 / 감속 / 지속 피해 배율
    public float rate;            // 공격 간격 배율 (작을수록 빠름)
    public float range;           // 사거리 배율
    public float cost;            // 강화 비용 배율
    public float successBonus;    // 강화 성공률 가산 (0.15 = +15%p)
    public float greatMultiplier; // 대성공 확률 배율
    public bool safeFail;         // 실패해도 레벨 유지 + 절반 환불
}

public static class TowerPersonality
{
    private static readonly PersonalityInfo[] infos =
    {
        // Steady
        new PersonalityInfo { name = "Steady", description = "Power +8%. No surprises.",
            color = new Color32(200, 210, 220, 255), weight = 1.2f, power = 1.08f, rate = 1f, range = 1f, cost = 1f, greatMultiplier = 1f },
        // Hothead (공격 타워만)
        new PersonalityInfo { name = "Hothead", description = "Attack speed +30%, but sometimes sulks and stops.",
            color = new Color32(255, 110, 80, 255), weight = 1f, attackOnly = true, power = 1f, rate = 0.77f, range = 1f, cost = 1f, greatMultiplier = 1f },
        // Lucky
        new PersonalityInfo { name = "Lucky", description = "Upgrade success +15%p, great success x2.",
            color = new Color32(120, 230, 120, 255), weight = 1f, power = 1f, rate = 1f, range = 1f, cost = 1f, successBonus = 0.15f, greatMultiplier = 2f },
        // Eagle Eye
        new PersonalityInfo { name = "Eagle Eye", description = "Range +20%.",
            color = new Color32(110, 190, 255, 255), weight = 1f, power = 1f, rate = 1f, range = 1.2f, cost = 1f, greatMultiplier = 1f },
        // Fierce
        new PersonalityInfo { name = "Fierce", description = "Power +20%, upgrades cost 15% more.",
            color = new Color32(255, 170, 60, 255), weight = 1f, power = 1.2f, rate = 1f, range = 1f, cost = 1.15f, greatMultiplier = 1f },
        // Thrifty
        new PersonalityInfo { name = "Thrifty", description = "Upgrades cost 20% less.",
            color = new Color32(255, 226, 90, 255), weight = 1f, power = 1f, rate = 1f, range = 1f, cost = 0.8f, greatMultiplier = 1f },
        // Timid
        new PersonalityInfo { name = "Timid", description = "Power -10%, but a failed upgrade never drops a level and refunds half.",
            color = new Color32(190, 160, 255, 255), weight = 0.9f, power = 0.9f, rate = 1f, range = 1f, cost = 1f, greatMultiplier = 1f, safeFail = true },
    };

    public static PersonalityInfo Get(Personality p) => infos[Mathf.Clamp((int)p, 0, infos.Length - 1)];

    /// <summary>타워 종류에 맞는 성격을 무작위로 하나 고름</summary>
    public static Personality Roll(bool isAttackTower)
    {
        float total = 0f;
        for (int i = 0; i < infos.Length; ++i)
            if (isAttackTower || !infos[i].attackOnly) total += infos[i].weight;

        float r = Random.value * total;
        for (int i = 0; i < infos.Length; ++i)
        {
            if (!isAttackTower && infos[i].attackOnly) continue;
            r -= infos[i].weight;
            if (r <= 0f) return (Personality)i;
        }
        return Personality.Steady;
    }

    /// <summary>정보 창에 표시할 한 줄 (색 포함, 현재 언어)</summary>
    public static string Label(Personality p, int descSizePercent = 80)
    {
        var info = Get(p);
        string hex = ColorUtility.ToHtmlStringRGB(info.color);
        return $"<color=#{hex}>{Loc.T(info.name)}</color> <size={descSizePercent}%><color=#B9C8D2>{Loc.T(info.description)}</color></size>";
    }
}
