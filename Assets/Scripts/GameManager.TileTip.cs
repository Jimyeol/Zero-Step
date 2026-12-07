using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 특수 타일 길게 누르기 설명 말풍선.
/// - 특수 타일(TileTips.KindOf) 위를 누른 채 약 0.45초 동안 손가락이 거의 움직이지 않으면 말풍선(ClayTileTipBubble)이 뜬다. 일반 숫자 타일에는 뜨지 않는다.
/// - 입력 처리(UpdateDragAndPath)는 바꾸지 않고 옆에서 지켜보기만 한다. 그래서 짧은 드래그·일반 타일·드래그 시작 시점은 예전과 같다.
///   지금 서 있는 칸(드래그 시작 칸)이 특수 타일이면 드래그는 눌렀을 때 그대로 시작되고, 말풍선이 떠 있다가 이웃 칸으로 실제로 옮겨 가면 닫힌다.
///   손을 떼면 닫히며, 옮겨 간 칸이 없으므로 이동·소비는 일어나지 않는다(시작 칸만 눌렀다 뗀 것과 같다).
/// - 창(튜토리얼·설정·지도 등)이 열려 있거나 클리어·실패·포탈 전환 중에는 판정하지 않고, 떠 있던 말풍선도 닫는다.
/// </summary>
public partial class GameManager
{
    /// <summary>누른 자리에서 이만큼(타일 한 변의 비율) 넘게 움직이면 길게 누르기가 아니다.</summary>
    private const float TileTipMoveToleranceRatio = 0.22f;
    private const float TileTipMinTolerancePixels = 8f;
    private const float TileTipMaxTolerancePixels = 64f;

    private readonly LongPressDetector tileTipPress = new LongPressDetector();
    private Tile tileTipTarget;
    private TileTipKind tileTipTargetKind;
    private ClayTileTipBubble tileTipBubble;

    /// <summary>지금 말풍선이 떠 있는 타일 종류(없으면 None).</summary>
    public TileTipKind VisibleTileTipKind => tileTipBubble != null && !tileTipBubble.IsClosing && tileTipTarget != null ? tileTipTargetKind : TileTipKind.None;

    /// <summary>손가락이 닿은 프레임: 누른 칸이 살아 있는 특수 타일이면 길게 누르기 판정을 시작한다.</summary>
    private void BeginTileTipPress(Vector2 screenPoint)
    {
        CancelTileTipPress();
        Tile hit = GetTileAtScreen(screenPoint);
        TileTipKind kind = GetTileTipKind(hit);
        if (kind == TileTipKind.None)
            return;
        tileTipTarget = hit;
        tileTipTargetKind = kind;
        tileTipPress.Begin(screenPoint, Time.unscaledTime, GetTileTipTolerancePixels());
    }

    /// <summary>매 입력 프레임(드래그 처리 뒤, 손 떼기 처리 전)에 부른다.</summary>
    private void UpdateTileTipPress(Vector2 screenPoint, bool pointerHeld, bool pointerUp)
    {
        if (tileTipTarget == null && tileTipBubble == null)
            return;
        // 손을 뗐거나(손 떼기 신호를 놓친 경우 포함) 타일이 사라졌으면 닫는다.
        if (pointerUp || !pointerHeld || tileTipTarget == null || !tileTipTarget.IsActive)
        {
            CancelTileTipPress();
            return;
        }
        // 시작 칸에서 시작한 드래그가 실제로 다른 칸으로 옮겨 갔으면 평소 드래그다.
        if (isDragging && currentPath.Count > 1)
        {
            CancelTileTipPress();
            return;
        }

        if (tileTipBubble != null)
        {
            if (tileTipBubble.parent != null)
                tileTipBubble.UpdateTileRect(GetTileRectInUiRoot(tileTipTarget, tileTipBubble.parent));
            return;
        }
        if (tileTipPress.Tick(screenPoint, Time.unscaledTime))
            ShowTileTip();
    }

    /// <summary>판정과 말풍선을 모두 끝낸다(손 떼기, 창 열림, 클리어·실패, 보드 교체).</summary>
    private void CancelTileTipPress()
    {
        tileTipPress.Cancel();
        tileTipTarget = null;
        tileTipTargetKind = TileTipKind.None;
        if (tileTipBubble != null)
        {
            tileTipBubble.Close();
            tileTipBubble = null;
        }
    }

