/// <summary>
/// PoolManager로 재사용되는 오브젝트가 구현하면, 꺼내질 때/반납될 때 상태를 초기화할 수 있음.
/// (재사용되는 오브젝트는 Awake/Start가 다시 호출되지 않으므로 여기서 초기화)
/// </summary>
public interface IPoolable
{
    void OnSpawned();     // 풀에서 꺼내져 활성화된 직후
    void OnDespawned();   // 풀로 반납되어 비활성화되기 직전
}
