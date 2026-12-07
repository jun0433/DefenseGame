using UnityEngine;

public class Projectile : MonoBehaviour, IPoolable
{
    private Movement2D movement2D;
    private Enemy target;
    private int targetVersion;  // 발사 당시 목표의 SpawnVersion (목표가 풀에서 재사용되면 달라짐)
    private float damage;

    private bool IsTargetValid => target != null && target.IsAlive && target.SpawnVersion == targetVersion;

    private void Awake()
    {
        movement2D = GetComponent<Movement2D>();
    }

    public void Setup(Enemy target, float damage)
    {
        // 타워로부터 전달받은 목표, 공격력
        this.target = target;
        this.targetVersion = target.SpawnVersion;
        this.damage = damage;
    }

    private void Update()
    {
        // 목표가 사라지면 발사체 반납
        if (!IsTargetValid)
        {
            PoolManager.Instance.Despawn(gameObject);
            return;
        }

        // 발사체를 목표 위치로 이동
        Vector3 direction = (target.transform.position - transform.position).normalized;
        movement2D.MoveTo(direction);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Enemy")) return;     // 적이 아닌 대상과 부딪힘
        if (!IsTargetValid || collision.transform != target.transform) return;  // 현재 목표가 아닌 적

        target.HP.TakeDamage(damage);
        AudioManager.Play(SFX.Hit);
        PoolManager.Instance.Despawn(gameObject);
    }

    public void OnSpawned() { }

    public void OnDespawned()
    {
        target = null;
        movement2D.MoveTo(Vector3.zero);
    }
}
