using System;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 소프트 클레이 테마의 데일리 챌린지(오늘의 퍼즐) 시트.
/// - 상단: 달력 아이콘 + 오늘의 퍼즐 제목 + 닫기
/// - 연속 참여(Streak) 배너 및 다음 힌트 보상 진행 막대
/// - 선택한 날짜의 초급/중급/고급 3단계 타일 카드 (즉시 도전)
/// - 월간 달력 도장판 (1~2판 클리어: 도장, 3판 모두 클리어: 황금 왕관 도장)
/// </summary>
public sealed class ClayDailySheet : VisualElement
{
    public const string ElementName = "ClayDailySheet";

    private static readonly Color Card = new Color32(0xFB, 0xF8, 0xF3, 0xFF);
    private static readonly Color Paper = new Color32(0xF3, 0xEE, 0xE6, 0xFF);
    private static readonly Color Shade = new Color32(0xE6, 0xDF, 0xD3, 0xFF);
    private static readonly Color Ink = VisualTheme.Ink;
    private static readonly Color InkSoft = VisualTheme.InkSoft;
    private static readonly Color Accent = VisualTheme.Accent;
    private static readonly Color GoldBg = new Color32(0xFB, 0xEC, 0xD1, 0xFF);
    private static readonly Color GoldInk = new Color32(0xB5, 0x6B, 0x16, 0xFF);
    private static readonly Color EasyBg = new Color32(0xDC, 0xEB, 0xD6, 0xFF);
    private static readonly Color EasyInk = new Color32(0x3D, 0x7A, 0x45, 0xFF);
    private static readonly Color MedBg = new Color32(0xF6, 0xDF, 0xCC, 0xFF);
    private static readonly Color MedInk = new Color32(0xB9, 0x5A, 0x2A, 0xFF);
    private static readonly Color HardBg = new Color32(0xE4, 0xDC, 0xF3, 0xFF);
    private static readonly Color HardInk = new Color32(0x63, 0x4B, 0xA8, 0xFF);

    private readonly Func<string, string> tr;
    private readonly Action<DateTime, int> onPlayTier;
    private readonly Action onClose;
    private readonly Action onClickSfx;

    private DateTime selectedDate;
    private int viewYear;
    private int viewMonth;

    private readonly VisualElement streakSlot;
    private readonly VisualElement tiersSlot;
    private readonly Label monthTitleLabel;
    private readonly Label monthCountLabel;
    private readonly VisualElement calendarGrid;
    private readonly Button nextMonthBtn;

