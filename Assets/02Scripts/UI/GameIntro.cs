using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/// <summary>
/// 타이틀에서 게임 시작을 눌렀을 때의 등장 연출.
/// 1) 타이틀: 카메라가 아치 속 소용돌이로 빨려 들어가며 어두워짐 (UITitleAnimator.SetExit)
/// 2) 바닥: 블랙홀이 열리고 → 돌길이 입구에서 성문까지 이어지고 → 길을 따라 풀밭 타일이 떨어져 채워지고 → 성문이 쿵
/// 3) UI: 왼쪽/오른쪽 패널이 화면 밖에서 밀려 들어오고 카드가 위에서부터 하나씩 튀어나옴
/// 연출 중에는 클릭/단축키를 막습니다. (클릭/아무 키로 건너뛰기는 현재 주석 처리되어 비활성화)
/// 씬에 없어도 자동으로 생기며, 값을 바꾸고 싶으면 씬의 빈 오브젝트에 붙여서 Inspector 에서 조절하면 됩니다.
/// 게임 속도/일시정지와 상관없도록 unscaled 시간을 씁니다.
/// </summary>
[AutoCreate]
public class GameIntro : Singleton<GameIntro>
{
    private const string CastleGateName = "CastleGate";   // 도착 지점 성문 오브젝트 (있을 때만 같이 등장)

    [Header("Title exit")]
    [SerializeField] private float exitDuration = 0.65f;
    [SerializeField] private Color curtainColor = new Color(0.05f, 0.02f, 0.09f, 1f);
    [SerializeField] private float curtainOpen = 0.35f;     // 게임 화면이 밝아지는 시간

    [Header("Floor")]
    [SerializeField] private float portalDuration = 0.5f;
    [SerializeField] private float roadStart = 0.2f;
    [SerializeField] private float roadStep = 0.028f;       // 길 한 칸마다 늦어지는 시간
    [SerializeField] private float roadDuration = 0.28f;
    [SerializeField] private float roadRise = 0.3f;         // 아래에서 솟아오르는 거리 (유닛)
    [SerializeField] private float grassDelay = 0.1f;       // 옆 길이 깔린 뒤 풀밭이 떨어지기까지
    [SerializeField] private float grassSpread = 0.07f;     // 길에서 한 칸 멀어질 때마다 늦어지는 시간
    [SerializeField] private float grassDuration = 0.36f;
    [SerializeField] private float grassDrop = 0.8f;        // 위에서 떨어지는 거리 (유닛)
    [SerializeField] private float gateDuration = 0.32f;
    [SerializeField] private float gateDrop = 2.2f;
    [SerializeField, Range(0f, 1f)] private float gateShake = 0.3f;

    [Header("UI")]
    [SerializeField] private float panelStart = 0.5f;
    [SerializeField] private float panelDuration = 0.5f;
    [SerializeField] private float cardStart = 0.25f;       // 패널이 움직이기 시작한 뒤 첫 카드까지
    [SerializeField] private float cardStep = 0.06f;
    [SerializeField] private float cardDuration = 0.32f;

    // 건너뛰기 비활성화
    // [Header("Skip")]
    // [SerializeField] private float skipLock = 0.4f;         // PLAY 더블클릭으로 바로 건너뛰지 않게

    /// <summary>연출 중인지 (단축키 막기용)</summary>
    public static bool IsPlaying => HasInstance && Instance.phase != Phase.None;

    private enum Phase { None, TitleExit, Reveal }
    private enum CellStyle { Road, Gate }

    private class Cell
    {
        public Tilemap map;
        public Vector3Int pos;
        public TileFlags flags;
        public Matrix4x4 matrix;
        public Color color;
        public CellStyle style;
        public float delay;
    }

    private class Prop          // 풀밭 타일, 블랙홀, 성문처럼 Transform 으로 움직이는 것
    {
        public Transform tr;
        public SpriteRenderer sr;   // 투명도까지 바꿀 때만
        public Vector3 pos, scale;
        public float alpha, delay;
    }

    private class Card
    {
        public RectTransform rt;
        public CanvasGroup group;
        public bool addedGroup;
        public Vector3 pos, scale;
        public float alpha, delay;
    }

