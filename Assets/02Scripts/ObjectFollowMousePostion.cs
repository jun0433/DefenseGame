using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 타워 건설 모드에서 마우스를 따라다니는 임시 타워.
/// UI 캔버스가 Screen Space - Overlay 라서 월드 스프라이트는 항상 UI 아래에 그려짐 →
/// 타워 그림과 사거리 원을 맨 위 전용 캔버스의 Image(고스트)로 대신 그려서 오른쪽 패널 위에서도 보이게 함.
/// </summary>
public class ObjectFollowMousePostion : MonoBehaviour
{
    private static Canvas ghostCanvas;      // 모든 UI 위에 그리는 전용 캔버스 (건설 미리보기 공용)

    // 월드 스프라이트 하나 ↔ 그 자리를 대신 그리는 UI 이미지 하나
    private readonly List<SpriteRenderer> sources = new List<SpriteRenderer>();
    private readonly List<Image> ghosts = new List<Image>();

    private void Start()
    {
        // 이 미리보기에 속한 스프라이트들 (사거리 원, 타워 그림) 을 그리는 순서대로
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
            if (sr.sprite != null && sr.enabled) sources.Add(sr);
        sources.Sort((a, b) => a.sortingOrder.CompareTo(b.sortingOrder));   // 낮은 것(사거리 원)이 먼저 = 아래
        if (sources.Count == 0) return;

        EnsureCanvas();
        foreach (var sr in sources)
        {
            var go = new GameObject("BuildGhost_" + sr.name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(ghostCanvas.transform, false);
            var img = go.GetComponent<Image>();
            img.sprite = sr.sprite;
            img.color = sr.color;
            img.preserveAspect = true;
            img.raycastTarget = false;      // 아래 버튼/맵 클릭을 막지 않게
            ghosts.Add(img);
        }

        UpdatePosition();
        foreach (var sr in sources) sr.enabled = false;   // 월드 쪽은 숨기고 고스트만 보임
    }

    private void Update() => UpdatePosition();

    private void UpdatePosition()
    {
        transform.position = ObjectDetector.Instance.GetPointerWorldPosition();
        if (ghosts.Count == 0) return;

        var cam = Camera.main;
        float scale = ghostCanvas.scaleFactor;
        for (int i = 0; i < ghosts.Count; i++)
        {
            var sr = sources[i];
            var img = ghosts[i];
            if (sr == null || img == null) continue;

            // 월드 스프라이트가 차지했을 화면 영역에 그대로 맞춤
            // (꺼진 Renderer 의 bounds 는 믿을 수 없어서 스프라이트 크기 x 스케일로 직접 계산)
            var sb = sr.sprite.bounds;
            Vector3 center = sr.transform.TransformPoint(sb.center);
            Vector3 ext = Vector3.Scale(sb.extents, sr.transform.lossyScale);
            Vector3 min = cam.WorldToScreenPoint(center - ext);
            Vector3 max = cam.WorldToScreenPoint(center + ext);

            var rt = img.rectTransform;
            rt.position = (min + max) * 0.5f;
            rt.sizeDelta = new Vector2(Mathf.Abs(max.x - min.x), Mathf.Abs(max.y - min.y)) / scale;
            img.color = sr.color;
        }
    }

    private void OnDestroy()
    {
        foreach (var img in ghosts) if (img != null) Destroy(img.gameObject);
        ghosts.Clear();
    }

    private static void EnsureCanvas()
    {
        if (ghostCanvas != null) return;
        var go = new GameObject("BuildGhostCanvas", typeof(Canvas));
        ghostCanvas = go.GetComponent<Canvas>();
        ghostCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        ghostCanvas.sortingOrder = 1000;    // 다른 모든 UI 위
    }
}
