using System;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// A2 소프트 클레이 테마의 챕터 지도(전체 화면). 상단 STAGE 글자를 누르면 열린다.
/// 20판 = 1챕터. 4×5 칸이 그대로 모자이크라서, 깬 판이 채워질수록 그 챕터의 숫자 그림(0~9 픽셀 글자)이 드러난다.
/// 깬 판은 다시 할 수 있고, 아직 안 깬 판은 맨 앞(frontier)부터 세 판까지 골라 할 수 있다.
/// </summary>
public sealed class ClayStageMap : VisualElement
{
    public const string ElementName = "ClayStageMap";
    public const int StagesPerChapter = 20;
    private const int Columns = 4;
    private const int Rows = 5;
    private const float Gap = 20f;

    // 3×5 픽셀 숫자(왼쪽 세 칸에 그리고 오른쪽 한 칸은 비운다). 챕터 번호의 끝자리 숫자가 그 챕터의 그림이다.
    private static readonly string[] DigitRows =
    {
        "111101101101111", "010110010010111", "111001111100111", "111001111001111", "101101111001001",
        "111100111001111", "111100111101111", "111001001001001", "111101111101111", "111101111001111"
    };

    public struct Texts
    {
        public string chapter;      // "챕터 {n}"
        public string complete;     // "완성!"
        public string continuePlay; // "이어하기"
        public string latest;       // "최신 판으로"
        public string lab;          // "연구소"
        public string labLocked;    // "연구소 · 41판"
        public string backToStage;  // "{n}판으로 돌아가기" (연구소·데일리에 있을 때)
        public string lockedHint;   // 잠긴 칸을 눌렀을 때 토스트: "앞 판을 먼저 깨야 열려요"
    }

    private readonly Texts texts;
    private readonly int finalStage;
    private readonly int currentStage;
    private readonly int frontier;
    private readonly Func<int, bool> isUnlocked;
    private readonly Action<int> onSelectStage;
    private readonly Action onClose;
    private readonly float cellSize;
    /// <summary>연구소에서 연 지도: 판을 고르면(지금 판 포함) 연구소를 나와 그 판으로 간다.</summary>
    private readonly bool inLab;

    private readonly Label chapterLabel;
    private readonly Label rangeLabel;
    private readonly Label progressLabel;
    private readonly Label totalStarsLabel;
    private readonly VisualElement grid;
    private readonly VisualElement previousButton;
    private readonly VisualElement nextButton;
    private int chapter;
    private ClayToastChip lockedToast;