    public ClayDailySheet(Func<string, string> translate, Action<DateTime, int> onPlayTier, Action onClose, Action onClickSfx, DateTime? initialDate = null)
    {
        tr = translate ?? (k => k);
        this.onPlayTier = onPlayTier;
        this.onClose = onClose;
        this.onClickSfx = onClickSfx;

        DateTime today = DailyChallengeStore.Today;
        selectedDate = initialDate.HasValue && initialDate.Value.Date <= today ? initialDate.Value.Date : today;
        viewYear = selectedDate.Year;
        viewMonth = selectedDate.Month;

        name = ElementName;
        pickingMode = PickingMode.Position;
        VisualTheme.ApplyClayFont(this, bold: false);
        style.width = 960;
        style.maxWidth = Length.Percent(94);
        style.maxHeight = Length.Percent(90);
        style.flexGrow = 0;
        style.flexShrink = 1;
        style.backgroundColor = Card;
        style.borderTopLeftRadius = style.borderTopRightRadius = style.borderBottomLeftRadius = style.borderBottomRightRadius = 52;
        style.borderBottomWidth = 12;
        style.borderBottomColor = Shade;
        style.paddingLeft = style.paddingRight = 36;
        style.paddingTop = 28;
        style.paddingBottom = 26;

        RegisterCallback<PointerDownEvent>(evt => evt.StopPropagation());
        RegisterCallback<ClickEvent>(evt => evt.StopPropagation());

        Add(BuildHeader());

        var scroll = new ScrollView(ScrollViewMode.Vertical)
        {
            horizontalScrollerVisibility = ScrollerVisibility.Hidden,
            verticalScrollerVisibility = ScrollerVisibility.Hidden
        };
        scroll.style.flexGrow = 0;
        scroll.style.flexShrink = 1;
        scroll.style.marginTop = 10;
        Add(scroll);

        streakSlot = new VisualElement();
        scroll.Add(streakSlot);

        tiersSlot = new VisualElement();
        tiersSlot.style.marginTop = 14;
        scroll.Add(tiersSlot);

        // 월간 달력 도장판 카드
        var calCard = new VisualElement { pickingMode = PickingMode.Ignore };
        calCard.style.backgroundColor = Paper;
        calCard.style.borderTopLeftRadius = calCard.style.borderTopRightRadius = calCard.style.borderBottomLeftRadius = calCard.style.borderBottomRightRadius = 32;
        calCard.style.paddingLeft = calCard.style.paddingRight = 20;
        calCard.style.paddingTop = 16;
        calCard.style.paddingBottom = 18;
        calCard.style.marginTop = 14;

        var calTop = new VisualElement();
        calTop.style.flexDirection = FlexDirection.Row;
        calTop.style.alignItems = Align.Center;
        calTop.style.justifyContent = Justify.SpaceBetween;
        calTop.style.marginBottom = 10;

        var prevMonthBtn = MakeNavButton(-1f, () => ShiftMonth(-1));
        calTop.Add(prevMonthBtn);

        var monthMid = new VisualElement { pickingMode = PickingMode.Ignore };
        monthMid.style.alignItems = Align.Center;
        monthTitleLabel = MakeLabel(string.Empty, 34f, Ink, true);
        monthCountLabel = MakeLabel(string.Empty, 23f, InkSoft, false);
        monthCountLabel.style.marginTop = 2;
        monthMid.Add(monthTitleLabel);
        monthMid.Add(monthCountLabel);
        calTop.Add(monthMid);

        nextMonthBtn = MakeNavButton(1f, () => ShiftMonth(1));
        calTop.Add(nextMonthBtn);
        calCard.Add(calTop);

        // 요일 헤더
        var dowRow = new VisualElement { pickingMode = PickingMode.Ignore };
        dowRow.style.flexDirection = FlexDirection.Row;
        dowRow.style.marginBottom = 6;
        string[] dows = ResolveDayOfWeekNames();
        for (int i = 0; i < 7; i++)
        {
            Color dowColor = i == 0 ? Accent : InkSoft;
            var lbl = MakeLabel(dows[i], 22f, dowColor, true);
            lbl.style.width = Length.Percent(100f / 7f);
            dowRow.Add(lbl);
        }
        calCard.Add(dowRow);

        calendarGrid = new VisualElement();
        calendarGrid.style.flexDirection = FlexDirection.Column;
        calCard.Add(calendarGrid);
        scroll.Add(calCard);

        RefreshAll();
        PlayEntrance();
    }

    private string T(string key, string fallback = "")
    {
        string v = tr(key);
        return !string.IsNullOrEmpty(v) && v != key ? v : fallback;
    }

    private VisualElement BuildHeader()
    {
        var row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.alignItems = Align.Center;
        row.style.minHeight = 96;

        // 달력 아이콘 배지
        var badge = new VisualElement { pickingMode = PickingMode.Ignore };
        badge.style.width = 88;
        badge.style.height = 88;
        badge.style.borderTopLeftRadius = badge.style.borderTopRightRadius = badge.style.borderBottomLeftRadius = badge.style.borderBottomRightRadius = 26;
        badge.style.backgroundColor = GoldBg;
        badge.style.borderBottomWidth = 6;
        badge.style.borderBottomColor = (Color)new Color32(0xE6, 0xCE, 0xA2, 0xFF);
        badge.style.alignItems = Align.Center;
        badge.style.justifyContent = Justify.Center;
        badge.style.marginRight = 20;
        badge.style.flexShrink = 0;
        badge.Add(MakeLabel(DailyChallengeStore.Today.Day.ToString(), 42f, GoldInk, true));
        row.Add(badge);

        var col = new VisualElement { pickingMode = PickingMode.Ignore };
        col.style.flexGrow = 1;
        col.style.justifyContent = Justify.Center;
        var pill = MakeLabel(T("daily_badge", "DAILY PUZZLE"), 22f, GoldInk, true);
        pill.style.unityTextAlign = TextAnchor.MiddleLeft;
        col.Add(pill);
        var title = MakeLabel(T("daily_title", "오늘의 퍼즐"), 46f, Ink, true);
        title.style.unityTextAlign = TextAnchor.MiddleLeft;
        title.style.marginTop = 2;
        col.Add(title);
        row.Add(col);

        var closeBtn = new Button(() =>
        {
            onClickSfx?.Invoke();
            onClose?.Invoke();
        }) { text = string.Empty };
        StyleButton(closeBtn, Shade, 44f, 6f);
        closeBtn.style.width = 86;
        closeBtn.style.height = 86;
        closeBtn.style.flexShrink = 0;
        closeBtn.generateVisualContent += ctx => DrawCross(ctx.painter2D, ctx.visualElement.contentRect);
        row.Add(closeBtn);

        return row;
    }

