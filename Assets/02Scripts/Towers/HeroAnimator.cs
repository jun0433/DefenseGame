using UnityEngine;

/// <summary>
/// 타워 캐릭터 애니메이션.
/// - 몸: 대기(숨쉬기) 프레임 반복, 공격하면 공격 프레임 재생
/// - 무기: 목표 쪽으로 몸을 돌리고 무기를 조준 회전, 쏠 때 반동 + 섬광 그림
/// - 발사 위치(spawnPoint)를 매 프레임 무기 끝으로 옮김
/// 공격 타워는 PlayAttack()/SetChanneling()을 부르고, 감속/버프 타워는 cosmeticInterval 마다 모션만 보여줌.
/// </summary>
public class HeroAnimator : MonoBehaviour
{
    [SerializeField] private HeroSpriteSet set;
    [SerializeField] private SpriteRenderer body;       // 기존 Renderer
    [SerializeField] private Transform weaponPivot;     // Renderer 아래 Weapon 오브젝트
    [SerializeField] private SpriteRenderer weapon;
    [SerializeField] private Transform spawnPoint;      // 없으면 무시

    private TowerWeapon tower;
    private AttackTower attacker;
    private float idleTime;
    private float attackTime = -1f;
    private bool channeling;
    private bool facingLeft;
    private float aim;              // 바라보는 방향 기준 조준 각도
    private float cosmeticTimer;
    private Transform target;

    public HeroSpriteSet Set => set;

    private void Awake()
    {
        tower = GetComponent<TowerWeapon>();
        attacker = tower as AttackTower;
        if (body == null) body = GetComponentInChildren<SpriteRenderer>();
        cosmeticTimer = Random.Range(0f, 1f);
        idleTime = Random.Range(0f, 1f);    // 여러 캐릭터가 똑같이 숨쉬지 않게
    }

    /// <summary>한 번 쏘는 공격 (대포, 석궁)</summary>
    public void PlayAttack() => attackTime = 0f;

    /// <summary>계속 쏘는 공격 (레이저). 켜져 있는 동안 발사 자세 유지</summary>
    public void SetChanneling(bool on)
    {
        channeling = on;
        if (on && attackTime < 0f) attackTime = 0f;
    }

    private void Update()
    {
        if (set == null) return;
        idleTime += Time.deltaTime;
        target = FindTarget();

        if (set.cosmeticInterval > 0f && attacker == null)
        {
            cosmeticTimer -= Time.deltaTime;
            bool needsTarget = set.aims;
            if (cosmeticTimer <= 0f && (!needsTarget || target != null))
            {
                cosmeticTimer = set.cosmeticInterval;
                PlayAttack();
            }
        }

        if (attackTime >= 0f)
        {
            attackTime += Time.deltaTime;
            var lv = set.Get(LevelIndex);
            int count = lv != null && lv.attack != null ? lv.attack.Length : 0;
            float hold = channeling ? float.MaxValue : count / set.attackFps;
            if (attackTime > hold) attackTime = -1f;
        }

        // 몸 방향 + 조준
        float wanted = 0f;
        if (target != null)
        {
            float dx = target.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.05f) facingLeft = dx < 0f;
            if (set.aims && weaponPivot != null)
            {
                Vector3 d = target.position - weaponPivot.position;
                wanted = Mathf.Atan2(d.y, facingLeft ? -d.x : d.x) * Mathf.Rad2Deg;
                wanted = Mathf.Clamp(wanted, -set.maxAimAngle, set.maxAimAngle);
            }
        }
        aim = Mathf.MoveTowardsAngle(aim, wanted, set.aimSpeed * Time.deltaTime);
    }

    private void LateUpdate()
    {
        if (set == null || body == null) return;
        var lv = set.Get(LevelIndex);
        if (lv == null) return;

        // 몸 프레임 (TowerWeapon이 레벨업 때 넣는 그림을 덮어씀)
        int attackFrame = -1;
        if (attackTime >= 0f && lv.attack != null && lv.attack.Length > 0)
        {
            attackFrame = channeling ? Mathf.Min(1, lv.attack.Length - 1)
                                     : Mathf.Min((int)(attackTime * set.attackFps), lv.attack.Length - 1);
            body.sprite = lv.attack[attackFrame];
        }
        int idleFrame = 0;
        if (attackFrame < 0 && lv.idle != null && lv.idle.Length > 0)
        {
            idleFrame = (int)(idleTime * set.idleFps) % lv.idle.Length;
            body.sprite = lv.idle[idleFrame];
        }
        body.flipX = facingLeft;

        if (weaponPivot == null || weapon == null) return;
        bool firing = attackFrame == 1 || (channeling && attackFrame >= 0);
        weapon.sprite = firing && lv.weaponFire != null ? lv.weaponFire : lv.weapon;
        weapon.color = body.color;      // 갈래 색/삐짐 색을 같이 입힘
        weapon.sortingLayerID = body.sortingLayerID;
        weapon.sortingOrder = body.sortingOrder + 1;

        float dy = attackFrame < 0 && lv.idleDy != null && lv.idleDy.Length > idleFrame ? lv.idleDy[idleFrame] : 0f;
        float kick = attackFrame >= 0 && lv.attackDx != null && lv.attackDx.Length > attackFrame ? lv.attackDx[attackFrame] : 0f;
        float side = facingLeft ? -1f : 1f;
        weaponPivot.localPosition = new Vector3((lv.attach.x + kick) * side, lv.attach.y - dy, 0f);
        weaponPivot.localScale = new Vector3(side, 1f, 1f);
        weaponPivot.localRotation = Quaternion.Euler(0f, 0f, aim * side);

        if (spawnPoint != null) spawnPoint.position = weaponPivot.TransformPoint(lv.tip);
    }

    private int LevelIndex => tower != null ? tower.Level - 1 : 0;

    private Transform FindTarget()
    {
        if (attacker != null) return attacker.Target != null ? attacker.Target.transform : null;
        if (tower == null || !EnemySpawner.HasInstance) return null;

        // 직접 공격하지 않는 타워: 사거리 안 가장 가까운 적을 바라봄
        float best = tower.Range * tower.Range;
        Transform found = null;
        var list = EnemySpawner.Instance.EnemyList;
        for (int i = 0; i < list.Count; i++)
        {
            var e = list[i];
            if (e == null || !e.IsAlive) continue;
            float d = (e.transform.position - transform.position).sqrMagnitude;
            if (d <= best) { best = d; found = e.transform; }
        }
        return found;
    }
}