    private class Panel
    {
        public RectTransform rt;
        public Vector2 pos;
        public float offset;        // 화면 밖까지의 거리 (왼쪽 패널은 음수)
        public readonly List<Card> cards = new List<Card>();
    }

    private Phase phase = Phase.None;
    private float t, total;             // 현재 단계의 시간 / 연출 시작부터의 시간
    private Action enterGame;
    private UITitleAnimator title;
    private Image curtain;

    private readonly List<Cell> cells = new List<Cell>();
    private readonly List<Prop> grass = new List<Prop>();
    private readonly List<Panel> panels = new List<Panel>();
    private Prop portal, gate;
    private FloorFog fog;
    private float gateLand, revealEnd;
    private bool landed;

    // ---------------------------------------------------------------- 시작 / 끝

    /// <summary>타이틀 퇴장 연출을 시작하고, 화면이 다 가려지면 onEnterGame 을 불러 게임 화면으로 바꾼 뒤 등장 연출을 재생합니다.</summary>
    public void Play(Action onEnterGame)
    {
        if (phase != Phase.None) return;

        var titleScreen = FindAnyObjectByType<UITitleScreen>();
        var canvas = titleScreen != null ? titleScreen.GetComponentInParent<Canvas>() : null;
        if (!isActiveAndEnabled || canvas == null)
        {
            onEnterGame?.Invoke();
            return;
        }

        enterGame = onEnterGame;
        title = FindAnyObjectByType<UITitleAnimator>();
        curtain = CreateCurtain(canvas.rootCanvas.transform);
        t = total = 0f;
        phase = Phase.TitleExit;
    }

    // 화면 전체를 덮는 막. 투명할 때도 클릭을 막아서 연출 중에 타워 건설/버튼이 눌리지 않게 함
    private static Image CreateCurtain(Transform parent)
    {
        var go = new GameObject("GameIntro_Curtain", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        go.transform.SetAsLastSibling();
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var image = go.GetComponent<Image>();
        image.color = Color.clear;
        image.raycastTarget = true;
        return image;
    }

    private void OnDisable()
    {
        if (phase == Phase.None) return;
        enterGame = null;       // 씬이 닫히는 중일 수 있으므로 상태는 바꾸지 않고 원래 값만 복구
        Finish();
    }

    // UI 버튼 효과(UIButtonFX), 안개(FloorFog) 등이 Update 에서 쓴 값을 덮어쓰도록 LateUpdate 에서 처리
    private void LateUpdate()
    {
        if (phase == Phase.None) return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);    // 순간 끊김이 있어도 연출이 건너뛰지 않게
        t += dt;
        total += dt;

        // 건너뛰기 비활성화 (다시 쓰려면 아래 주석과 skipLock / SkipPressed 주석을 해제)
        // if (total > skipLock && SkipPressed())
        // {
        //     Finish();
        //     return;
        // }

        if (phase == Phase.TitleExit)
        {
            float e = Progress(0f, exitDuration);
            if (title != null) title.SetExit(e);
            SetCurtain(Mathf.SmoothStep(0f, 1f, (e - 0.4f) / 0.55f));
            if (e < 1f) return;

            EnterGame();
            Capture();
            t = 0f;
            phase = Phase.Reveal;
        }

        ApplyReveal();
        if (t >= revealEnd) Finish();
    }
    
    // 건너뛰기 비활성화
    // private static bool SkipPressed()
    // {
    //     var pointer = Pointer.current;
    //     if (pointer != null && pointer.press.wasPressedThisFrame) return true;
    //     var keyboard = Keyboard.current;
    //     return keyboard != null && keyboard.anyKey.wasPressedThisFrame;
    // }

    private void EnterGame()
    {
        var callback = enterGame;
        enterGame = null;
        callback?.Invoke();
    }