    private static TileTipKind GetTileTipKind(Tile tile)
    {
        if (tile == null || !tile.IsActive)
            return TileTipKind.None;
        // 잠긴 숨은 타일은 보이지 않고 콜라이더도 꺼져 있어 여기까지 오지 않지만, 혹시 와도 정체를 미리 알려 주지 않는다.
        HiddenTile hidden = tile.GetComponent<HiddenTile>();
        if (hidden != null && !hidden.IsLive)
            return TileTipKind.None;
        return TileTips.KindOf(tile.gameObject);
    }

    private float GetTileTipTolerancePixels()
    {
        float tileScreenSize = 0f;
        if (mainCamera != null)
        {
            Vector3 a = mainCamera.WorldToScreenPoint(Vector3.zero);
            Vector3 b = mainCamera.WorldToScreenPoint(new Vector3(Mathf.Min(tileWidth, tileHeight), 0f, 0f));
            tileScreenSize = Mathf.Abs(b.x - a.x);
        }
        return Mathf.Clamp(tileScreenSize * TileTipMoveToleranceRatio, TileTipMinTolerancePixels, TileTipMaxTolerancePixels);
    }

    private void ShowTileTip()
    {
        if (mainUI == null || tileTipTarget == null)
            return;
        UIDocument document = mainUI.GetComponent<UIDocument>();
        VisualElement root = document != null ? document.rootVisualElement : null;
        if (root == null || root.panel == null)
            return;

        string language = mainUI.ActiveLanguageCode;
        string title = GameLocalization.Get(TileTips.NameKey(tileTipTargetKind), language);
        string body = GameLocalization.Get(TileTips.BodyKey(tileTipTargetKind), language);
        GetTileTipSafeBand(root, out float safeTop, out float safeBottom);
        tileTipBubble = new ClayTileTipBubble(GetTileRectInUiRoot(tileTipTarget, root), safeTop, safeBottom, title, body);
        root.Add(tileTipBubble);
        PlayFeedbackHaptic(0.15f);
    }

    /// <summary>타일 칸(그리드 한 칸 크기)을 UI 루트 좌표 사각형으로 옮긴다. 카메라와 UI가 같은 화면을 덮으므로 뷰포트 비율로 옮긴다.</summary>
    private Rect GetTileRectInUiRoot(Tile tile, VisualElement root)
    {
        Camera cam = mainCamera != null ? mainCamera : Camera.main;
        if (tile == null || root == null || root.panel == null || cam == null)
            return Rect.zero;
        Vector3 center = tile.transform.position;
        float halfW = Mathf.Max(0.01f, tileWidth) * 0.5f;
        float halfH = Mathf.Max(0.01f, tileHeight) * 0.5f;
        Vector2 topLeft = WorldToUiRoot(root, cam, center + new Vector3(-halfW, halfH, 0f));
        Vector2 bottomRight = WorldToUiRoot(root, cam, center + new Vector3(halfW, -halfH, 0f));
        return Rect.MinMaxRect(
            Mathf.Min(topLeft.x, bottomRight.x),
            Mathf.Min(topLeft.y, bottomRight.y),
            Mathf.Max(topLeft.x, bottomRight.x),
            Mathf.Max(topLeft.y, bottomRight.y));
    }

    private static Vector2 WorldToUiRoot(VisualElement root, Camera cam, Vector3 world)
    {
        Rect panelRect = root.panel.visualTree.layout;
        Vector3 viewport = cam.WorldToViewportPoint(world);
        Vector2 panelPoint = new Vector2(panelRect.x + viewport.x * panelRect.width, panelRect.y + (1f - viewport.y) * panelRect.height);
        return root.WorldToLocal(panelPoint);
    }

