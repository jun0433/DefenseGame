using UnityEngine;

public class Projectile : MonoBehaviour, IPoolable
{
    private Movement2D movement2D;
    private Enemy target;
    private int targetVersion;  // 발사 당시 목표의 SpawnVersion (목표가 풀에서 재사용되면 달라짐)
    private float damage;
    private float splashRadius;     // 0보다 크면 맞은 자리 주변 적에게 50% 피해
    private const float SplashDamageRate = 0.5f;

    private bool IsTargetValid => target != null && target.IsAlive && target.SpawnVersion == targetVersion;

    private void Awake()
    {
        movement2D = GetComponent<Movement2D>();
    }

    public void Setup(Enemy target, float damage, float splashRadius = 0f)
    {
        this.splashRadius = splashRadius;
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

        Vector3 hitPosition = target.transform.position;
        Enemy mainTarget = target;
        mainTarget.HP.TakeDamage(damage);
        if (splashRadius > 0f) Splash(hitPosition, mainTarget);
        AudioManager.Play(SFX.Hit);
        PoolManager.Instance.Despawn(gameObject);
    }

    private void Splash(Vector3 center, Enemy mainTarget)
    {
        float radiusSqr = splashRadius * splashRadius;
        var enemies = EnemySpawner.Instance.EnemyList;

        // 피해로 적이 죽으면 목록에서 빠지므로 뒤에서부터 순회
        for (int i = enemies.Count - 1; i >= 0; --i)
        {
            if (i >= enemies.Count) continue;
            var enemy = enemies[i];
            if (enemy == mainTarget || !enemy.IsAlive) continue;
            if ((enemy.transform.position - center).sqrMagnitude > radiusSqr) continue;
            enemy.HP.TakeDamage(damage * SplashDamageRate);
        }
    }

    public void OnSpawned() { }

    public void OnDespawned()
    {
        target = null;
        movement2D.MoveTo(Vector3.zero);
    }
}