    private void RefreshAll()
    {
        RebuildStreakBanner();
        RebuildTierCards();
        RebuildCalendar();
    }

    private void RebuildStreakBanner()
    {
        streakSlot.Clear();
        int streak = DailyChallengeStore.GetCurrentStreak(DailyChallengeStore.Today);
        int best = DailyChallengeStore.BestStreak;

        var box = new VisualElement { pickingMode = PickingMode.Ignore };
        box.style.backgroundColor = GoldBg;
        box.style.borderTopLeftRadius = box.style.borderTopRightRadius = box.style.borderBottomLeftRadius = box.style.borderBottomRightRadius = 26;
        box.style.paddingLeft = box.style.paddingRight = 22;
        box.style.paddingTop = 14;
        box.style.paddingBottom = 14;

        var topRow = new VisualElement { pickingMode = PickingMode.Ignore };
        topRow.style.flexDirection = FlexDirection.Row;
        topRow.style.alignItems = Align.Center;
        topRow.style.justifyContent = Justify.SpaceBetween;

        string streakTxt = T("daily_streak_fmt", "{n}일 연속 도장").Replace("{n}", streak.ToString());
        var leftLbl = MakeLabel(streakTxt, 30f, GoldInk, true);
        leftLbl.style.unityTextAlign = TextAnchor.MiddleLeft;
        topRow.Add(leftLbl);

        string bestTxt = T("daily_best_fmt", "최고 {n}일").Replace("{n}", best.ToString());
        var rightLbl = MakeLabel(bestTxt, 24f, InkSoft, true);
        topRow.Add(rightLbl);
        box.Add(topRow);

        if (DailyChallengeStore.HasNextMilestone(streak, out int targetDays, out int rewardHints))
        {
            int remain = Mathf.Max(0, targetDays - streak);
            string goalTxt = T("daily_milestone_fmt", "{d}일 연속 시 힌트 +{h} ({r}일 남음)")
                .Replace("{d}", targetDays.ToString())
                .Replace("{h}", rewardHints.ToString())
                .Replace("{r}", remain.ToString());
            var goalLbl = MakeLabel(goalTxt, 23f, Ink, false);
            goalLbl.style.unityTextAlign = TextAnchor.MiddleLeft;
            goalLbl.style.marginTop = 6;
            box.Add(goalLbl);

            var track = new VisualElement { pickingMode = PickingMode.Ignore };
            track.style.height = 12;
            track.style.marginTop = 8;
            track.style.backgroundColor = (Color)new Color32(0xEB, 0xD8, 0xB4, 0xFF);
            track.style.borderTopLeftRadius = track.style.borderTopRightRadius = track.style.borderBottomLeftRadius = track.style.borderBottomRightRadius = 6;
            track.style.overflow = Overflow.Hidden;
            var fill = new VisualElement { pickingMode = PickingMode.Ignore };
            fill.style.height = Length.Percent(100);
            fill.style.width = Length.Percent(Mathf.Clamp01(streak / (float)Mathf.Max(1, targetDays)) * 100f);
            fill.style.backgroundColor = Accent;
            fill.style.borderTopLeftRadius = fill.style.borderTopRightRadius = fill.style.borderBottomLeftRadius = fill.style.borderBottomRightRadius = 6;
            track.Add(fill);
            box.Add(track);
        }

        streakSlot.Add(box);
    }

