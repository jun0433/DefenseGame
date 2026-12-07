using UnityEngine;

/// <summary>타워 정보 패널(PanelTower)이 꺼져 있을 때 "타워를 선택하세요" 안내를 보여줍니다.</summary>
public class UITowerPanelHint : MonoBehaviour
{
    [SerializeField] private GameObject towerPanel;
    [SerializeField] private GameObject hint;

    private void LateUpdate()
    {
        if (towerPanel == null || hint == null) return;
        bool show = !towerPanel.activeInHierarchy;
        if (hint.activeSelf != show) hint.SetActive(show);
    }
}