    /// <summary>모든 것을 원래 위치/크기/색으로 되돌리고 연출을 끝냄 (건너뛰기도 여기로)</summary>
    private void Finish()
    {
        EnterGame();    // 타이틀 퇴장 중에 건너뛴 경우
        phase = Phase.None;

        foreach (var c in cells)
        {
            if (c.map == null) continue;
            c.map.SetTransformMatrix(c.pos, c.matrix);
            c.map.SetColor(c.pos, c.color);
            c.map.SetTileFlags(c.pos, c.flags);
        }
        foreach (var p in grass) Restore(p);
        Restore(portal);
        Restore(gate);

        foreach (var panel in panels)
        {
            if (panel.rt != null) panel.rt.anchoredPosition = panel.pos;
            foreach (var card in panel.cards)
            {
                if (card.rt != null)
                {
                    card.rt.localScale = card.scale;
                    card.rt.localPosition = card.pos;
                }
                if (card.group == null) continue;
                card.group.alpha = card.alpha;
                if (card.addedGroup) Destroy(card.group);
            }
        }

        cells.Clear();
        grass.Clear();
        panels.Clear();
        portal = gate = null;
        fog = null;
        title = null;
        landed = false;
        if (curtain != null) Destroy(curtain.gameObject);
        curtain = null;
    }

    private static void Restore(Prop p)
    {
        if (p == null || p.tr == null) return;
        p.tr.localPosition = p.pos;
        p.tr.localScale = p.scale;
        if (p.sr != null) SetAlpha(p.sr, p.alpha);
    }

    // ---------------------------------------------------------------- 준비: 원래 값 기억 + 등장 순서 계산

    private void Capture()
    {
        CaptureFloor();
        CapturePanels();

        revealEnd = Mathf.Max(curtainOpen, gateLand + 0.3f);
        foreach (var p in grass) revealEnd = Mathf.Max(revealEnd, p.delay + grassDuration);
        foreach (var panel in panels)
        {
            revealEnd = Mathf.Max(revealEnd, panelStart + panelDuration);
            foreach (var card in panel.cards) revealEnd = Mathf.Max(revealEnd, card.delay + cardDuration);
        }
    }

    private void CaptureFloor()
    {
        fog = FindAnyObjectByType<FloorFog>();
        var spawnPortal = FindAnyObjectByType<SpawnPortal>();
        if (spawnPortal != null) portal = MakeProp(spawnPortal.transform, null, 0.05f);

        gateLand = roadStart;
        var grid = FindAnyObjectByType<Grid>();
        if (grid == null) return;

        // 길/시작/도착 칸 모으기
        var road = new HashSet<Vector2Int>();
        foreach (var map in grid.GetComponentsInChildren<Tilemap>())
        {
            foreach (var pos in map.cellBounds.allPositionsWithin)
            {
                if (!map.HasTile(pos)) continue;
                road.Add(new Vector2Int(pos.x, pos.y));
                cells.Add(new Cell
                {
                    map = map,
                    pos = pos,
                    flags = map.GetTileFlags(pos),
                    matrix = map.GetTransformMatrix(pos),
                    color = map.GetColor(pos)
                });
            }
        }

        // 블랙홀 칸에서 길을 따라 몇 칸째인지 → 그 순서대로 등장
        var steps = new Dictionary<Vector2Int, int>();
        if (road.Count > 0)
        {
            Vector2Int start = FindStart(road, grid, spawnPortal);
            steps = WalkRoad(road, start, out Vector2Int goal);
            gateLand = roadStart + steps[goal] * roadStep + gateDuration;

            // 도착 칸에서 맨 위에 그려지는 타일만 성문처럼 떨어짐 (그 밑의 길은 길처럼)
            Cell top = null;
            foreach (var c in cells)
            {
                var key = new Vector2Int(c.pos.x, c.pos.y);
                c.style = CellStyle.Road;
                c.delay = roadStart + steps[key] * roadStep;
                c.map.SetTileFlags(c.pos, TileFlags.None);      // 잠긴 색/변형을 연출 동안만 풀기
                if (key == goal && (top == null || Order(c) > Order(top))) top = c;
            }
            if (top != null && goal != start)
            {
                top.style = CellStyle.Gate;
                top.delay = gateLand - gateDuration;
            }
        }

        var gateObject = GameObject.Find(CastleGateName);
        if (gateObject != null) gate = MakeProp(gateObject.transform, null, gateLand - gateDuration);

        // 풀밭: 가장 먼저 깔리는 가까운 길을 따라 퍼져 나감
        foreach (var tile in grid.GetComponentsInChildren<Tile>())
        {
            var cell = grid.WorldToCell(tile.transform.position);
            float delay = steps.Count > 0 ? float.MaxValue : roadStart;
            foreach (var s in steps)
            {
                float distance = Vector2.Distance(new Vector2(cell.x, cell.y), s.Key);
                delay = Mathf.Min(delay, roadStart + s.Value * roadStep + grassDelay + distance * grassSpread);
            }
            grass.Add(MakeProp(tile.transform, tile.GetComponent<SpriteRenderer>(), delay));
        }
    }

