using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum EnemyDestroyType { Kill = 0, Arrive = 1 };

public class Enemy : MonoBehaviour, IPoolable
{
    private const float MaxTimeOffset = 5.0f;   // 타일 한 칸 이동에 최대 5초

    [SerializeField]
    private Transform hudPoint;

    [SerializeField]
    private Transform rotator;

    [SerializeField]
    private float timeOffset = 1f;  // 타일 한 칸 이동 시간 (클수록 느림)

    [SerializeField]
    private int gold = 10;  // 적 사망 시 획득 골드

    [SerializeField]
    private int arriveDamage = 1;   // 목표 지점 도착 시 플레이어가 잃는 체력

    [SerializeField]
    private bool gameOverOnArrive;  // 도착하면 바로 게임 오버 (보스)

    private float speedMultiplier = 1f;  // 웨이브 속도 배율
    private float goldMultiplier = 1f;   // 웨이브 골드 배율
    private Vector3 baseScale;           // 프리팹 원래 크기

    private Transform[] wayPoints;  // 이동 경로
    private int currentIndex;       // 현재 목표지점 인덱스
    private readonly HashSet<SlowTower> slowSources = new HashSet<SlowTower>();  // 현재 영향을 주는 감속 타워

    public Transform HUDPoint => hudPoint;
    public EnemyTraits Traits { get; private set; }     // 특수 능력 (없으면 null)
    public int CurrentWayPointIndex => currentIndex;    // 다음에 향할 wayPoint 인덱스
    public int ArriveDamage => arriveDamage;
    public bool GameOverOnArrive => gameOverOnArrive;
    public int Gold => Mathf.Max(1, Mathf.RoundToInt(gold * goldMultiplier));
    public EnemyHP HP { get; private set; }
    public bool IsAlive { get; private set; }

    // 풀에서 재사용될 때마다 증가 (발사체가 "같은 적"을 계속 노리는지 확인용)
    public int SpawnVersion { get; private set; }

    // 이 적을 따라다니는 체력 UI (EnemySpawner가 관리)
    public GameObject HPBar { get; set; }

    // 감속 타워가 여러 개 겹치면 가장 강한 감속만 적용
    public float CurrentTimeOffset
    {
        get
        {
            float slow = 0f;
            if (Traits == null || !Traits.slowImmune)
            {
                foreach (var source in slowSources)
                {
                    if (source != null) slow = Mathf.Max(slow, source.Slow);
                }
            }
            float baseOffset = timeOffset / speedMultiplier;
            if (Traits != null && Traits.IsDashing) baseOffset /= Mathf.Max(0.1f, Traits.dashSpeedMultiplier);
            return Mathf.Min(baseOffset * (1f + slow), Mathf.Max(MaxTimeOffset, baseOffset));
        }
    }

    private void Awake()
    {
        HP = GetComponent<EnemyHP>();
        Traits = GetComponent<EnemyTraits>();
        baseScale = transform.localScale;
    }

    /// <summary>EnemySpawner가 생성 직후 호출. 웨이브 배율을 적용 (풀에서 재사용될 때마다 새로 설정)</summary>
    /// <param name="childHpMultiplier">소환/분열로 나오는 졸개의 체력 배율 기준 (음수면 hpMultiplier 사용)</param>
    public void ApplyWaveModifiers(float hpMultiplier, float speedMultiplier, float goldMultiplier, float scale, float childHpMultiplier = -1f)
    {
        if (Traits != null) Traits.SetChildHpMultiplier(childHpMultiplier > 0f ? childHpMultiplier : hpMultiplier);
        this.speedMultiplier = Mathf.Max(0.05f, speedMultiplier);
        this.goldMultiplier = Mathf.Max(0f, goldMultiplier);
        transform.localScale = baseScale * scale;
        HP.SetHPMultiplier(hpMultiplier);
    }

    public void Setup(Transform[] wayPoints) => Setup(wayPoints, 1, wayPoints[0].position);

    /// <summary>경로 중간에서 시작 (소환/분열된 적). startIndex는 다음에 향할 wayPoint</summary>
    public void Setup(Transform[] wayPoints, int startIndex, Vector3 startPosition)
    {
        this.wayPoints = wayPoints;

        transform.position = startPosition;
        currentIndex = Mathf.Clamp(startIndex, 1, wayPoints.Length);
        IsAlive = true;

        StartCoroutine(Process());
    }

    public void AddSlow(SlowTower source) => slowSources.Add(source);
    public void RemoveSlow(SlowTower source) => slowSources.Remove(source);

    private IEnumerator Process()
    {
        while (currentIndex < wayPoints.Length)
        {
            yield return StartCoroutine(MoveTo(wayPoints[currentIndex].position));
            currentIndex++;
        }

        // 목표 지점 도착
        OnDie(EnemyDestroyType.Arrive);
    }

    private IEnumerator MoveTo(Vector3 end)
    {
        // 이동 방향을 바라보도록 회전 (스프라이트는 오른쪽을 바라보는 기준)
        Vector3 direction = end - transform.position;
        if (direction.sqrMagnitude > 0.0001f)
        {
            float degree = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            rotator.rotation = Quaternion.Euler(0, 0, degree);
        }

        // 매 프레임 현재 감속을 반영해서 이동 (이동 중에 감속 범위에 들어가도 바로 느려짐)
        while ((transform.position - end).sqrMagnitude > 0.000001f)
        {
            float speed = 1f / CurrentTimeOffset;
            transform.position = Vector3.MoveTowards(transform.position, end, speed * Time.deltaTime);
            yield return null;
        }
    }

    public void OnDie(EnemyDestroyType type)
    {
        if (!IsAlive) return;
        IsAlive = false;

        // 리스트 관리와 오브젝트 반납은 EnemySpawner에서 처리
        EnemySpawner.Instance.DestroyEnemy(type, this);
    }

    public void OnSpawned()
    {
        SpawnVersion++;
        slowSources.Clear();
    }

    public void OnDespawned()
    {
        StopAllCoroutines();
        IsAlive = false;
        slowSources.Clear();
    }
}
