using System;
using UnityEngine;

/// <summary>
/// 타워 캐릭터(NPC) 한 종류의 그림 묶음. 레벨마다 몸 프레임(대기/공격)과 무기 그림, 무기를 붙일 위치를 가짐.
/// 메뉴 Tools > DefenseGame > Apply Dark Fantasy Art 가 자동으로 만들어 줌 (Assets/06Database/Heroes).
/// 단위: 위치 값은 타워의 Renderer 자식 기준 로컬 좌표.
/// </summary>
[CreateAssetMenu(menuName = "DefenseGame/Hero Sprite Set")]
public class HeroSpriteSet : ScriptableObject
{
    [Serializable]
    public class Level
    {
        public Sprite[] idle;           // 숨쉬기 대기 프레임
        public Sprite[] attack;         // 공격 프레임 (준비, 발사, 마무리)
        public Sprite weapon;           // 손에 든 무기 (손 포함)
        public Sprite weaponFire;       // 발사 순간의 무기 (섬광 포함)
        public Vector2 attach;          // 몸에서 무기를 잡는 위치
        public Vector2 tip;             // 무기 끝(총구/수정) 위치, 무기 기준
        public float[] idleDy;          // 대기 프레임별 무기 위아래 이동 (+ 아래)
        public float[] attackDx;        // 공격 프레임별 무기 반동 (- 뒤로)
        public float[] attackDy;        // 공격 프레임별 무기 위아래 이동 (+ 아래, 서리 마녀가 지팡이를 들었다 내려찍음). 비워도 됨
    }

    public bool aims = true;            // 무기가 목표를 향해 회전하는지 (사제는 X)
    [Range(0f, 90f)] public float maxAimAngle = 50f;
    public float aimSpeed = 540f;       // 초당 회전 각도
    public float idleFps = 5f;
    public float attackFps = 14f;
    [Tooltip("0보다 크면 이 간격(초)마다 공격 모션만 보여줌 (감속/버프처럼 직접 쏘지 않는 타워용)")]
    public float cosmeticInterval;
    [Tooltip("켜면 사거리 안에 적이 있을 때만 공격 모션을 보여줌 (서리 마녀)")]
    public bool cosmeticNeedsTarget;
    public Level[] levels;

    public Level Get(int levelIndex)
    {
        if (levels == null || levels.Length == 0) return null;
        return levels[Mathf.Clamp(levelIndex, 0, levels.Length - 1)];
    }
}
