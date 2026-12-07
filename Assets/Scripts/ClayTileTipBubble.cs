using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 특수 타일을 길게 눌렀을 때 뜨는 설명 말풍선(A2 소프트 클레이). 흰 둥근 카드에 타일 이름(테라코타)과 한두 문장 설명(잉크색),
/// 타일을 가리키는 꼬리가 붙는다. 기본은 타일 위에 뜨고, 위가 좁으면 아래로 내려가며, 좌우는 화면 안으로 당긴다.
/// 터치는 막지 않는다(PickingMode.Ignore). 모든 요소에 .clay-keep을 붙여 ClayUiRemapper가 색을 바꾸지 않게 한다.
/// </summary>
public sealed class ClayTileTipBubble : VisualElement
{
    public const string ElementName = "ClayTileTipBubble";

    private const float InDuration = 0.14f;
    private const float OutDuration = 0.1f;
    private const float ScreenMargin = 24f;
    private const float TileGap = 10f;
    private const float TailHeight = 18f;
    private const float TailHalfWidth = 17f;
    private const float CornerRadius = 30f;
    private const float BorderWidth = 2f;
    private const float MaxCardWidth = 640f;

    private static readonly Color CardColor = Color.white;
    private static readonly Color LineColor = new Color32(0xDC, 0xD3, 0xC6, 0xFF);
    private static readonly Color TitleColor = new Color32(0xC0, 0x60, 0x3E, 0xFF);
    private static readonly Color ShadowColor = new Color(0.17f, 0.15f, 0.12f, 0.14f);

    private readonly VisualElement shadow;
    private readonly VisualElement card;
    private readonly VisualElement tail;
    private readonly IVisualElementScheduledItem ticker;

    private Rect tileRect;
    private readonly float safeTop;
    private readonly float safeBottom;
    private bool placed;
    private bool pointsDown = true;
    private float tailCenterX;
    private float shownAt = -1f;
    private float closingAt = -1f;

    /// <summary>위가 좁아 타일 아래쪽에 놓였는지.</summary>
    public bool IsBelowTile => placed && !pointsDown;
    /// <summary>자리를 잡고 화면에 그려지기 시작했는지.</summary>
    public bool IsPlaced => placed;
    public bool IsClosing => closingAt >= 0f;
    /// <summary>카드(꼬리 제외)가 차지하는 사각형(부모 루트 좌표). 자리를 잡기 전에는 Rect.zero.</summary>
    public Rect CardRect => placed ? card.layout : Rect.zero;

    /// <param name="tileRectInRoot">타일 칸이 차지하는 사각형(부모 루트 좌표).</param>
    /// <param name="safeTopInRoot">이보다 위에는 놓지 않는다(노치·상단 바 아래).</param>
    /// <param name="safeBottomInRoot">이보다 아래에는 놓지 않는다(하단 버튼·홈 바 위).</param>
    public ClayTileTipBubble(Rect tileRectInRoot, float safeTopInRoot, float safeBottomInRoot, string title, string body)
    {
        name = ElementName;
        tileRect = tileRectInRoot;
        safeTop = safeTopInRoot;
        safeBottom = safeBottomInRoot;
        pickingMode = PickingMode.Ignore;
        AddToClassList("clay-keep");
        style.position = Position.Absolute;
        style.left = 0f;
        style.top = 0f;
        style.right = 0f;
        style.bottom = 0f;
        style.overflow = Overflow.Visible;
        style.opacity = 0f;

        shadow = MakeBox(ShadowColor, 0f);
        Add(shadow);

        card = MakeBox(CardColor, BorderWidth);
        card.style.paddingLeft = 30f;
        card.style.paddingRight = 30f;
        card.style.paddingTop = 20f;
        card.style.paddingBottom = 24f;
        card.style.flexDirection = FlexDirection.Column;
        card.style.alignItems = Align.FlexStart;
        card.style.maxWidth = MaxCardWidth;
        Add(card);

        Label titleLabel = MakeLabel(title, 32f, TitleColor, FontStyle.Bold);
        titleLabel.style.marginBottom = 6f;
        titleLabel.style.whiteSpace = WhiteSpace.NoWrap;
        titleLabel.style.display = string.IsNullOrEmpty(title) ? DisplayStyle.None : DisplayStyle.Flex;
        card.Add(titleLabel);

        Label bodyLabel = MakeLabel(body, 30f, VisualTheme.Ink, FontStyle.Normal);
        bodyLabel.style.whiteSpace = WhiteSpace.Normal;
        card.Add(bodyLabel);

        // 꼬리는 카드 위에 그려서 꼬리가 붙는 자리의 카드 테두리를 덮는다.
        tail = new VisualElement { pickingMode = PickingMode.Ignore };
        tail.AddToClassList("clay-keep");
        tail.style.position = Position.Absolute;
        tail.style.width = TailHalfWidth * 2f;
        tail.style.height = TailHeight + BorderWidth;
        tail.generateVisualContent += DrawTail;
        Add(tail);

        // 루트 크기가 정해질 때와 카드 크기(줄바꿈)가 정해질 때 모두 다시 놓는다. 같은 값이면 레이아웃이 바뀌지 않아 이벤트가 멈춘다.
        RegisterCallback<GeometryChangedEvent>(_ => Place());
        card.RegisterCallback<GeometryChangedEvent>(_ => Place());
        ticker = schedule.Execute(Animate).Every(16);
    }