    public ClayStageMap(
        Texts texts, Rect panel, float topInset, float bottomInset,
        int currentStage, int frontier, int finalStage,
        Func<int, bool> isUnlocked, Action<int> onSelectStage, Action onClose, Action onLab, Action onDebug, bool inLab = false,
        Action onDaily = null, Action onCollection = null)
    {
        this.inLab = inLab;
        this.texts = texts;
        this.finalStage = Mathf.Max(1, finalStage);
        this.currentStage = currentStage;
        this.frontier = frontier;
        this.isUnlocked = isUnlocked;
        this.onSelectStage = onSelectStage;
        this.onClose = onClose;

        name = ElementName;
        pickingMode = PickingMode.Position;
        style.position = Position.Absolute;
        style.left = 0f;
        style.right = 0f;
        style.top = 0f;
        style.bottom = 0f;
        style.backgroundColor = VisualTheme.Paper;
        style.alignItems = Align.Center;
        style.justifyContent = Justify.Center;
        style.paddingTop = Mathf.Max(40f, topInset + 24f);
        style.paddingBottom = Mathf.Max(40f, bottomInset + 24f);
        // 지도 아래의 게임 화면으로 터치가 새지 않게 한다.
        RegisterCallback<PointerDownEvent>(evt => evt.StopPropagation());
        RegisterCallback<ClickEvent>(evt => evt.StopPropagation());

        const float headerHeight = 110f + 150f + 56f;
        const float footerHeight = 150f;
        float availableHeight = panel.height - Mathf.Max(40f, topInset + 24f) - Mathf.Max(40f, bottomInset + 24f) - headerHeight - footerHeight - 40f;
        float byWidth = (panel.width - 140f - Gap * (Columns - 1)) / Columns;
        float byHeight = (availableHeight - Gap * (Rows - 1)) / Rows;
        // 칸 크기는 정수로 내리고 칸은 좌표로 직접 놓는다. 줄바꿈(flex-wrap)에 맡기면 화면 배율에 따라
        // 소수점 반올림으로 네 번째 칸이 다음 줄로 밀려 3칸씩 어긋나게 보인다.
        cellSize = Mathf.Floor(Mathf.Clamp(Mathf.Min(byWidth, byHeight), 90f, 230f));
        float gridWidth = cellSize * Columns + Gap * (Columns - 1);

        // 윗줄: 모은 별 합계 · 닫기
        var topRow = Row(110f);
        topRow.style.width = gridWidth;
        topRow.style.justifyContent = Justify.SpaceBetween;
        var starTotal = Row(72f);
        var starIcon = new VisualElement { pickingMode = PickingMode.Ignore };
        starIcon.style.width = 52f;
        starIcon.style.height = 52f;
        starIcon.style.marginRight = 12f;
        starIcon.generateVisualContent += ctx => DrawStar(ctx.painter2D, ctx.visualElement.contentRect.center, 26f, VisualTheme.Accent);
        starTotal.Add(starIcon);
        totalStarsLabel = MakeLabel(string.Empty, 44f, VisualTheme.Ink);
        starTotal.Add(totalStarsLabel);
        topRow.Add(starTotal);
        var rightButtons = Row(96f);
        if (onDaily != null)
        {
            var dailyButton = RoundButton(96f, () => onDaily(), 7f);
            dailyButton.style.marginRight = 14f;
            dailyButton.generateVisualContent += ctx => DrawCalendarIcon(ctx.painter2D, ctx.visualElement.contentRect);
            if (!DailyChallengeStore.IsDayStamped(DailyChallengeStore.Today))
            {
                var dot = new VisualElement { pickingMode = PickingMode.Ignore };
                dot.style.position = Position.Absolute;
                dot.style.right = 12f;
                dot.style.top = 12f;
                dot.style.width = 18f;
                dot.style.height = 18f;
                dot.style.borderTopLeftRadius = dot.style.borderTopRightRadius = dot.style.borderBottomLeftRadius = dot.style.borderBottomRightRadius = 9f;
                dot.style.backgroundColor = VisualTheme.Accent;
                dailyButton.Add(dot);
            }
            rightButtons.Add(dailyButton);
        }
        if (onCollection != null)
        {
            var colButton = RoundButton(96f, () => onCollection(), 7f);
            colButton.style.marginRight = 14f;
            colButton.generateVisualContent += ctx => DrawTrophyIcon(ctx.painter2D, ctx.visualElement.contentRect);
            rightButtons.Add(colButton);
        }
        if (onDebug != null)
        {
            var debugButton = RoundButton(96f, () => onDebug(), 7f);
            debugButton.Add(MakeLabel("DBG", 26f, VisualTheme.InkSoft));
            debugButton.style.marginRight = 14f;
            rightButtons.Add(debugButton);
        }
        var closeButton = RoundButton(96f, Close, 7f);
        closeButton.generateVisualContent += ctx => DrawCross(ctx.painter2D, ctx.visualElement.contentRect);
        rightButtons.Add(closeButton);
        topRow.Add(rightButtons);
        Add(topRow);

        // 챕터 줄: ‹ 챕터 3 (41–60) ›
        var chapterRow = Row(150f);
        chapterRow.style.width = gridWidth;
        chapterRow.style.justifyContent = Justify.SpaceBetween;
        previousButton = RoundButton(104f, () => ShowChapter(chapter - 1), 20f);
        previousButton.generateVisualContent += ctx => DrawChevron(ctx.painter2D, ctx.visualElement.contentRect, -1f);
        chapterRow.Add(previousButton);
        var titleBlock = new VisualElement { pickingMode = PickingMode.Ignore };
        titleBlock.style.alignItems = Align.Center;
        chapterLabel = MakeLabel(string.Empty, 64f, VisualTheme.Ink);
        rangeLabel = MakeLabel(string.Empty, 30f, VisualTheme.InkSoft);
        rangeLabel.style.unityFontStyleAndWeight = FontStyle.Normal;
        titleBlock.Add(chapterLabel);
        titleBlock.Add(rangeLabel);
        chapterRow.Add(titleBlock);
        nextButton = RoundButton(104f, () => ShowChapter(chapter + 1), 20f);
        nextButton.generateVisualContent += ctx => DrawChevron(ctx.painter2D, ctx.visualElement.contentRect, 1f);
        chapterRow.Add(nextButton);
        Add(chapterRow);

        progressLabel = MakeLabel(string.Empty, 30f, VisualTheme.InkSoft);
        progressLabel.style.height = 56f;
        Add(progressLabel);

        grid = new VisualElement { pickingMode = PickingMode.Ignore };
        grid.style.width = gridWidth;
        grid.style.height = cellSize * Rows + Gap * (Rows - 1);
        grid.style.flexShrink = 0f;
        grid.style.marginTop = 12f;
        Add(grid);

        // 아랫줄: 연구소(열림/잠금 예고) · 이어하기(또는 최신 판으로)
        var footer = Row(footerHeight);
        footer.style.width = gridWidth;
        footer.style.justifyContent = Justify.SpaceBetween;
        footer.style.marginTop = 28f;
        bool hasLeftButton = onLab != null || (!inLab && !string.IsNullOrEmpty(texts.labLocked));
        if (onLab != null)
        {
            footer.Add(PillButton(texts.lab, false, gridWidth * 0.36f, () => onLab()));
        }
        else if (!inLab && !string.IsNullOrEmpty(texts.labLocked))
        {
            var lockedBtn = PillButton(texts.labLocked, false, gridWidth * 0.38f, null);
            lockedBtn.style.backgroundColor = VisualTheme.PaperShade;
            lockedBtn.style.opacity = 0.72f;
            lockedBtn.pickingMode = PickingMode.Ignore;
            footer.Add(lockedBtn);
        }
        bool atFrontier = currentStage == frontier && !inLab;
        string primaryText = inLab
            ? (texts.backToStage ?? "{n}").Replace("{n}", currentStage.ToString())
            : atFrontier ? texts.continuePlay : texts.latest + " · " + frontier.ToString("D2");
        footer.Add(PillButton(primaryText, true, hasLeftButton ? gridWidth * 0.58f : gridWidth, () =>
        {
            if (atFrontier)
                Close();
            else
                this.onSelectStage?.Invoke(inLab ? currentStage : frontier);
        }));
        Add(footer);

        ShowChapter(ChapterOf(currentStage));
    }