    private static int Order(Cell c)
    {
        var renderer = c.map.GetComponent<TilemapRenderer>();
        return renderer != null ? renderer.sortingOrder : 0;
    }

    private static Vector2Int FindStart(HashSet<Vector2Int> road, Grid grid, SpawnPortal spawnPortal)
    {
        // 블랙홀이 없으면 왼쪽 아래에서 시작
        Vector2 from = new Vector2(-1000f, -1000f);
        if (spawnPortal != null)
        {
            var cell = grid.WorldToCell(spawnPortal.transform.position);
            from = new Vector2(cell.x, cell.y);
        }

        Vector2Int best = default;
        float bestDistance = float.MaxValue;
        foreach (var c in road)
        {
            float d = (c - from).sqrMagnitude;
            if (d >= bestDistance) continue;
            bestDistance = d;
            best = c;
        }
        return best;
    }

    private static Dictionary<Vector2Int, int> WalkRoad(HashSet<Vector2Int> road, Vector2Int start, out Vector2Int goal)
    {
        var steps = new Dictionary<Vector2Int, int> { [start] = 0 };
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(start);
        goal = start;
        while (queue.Count > 0)
        {
            var c = queue.Dequeue();
            goal = c;       // 너비 우선 탐색이라 마지막에 꺼낸 칸이 가장 먼 칸
            foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                var next = c + d;
                if (!road.Contains(next) || steps.ContainsKey(next)) continue;
                steps[next] = steps[c] + 1;
                queue.Enqueue(next);
            }
        }