    private void RebuildTierCards()
    {
        tiersSlot.Clear();
        bool isToday = selectedDate == DailyChallengeStore.Today;
        string headerStr = isToday
            ? T("daily_today_section", "오늘의 3단계 도전")
            : T("daily_date_section_fmt", "{m}월 {d}일 퍼즐")
                .Replace("{m}", selectedDate.Month.ToString())
                .Replace("{d}", selectedDate.Day.ToString());
        var sub = MakeLabel(headerStr, 25f, InkSoft, true);
        sub.style.unityTextAlign = TextAnchor.MiddleLeft;
        sub.style.marginBottom = 10;
        sub.style.marginLeft = 4;
        tiersSlot.Add(sub);

        var row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.justifyContent = Justify.SpaceBetween;

        string[] tierNames = { T("daily_tier_easy", "가벼운 판"), T("daily_tier_medium", "보통 판"), T("daily_tier_hard", "도전 판") };
        string[] tierSubs = { T("daily_tier_easy_sub", "특수 1개"), T("daily_tier_medium_sub", "특수 2개"), T("daily_tier_hard_sub", "특수 3개") };
        Color[] bgs = { EasyBg, MedBg, HardBg };
        Color[] inks = { EasyInk, MedInk, HardInk };

        for (int t = 0; t < DailyChallengeStore.TierCount; t++)
        {
            int capturedTier = t;
            DateTime capturedDate = selectedDate;
            bool cleared = DailyChallengeStore.IsTierCleared(selectedDate, t);

            var btn = new Button(() =>
            {
                onClickSfx?.Invoke();
                onPlayTier?.Invoke(capturedDate, capturedTier);
            }) { text = string.Empty };
            StyleButton(btn, bgs[t], 28f, 7f);
            btn.style.flexGrow = 1;
            btn.style.flexBasis = 0;
            btn.style.height = 176;
            btn.style.flexDirection = FlexDirection.Column;
            btn.style.alignItems = Align.Center;
            btn.style.justifyContent = Justify.Center;
            if (t < DailyChallengeStore.TierCount - 1)
                btn.style.marginRight = 14;

            var statusPill = new VisualElement { pickingMode = PickingMode.Ignore };
            statusPill.style.backgroundColor = cleared ? inks[t] : new Color(1f, 1f, 1f, 0.7f);
            statusPill.style.borderTopLeftRadius = statusPill.style.borderTopRightRadius = statusPill.style.borderBottomLeftRadius = statusPill.style.borderBottomRightRadius = 14;
            statusPill.style.paddingLeft = statusPill.style.paddingRight = 14;
            statusPill.style.paddingTop = statusPill.style.paddingBottom = 3;
            statusPill.style.marginBottom = 8;
            statusPill.Add(MakeLabel(
                cleared ? T("daily_cleared", "완료 ✓") : tierSubs[t],
                21f,
                cleared ? Color.white : inks[t],
                true));
            btn.Add(statusPill);

            btn.Add(MakeLabel(tierNames[t], 31f, Ink, true));

            var playLbl = MakeLabel(cleared ? T("daily_replay", "다시 하기") : T("daily_play", "도전하기"), 22f, inks[t], true);
            playLbl.style.marginTop = 8;
            btn.Add(playLbl);

            row.Add(btn);
        }

        tiersSlot.Add(row);
    }