    public static int ChapterOf(int stage) => (Mathf.Max(1, stage) - 1) / StagesPerChapter;

    private int ChapterCount => (finalStage - 1) / StagesPerChapter + 1;

    private void Close() => onClose?.Invoke();

    private void ShowChapter(int index)
    {
        chapter = Mathf.Clamp(index, 0, ChapterCount - 1);
        int first = chapter * StagesPerChapter + 1;
        int last = Mathf.Min(finalStage, first + StagesPerChapter - 1);
        VisualTheme.ChapterPalette chapterTheme = VisualTheme.PaletteForChapter(chapter);
        style.backgroundColor = chapterTheme.Paper;
        Color chapterColor = VisualTheme.LinkGroupColor(chapter);
        string digit = DigitRows[(chapter + 1) % 10];

        grid.Clear();
        int cleared = 0;
        int stars = 0;
        for (int i = 0; i < StagesPerChapter; i++)
        {
            int stage = first + i;
            int row = i / Columns;
            int column = i % Columns;
            var cell = new VisualElement();
            cell.style.position = Position.Absolute;
            cell.style.left = column * (cellSize + Gap);
            cell.style.top = row * (cellSize + Gap);
            cell.style.width = cellSize;
            cell.style.height = cellSize;
            float radius = cellSize * 0.2f;
            cell.style.borderTopLeftRadius = radius;
            cell.style.borderTopRightRadius = radius;
            cell.style.borderBottomLeftRadius = radius;
            cell.style.borderBottomRightRadius = radius;
            cell.style.alignItems = Align.Center;
            cell.style.justifyContent = Justify.Center;
            if (stage > last)
                continue;

            int stageStars = StageStarsStore.GetStars(stage);
            bool isCleared = stageStars > 0;
            bool unlocked = isUnlocked != null && isUnlocked(stage);
            bool motifOn = column < 3 && digit[row * 3 + column] == '1';
            if (isCleared)
            {
                cleared++;
                stars += stageStars;
            }

            Color background;
            Color textColor;
            if (isCleared)
            {
                background = motifOn ? chapterColor : Color.Lerp(chapterColor, Color.white, 0.74f);
                textColor = motifOn ? Color.white : VisualTheme.Ink;
            }
            else if (unlocked)
            {
                background = Color.white;
                textColor = VisualTheme.Ink;
            }
            else
            {
                background = VisualTheme.PaperShade;
                textColor = new Color(VisualTheme.InkSoft.r, VisualTheme.InkSoft.g, VisualTheme.InkSoft.b, 0.45f);
            }
            cell.style.backgroundColor = background;

            bool isCurrent = stage == currentStage;
            bool isBoss = ChapterBossStore.IsBossStage(stage);
            float border = isCurrent ? Mathf.Max(5f, cellSize * 0.035f) : (isBoss ? 4f : (unlocked && !isCleared ? 2f : 0f));
            Color bossGold = new Color32(0xD4, 0x8C, 0x24, 0xFF);
            Color borderColor = isCurrent ? VisualTheme.Accent : (isBoss ? bossGold : new Color32(0xDC, 0xD3, 0xC6, 0xFF));
            cell.style.borderLeftWidth = border;
            cell.style.borderRightWidth = border;
            cell.style.borderTopWidth = border;
            cell.style.borderBottomWidth = border;
            cell.style.borderLeftColor = borderColor;
            cell.style.borderRightColor = borderColor;
            cell.style.borderTopColor = borderColor;
            cell.style.borderBottomColor = borderColor;

            if (isBoss)
            {
                var crown = new VisualElement { pickingMode = PickingMode.Ignore };
                crown.style.position = Position.Absolute;
                crown.style.top = 6f;
                crown.style.right = 8f;
                crown.style.width = cellSize * 0.22f;
                crown.style.height = cellSize * 0.16f;
                Color crownCol = isCleared && motifOn ? new Color32(0xFF, 0xEA, 0xA8, 0xFF) : bossGold;
                crown.generateVisualContent += ctx => DrawCrown(ctx.painter2D, ctx.visualElement.contentRect, crownCol);
                cell.Add(crown);
            }

            var number = MakeLabel(stage.ToString(), cellSize * 0.3f, textColor);
            cell.Add(number);
            if (isCleared)
            {
                var starRow = new VisualElement { pickingMode = PickingMode.Ignore };
                starRow.style.width = cellSize * 0.62f;
                starRow.style.height = cellSize * 0.2f;
                int earned = stageStars;
                Color on = motifOn ? Color.white : VisualTheme.Accent;
                Color off = motifOn ? new Color(1f, 1f, 1f, 0.3f) : new Color(0f, 0f, 0f, 0.1f);
                starRow.generateVisualContent += ctx =>
                {
                    Rect r = ctx.visualElement.contentRect;
                    for (int k = 0; k < 3; k++)
                        DrawStar(ctx.painter2D, new Vector2(r.width * (0.18f + k * 0.32f), r.height * 0.5f), r.height * 0.48f, k < earned ? on : off);
                };
                cell.Add(starRow);
            }

            if (!isCleared && !unlocked)
            {
                var lockMark = new VisualElement { pickingMode = PickingMode.Ignore };
                lockMark.style.width = cellSize * 0.2f;
                lockMark.style.height = cellSize * 0.24f;
                lockMark.style.marginTop = cellSize * 0.03f;
                lockMark.generateVisualContent += ctx => DrawLock(ctx.painter2D, ctx.visualElement.contentRect);
                cell.Add(lockMark);
            }

            if (unlocked)
            {
                int target = stage;
                cell.pickingMode = PickingMode.Position;
                cell.RegisterCallback<ClickEvent>(evt =>
                {
                    evt.StopPropagation();
                    if (target == currentStage && !this.inLab)
                        Close();
                    else
                        onSelectStage?.Invoke(target);
                });
            }
            else
            {
                // 잠긴 칸: 눌러도 열리진 않지만 살짝 흔들리고 이유를 알려 준다.
                cell.pickingMode = PickingMode.Position;
                VisualElement lockedCell = cell;
                cell.RegisterCallback<ClickEvent>(evt =>
                {
                    evt.StopPropagation();
                    ShakeCell(lockedCell);
                    ShowLockedToast();
                });
            }
            grid.Add(cell);
        }

        int count = last - first + 1;
        chapterLabel.text = (texts.chapter ?? "{n}").Replace("{n}", (chapter + 1).ToString());
        rangeLabel.text = first + " – " + last;
        bool complete = cleared >= count;
        progressLabel.text = complete ? texts.complete + "  ·  " + stars + " / " + count * 3 : cleared + " / " + count + "  ·  " + stars + " / " + count * 3;
        progressLabel.style.color = complete ? VisualTheme.Accent : VisualTheme.InkSoft;
        totalStarsLabel.text = StageStarsStore.TotalStars().ToString();
        previousButton.style.visibility = chapter > 0 ? Visibility.Visible : Visibility.Hidden;
        nextButton.style.visibility = chapter < ChapterCount - 1 ? Visibility.Visible : Visibility.Hidden;
    }

