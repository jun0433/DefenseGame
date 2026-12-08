using UnityEngine;
using UnityEngine.InputSystem;

public class ObjectDetector : Singleton<ObjectDetector>
{
    private Camera mainCamera;
    private Vector2 screenPoint;

    protected override void Awake()
    {
        base.Awake();
        mainCamera = Camera.main;
    }

    public Vector3 GetPointerWorldPosition()
    {
        Vector3 worldPoint = mainCamera.ScreenToWorldPoint(screenPoint);
        worldPoint.z = 0;

        return worldPoint;
    }

    // PlayerInput 이벤트에 연결 (포인터 위치)
    public void Onpoint(InputAction.CallbackContext context)
    {
        screenPoint = context.ReadValue<Vector2>();
    }

    // PlayerInput 이벤트에 연결 (클릭)
    public void OnClick(InputAction.CallbackContext context)
    {
        // 버튼을 눌렀을 때 한 번만 처리
        if (!context.performed) return;
        if (!context.ReadValueAsButton()) return;

        // 환경설정 창이 열려 있으면 맵 클릭 무시
        if (UISettingsPanel.IsOpen) return;

        // 카메라 위치에서 화면의 클릭 위치를 관통하는 광선
        Ray ray = mainCamera.ScreenPointToRay(screenPoint);

        // 2D 게임이지만 타일/타워는 3D 콜라이더(BoxCollider)로 클릭을 감지
        if (Physics.Raycast(ray, out var hit, Mathf.Infinity))
        {
            if (hit.transform.CompareTag("Tile"))
            {
                // 타일 클릭: 타워 건설 시도
                TowerSpawner.Instance.TrySpawnTower(hit.transform);
            }
            else if (hit.transform.CompareTag("Tower"))
            {
                // 타워 클릭: 타워 정보 팝업
                UIPopupTower.Instance.OnPopup(hit.transform);
            }
        }
    }
}