    private void RebuildCalendar()
    {
        DateTime today = DailyChallengeStore.Today;
        monthTitleLabel.text = T("daily_month_fmt", "{y}년 {m}월")
            .Replace("{y}", viewYear.ToString())
            .Replace("{m}", viewMonth.ToString());
        int stamps = DailyChallengeStore.CountMonthStamps(viewYear, viewMonth);
        int daysInMonth = DateTime.DaysInMonth(viewYear, viewMonth);
        monthCountLabel.text = T("daily_month_stamps_fmt", "이번 달 도장 {n} / {t}")
            .Replace("{n}", stamps.ToString())
            .Replace("{t}", daysInMonth.ToString());

        bool canGoNext = viewYear < today.Year || (viewYear == today.Year && viewMonth < today.Month);
        nextMonthBtn.SetEnabled(canGoNext);
        nextMonthBtn.style.opacity = canGoNext ? 1f : 0.35f;

        calendarGrid.Clear();
        DateTime first = new DateTime(viewYear, viewMonth, 1);
        int startDow = (int)first.DayOfWeek; // 0=Sun..6=Sat
        int totalSlots = startDow + daysInMonth;
        int rows = (totalSlots + 6) / 7;

        int day = 1;
        for (int r = 0; r < rows; r++)
        {
            var rowEl = new VisualElement();
            rowEl.style.flexDirection = FlexDirection.Row;
            rowEl.style.marginBottom = 6;
            for (int c = 0; c < 7; c++)
            {
                int slot = r * 7 + c;
                var cellWrap = new VisualElement();
                cellWrap.style.width = Length.Percent(100f / 7f);
                cellWrap.style.height = 76;
                cellWrap.style.alignItems = Align.Center;
                cellWrap.style.justifyContent = Justify.Center;
                cellWrap.style.paddingLeft = cellWrap.style.paddingRight = 3;

                if (slot >= startDow && day <= daysInMonth)
                {
                    DateTime cellDate = new DateTime(viewYear, viewMonth, day);
                    bool isFuture = cellDate > today;
                    bool isSelected = cellDate == selectedDate;
                    bool isToday = cellDate == today;
                    bool stamped = DailyChallengeStore.IsDayStamped(cellDate);
                    bool perfect = DailyChallengeStore.IsDayPerfect(cellDate);
                    int clearedCount = DailyChallengeStore.ClearedTierCount(cellDate);

                    var cellBtn = new Button(() =>
                    {
                        if (isFuture) return;
                        onClickSfx?.Invoke();
                        selectedDate = cellDate;
                        RebuildTierCards();
                        RebuildCalendar();
                    }) { text = string.Empty };
                    cellBtn.SetEnabled(!isFuture);
                    cellBtn.style.width = Length.Percent(92);
                    cellBtn.style.height = 68;
                    cellBtn.style.borderTopLeftRadius = cellBtn.style.borderTopRightRadius = cellBtn.style.borderBottomLeftRadius = cellBtn.style.borderBottomRightRadius = 18;
                    cellBtn.style.paddingLeft = cellBtn.style.paddingRight = cellBtn.style.paddingTop = cellBtn.style.paddingBottom = 0;
                    cellBtn.style.marginLeft = cellBtn.style.marginRight = cellBtn.style.marginTop = cellBtn.style.marginBottom = 0;
                    cellBtn.style.alignItems = Align.Center;
                    cellBtn.style.justifyContent = Justify.Center;
                    cellBtn.style.flexDirection = FlexDirection.Column;

                    Color bg = perfect
                        ? Accent
                        : (stamped ? EasyBg : (isFuture ? Color.clear : Color.white));
                    cellBtn.style.backgroundColor = bg;

                    float bw = isSelected ? 4f : (isToday ? 3f : 0f);
                    Color bc = isSelected ? Ink : Accent;
                    cellBtn.style.borderLeftWidth = cellBtn.style.borderRightWidth = cellBtn.style.borderTopWidth = cellBtn.style.borderBottomWidth = bw;
                    cellBtn.style.borderLeftColor = cellBtn.style.borderRightColor = cellBtn.style.borderTopColor = cellBtn.style.borderBottomColor = bc;

                    Color numCol = perfect
                        ? Color.white
                        : (isFuture ? new Color(InkSoft.r, InkSoft.g, InkSoft.b, 0.35f) : (c == 0 && !stamped ? Accent : Ink));
                    cellBtn.Add(MakeLabel(day.ToString(), 25f, numCol, isToday || stamped || isSelected));

                    if (stamped)
                    {
                        string dots = perfect ? "★★★" : new string('●', clearedCount);
                        var dotLbl = MakeLabel(dots, perfect ? 14f : 12f, perfect ? new Color32(0xFF, 0xEA, 0xA8, 0xFF) : EasyInk, true);
                        dotLbl.style.marginTop = 1;
                        cellBtn.Add(dotLbl);
                    }

                    cellWrap.Add(cellBtn);
                    day++;
                }
                rowEl.Add(cellWrap);
            }
            calendarGrid.Add(rowEl);
        }
    }

    private void ShiftMonth(int delta)
    {
        onClickSfx?.Invoke();
        DateTime cur = new DateTime(viewYear, viewMonth, 1).AddMonths(delta);
        DateTime today = DailyChallengeStore.Today;
        if (cur.Year > today.Year || (cur.Year == today.Year && cur.Month > today.Month))
            return;
        viewYear = cur.Year;
        viewMonth = cur.Month;
        RebuildCalendar();
    }