    /// <summary>잠긴 칸이 좌우로 작게 떨린다(효과 줄임/최소 단계에서는 폭을 줄이거나 멈춘다).</summary>
    private static void ShakeCell(VisualElement cell)
    {
        float amplitude = cell.resolvedStyle.width * 0.06f * GameplayFeedback.Intensity;
        if (amplitude < 0.5f)
            return;
        const float duration = 0.34f;
        float start = Time.unscaledTime;
        IVisualElementScheduledItem item = null;
        item = cell.schedule.Execute(() =>
        {
            float t = (Time.unscaledTime - start) / duration;
            if (t >= 1f)
            {
                cell.style.translate = new Translate(0f, 0f);
                item?.Pause();
                return;
            }
            float x = Mathf.Sin(t * Mathf.PI * 6f) * (1f - t) * amplitude;
            cell.style.translate = new Translate(x, 0f);
        }).Every(16);
    }

    private void ShowLockedToast()
    {
        if (string.IsNullOrEmpty(texts.lockedHint))
            return;
        lockedToast?.RemoveFromHierarchy();
        float top = layout.height * 0.2f;
        Rect g = this.WorldToLocal(grid.worldBound);
        if (!float.IsNaN(g.yMin) && g.height > 1f)
            top = Mathf.Max(20f, g.yMin - 76f);
        lockedToast = new ClayToastChip(new Vector2(layout.width * 0.5f, top), texts.lockedHint, false, 1.4f);
        Add(lockedToast);
    }

