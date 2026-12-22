using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class ObjectDetector : Singleton<ObjectDetector>
{
    private Camera mainCamera;
    private Vector2 screenPoint;
    private static readonly List<RaycastResult> uiHits = new List<RaycastResult>();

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

        // 게임이 끝났으면 (성이 무너지는 중 포함) 맵 클릭 무시
        if (GameManager.Instance.IsGameEnded) return;

        // 환경설정 창이 열려 있으면 맵 클릭 무시
        if (UISettingsPanel.IsOpen) return;

        // UI(타워 정보 창, 갈래 선택 창, 버튼 등) 위를 클릭했으면 맵 클릭 무시
        // (UI 뒤에 있는 타워가 같이 눌려서 창이 바뀌거나 꺼지는 문제 방지)
        if (IsPointerOverUI()) return;

        // 카메라 위치에서 화면의 클릭 위치를 관통하는 광선
        Ray ray = mainCamera.ScreenPointToRay(screenPoint);

        // 2D 게임이지만 타일/타워는 3D 콜라이더(BoxCollider)로 클릭을 감지
        if (Physics.Raycast(ray, out var hit, Mathf.Infinity) && hit.transform.CompareTag("Tower"))
        {
            // 타워 클릭: 타워 정보 팝업
            UIPopupTower.Instance.OnPopup(hit.transform);
            return;
        }

        // 타워가 아닌 곳을 클릭하면 선택 해제
        if (UIPopupTower.HasInstance) UIPopupTower.Instance.OffPopup();

        if (hit.transform != null && hit.transform.CompareTag("Tile"))
        {
            // 타일 클릭: 타워 건설 시도
            TowerSpawner.Instance.TrySpawnTower(hit.transform);
        }
    }

    private bool IsPointerOverUI()
    {
        var eventSystem = EventSystem.current;
        if (eventSystem == null) return false;

        var pointer = new PointerEventData(eventSystem) { position = screenPoint };
        uiHits.Clear();
        eventSystem.RaycastAll(pointer, uiHits);

        for (int i = 0; i < uiHits.Count; ++i)
        {
            var go = uiHits[i].gameObject;
            if (go == null) continue;

            // 적 체력바, 버튼이 아닌 글자(시스템 메시지 등)는 맵 클릭을 막지 않음
            if (go.GetComponentInParent<EnemyHPViewer>() != null) continue;
            if (go.GetComponent<TMPro.TMP_Text>() != null && go.GetComponentInParent<UnityEngine.UI.Selectable>() == null) continue;

            return true;
        }
        return false;
    }
}
