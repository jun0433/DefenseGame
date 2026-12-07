using UnityEngine;
using System.Collections;
using Unity.AppUI.Core;
using Unity.VisualScripting;

public enum WeaponType { Cannon = 0, Laser = 1, Slow = 2, Buff = 3};
public enum WeaponState { SearchClosetTarget = 0, TryAttackCannon, TryAttackLaser }

public class TowerWeapon : MonoBehaviour
{
    [Header("Commons")]
    [SerializeField]
    private TowerTemplateSO towerTemplate;  // 타워 정보
    [SerializeField]
    private Transform spawnPoint;   // 발사체 생성 위치
    [SerializeField]
    private WeaponType weaponType;  // 무기 속성 설정

    [Header("Cannon")]
    [SerializeField]
    private GameObject projectilePrefab; // 발사체 프리팹

    [Header("Laser")]
    [SerializeField]
    private LineRenderer lineRenderer;  // 레이저 선
    [SerializeField]
    private Transform hitEffect;    // 피격 효과
    [SerializeField]
    private LayerMask targetLayer;  // 광선 충돌 레이어 설정

    private TowerSpawner towerSpawner;   // 버프 메소드 호출용
    private EnemySpawner enemySpawner;  // 게임에 존재하는 적 정보 획득용
    private SpriteRenderer spriteRenderer;  // 타워 오브젝트 이미지 변겨용ㅇ
    private PlayerGold playerGold;  // 플레이어 골드 정보
    private Transform attackTarget = null;  // 공격 대상
    private Tile ownerTile; // 현재 타일 배치 상태
    private WeaponState weaponState;    //타워 무기의 상태
    private int level;  // 타워 레벨
    private float addedDamage;  // 버프 추가 데미지
    private int buffLevel;  // 버프 적용 레벨
    private AudioSource laserAudio;  // 레이저 지속음

    public Sprite TowerSprite => towerTemplate.weapon[level].sprite;
    public float Damage => towerTemplate.weapon[level].damage;
    public float Rate => towerTemplate.weapon[level].rate;
    public float Range => towerTemplate.weapon[level].range;
    public float Slow => towerTemplate.weapon[level].slow;
    public float Buff => towerTemplate.weapon[level].buff;
    public int Level => level + 1;
    public int MaxLevel => towerTemplate.weapon.Length;
    public int UpgradeCost => Level < MaxLevel ? towerTemplate.weapon[level + 1].cost : 0;
    public int SellCost => towerTemplate.weapon[level].sell;
    public WeaponType WeaponType => weaponType;
    public float AddedDamage
    {
        get => addedDamage;
        set => addedDamage = Mathf.Max(0,value);
    }
    public int BuffLevel
    {
        get => buffLevel;
        set => buffLevel = Mathf.Max(0, value);
    }


    public void Setup(TowerSpawner towerSpawner, EnemySpawner enemySpawner, PlayerGold playerGold, Tile ownerTile)
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        this.towerSpawner = towerSpawner;
        this.enemySpawner = enemySpawner;
        this.playerGold = playerGold;
        this.ownerTile = ownerTile;

        if (weaponType == WeaponType.Laser)
        {
            // 레이저 지속음 (타워에 붙어서 같이 삭제됨)
            laserAudio = AudioManager.CreateLoopSource(gameObject, "SFX_LaserLoop", 0.25f);
            DisableLaser();
        }