    private static VisualElement Row(float height)
    {
        var row = new VisualElement { pickingMode = PickingMode.Ignore };
        row.style.flexDirection = FlexDirection.Row;
        row.style.alignItems = Align.Center;
        row.style.height = height;
        row.style.flexShrink = 0f;
        return row;
    }

    private static Label MakeLabel(string text, float size, Color color)
    {
        var label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.AddToClassList("clay-intro-text");
        VisualTheme.ApplyClayFont(label, bold: true);
        label.style.fontSize = size;
        label.style.color = color;
        label.style.unityFontStyleAndWeight = FontStyle.Bold;
        label.style.unityTextAlign = TextAnchor.MiddleCenter;
        label.style.whiteSpace = WhiteSpace.NoWrap;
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

    /// <param name="hitExtendX">보이는 크기는 두고 좌우 터치 영역만 넓히는 최대치(이웃 버튼과 겹치지 않게 호출자가 정한다). 위아래는 48dp까지 넓힌다.</param>
    private static VisualElement RoundButton(float size, Action onClick, float hitExtendX)
    {
        var button = new VisualElement { pickingMode = PickingMode.Position };
        button.style.width = size;
        button.style.height = size;
        button.style.flexShrink = 0f;
        float radius = size * 0.5f;
        button.style.borderTopLeftRadius = radius;
        button.style.borderTopRightRadius = radius;
        button.style.borderBottomLeftRadius = radius;
        button.style.borderBottomRightRadius = radius;
        button.style.backgroundColor = Color.white;
        button.style.alignItems = Align.Center;
        button.style.justifyContent = Justify.Center;
        button.RegisterCallback<ClickEvent>(evt =>
        {
            evt.StopPropagation();
            onClick?.Invoke();
        });
        ClayTouch.Extend(button, maxExtendX: hitExtendX, maxExtendY: 40f);
        return button;
    }

    private static VisualElement PillButton(string text, bool primary, float width, Action onClick)
    {
        var button = new VisualElement { pickingMode = PickingMode.Position };
        button.style.width = width;
        button.style.height = 116f;
        const float radius = 58f;
        button.style.borderTopLeftRadius = radius;
        button.style.borderTopRightRadius = radius;
        button.style.borderBottomLeftRadius = radius;
        button.style.borderBottomRightRadius = radius;
        button.style.backgroundColor = primary ? VisualTheme.Accent : Color.white;
        button.style.alignItems = Align.Center;
        button.style.justifyContent = Justify.Center;
        // 좁은 화면(4:3 태블릿 등)에서 글자가 알약 밖으로 넘치지 않게 폭에 맞춰 줄인다.
        float fontSize = Mathf.Clamp((width - 56f) / Mathf.Max(1f, EstimateTextEm(text)), 24f, 40f);
        button.Add(MakeLabel(text, fontSize, primary ? Color.white : VisualTheme.Ink));
        button.RegisterCallback<ClickEvent>(evt =>
        {
            evt.StopPropagation();
            onClick?.Invoke();
        });
        return button;
    }

    /// <summary>글자 폭을 em 단위로 어림한다(한글·한자 1.0, 영문 대문자·숫자는 좁게).</summary>
    public static float EstimateTextEm(string text)
    {
        if (string.IsNullOrEmpty(text))
            return 0f;
        float em = 0f;
        foreach (char c in text)
        {
            if (c >= 0x1100) em += 1f;
            else if (c == ' ') em += 0.3f;
            else if (c == '·' || c == '.' || c == ':') em += 0.4f;
            else if (char.IsUpper(c) || char.IsDigit(c)) em += 0.72f;
            else em += 0.6f;
        }
        return em;
    }

    private static void DrawLock(Painter2D p, Rect r)
    {
        // 점토 자물쇠: 둥근 몸통 + 위의 고리 + 열쇠 구멍. 잠금 칸의 옅은 잉크색에 맞춘다.
        Color body = new Color(VisualTheme.InkSoft.r, VisualTheme.InkSoft.g, VisualTheme.InkSoft.b, 0.5f);
        float w = r.width;
        float h = r.height;
        float bodyTop = h * 0.42f;
        float radius = w * 0.2f;
        p.strokeColor = body;
        p.lineWidth = w * 0.15f;
        p.lineCap = LineCap.Round;
        p.BeginPath();
        p.MoveTo(new Vector2(w * 0.28f, bodyTop));
        p.LineTo(new Vector2(w * 0.28f, h * 0.3f));
        p.Arc(new Vector2(w * 0.5f, h * 0.3f), w * 0.22f, 180f, 360f);
        p.LineTo(new Vector2(w * 0.72f, bodyTop));
        p.Stroke();
        p.fillColor = body;
        p.BeginPath();
        p.MoveTo(new Vector2(radius, bodyTop));
        p.LineTo(new Vector2(w - radius, bodyTop));
        p.ArcTo(new Vector2(w, bodyTop), new Vector2(w, bodyTop + radius), radius);
        p.LineTo(new Vector2(w, h - radius));
        p.ArcTo(new Vector2(w, h), new Vector2(w - radius, h), radius);
        p.LineTo(new Vector2(radius, h));
        p.ArcTo(new Vector2(0f, h), new Vector2(0f, h - radius), radius);
        p.LineTo(new Vector2(0f, bodyTop + radius));
        p.ArcTo(new Vector2(0f, bodyTop), new Vector2(radius, bodyTop), radius);
        p.ClosePath();
        p.Fill();
        p.fillColor = VisualTheme.PaperShade;
        float cy = bodyTop + (h - bodyTop) * 0.45f;
        p.BeginPath();
        p.Arc(new Vector2(w * 0.5f, cy), w * 0.09f, 0f, 360f);
        p.Fill();
        p.BeginPath();
        p.MoveTo(new Vector2(w * 0.5f - w * 0.04f, cy));
        p.LineTo(new Vector2(w * 0.5f + w * 0.04f, cy));
        p.LineTo(new Vector2(w * 0.5f + w * 0.06f, cy + (h - bodyTop) * 0.3f));
        p.LineTo(new Vector2(w * 0.5f - w * 0.06f, cy + (h - bodyTop) * 0.3f));
        p.ClosePath();
        p.Fill();
    }

    private static void DrawStar(Painter2D painter, Vector2 center, float radius, Color color)
    {
        painter.fillColor = color;
        painter.BeginPath();
        for (int k = 0; k < 10; k++)
        {
            float angle = -Mathf.PI * 0.5f + k * Mathf.PI / 5f;
            float rr = k % 2 == 0 ? radius : radius * 0.48f;
            Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * rr;
            if (k == 0)
                painter.MoveTo(point);
            else
                painter.LineTo(point);
        }
        painter.ClosePath();
        painter.Fill();
    }

    private static void DrawCross(Painter2D painter, Rect rect)
    {
        float half = rect.width * 0.17f;
        Vector2 c = rect.center;
        painter.strokeColor = VisualTheme.Ink;
        painter.lineWidth = rect.width * 0.075f;
        painter.lineCap = LineCap.Round;
        painter.BeginPath();
        painter.MoveTo(c + new Vector2(-half, -half));
        painter.LineTo(c + new Vector2(half, half));
        painter.MoveTo(c + new Vector2(half, -half));
        painter.LineTo(c + new Vector2(-half, half));
        painter.Stroke();
    }

    private static void DrawChevron(Painter2D painter, Rect rect, float direction)
    {
        float size = rect.width * 0.16f;
        Vector2 c = rect.center + new Vector2(direction * size * 0.25f, 0f);
        painter.strokeColor = VisualTheme.Ink;
        painter.lineWidth = rect.width * 0.075f;
        painter.lineCap = LineCap.Round;
        painter.lineJoin = LineJoin.Round;
        painter.BeginPath();
        painter.MoveTo(c + new Vector2(-direction * size, -size * 1.3f));
        painter.LineTo(c + new Vector2(direction * size * 0.4f, 0f));
        painter.LineTo(c + new Vector2(-direction * size, size * 1.3f));
        painter.Stroke();
    }

    private static void DrawCrown(Painter2D p, Rect r, Color color)
    {
        float w = r.width;
        float h = r.height;
        p.fillColor = color;
        p.BeginPath();
        p.MoveTo(new Vector2(0f, h));
        p.LineTo(new Vector2(w * 0.1f, h * 0.25f));
        p.LineTo(new Vector2(w * 0.35f, h * 0.62f));
        p.LineTo(new Vector2(w * 0.5f, 0f));
        p.LineTo(new Vector2(w * 0.65f, h * 0.62f));
        p.LineTo(new Vector2(w * 0.9f, h * 0.25f));
        p.LineTo(new Vector2(w, h));
        p.ClosePath();
        p.Fill();
    }

    private static void DrawCalendarIcon(Painter2D p, Rect r)
    {
        Vector2 c = r.center;
        float s = Mathf.Min(r.width, r.height) * 0.23f;
        p.strokeColor = VisualTheme.Ink;
        p.fillColor = VisualTheme.Accent;
        p.lineWidth = 4.5f;
        p.lineCap = LineCap.Round;
        p.lineJoin = LineJoin.Round;
        p.BeginPath();
        p.MoveTo(c + new Vector2(-s, -s * 0.72f));
        p.LineTo(c + new Vector2(s, -s * 0.72f));
        p.LineTo(c + new Vector2(s, s));
        p.LineTo(c + new Vector2(-s, s));
        p.ClosePath();
        p.Stroke();
        p.BeginPath();
        p.MoveTo(c + new Vector2(-s * 0.48f, -s * 1.05f));
        p.LineTo(c + new Vector2(-s * 0.48f, -s * 0.45f));
        p.MoveTo(c + new Vector2(s * 0.48f, -s * 1.05f));
        p.LineTo(c + new Vector2(s * 0.48f, -s * 0.45f));
        p.MoveTo(c + new Vector2(-s, -s * 0.18f));
        p.LineTo(c + new Vector2(s, -s * 0.18f));
        p.Stroke();
        p.BeginPath();
        p.Arc(c + new Vector2(0f, s * 0.42f), s * 0.24f, 0f, 360f);
        p.Fill();
    }

    private static void DrawTrophyIcon(Painter2D p, Rect r)
    {
        Vector2 c = r.center;
        float s = Mathf.Min(r.width, r.height) * 0.22f;
        p.strokeColor = VisualTheme.Ink;
        p.fillColor = VisualTheme.Ink;
        p.lineWidth = 4.2f;
        p.lineCap = LineCap.Round;
        p.lineJoin = LineJoin.Round;
        p.BeginPath();
        p.MoveTo(c + new Vector2(-s, -s * 0.85f));
        p.LineTo(c + new Vector2(s, -s * 0.85f));
        p.LineTo(c + new Vector2(s * 0.62f, s * 0.24f));
        p.LineTo(c + new Vector2(-s * 0.62f, s * 0.24f));
        p.ClosePath();
        p.Fill();
        p.BeginPath();
        p.MoveTo(c + new Vector2(-s, -s * 0.55f));
        p.LineTo(c + new Vector2(-s * 1.38f, -s * 0.35f));
        p.LineTo(c + new Vector2(-s * 0.82f, s * 0.05f));
        p.MoveTo(c + new Vector2(s, -s * 0.55f));
        p.LineTo(c + new Vector2(s * 1.38f, -s * 0.35f));
        p.LineTo(c + new Vector2(s * 0.82f, s * 0.05f));
        p.MoveTo(c + new Vector2(0f, s * 0.24f));
        p.LineTo(c + new Vector2(0f, s * 0.84f));
        p.MoveTo(c + new Vector2(-s * 0.62f, s * 0.88f));
        p.LineTo(c + new Vector2(s * 0.62f, s * 0.88f));
        p.Stroke();
    }
}
