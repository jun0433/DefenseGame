using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 타워 건설과 건설된 타워 목록(레지스트리) 관리.
/// 버프 계산 등은 FindGameObjectsWithTag 대신 이 목록을 사용.
/// </summary>
public class TowerSpawner : Singleton<TowerSpawner>
{
    [SerializeField]
    private TowerTemplateSO[] towerTemplate;  // 타워 정보 (건설 버튼 순서)

    private readonly List<TowerWeapon> towers = new List<TowerWeapon>();  // 맵에 건설된 모든 타워
    private GameObject followTowerClone = null; // 마우스를 따라다니는 임시 타워
    private int towerType;              // 건설할 타워 종류
    private bool isOnTowerButton = false; // 타워 건설 모드인지

    public IReadOnlyList<TowerWeapon> Towers => towers;

    // 타워 건설 버튼에서 호출
    public void ReadyToSpawnTower(int type)
    {
        if (!GameManager.Instance.IsPlaying) return;

        // 같은 타워 버튼을 다시 누르면 건설 취소
        if (isOnTowerButton && towerType == type)
        {
            CancelBuild();
            AudioManager.Play(SFX.Sell);
            return;
        }

        // 이미 건설 모드면 이전 선택을 취소하고 새 타워로 교체
        if (isOnTowerButton) CancelBuild();

        // 건설 비용 확인
        if (towerTemplate[type].weapon[0].cost > PlayerGold.Instance.CurrentGold)
        {
            SystemTextViwer.Instance.PrintText(MESSAGE.MONEY);
            return;
        }

        towerType = type;

        // 마우스를 따라다니는 임시 타워 생성
        // (처음부터 마우스 위치에 만들어야 한 프레임 동안 화면 가운데에 보이지 않음)
        Vector3 pointer = ObjectDetector.Instance.GetPointerWorldPosition();
        followTowerClone = Instantiate(towerTemplate[towerType].followerTowerPrefab, pointer, Quaternion.identity);
        isOnTowerButton = true;

        // ESC/우클릭으로 건설 취소 대기
        StartCoroutine(nameof(OnTowerCancelProcess));
    }

    // ObjectDetector에서 타일을 클릭했을 때 호출
    public void TrySpawnTower(Transform tileTransform)
    {
        if (!isOnTowerButton) return;
        if (!GameManager.Instance.IsPlaying || GameManager.Instance.IsPaused) return;

        Tile tile = tileTransform.GetComponent<Tile>();

        // 이미 타워가 건설된 타일
        if (tile.isBuildTower)
        {
            SystemTextViwer.Instance.PrintText(MESSAGE.BUILD);
            return;
        }

        TowerTemplateSO template = towerTemplate[towerType];
        if (!PlayerGold.Instance.TrySpend(template.weapon[0].cost))
        {
            SystemTextViwer.Instance.PrintText(MESSAGE.MONEY);
            CancelBuild();
            return;
        }

        tile.isBuildTower = true;

        // 선택한 타일 위치에 타워 생성
        Vector3 position = tileTransform.position + Vector3.back;
        var clone = Instantiate(template.towerPrefab, position, Quaternion.identity);
        var tower = clone.GetComponent<TowerWeapon>();

        towers.Add(tower);
        tower.Setup(tile);
        AudioManager.Play(SFX.Build);

        // 새 타워가 버프 타워 범위 안이거나, 새 타워가 버프 타워일 수 있으므로 버프 다시 계산
        RefreshBuffs();

        CancelBuild();
    }

    // 타워 판매 시 호출
    public void RemoveTower(TowerWeapon tower)
    {
        towers.Remove(tower);
        RefreshBuffs();
    }

    // 모든 버프를 초기화한 뒤, 모든 버프 타워의 효과를 다시 적용
    public void RefreshBuffs()
    {
        for (int i = 0; i < towers.Count; ++i)
        {
            if (towers[i] is AttackTower attackTower) attackTower.ClearBuff();
        }

        for (int i = 0; i < towers.Count; ++i)
        {
            if (towers[i] is BuffTower buffTower) buffTower.ApplyBuff(towers);
        }
    }

    private void CancelBuild()
    {
        StopCoroutine(nameof(OnTowerCancelProcess));
        ClearBuildState();
    }

    private void ClearBuildState()
    {
        isOnTowerButton = false;
        if (followTowerClone != null) Destroy(followTowerClone);
        followTowerClone = null;
    }

    private IEnumerator OnTowerCancelProcess()
    {
        while (true)
        {
            // ESC 또는 마우스 오른쪽 버튼을 눌렀을 때 취소
            bool esc = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            bool rightClick = Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;

            if (esc || rightClick)
            {
                ClearBuildState();
                yield break;
            }

            yield return null;
        }
    }
}