        // 길과 이어지지 않은 칸은 마지막에
        int last = steps[goal];
        foreach (var c in road)
            if (!steps.ContainsKey(c)) steps[c] = last;
        return steps;
    }

    private static Prop MakeProp(Transform tr, SpriteRenderer sr, float delay) => new Prop
    {
        tr = tr,
        sr = sr,
        pos = tr.localPosition,
        scale = tr.localScale,
        alpha = sr != null ? sr.color.a : 1f,
        delay = delay
    };

    private void CapturePanels()
    {
        var flow = FindAnyObjectByType<UIGameFlow>();
        if (flow == null) return;

        foreach (var go in flow.HudPanels)
        {
            if (go == null || !go.activeInHierarchy || !(go.transform is RectTransform rt)) continue;

            var panel = new Panel { rt = rt, pos = rt.anchoredPosition };
            float distance = rt.rect.width + 60f;
            if (rt.anchorMax.x < 0.5f) panel.offset = -distance;
            else if (rt.anchorMin.x > 0.5f) panel.offset = distance;

            foreach (Transform child in rt)
            {
                if (!child.gameObject.activeSelf || !(child is RectTransform crt)) continue;
                var group = child.GetComponent<CanvasGroup>();
                bool added = group == null;
                if (added) group = child.gameObject.AddComponent<CanvasGroup>();
                panel.cards.Add(new Card { rt = crt, group = group, addedGroup = added, pos = crt.localPosition, scale = crt.localScale, alpha = group.alpha });
            }

            // 위에 있는 카드부터 하나씩
            panel.cards.Sort((a, b) => Top(b.rt).CompareTo(Top(a.rt)));
            for (int i = 0; i < panel.cards.Count; i++)
                panel.cards[i].delay = panelStart + cardStart + i * cardStep;
            panels.Add(panel);
        }
    }

    private static float Top(RectTransform rt) => rt.localPosition.y + rt.rect.yMax;

    // ---------------------------------------------------------------- 매 프레임 적용

    private void ApplyReveal()
    {
        SetCurtain(1f - Progress(0f, curtainOpen));

        foreach (var c in cells)
        {
            if (c.map == null) continue;
            Vector3 offset, scale;
            float alpha;
            if (c.style == CellStyle.Gate) GatePose(out offset, out scale, out alpha);
            else
            {
                float p = Progress(c.delay, roadDuration);
                float s = Mathf.LerpUnclamped(0.4f, 1f, EaseOutBack(p));
                offset = new Vector3(0f, -roadRise * (1f - EaseOutCubic(p)), 0f);
                scale = new Vector3(s, s, 1f);
                alpha = Mathf.Clamp01(p * 2.5f);
            }
            c.map.SetTransformMatrix(c.pos, Matrix4x4.TRS(offset, Quaternion.identity, scale) * c.matrix);
            var color = c.color;
            color.a *= alpha;
            c.map.SetColor(c.pos, color);
        }

        foreach (var g in grass)
        {
            if (g.tr == null) continue;
            float p = Progress(g.delay, grassDuration);
            float s = Mathf.LerpUnclamped(1.3f, 1f, EaseOutBack(p));
            g.tr.localPosition = g.pos + new Vector3(0f, grassDrop * (1f - EaseOutBack(p)), 0f);
            g.tr.localScale = g.scale * s;
            if (g.sr != null) SetAlpha(g.sr, g.alpha * Mathf.Clamp01(p * 2.5f));
        }

        if (portal != null && portal.tr != null)
            portal.tr.localScale = portal.scale * EaseOutBack(Progress(portal.delay, portalDuration));

        if (gate != null && gate.tr != null)
        {
            GatePose(out var offset, out var scale, out var alpha);
            gate.tr.localPosition = gate.pos + offset;
            // 여러 스프라이트로 된 오브젝트라 투명도 대신 크기 0 으로 숨김
            gate.tr.localScale = alpha > 0f ? Vector3.Scale(gate.scale, scale) : Vector3.zero;
        }

        if (!landed && t >= gateLand)
        {
            landed = true;
            AudioManager.Play(SFX.Build);
            HitFeedback.Play(gateShake);
        }

        if (fog != null && fog.bands != null)
        {
            float k = Progress(gateLand - 0.4f, 0.7f);
            foreach (var band in fog.bands)
                if (band != null && band.renderer != null) SetAlpha(band.renderer, band.renderer.color.a * k);
        }

        foreach (var panel in panels)
        {
            if (panel.rt == null) continue;
            float slide = EaseOutCubic(Progress(panelStart, panelDuration));
            panel.rt.anchoredPosition = panel.pos + new Vector2(panel.offset * (1f - slide), 0f);
            foreach (var card in panel.cards)
            {
                if (card.rt == null || card.group == null) continue;
                float p = Progress(card.delay, cardDuration);
                float s = Mathf.LerpUnclamped(0.6f, 1f, EaseOutBack(p));
                card.rt.localScale = card.scale * s;
                // 피벗이 모서리에 있어도 카드 가운데를 중심으로 커지게 위치 보정
                Vector3 center = Vector3.Scale(card.rt.rect.center, card.scale);
                card.rt.localPosition = card.pos + center * (1f - s);
                card.group.alpha = card.alpha * Mathf.Clamp01(p * 2f);
            }
        }
    }

    // 성문: 점점 빨리 떨어져 쿵 → 납작해졌다가 돌아옴
    private void GatePose(out Vector3 offset, out Vector3 scale, out float alpha)
    {
        float fall = Progress(gateLand - gateDuration, gateDuration);
        float squash = Mathf.Sin(Progress(gateLand, 0.25f) * Mathf.PI) * 0.16f;
        offset = new Vector3(0f, gateDrop * (1f - fall * fall) - squash * 0.5f, 0f);
        scale = new Vector3(1f + squash, 1f - squash, 1f);
        alpha = Mathf.Clamp01(fall * 4f);
    }

    private float Progress(float delay, float duration) => duration > 0f ? Mathf.Clamp01((t - delay) / duration) : (t >= delay ? 1f : 0f);

    private void SetCurtain(float alpha)
    {
        if (curtain == null) return;
        var c = curtainColor;
        c.a *= Mathf.Clamp01(alpha);
        curtain.color = c;
    }

    private static void SetAlpha(SpriteRenderer sr, float a)
    {
        var c = sr.color;
        c.a = a;
        sr.color = c;
    }

    private static float EaseOutCubic(float x) => 1f - (1f - x) * (1f - x) * (1f - x);

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        x -= 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }
}