    /// <summary>타일 위치가 바뀌었을 때(카메라 이동 등) 다시 놓는다.</summary>
    public void UpdateTileRect(Rect tileRectInRoot)
    {
        if (tileRectInRoot == tileRect)
            return;
        tileRect = tileRectInRoot;
        Place();
    }

    /// <summary>짧게 사라진 뒤 스스로 빠진다.</summary>
    public void Close()
    {
        if (closingAt >= 0f)
            return;
        closingAt = Time.unscaledTime;
        if (!placed)
        {
            ticker?.Pause();
            RemoveFromHierarchy();
        }
    }

    private void Place()
    {
        if (closingAt >= 0f)
            return;
        Rect root = layout;
        if (float.IsNaN(root.width) || root.width <= 1f || root.height <= 1f)
            return;

        float maxWidth = Mathf.Min(MaxCardWidth, root.width - ScreenMargin * 2f);
        if (Mathf.Abs(card.resolvedStyle.maxWidth.value - maxWidth) > 0.5f)
            card.style.maxWidth = maxWidth;
        Rect cardLayout = card.layout;
        float width = cardLayout.width;
        float height = cardLayout.height;
        if (float.IsNaN(width) || float.IsNaN(height) || width <= 1f || height <= 1f)
            return;
        // 최대 폭을 바꾼 프레임에는 줄바꿈이 다시 계산되므로 다음 GeometryChanged에서 맞춘다.
        if (width > maxWidth + 0.5f)
            return;

        float top = Mathf.Max(ScreenMargin, safeTop);
        float bottom = Mathf.Min(root.height - ScreenMargin, safeBottom);
        if (bottom - top < height + TailHeight)
        {
            top = ScreenMargin;
            bottom = root.height - ScreenMargin;
        }

        float spaceAbove = tileRect.yMin - TileGap - TailHeight - top;
        float spaceBelow = bottom - (tileRect.yMax + TileGap + TailHeight);
        pointsDown = spaceAbove >= height || spaceAbove >= spaceBelow;
        float cardTop = pointsDown
            ? tileRect.yMin - TileGap - TailHeight - height
            : tileRect.yMax + TileGap + TailHeight;
        cardTop = Mathf.Clamp(cardTop, top, Mathf.Max(top, bottom - height));

        float centerX = tileRect.center.x;
        float cardLeft = Mathf.Clamp(centerX - width * 0.5f, ScreenMargin, Mathf.Max(ScreenMargin, root.width - ScreenMargin - width));
        card.style.left = cardLeft;
        card.style.top = cardTop;

        shadow.style.left = cardLeft;
        shadow.style.top = cardTop + 6f;
        shadow.style.width = width;
        shadow.style.height = height;

        float tailMin = CornerRadius + TailHalfWidth;
        float tailMax = width - CornerRadius - TailHalfWidth;
        tailCenterX = tailMax > tailMin ? Mathf.Clamp(centerX - cardLeft, tailMin, tailMax) : width * 0.5f;
        tail.style.left = cardLeft + tailCenterX - TailHalfWidth;
        tail.style.top = pointsDown ? cardTop + height - BorderWidth : cardTop - TailHeight;
        tail.MarkDirtyRepaint();

        if (!placed)
        {
            placed = true;
            shownAt = Time.unscaledTime;
            Animate();
        }
    }

