using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// 프리팹별 오브젝트 풀. Instantiate/Destroy 대신 Spawn/Despawn 사용.
///   var go = PoolManager.Instance.Spawn(prefab, position, rotation);
///   PoolManager.Instance.Despawn(go);
/// 씬에 배치하지 않아도 처음 사용할 때 자동 생성됨.
/// </summary>
[AutoCreate]
public class PoolManager : Singleton<PoolManager>
{
    private class Entry
    {
        public ObjectPool<GameObject> pool;
        public IPoolable[] poolables;
    }

    private readonly Dictionary<GameObject, ObjectPool<GameObject>> poolsByPrefab = new Dictionary<GameObject, ObjectPool<GameObject>>();
    private readonly Dictionary<GameObject, Entry> entries = new Dictionary<GameObject, Entry>();

    // 월드 오브젝트 생성 (적, 발사체 등)
    public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        var go = GetPool(prefab).Get();
        go.transform.SetPositionAndRotation(position, rotation);
        Activate(go);
        return go;
    }

    // UI 오브젝트 생성 (부모 Canvas 아래에 배치)
    public GameObject Spawn(GameObject prefab, Transform parent)
    {
        var go = GetPool(prefab).Get();
        go.transform.SetParent(parent, false);
        Activate(go);
        return go;
    }

    public void Despawn(GameObject go)
    {
        if (go == null) return;

        // 풀에서 만든 오브젝트가 아니면 그냥 파괴
        if (!entries.TryGetValue(go, out var entry))
        {
            Destroy(go);
            return;
        }

        // 이미 반납된 오브젝트 (중복 반납 방지)
        if (!go.activeSelf) return;

        for (int i = 0; i < entry.poolables.Length; ++i) entry.poolables[i].OnDespawned();
        entry.pool.Release(go);
    }

    private void Activate(GameObject go)
    {
        go.SetActive(true);
        var poolables = entries[go].poolables;
        for (int i = 0; i < poolables.Length; ++i) poolables[i].OnSpawned();
    }

    private ObjectPool<GameObject> GetPool(GameObject prefab)
    {
        if (poolsByPrefab.TryGetValue(prefab, out var pool)) return pool;
        return CreatePool(prefab);
    }

    // 람다가 prefab을 캡처하므로 GetPool과 분리 (합치면 풀이 이미 있어도 호출마다 클로저 40B 할당)
    private ObjectPool<GameObject> CreatePool(GameObject prefab)
    {
        ObjectPool<GameObject> created = null;
        created = new ObjectPool<GameObject>(
            createFunc: () =>
            {
                var go = Instantiate(prefab, transform);
                go.name = prefab.name;
                go.SetActive(false);
                entries[go] = new Entry { pool = created, poolables = go.GetComponentsInChildren<IPoolable>(true) };
                return go;
            },
            actionOnGet: null,
            actionOnRelease: go => go.SetActive(false),
            actionOnDestroy: go =>
            {
                entries.Remove(go);
                Destroy(go);
            },
            collectionCheck: false,
            defaultCapacity: 16,
            maxSize: 512);

        poolsByPrefab[prefab] = created;
        return created;
    }
}
