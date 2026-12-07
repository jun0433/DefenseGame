using System;
using UnityEngine;

/// <summary>
/// 씬 단위 싱글톤 베이스 클래스.
/// - 씬에 배치된 컴포넌트를 어디서든 <c>T.Instance</c>로 접근
/// - Awake 실행 순서와 관계없이 처음 접근할 때 씬에서 찾아서 캐싱 (비활성 오브젝트 포함)
/// - [AutoCreate]가 붙은 타입은 씬에 없으면 자동으로 생성
/// - 씬이 바뀌면 함께 파괴됨 (DontDestroyOnLoad 아님)
///
/// 주의: OnDisable/OnDestroy에서 이벤트 구독을 해제할 때는 <c>T.HasInstance</c>로 먼저 확인할 것
///       (씬 종료 중에 Instance를 호출하면 이미 파괴된 매니저를 다시 찾거나 생성하게 됨)
/// </summary>
public abstract class Singleton<T> : MonoBehaviour where T : Singleton<T>
{
    private static T instance;

    public static T Instance
    {
        get
        {
            if (instance != null) return instance;
            if (SingletonRuntime.IsQuitting) return null;

            instance = FindAnyObjectByType<T>(FindObjectsInactive.Include);

            if (instance == null && Attribute.IsDefined(typeof(T), typeof(AutoCreateAttribute)))
            {
                instance = new GameObject(typeof(T).Name).AddComponent<T>();
            }

            return instance;
        }
    }

    // 찾거나 생성하지 않고, 이미 존재하는지만 확인
    public static bool HasInstance => instance != null;

    protected virtual void Awake()
    {
        if (instance == null)
        {
            instance = (T)this;
        }
        else if (instance != this)
        {
            Debug.LogWarning($"[{typeof(T).Name}] 중복 인스턴스가 있어 제거합니다: {name}");
            Destroy(this);
        }
    }

    protected virtual void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}

/// <summary>씬에 없으면 Instance 접근 시 자동으로 GameObject를 만들어 붙이는 싱글톤 표시</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class AutoCreateAttribute : Attribute { }

internal static class SingletonRuntime
{
    public static bool IsQuitting { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        IsQuitting = false;
        Application.quitting -= OnQuitting;
        Application.quitting += OnQuitting;
    }

    private static void OnQuitting() => IsQuitting = true;
}