    /// <summary>말풍선이 들어갈 세로 범위: 상단 바 아래 ~ 하단 버튼 줄 위. 찾지 못하면 기기 안전 영역을 쓴다.</summary>
    private static void GetTileTipSafeBand(VisualElement root, out float safeTop, out float safeBottom)
    {
        float height = root.layout.height;
        if (float.IsNaN(height) || height <= 1f)
            height = root.panel.visualTree.layout.height;
        safeTop = 0f;
        safeBottom = height;
        if (Screen.height > 0)
        {
            Rect safe = Screen.safeArea;
            safeTop = (Screen.height - safe.yMax) / Screen.height * height;
            safeBottom = (Screen.height - safe.yMin) / Screen.height * height;
        }

        VisualElement topBar = root.Q("TopBar");
        if (topBar != null && topBar.resolvedStyle.display != DisplayStyle.None)
        {
            Rect bar = root.WorldToLocal(topBar.worldBound);
            if (!float.IsNaN(bar.yMax) && bar.height > 1f)
                safeTop = Mathf.Max(safeTop, bar.yMax);
        }
        VisualElement bottomBar = root.Q("BottomBar");
        if (bottomBar != null && bottomBar.resolvedStyle.display != DisplayStyle.None)
        {
            Rect bar = root.WorldToLocal(bottomBar.worldBound);
            if (!float.IsNaN(bar.yMin) && bar.height > 1f && bar.yMin > safeTop)
                safeBottom = Mathf.Min(safeBottom, bar.yMin);
        }
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // ===== 자동 검증 전용: 실제 손가락 대신 테스트가 정한 포인터 상태를 입력 처리(UpdateDragAndPath)에 넣는다. =====
    private bool automationPointerEnabled;
    private bool automationPointerPressed;
    private bool automationPointerPressedLastFrame;
    private Vector2 automationPointerScreen;
    private int automationPointerFrame = -1;
    private bool automationPointerDownNow;
    private bool automationPointerUpNow;

    /// <summary>이후 프레임에서 포인터가 screen 위치에 눌려(pressed) 있는 것으로 본다. 누름이 바뀐 프레임에 눌림/뗌 신호가 한 번 난다.</summary>
    public void AutomationSetPointer(Vector2 screen, bool pressed)
    {
        automationPointerEnabled = true;
        automationPointerScreen = screen;
        automationPointerPressed = pressed;
    }

    /// <summary>실제 마우스·터치 입력으로 되돌린다.</summary>
    public void AutomationClearPointer()
    {
        automationPointerEnabled = false;
        automationPointerPressed = false;
        automationPointerPressedLastFrame = false;
        automationPointerFrame = -1;
    }

    public Vector2 AutomationTileScreenPoint(int x, int y)
    {
        Tile tile = GetTileAtGrid(x, y);
        Camera cam = mainCamera != null ? mainCamera : Camera.main;
        if (tile == null || cam == null)
            return new Vector2(-1f, -1f);
        Vector3 screen = cam.WorldToScreenPoint(tile.transform.position);
        return new Vector2(screen.x, screen.y);
    }

    /// <summary>떠 있는 말풍선 카드의 UI 루트 좌표 사각형과 루트 크기(화면 밖으로 잘리지 않는지 확인용).</summary>
    public bool AutomationTryGetTileTipRect(out Rect card, out Rect root, out bool belowTile)
    {
        card = root = Rect.zero;
        belowTile = false;
        if (tileTipBubble == null || !tileTipBubble.IsPlaced || tileTipBubble.parent == null)
            return false;
        card = tileTipBubble.CardRect;
        root = tileTipBubble.layout;
        belowTile = tileTipBubble.IsBelowTile;
        return true;
    }

    private bool TryGetAutomationPointer(out Vector2 screen, out bool down, out bool held, out bool up)
    {
        screen = automationPointerScreen;
        down = held = up = false;
        if (!automationPointerEnabled)
            return false;
        if (automationPointerFrame != Time.frameCount)
        {
            automationPointerFrame = Time.frameCount;
            automationPointerDownNow = automationPointerPressed && !automationPointerPressedLastFrame;
            automationPointerUpNow = !automationPointerPressed && automationPointerPressedLastFrame;
            automationPointerPressedLastFrame = automationPointerPressed;
        }
        down = automationPointerDownNow;
        held = automationPointerPressed;
        up = automationPointerUpNow;
        return true;
    }
#endif
}
