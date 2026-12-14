using UnityEngine;

/// <summary>
/// 타워 캐릭터 애니메이션.
/// - 몸: 대기(숨쉬기) 프레임 반복, 공격하면 공격 프레임 재생
/// - 몸 전체 움직임(절차적): 숨쉬기 늘어남/눌림, 흔들림, 조준 쪽으로 기울기, 공격 전 웅크림 + 반동,
///   방향 전환/레벨업 때 깡충, 적이 없으면 두리번거림, 삐지면 축 처짐
/// - 무기: 스프링으로 부드럽게 조준(살짝 넘쳤다 돌아옴), 몸이 기운 만큼은 무기가 덜 돌아감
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

    [Header("몸 움직임")]
    [SerializeField] private float breathAmount = 0.035f;   // 숨쉬기 늘어남 정도
    [SerializeField] private float breathSpeed = 2.6f;      // 숨쉬기 속도 (rad/s)
    [SerializeField] private float swayAngle = 2.5f;        // 대기 중 좌우 흔들림 (도)
    [SerializeField, Range(0f, 1f)] private float bodyAimShare = 0.3f;  // 조준 각도 중 몸이 맡는 비율
    [SerializeField] private float maxBodyLean = 12f;       // 몸 최대 기울기 (도)
    [SerializeField] private float recoilLean = 9f;         // 발사 반동으로 뒤로 젖혀지는 정도
    [SerializeField] private float hopHeight = 0.07f;       // 깡충 높이
    [SerializeField, Range(0f, 0.5f)] private float footHeight = 0.1f;  // 그림 아래에서 발까지 (그림 높이 비율)

    private TowerWeapon tower;
    private AttackTower attacker;
    private float idleTime;
    private float attackTime = -1f;
    private bool channeling;
    private bool facingLeft;
    private float aim, aimVel;      // 바라보는 방향 기준 조준 각도 (스프링)
    private float cosmeticTimer;
    private Transform target;

    // 몸 스프링
    private float squash, squashVel;    // + 늘어남, - 눌림
    private float lean, leanVel;        // + 앞으로 기울기 (도)
    private float push, pushVel;        // 뒤로 밀림 (반동)
    private float hopY, hopVel;
    private float idleSeed;
    private float lookTimer;
    private float noTargetTime;
    private int lastAttackFrame = -1;
    private int lastLevel = -1;

    private Vector3 bodyBasePos, bodyBaseScale;
    private Quaternion bodyBaseRot;
    private bool moveBody;

    public HeroSpriteSet Set => set;

    /// <summary>공격 모션을 시작할 때마다 (실제 공격 + 감속/버프 타워의 모션). FrostNova 가 듣고 서리 고리를 퍼뜨림</summary>
    public event System.Action Attacked;

    private void Awake()
    {
        tower = GetComponent<TowerWeapon>();
        attacker = tower as AttackTower;
        if (body == null) body = GetComponentInChildren<SpriteRenderer>();
        cosmeticTimer = Random.Range(0f, 1f);
        idleTime = Random.Range(0f, 1f);    // 여러 캐릭터가 똑같이 숨쉬지 않게
        idleSeed = Random.Range(0f, 100f);
        lookTimer = Random.Range(1.5f, 4f);

        // 몸(Renderer)이 타워 자체가 아닐 때만 몸을 움직임 (타워 위치를 건드리지 않게)
        moveBody = body != null && body.transform != transform;
        if (moveBody)
        {
            bodyBasePos = body.transform.localPosition;
            bodyBaseScale = body.transform.localScale;
            bodyBaseRot = body.transform.localRotation;
        }
    }

    private void OnEnable()
    {
        // 설치될 때 살짝 떨어지며 착지
        hopY = hopHeight * 1.5f;
        hopVel = 0f;
    }

    /// <summary>한 번 쏘는 공격 (대포, 서리 마녀의 내려찍기)</summary>
    public void PlayAttack()
    {
        attackTime = 0f;
        lastAttackFrame = -1;
        squashVel -= 1.6f;      // 쏘기 전 웅크림
        leanVel += 40f;         // 앞으로 살짝
        Attacked?.Invoke();
    }

    /// <summary>계속 쏘는 공격 (레이저). 켜져 있는 동안 발사 자세 유지</summary>
    public void SetChanneling(bool on)
    {
        if (on && !channeling) { squashVel -= 1.2f; leanVel += 30f; }
        channeling = on;
        if (on && attackTime < 0f) { attackTime = 0f; lastAttackFrame = -1; }
    }

    private void Update()
    {
        if (set == null) return;
        float dt = Time.deltaTime;
        idleTime += dt;
        target = FindTarget();
        bool sulking = attacker != null && attacker.IsSulking;

        if (set.cosmeticInterval > 0f && attacker == null)
        {
            cosmeticTimer -= dt;
            bool needsTarget = set.aims || set.cosmeticNeedsTarget;
            if (cosmeticTimer <= 0f && (!needsTarget || target != null))
            {
                cosmeticTimer = set.cosmeticInterval;
                PlayAttack();
            }
        }

        if (attackTime >= 0f)
        {
            attackTime += dt;
            var lv = set.Get(LevelIndex);
            int count = lv != null && lv.attack != null ? lv.attack.Length : 0;
            float hold = channeling ? float.MaxValue : count / set.attackFps;
            if (attackTime > hold) attackTime = -1f;
        }

        // 레벨업 하면 신나서 깡충
        int levelNow = LevelIndex;
        if (lastLevel >= 0 && levelNow > lastLevel) Hop(1.3f);
        lastLevel = levelNow;

        // 몸 방향 + 조준
        float wanted = 0f;
        if (target != null)
        {
            noTargetTime = 0f;
            float dx = target.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.05f)
            {
                bool left = dx < 0f;
                if (left != facingLeft) { facingLeft = left; Hop(0.7f); }   // 돌아설 때 깡충
            }
            if (set.aims && weaponPivot != null)
            {
                Vector3 d = target.position - weaponPivot.position;
                wanted = Mathf.Atan2(d.y, facingLeft ? -d.x : d.x) * Mathf.Rad2Deg;
                wanted = Mathf.Clamp(wanted, -set.maxAimAngle, set.maxAimAngle);
            }
        }
        else
        {
            noTargetTime += dt;
            // 쉬는 중엔 무기를 살짝 내림
            if (set.aims && noTargetTime > 0.8f) wanted = -12f;
            // 가끔 두리번거림
            lookTimer -= dt;
            if (lookTimer <= 0f && attackTime < 0f)
            {
                lookTimer = Random.Range(2.5f, 5.5f);
                if (Random.value < 0.55f) { facingLeft = !facingLeft; Hop(0.6f); }
                else { squashVel -= 0.9f; leanVel += Random.Range(-35f, 35f); }
            }
        }
        if (sulking) wanted = -25f;     // 삐지면 무기를 축 늘어뜨림

        // 조준 스프링 (살짝 넘쳤다가 돌아옴). 회전 속도는 aimSpeed로 제한
        aimVel += (Mathf.DeltaAngle(aim, wanted) * 160f - aimVel * 18f) * dt;
        aimVel = Mathf.Clamp(aimVel, -set.aimSpeed, set.aimSpeed);
        aim += aimVel * dt;

        UpdateBodySprings(dt, sulking);
    }

    private void Hop(float strength)
    {
        if (hopY > 0.01f) return;   // 공중에선 다시 뛰지 않음
        hopVel = Mathf.Sqrt(2f * 9f * hopHeight * strength);
        squashVel += 1.4f * strength;   // 뛰어오르며 늘어남
    }

    private void UpdateBodySprings(float dt, bool sulking)
    {
        // 목표 자세
        float breath = Mathf.Sin(idleTime * breathSpeed) * breathAmount;
        float sway = (Mathf.PerlinNoise(idleSeed, idleTime * 0.35f) - 0.5f) * 2f * swayAngle;
        float aimLean = Mathf.Clamp(-aim * bodyAimShare, -maxBodyLean, maxBodyLean);   // 위를 쏘면 뒤로 젖힘

        float squashTarget = breath;
        float leanTarget = sway + aimLean;
        if (channeling && attackTime >= 0f)
        {
            squashTarget = -0.05f + Mathf.Sin(Time.time * 40f) * 0.012f;   // 버티며 떨림
            leanTarget = aimLean + 4f;
        }
        if (sulking)
        {
            squashTarget = -0.08f + breath * 0.4f;   // 축 처짐
            leanTarget = -6f + sway * 0.5f;
        }

        // 스프링 (탄력 있게)
        squashVel += ((squashTarget - squash) * 220f - squashVel * 13f) * dt;
        squash += squashVel * dt;
        squash = Mathf.Clamp(squash, -0.22f, 0.22f);

        leanVel += ((leanTarget - lean) * 140f - leanVel * 12f) * dt;
        lean += leanVel * dt;
        lean = Mathf.Clamp(lean, -maxBodyLean - recoilLean, maxBodyLean + 6f);

        pushVel += (-push * 260f - pushVel * 18f) * dt;
        push += pushVel * dt;

        // 깡충 (중력), 착지하면 눌림
        if (hopY > 0f || hopVel > 0f)
        {
            hopVel -= 9f * dt;
            hopY += hopVel * dt;
            if (hopY <= 0f)
            {
                squashVel -= Mathf.Min(1.6f, -hopVel * 2f);
                hopY = 0f;
                hopVel = 0f;
            }
        }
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

        // 발사 순간: 늘어나며 뒤로 젖혀짐 + 밀림
        if (attackFrame == 1 && lastAttackFrame != 1 && !channeling)
        {
            squashVel += 1.8f;
            leanVel -= recoilLean * 14f;
            pushVel -= 1.2f;
        }
        lastAttackFrame = attackFrame;

        float side = facingLeft ? -1f : 1f;
        ApplyBodyTransform(side);

        if (weaponPivot == null || weapon == null) return;
        bool firing = attackFrame == 1 || (channeling && attackFrame >= 0);
        weapon.sprite = firing && lv.weaponFire != null ? lv.weaponFire : lv.weapon;
        weapon.color = body.color;      // 갈래 색/삐짐 색을 같이 입힘
        weapon.sortingLayerID = body.sortingLayerID;
        weapon.sortingOrder = body.sortingOrder + 1;

        float dy = attackFrame < 0
            ? (lv.idleDy != null && lv.idleDy.Length > idleFrame ? lv.idleDy[idleFrame] : 0f)
            : (lv.attackDy != null && lv.attackDy.Length > attackFrame ? lv.attackDy[attackFrame] : 0f);
        float kick = attackFrame >= 0 && lv.attackDx != null && lv.attackDx.Length > attackFrame ? lv.attackDx[attackFrame] : 0f;
        weaponPivot.localPosition = new Vector3((lv.attach.x + kick) * side, lv.attach.y - dy, 0f);
        weaponPivot.localScale = new Vector3(side, 1f, 1f);
        // 몸이 기운 만큼 빼서 무기가 실제로는 목표를 향하게. 몸이 조준 일부를 맡으니 팔만 휘두르지 않음
        float weaponAngle = set.aims ? aim + lean : lean * 0.4f;
        weaponPivot.localRotation = Quaternion.Euler(0f, 0f, weaponAngle * side);

        if (spawnPoint != null) spawnPoint.position = weaponPivot.TransformPoint(lv.tip);
    }

    /// <summary>발 위치를 기준으로 몸을 늘이고/누르고/기울임</summary>
    private void ApplyBodyTransform(float side)
    {
        if (!moveBody) return;
        Transform t = body.transform;

        float sy = 1f + squash;
        float sx = 1f - squash * 0.6f;     // 부피 유지
        Vector3 scale = new Vector3(bodyBaseScale.x * sx, bodyBaseScale.y * sy, bodyBaseScale.z);
        Quaternion rot = bodyBaseRot * Quaternion.Euler(0f, 0f, -lean * side);

        float footY = 0f;
        if (body.sprite != null)
        {
            Bounds b = body.sprite.bounds;
            footY = b.min.y + b.size.y * footHeight;
        }
        Vector3 foot = new Vector3(0f, footY, 0f);
        Vector3 baseFoot = bodyBaseRot * Vector3.Scale(bodyBaseScale, foot);
        Vector3 newFoot = rot * Vector3.Scale(scale, foot);

        t.localScale = scale;
        t.localRotation = rot;
        t.localPosition = bodyBasePos + baseFoot - newFoot + new Vector3(push * side, hopY, 0f);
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