    private string[] ResolveDayOfWeekNames()
    {
        string raw = T("daily_weekdays", "일,월,화,수,목,금,토");
        string[] parts = raw.Split(',');
        return parts.Length == 7 ? parts : new[] { "일", "월", "화", "수", "목", "금", "토" };
    }

    private void PlayEntrance()
    {
        float start = Time.unscaledTime;
        style.opacity = 0f;
        style.scale = new Scale(new Vector3(0.90f, 0.90f, 1f));
        schedule.Execute(() =>
        {
            float u = Mathf.Clamp01((Time.unscaledTime - start) / 0.22f);
            float e = 1f - Mathf.Pow(1f - u, 3f);
            float s = Mathf.Lerp(0.90f, 1f, e);
            style.scale = new Scale(new Vector3(s, s, 1f));
            style.opacity = Mathf.Clamp01(u * 3f);
        }).Every(16).Until(() => Time.unscaledTime - start >= 0.25f || panel == null);
    }

    private Button MakeNavButton(float dir, Action onClick)
    {
        var btn = new Button(onClick) { text = string.Empty };
        StyleButton(btn, Card, 28f, 4f);
        btn.style.width = 64;
        btn.style.height = 64;
        btn.generateVisualContent += ctx => DrawChevron(ctx.painter2D, ctx.visualElement.contentRect, dir);
        return btn;
    }

    private static Label MakeLabel(string text, float size, Color color, bool bold)
    {
        var label = new Label(text ?? string.Empty) { pickingMode = PickingMode.Ignore };
        label.AddToClassList("clay-intro-text");
        VisualTheme.ApplyClayFont(label, bold);
        label.style.fontSize = size;
        label.style.color = color;
        label.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
        label.style.unityTextAlign = TextAnchor.MiddleCenter;
        label.style.marginLeft = label.style.marginRight = label.style.marginTop = label.style.marginBottom = 0;
        label.style.paddingLeft = label.style.paddingRight = label.style.paddingTop = label.style.paddingBottom = 0;
        return label;
    }

    private static void StyleButton(Button b, Color bg, float radius, float bevel)
    {
        b.style.backgroundColor = bg;
        b.style.borderTopLeftRadius = b.style.borderTopRightRadius = b.style.borderBottomLeftRadius = b.style.borderBottomRightRadius = radius;
        b.style.borderLeftWidth = b.style.borderRightWidth = b.style.borderTopWidth = 0;
        b.style.borderBottomWidth = bevel;
        b.style.borderBottomColor = new Color(bg.r * 0.84f, bg.g * 0.84f, bg.b * 0.84f, 1f);
        b.style.paddingLeft = b.style.paddingRight = b.style.paddingTop = b.style.paddingBottom = 0;
        b.style.marginLeft = b.style.marginRight = b.style.marginTop = b.style.marginBottom = 0;
        b.style.alignItems = Align.Center;
        b.style.justifyContent = Justify.Center;
    }

    private static void DrawCross(Painter2D p, Rect r)
    {
        float d = Mathf.Min(r.width, r.height) * 0.18f;
        Vector2 c = r.center;
        p.strokeColor = Ink;
        p.lineWidth = 6f;
        p.lineCap = LineCap.Round;
        p.BeginPath();
        p.MoveTo(c + new Vector2(-d, -d));
        p.LineTo(c + new Vector2(d, d));
        p.MoveTo(c + new Vector2(d, -d));
        p.LineTo(c + new Vector2(-d, d));
        p.Stroke();
    }

    private static void DrawChevron(Painter2D p, Rect r, float dir)
    {
        float d = Mathf.Min(r.width, r.height) * 0.17f;
        Vector2 c = r.center;
        p.strokeColor = Ink;
        p.lineWidth = 5.5f;
        p.lineCap = LineCap.Round;
        p.lineJoin = LineJoin.Round;
        p.BeginPath();
        p.MoveTo(c + new Vector2(-dir * d * 0.55f, -d));
        p.LineTo(c + new Vector2(dir * d * 0.55f, 0f));
        p.LineTo(c + new Vector2(-dir * d * 0.55f, d));
        p.Stroke();
    }
}