        // 타워가 공격형일때
        if (weaponType == WeaponType.Cannon || weaponType == WeaponType.Laser)
        {
            // 첫 상태는 목표를 탐색하는 SearchClosetTarget으로 설정
            ChangeState(WeaponState.SearchClosetTarget);
        }


    }

    public void ChangeState(WeaponState newState)
    {
        // 이전에 재생중이던 상태 종료
        StopCoroutine(weaponState.ToString());

        // 상태 변경
        weaponState = newState;

        // 새로운 상태 재생
        StartCoroutine(weaponState.ToString());
    }

    private void Update()
    {
        if (attackTarget != null)
        {
            RotateToTarget();
        }
    }

    private void RotateToTarget()
    {
        // 원점으로부터의 거리와 수평축으로부터의 각도를 이용해 위치를 구하는 극 좌표계 이용
        // 각도 = acrtan(y/x)
        // x,y 변위값 구하기
        float dx = attackTarget.position.x - transform.position.x;
        float dy = attackTarget.position.y - transform.position.y;

        // x,y 변위값을 바탕으로 각도 구하기
        // 각도가 radian 단위이기 때문에 Mathf.Rad2Deg를 곱해 도 단위를 구함
        float degree = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, degree);
    }

    private IEnumerator SearchClosetTarget()
    {
        while (true)
        {

            // 현재 타워에 가장 가까이 있는 적 탐색
            attackTarget = FindClosetTarget();

            if (attackTarget != null)
            {
                if (weaponType == WeaponType.Cannon)
                {
                    ChangeState(WeaponState.TryAttackCannon);
                }
                else if (weaponType == WeaponType.Laser)
                {
                    ChangeState(WeaponState.TryAttackLaser);
                }
            }

            yield return null;
        }

    }

    private IEnumerator TryAttackCannon()
    {
        while (true)
        {
            // 적 공격 가능 확인
            if (IsPossibleToAttackTarget() == false)
            {
                ChangeState(WeaponState.SearchClosetTarget);
                break;
            }
            // 3. attackRate 시간만큼 대기
            yield return new WaitForSeconds(towerTemplate.weapon[level].rate);

            // 4. 공격 (발사체 생성)
            SpawnProjectile();
        }
    }

    private IEnumerator TryAttackLaser()
    {
        // 레이저, 레이저 피격 효과 활성화
        EnableLaser();

        while (true)
        {
            // 공격 가능 확인
            if (IsPossibleToAttackTarget() == false)
            {
                // 레이저, 레이저 피격 효과 비활성화
                DisableLaser();
                ChangeState(WeaponState.SearchClosetTarget);
                break;
            }

            // 레이저 공격

            SpawnLaser();

            yield return null;
        }
    }


    private void SpawnProjectile()
    {
        var clone = Instantiate(projectilePrefab, spawnPoint.position, Quaternion.identity);
        // 공격력 = 타워 기본 공격력 + 버프 추가 공격력
        float damage = towerTemplate.weapon[level].damage + addedDamage;
        // 생선된 발사체에게 공격 대상(attackTarget) 전달
        clone.GetComponent<Projectile>().Setup(attackTarget, damage);

        AudioManager.Play(SFX.CannonShoot);
    }

    public bool Upgrade()
    {
        // 타워 업그레이드 가능 확인
        if (playerGold.CurrentGold < towerTemplate.weapon[level + 1].cost)
        {
            return false;
        }

        // 타워 레벨 증가
        level++;
        // 타워 외형 변경
        spriteRenderer.sprite = TowerSprite;
        // 골드 사용
        playerGold.CurrentGold -= towerTemplate.weapon[level].cost;

        // 무기 속성에 따라
        if (weaponType == WeaponType.Laser)
        {
            // 레벨에 따라 레이저 굵기 설정
            lineRenderer.startWidth = 0.15f + level * 0.06f;
            lineRenderer.endWidth = 0.12f;
        }

        // 타워 업그레이드 될 때 모든 버프 타워 효과 갱신
        // 현재 타워가 버프 타워인 경우, 현재 타워가 공격 타워인 경우
        towerSpawner.OnBuffAllBuffTowers();

        AudioManager.Play(SFX.Upgrade);
        if (weaponType == WeaponType.Buff) AudioManager.Play(SFX.Buff);

        return true;
    }

    public void Sell()
    {
        playerGold.CurrentGold += towerTemplate.weapon[level].sell;
        AudioManager.Play(SFX.Sell);
        // 현태 타일에 다시 건설 가능하도록 설정
        ownerTile.isBuildTower = false;
        // 타워 파괴
        Destroy(gameObject);

        // 현재 타워 파괴로 모든 타워 버프 재설정
        towerSpawner.ResetBuff();
    }

    public void OnBuffAroundTwoer()
    {
        // 현재 맵에 배치된 "Tower" 태그를 가진 오브젝트 탐색
        // 추후 Find -> List, Dict으로 변경 필요
        GameObject[] towers = GameObject.FindGameObjectsWithTag("Tower");

        for(int i = 0; i < towers.Length; ++i)
        {
            TowerWeapon weapon = towers[i].GetComponent<TowerWeapon>();

            // 버프 받고 있는지 확인(더 높은 버프면 패스)
            if (weapon.BuffLevel > Level) continue;


            // 버프 타워 범위에 다른 타워 확인
            if(Vector3.Distance(weapon.transform.position, transform.position) <= towerTemplate.weapon[level].range)
            {
                // 공격 가능 타워
                if(weapon.weaponType == WeaponType.Cannon || weapon.WeaponType == WeaponType.Laser)
                {
                    weapon.AddedDamage = weapon.Damage * (towerTemplate.weapon[level].buff);
                    Debug.Log($"{weapon.addedDamage} = {weapon.Damage} * {towerTemplate.weapon[level].buff}");
                    // 버프 레벨 설정
                    weapon.BuffLevel = Level;
                }
            }
        }
    }

    private Transform FindClosetTarget()
    {
        // 제일 가까이 있는 적을 찾기 위해 최초 거리를 최대한 크게 설정
        float closetDistSqr = Mathf.Infinity;

        // EnemySpanwer의 EnemyList에 있는 현재 맵에 존재하는 모든 적 검사
        for (int i = 0; i < enemySpawner.EnemyList.Count; i++)
        {
            float distance = Vector3.Distance(enemySpawner.EnemyList[i].transform.position, transform.position);

            // 현재 검사중인 적과 거리가 공격 범위 내에 있고, 현재까지 검사한 적보다 거리가 가까우면
            if (distance <= towerTemplate.weapon[level].range && distance <= closetDistSqr)
            {
                closetDistSqr = distance;
                attackTarget = enemySpawner.EnemyList[i].transform;
            }
        }

        return attackTarget;
    }

    private bool IsPossibleToAttackTarget()
    {
        // 1. target이 있는지 검사 (다른 발사체에 의해 제거, Goal 지점까지 이동해 삭제 등)
        if (attackTarget == null)
        {
            return false;
        }

        // 2. target이 공격 범위 안에 있는지 검사 (범위를 벗어나면 새로운 적 탐색)
        float distance = Vector3.Distance(attackTarget.position, transform.position);
        if (distance > towerTemplate.weapon[level].range)
        {
            attackTarget = null;

            return false;
        }

        return true;

    }

    private void EnableLaser()
    {
        lineRenderer.gameObject.SetActive(true);
        hitEffect.gameObject.SetActive(true);

        AudioManager.Play(SFX.LaserStart);
        if (laserAudio != null && !laserAudio.isPlaying) laserAudio.Play();
    }

    private void DisableLaser()
    {
        lineRenderer.gameObject.SetActive(false);
        hitEffect.gameObject.SetActive(false);

        if (laserAudio != null) laserAudio.Stop();
    }

    private void SpawnLaser()
    {
        Vector3 direction = (attackTarget.position - spawnPoint.position).normalized;
        // 레이저 관통되게 설정
        var hit = Physics2D.RaycastAll(spawnPoint.position, direction, towerTemplate.weapon[level].range, targetLayer);

        // 같은 방향으로 여러 개의 광선을 쏴서 현재 target과 동일한 오브젝트 검출
        for (int i = 0; i < hit.Length; ++i)
        {
            if (hit[i].transform == attackTarget)
            {
                // 광선의 시작, 목표 지점
                lineRenderer.SetPosition(0, spawnPoint.position);
                lineRenderer.SetPosition(1, new Vector3(hit[i].point.x, hit[i].point.y, 0) + Vector3.back);

                // 피격 효과 위치 설정
                hitEffect.position = hit[i].point;

                // 공격력 = 타워 기본 공격력 + 버프 추가 공격력
                float damage = towerTemplate.weapon[level].damage + addedDamage;

                // 적 체력 감소(초당 dmg만큼)
                attackTarget.GetComponent<EnemyHP>().TakeDamage(damage * Time.deltaTime);
            }
        }
    }
}