    private void Animate()
    {
        if (!placed)
            return;
        float now = Time.unscaledTime;
        if (closingAt >= 0f)
        {
            float exit = Mathf.Clamp01((now - closingAt) / OutDuration);
            style.opacity = 1f - exit;
            if (exit >= 1f)
            {
                ticker?.Pause();
                RemoveFromHierarchy();
            }
            return;
        }

        float enter = Mathf.Clamp01((now - shownAt) / InDuration);
        float eased = 1f - (1f - enter) * (1f - enter);
        style.opacity = eased;
        // 꼬리 끝(타일 쪽)에서 살짝 자라나듯 나타난다.
        float scale = Mathf.Lerp(0.92f, 1f, eased);
        Rect c = card.layout;
        float pivotX = c.x + tailCenterX;
        float pivotY = pointsDown ? c.yMax + TailHeight : c.y - TailHeight;
        style.transformOrigin = new TransformOrigin(pivotX, pivotY);
        style.scale = new Scale(new Vector3(scale, scale, 1f));
    }

    private static VisualElement MakeBox(Color color, float border)
    {
        var box = new VisualElement { pickingMode = PickingMode.Ignore };
        box.AddToClassList("clay-keep");
        box.style.position = Position.Absolute;
        box.style.backgroundColor = color;
        box.style.borderTopLeftRadius = CornerRadius;
        box.style.borderTopRightRadius = CornerRadius;
        box.style.borderBottomLeftRadius = CornerRadius;
        box.style.borderBottomRightRadius = CornerRadius;
        if (border > 0f)
        {
            box.style.borderLeftColor = LineColor;
            box.style.borderRightColor = LineColor;
            box.style.borderTopColor = LineColor;
            box.style.borderBottomColor = LineColor;
            box.style.borderLeftWidth = border;
            box.style.borderRightWidth = border;
            box.style.borderTopWidth = border;
            box.style.borderBottomWidth = border;
        }
        return box;
    }

    private static Label MakeLabel(string text, float size, Color color, FontStyle fontStyle)
    {
        var label = new Label(text ?? string.Empty) { pickingMode = PickingMode.Ignore };
        label.AddToClassList("clay-intro-text");
        label.AddToClassList("clay-keep");
        label.style.fontSize = size;
        label.style.color = color;
        label.style.unityFontStyleAndWeight = fontStyle;
        label.style.unityTextAlign = TextAnchor.UpperLeft;
        label.style.marginLeft = 0f;
        label.style.marginRight = 0f;
        label.style.marginTop = 0f;
        label.style.marginBottom = 0f;
        label.style.paddingLeft = 0f;
        label.style.paddingRight = 0f;
        label.style.paddingTop = 0f;
        label.style.paddingBottom = 0f;
        return label;
    }

    private void DrawTail(MeshGenerationContext context)
    {
        Rect r = context.visualElement.contentRect;
        if (r.width <= 1f)
            return;
        Painter2D painter = context.painter2D;
        float baseY = pointsDown ? 0f : r.height;
        float tipY = pointsDown ? r.height : 0f;
        Vector2 left = new Vector2(0f, baseY);
        Vector2 right = new Vector2(r.width, baseY);
        Vector2 tip = new Vector2(r.width * 0.5f, tipY);

        // 채우기: 카드 테두리 두께만큼 카드 안쪽으로 겹쳐 그려 이음매를 덮는다.
        painter.fillColor = CardColor;
        painter.BeginPath();
        painter.MoveTo(left);
        painter.LineTo(tip);
        painter.LineTo(right);
        painter.ClosePath();
        painter.Fill();

        // 바깥 두 변만 카드 테두리 색으로 긋는다.
        float edgeY = pointsDown ? BorderWidth : r.height - BorderWidth;
        painter.strokeColor = LineColor;
        painter.lineWidth = BorderWidth;
        painter.lineJoin = LineJoin.Round;
        painter.lineCap = LineCap.Round;
        painter.BeginPath();
        painter.MoveTo(new Vector2(0f, edgeY));
        painter.LineTo(tip);
        painter.LineTo(new Vector2(r.width, edgeY));
        painter.Stroke();
    }
}
