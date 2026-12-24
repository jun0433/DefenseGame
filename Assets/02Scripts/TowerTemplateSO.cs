using UnityEngine;

/// <summary>
/// 타워 데이터.
/// - weapon: 기본 레벨 (Lv1 ~ Lv3)
/// - branches: Lv3 이후 고르는 강화 갈래 (보통 2개). 각 갈래마다 Lv4, Lv5 정보
///   갈래 레벨의 sprite가 비어 있으면 이전 레벨 이미지를 그대로 쓰고 tint 색만 입힘
/// </summary>
[CreateAssetMenu]
public class TowerTemplateSO : ScriptableObject
{
    public string displayName;      // UI 표시 이름
    public GameObject towerPrefab;  // 타워 생성 프리팹
    public GameObject followerTowerPrefab;  // 마우스 추적 임시 타워 프리팹
    public Weapon[] weapon; // 레벨별 타워 정보 (기본 레벨)
    public Branch[] branches;   // Lv3 이후 강화 갈래

    [System.Serializable]
    public struct Weapon
    {
        public Sprite sprite;   // 타워 이미지
        public float damage;    // 공격력 (레이저는 초당 공격력)
        public float slow;      // 감속
        public float buff;      // 버프
        public float rate;      // 공격 속도 (공격 간격, 초)
        public float range;     // 공격 범위
        public int cost;        // 건설/업그레이드 비용
        public int sell;        // 판매 비용

        [Header("Branch Effects (0이면 없음)")]
        public float splash;    // 캐논: 폭발 반경 (주변 적에게 50% 피해)
        public float ramp;      // 레이저: 같은 적을 계속 쏘면 초당 증가하는 피해 비율 (최대 +200%)
        public float strike;    // 레이저: 0보다 크면 레이저 대신 번개를 떨어뜨림. 값은 번개 하나의 폭발 반경 (damage는 한 번 맞을 때 피해, rate는 간격)
        public int bolts;       // 레이저: 한 번에 떨어지는 번개 수
        public float dot;       // 감속: 범위 안 적에게 초당 피해
        public float haste;     // 버프: 주변 공격 타워 공격 속도 증가 비율
    }

    [System.Serializable]
    public struct Branch
    {
        public string name;         // 갈래 이름 (예: Heavy Shell)
        [TextArea]
        public string description;  // 갈래 설명
        public Color tint;          // 갈래를 고르면 타워에 입힐 색 (알파 0이면 색 변경 없음)
        public Weapon[] levels;     // Lv4, Lv5 ...
    }

    public int BaseLevelCount => weapon != null ? weapon.Length : 0;
    public bool HasBranches => branches != null && branches.Length > 0 && branches[0].levels != null && branches[0].levels.Length > 0;
    public int BranchLevelCount => HasBranches ? branches[0].levels.Length : 0;
    public int MaxLevelCount => BaseLevelCount + BranchLevelCount;

    /// <summary>levelIndex(0부터)의 능력치. 갈래 레벨이면 branchIndex의 정보 (갈래 미선택이면 0번)</summary>
    public Weapon GetLevel(int levelIndex, int branchIndex)
    {
        if (levelIndex < BaseLevelCount) return weapon[levelIndex];

        var b = branches[Mathf.Clamp(branchIndex, 0, branches.Length - 1)];
        return b.levels[Mathf.Clamp(levelIndex - BaseLevelCount, 0, b.levels.Length - 1)];
    }
}
