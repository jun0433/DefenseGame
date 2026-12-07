using UnityEngine;

public class FollowTargetUI : MonoBehaviour
{
    [SerializeField]
    private Transform target;

    private RectTransform rectTransform;
    private Camera mainCamera;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        mainCamera = Camera.main;
    }

    public void SetTarget(Transform target) => this.target = target;

    // 오브젝트의 위치가 갱신된 이후에 UI도 함께 위치를 설정하도록 LateUpdate()에서 처리
    // (대상이 사라지면 EnemySpawner가 이 UI도 풀에 반납함)
    private void LateUpdate()
    {
        if (target == null || !target.gameObject.activeInHierarchy) return;

        // 오브젝트의 월드 좌표를 기준으로 화면 좌표를 구함
        rectTransform.position = mainCamera.WorldToScreenPoint(target.position);
    }
}
