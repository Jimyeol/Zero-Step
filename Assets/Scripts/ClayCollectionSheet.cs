using System;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 소프트 클레이 테마의 트로피·통계 & 타일 도감 시트.
/// - 탭 1 (기록 · 트로피): 모은 별, 최고 스테이지, 최장 연승, 데일리 도장, 플레이 시간 + 업적 17종 진행 막대
/// - 탭 2 (타일 도감): 10종 타일 카드(발견/미발견 상태), 발견한 타일을 누르면 애니메이션 도움말(ClayTutorialSheet)이 즉시 열린다.
/// </summary>
public sealed class ClayCollectionSheet : VisualElement
{
    public const string ElementName = "ClayCollectionSheet";

    private static readonly Color Card = new Color32(0xFB, 0xF8, 0xF3, 0xFF);
    private static readonly Color Paper = new Color32(0xF3, 0xEE, 0xE6, 0xFF);
    private static readonly Color Shade = new Color32(0xE6, 0xDF, 0xD3, 0xFF);
    private static readonly Color Ink = VisualTheme.Ink;
    private static readonly Color InkSoft = VisualTheme.InkSoft;
    private static readonly Color Accent = VisualTheme.Accent;
    private static readonly Color GoldBg = new Color32(0xFB, 0xEC, 0xD1, 0xFF);
    private static readonly Color GoldInk = new Color32(0xB5, 0x6B, 0x16, 0xFF);
    private static readonly Color SageBg = new Color32(0xDF, 0xEC, 0xDA, 0xFF);
    private static readonly Color SageInk = new Color32(0x3F, 0x7E, 0x48, 0xFF);
    private static readonly Color SkyBg = new Color32(0xDF, 0xEB, 0xF6, 0xFF);
    private static readonly Color SkyInk = new Color32(0x36, 0x68, 0x99, 0xFF);
    private static readonly Color LavBg = new Color32(0xE9, 0xE2, 0xF5, 0xFF);
    private static readonly Color LavInk = new Color32(0x69, 0x52, 0xAD, 0xFF);

    private readonly struct CompendiumItem
    {
        public readonly string TutorialType;
        public readonly int UnlockStage;
        public readonly string TitleKey;
        public readonly string DescKey;
        public readonly Color TileColor;
        public readonly VisualTheme.Icon? CornerIcon;
        public readonly string CenterGlyph;

        public CompendiumItem(string type, int stage, string titleKey, string descKey, Color tileColor, VisualTheme.Icon? icon, string glyph)
        {
            TutorialType = type;
            UnlockStage = stage;
            TitleKey = titleKey;
            DescKey = descKey;
            TileColor = tileColor;
            CornerIcon = icon;
            CenterGlyph = glyph;
        }
    }

    private static readonly CompendiumItem[] CompendiumItems =
    {
        new CompendiumItem("BasicPath", 1, "tutorial_basic_title", "tutorial_basic_summary", VisualTheme.ClayColorForCount(1), null, ""),
        new CompendiumItem("ShortCircuit", 21, "tutorial_short_circuit_title", "tutorial_short_circuit_description", VisualTheme.ClayColorForCount(1), VisualTheme.Icon.Arrow, "1"),
        new CompendiumItem("CrossBlast", 51, "tutorial_cross_blast_title", "tutorial_cross_blast_description", VisualTheme.ClayColorForCount(1), VisualTheme.Icon.Burst, "1"),
        new CompendiumItem("FixedKnot", 101, "tutorial_fixed_knot_title", "tutorial_fixed_knot_description", new Color32(0xB4, 0xD3, 0xA6, 0xFF), VisualTheme.Icon.Lock, "1"),
        new CompendiumItem("TwinLink", 151, "tutorial_twin_link_title", "tutorial_twin_link_description", VisualTheme.ClayColorForCount(2), VisualTheme.Icon.Link, "2"),
        new CompendiumItem("Igniter", 201, "tutorial_igniter_title", "tutorial_igniter_description", VisualTheme.ClayColorForCount(1), VisualTheme.Icon.Bolt, "1"),
        new CompendiumItem("BlindCurtain", 251, "tutorial_blind_curtain_title", "tutorial_blind_curtain_description", VisualTheme.ClayHiddenColor, VisualTheme.Icon.EyeOff, "?"),
        new CompendiumItem("Blackout", 301, "tutorial_blackout_title", "tutorial_blackout_description", VisualTheme.ClayHiddenColor, VisualTheme.Icon.Moon, ""),
        new CompendiumItem("Charge", 401, "tutorial_charge_title", "tutorial_charge_description", VisualTheme.ClayColorForCount(2), VisualTheme.Icon.Plus, "2"),
        new CompendiumItem("Portal", 451, "tutorial_portal_title", "tutorial_portal_description", VisualTheme.ClayColorForCount(1), null, ""),
    };

    private static Texture2D cachedTileTex;
    private static Texture2D cachedRingTex;
    private static Texture2D TileTex => cachedTileTex != null ? cachedTileTex : (cachedTileTex = Resources.Load<Texture2D>("Sprites/Clay/clay_tile"));
    private static Texture2D RingTex => cachedRingTex != null ? cachedRingTex : (cachedRingTex = Resources.Load<Texture2D>("Sprites/Clay/clay_ring"));

    private readonly Func<string, string> tr;
    private readonly int stageFrontier;
    private readonly Action<string> onOpenTileGuide;
    private readonly Action onClose;
    private readonly Action onClickSfx;

    private int activeTab;
    private readonly Button statsTabBtn;
    private readonly Button tilesTabBtn;
    private readonly Label statsTabLabel;
    private readonly Label tilesTabLabel;
    private readonly ScrollView scroll;
    private readonly VisualElement bodySlot;

    public ClayCollectionSheet(
        Func<string, string> translate,
        int stageFrontier,
        Action<string> onOpenTileGuide,
        Action onClose,
        Action onClickSfx,
        int initialTab = 0)
    {
        tr = translate ?? (k => k);
        this.stageFrontier = Mathf.Max(1, stageFrontier);
        this.onOpenTileGuide = onOpenTileGuide;
        this.onClose = onClose;
        this.onClickSfx = onClickSfx;
        activeTab = Mathf.Clamp(initialTab, 0, 1);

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

        // 2-탭 세그먼트 바
        var tabBar = new VisualElement();
        tabBar.style.flexDirection = FlexDirection.Row;
        tabBar.style.backgroundColor = Shade;
        tabBar.style.borderTopLeftRadius = tabBar.style.borderTopRightRadius = tabBar.style.borderBottomLeftRadius = tabBar.style.borderBottomRightRadius = 26;
        tabBar.style.paddingLeft = tabBar.style.paddingRight = tabBar.style.paddingTop = tabBar.style.paddingBottom = 6;
        tabBar.style.marginTop = 12;
        tabBar.style.marginBottom = 14;

        statsTabBtn = MakeTabButton(T("collection_tab_trophies", "기록 · 트로피"), out statsTabLabel, () => SelectTab(0));
        tilesTabBtn = MakeTabButton(T("collection_tab_tiles", "타일 도감"), out tilesTabLabel, () => SelectTab(1));
        tabBar.Add(statsTabBtn);
        tabBar.Add(tilesTabBtn);
        Add(tabBar);

        scroll = new ScrollView(ScrollViewMode.Vertical)
        {
            horizontalScrollerVisibility = ScrollerVisibility.Hidden,
            verticalScrollerVisibility = ScrollerVisibility.Hidden
        };
        scroll.style.flexGrow = 0;
        scroll.style.flexShrink = 1;
        Add(scroll);

        bodySlot = new VisualElement();
        scroll.Add(bodySlot);

        RefreshTab();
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
        row.style.minHeight = 94;

        var badge = new VisualElement { pickingMode = PickingMode.Ignore };
        badge.style.width = 86;
        badge.style.height = 86;
        badge.style.borderTopLeftRadius = badge.style.borderTopRightRadius = badge.style.borderBottomLeftRadius = badge.style.borderBottomRightRadius = 26;
        badge.style.backgroundColor = GoldBg;
        badge.style.borderBottomWidth = 6;
        badge.style.borderBottomColor = (Color)new Color32(0xE6, 0xCE, 0xA2, 0xFF);
        badge.style.alignItems = Align.Center;
        badge.style.justifyContent = Justify.Center;
        badge.style.marginRight = 20;
        badge.style.flexShrink = 0;
        badge.generateVisualContent += ctx => DrawTrophyIcon(ctx.painter2D, ctx.visualElement.contentRect, GoldInk);
        row.Add(badge);

        var col = new VisualElement { pickingMode = PickingMode.Ignore };
        col.style.flexGrow = 1;
        col.style.justifyContent = Justify.Center;
        var pill = MakeLabel(T("collection_badge", "COLLECTION"), 22f, GoldInk, true);
        pill.style.unityTextAlign = TextAnchor.MiddleLeft;
        col.Add(pill);
        var title = MakeLabel(T("collection_title", "도감 & 트로피"), 46f, Ink, true);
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

    private void SelectTab(int tab)
    {
        if (activeTab == tab)
            return;
        onClickSfx?.Invoke();
        activeTab = tab;
        RefreshTab();
    }

    private void RefreshTab()
    {
        ApplyTabStyle(statsTabBtn, statsTabLabel, activeTab == 0);
        ApplyTabStyle(tilesTabBtn, tilesTabLabel, activeTab == 1);
        scroll.scrollOffset = Vector2.zero;
        bodySlot.Clear();
        if (activeTab == 0)
            BuildStatsAndTrophies();
        else
            BuildTileCompendium();
    }

    // ------------------------------------------------------------------------------------------- Tab 1: 통계 & 트로피
    private void BuildStatsAndTrophies()
    {
        AchievementProgressStore.StatsSnapshot stats = AchievementProgressStore.GetStatsSnapshot();
        int totalStars = StageStarsStore.TotalStars();
        int bossCrowns = ChapterBossStore.ClaimedCount;
        int dailyStamps = DailyChallengeStore.TotalStampedDays;

        // 2x2 히어로 통계 카드
        var row1 = new VisualElement();
        row1.style.flexDirection = FlexDirection.Row;
        row1.style.marginBottom = 12;
        row1.Add(MakeStatCard(T("stat_total_stars", "모은 별"), $"{totalStars} / 3000", GoldBg, GoldInk, true));
        row1.Add(MakeStatCard(T("stat_highest_stage", "최고 스테이지"), $"{Mathf.Max(stats.HighestClearedStage, stageFrontier - 1)} / 1000", SageBg, SageInk, false));
        bodySlot.Add(row1);

        var row2 = new VisualElement();
        row2.style.flexDirection = FlexDirection.Row;
        row2.style.marginBottom = 18;
        string streakSub = T("stat_boss_fmt", "보스 {n}/50").Replace("{n}", bossCrowns.ToString());
        row2.Add(MakeStatCard(T("stat_best_streak", "최장 연승"), $"{stats.BestClearStreak}  ·  {streakSub}", SkyBg, SkyInk, true));
        string playStr = FormatPlayTime(stats.TotalPlaySeconds);
        string dailyStr = T("stat_daily_fmt", "도장 {n}일").Replace("{n}", dailyStamps.ToString());
        row2.Add(MakeStatCard(T("stat_daily_play", "데일리 · 플레이"), $"{dailyStr}  ·  {playStr}", LavBg, LavInk, false));
        bodySlot.Add(row2);

        // 업적 목록
        AchievementProgressRecord[] records = AchievementProgressStore.GetAchievementRecords();
        int achievedCount = 0;
        for (int i = 0; i < records.Length; i++)
            if (records[i] != null && records[i].achieved) achievedCount++;

        var secRow = new VisualElement();
        secRow.style.flexDirection = FlexDirection.Row;
        secRow.style.justifyContent = Justify.SpaceBetween;
        secRow.style.alignItems = Align.Center;
        secRow.style.marginBottom = 10;
        secRow.style.paddingLeft = secRow.style.paddingRight = 4;
        secRow.Add(MakeLabel(T("collection_achievements_header", "업적 트로피"), 28f, Ink, true));
        secRow.Add(MakeLabel($"{achievedCount} / {records.Length}", 25f, Accent, true));
        bodySlot.Add(secRow);

        // 달성 완료 업적을 먼저, 진행 중 업적을 그 뒤에 정렬해 보여준다.
        Array.Sort(records, (a, b) =>
        {
            bool aa = a != null && a.achieved;
            bool bb = b != null && b.achieved;
            if (aa != bb) return aa ? -1 : 1;
            float pa = a != null && a.target > 0 ? a.progress / (float)a.target : 0f;
            float pb = b != null && b.target > 0 ? b.progress / (float)b.target : 0f;
            return pb.CompareTo(pa);
        });

        for (int i = 0; i < records.Length; i++)
        {
            AchievementProgressRecord rec = records[i];
            if (rec == null) continue;
            bodySlot.Add(MakeAchievementRow(rec));
        }
    }

    private VisualElement MakeStatCard(string label, string value, Color bg, Color inkColor, bool marginRight)
    {
        var card = new VisualElement { pickingMode = PickingMode.Ignore };
        card.style.flexGrow = 1;
        card.style.flexBasis = 0;
        card.style.backgroundColor = bg;
        card.style.borderTopLeftRadius = card.style.borderTopRightRadius = card.style.borderBottomLeftRadius = card.style.borderBottomRightRadius = 26;
        card.style.paddingLeft = card.style.paddingRight = 20;
        card.style.paddingTop = 16;
        card.style.paddingBottom = 16;
        if (marginRight)
            card.style.marginRight = 12;

        var lbl = MakeLabel(label, 22f, inkColor, true);
        lbl.style.unityTextAlign = TextAnchor.MiddleLeft;
        card.Add(lbl);

        var val = MakeLabel(value, 29f, Ink, true);
        val.style.unityTextAlign = TextAnchor.MiddleLeft;
        val.style.marginTop = 6;
        card.Add(val);
        return card;
    }

    private VisualElement MakeAchievementRow(AchievementProgressRecord rec)
    {
        bool done = rec.achieved;
        var row = new VisualElement { pickingMode = PickingMode.Ignore };
        row.style.flexDirection = FlexDirection.Row;
        row.style.alignItems = Align.Center;
        row.style.backgroundColor = done ? GoldBg : Paper;
        row.style.borderTopLeftRadius = row.style.borderTopRightRadius = row.style.borderBottomLeftRadius = row.style.borderBottomRightRadius = 24;
        row.style.paddingLeft = 16;
        row.style.paddingRight = 20;
        row.style.paddingTop = 12;
        row.style.paddingBottom = 12;
        row.style.marginBottom = 10;

        var medal = new VisualElement { pickingMode = PickingMode.Ignore };
        medal.style.width = 52;
        medal.style.height = 52;
        medal.style.borderTopLeftRadius = medal.style.borderTopRightRadius = medal.style.borderBottomLeftRadius = medal.style.borderBottomRightRadius = 26;
        medal.style.backgroundColor = done ? Accent : Shade;
        medal.style.alignItems = Align.Center;
        medal.style.justifyContent = Justify.Center;
        medal.style.marginRight = 16;
        medal.style.flexShrink = 0;
        medal.Add(MakeLabel(done ? "★" : "·", 28f, done ? Color.white : InkSoft, true));
        row.Add(medal);

        var col = new VisualElement { pickingMode = PickingMode.Ignore };
        col.style.flexGrow = 1;
        col.style.flexShrink = 1;

        var topLine = new VisualElement { pickingMode = PickingMode.Ignore };
        topLine.style.flexDirection = FlexDirection.Row;
        topLine.style.justifyContent = Justify.SpaceBetween;
        topLine.style.alignItems = Align.Center;

        string title = T("ach_" + rec.id, rec.id);
        var titleLbl = MakeLabel(title, 26f, Ink, true);
        titleLbl.style.unityTextAlign = TextAnchor.MiddleLeft;
        topLine.Add(titleLbl);

        int clampedProgress = Mathf.Min(rec.progress, rec.target);
        string progStr = rec.id.StartsWith("total_play_time", StringComparison.Ordinal)
            ? $"{clampedProgress / 60}m / {rec.target / 60}m"
            : $"{clampedProgress} / {rec.target}";
        var progLbl = MakeLabel(done ? T("daily_cleared", "완료 ✓") : progStr, 22f, done ? GoldInk : InkSoft, true);
        topLine.Add(progLbl);
        col.Add(topLine);

        var track = new VisualElement { pickingMode = PickingMode.Ignore };
        track.style.height = 10;
        track.style.marginTop = 8;
        track.style.backgroundColor = done ? (Color)new Color32(0xEB, 0xD5, 0xAC, 0xFF) : Shade;
        track.style.borderTopLeftRadius = track.style.borderTopRightRadius = track.style.borderBottomLeftRadius = track.style.borderBottomRightRadius = 5;
        track.style.overflow = Overflow.Hidden;
        var fill = new VisualElement { pickingMode = PickingMode.Ignore };
        fill.style.height = Length.Percent(100);
        float pct = rec.target > 0 ? Mathf.Clamp01(clampedProgress / (float)rec.target) : (done ? 1f : 0f);
        fill.style.width = Length.Percent(pct * 100f);
        fill.style.backgroundColor = done ? Accent : InkSoft;
        fill.style.borderTopLeftRadius = fill.style.borderTopRightRadius = fill.style.borderBottomLeftRadius = fill.style.borderBottomRightRadius = 5;
        track.Add(fill);
        col.Add(track);

        row.Add(col);
        return row;
    }

    // ------------------------------------------------------------------------------------------- Tab 2: 타일 도감
    private void BuildTileCompendium()
    {
        int discovered = 0;
        for (int i = 0; i < CompendiumItems.Length; i++)
            if (IsTileDiscovered(CompendiumItems[i])) discovered++;

        var topLine = new VisualElement();
        topLine.style.flexDirection = FlexDirection.Row;
        topLine.style.justifyContent = Justify.SpaceBetween;
        topLine.style.alignItems = Align.Center;
        topLine.style.marginBottom = 12;
        topLine.style.paddingLeft = topLine.style.paddingRight = 4;
        topLine.Add(MakeLabel(T("compendium_hint", "발견한 타일을 눌러 애니메이션 도움말 보기"), 23f, InkSoft, false));
        topLine.Add(MakeLabel($"{discovered} / {CompendiumItems.Length}", 25f, Accent, true));
        bodySlot.Add(topLine);

        for (int i = 0; i < CompendiumItems.Length; i += 2)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.marginBottom = 12;
            row.Add(MakeCompendiumCard(CompendiumItems[i], true));
            if (i + 1 < CompendiumItems.Length)
                row.Add(MakeCompendiumCard(CompendiumItems[i + 1], false));
            bodySlot.Add(row);
        }
    }

    private bool IsTileDiscovered(CompendiumItem item)
    {
        return item.UnlockStage <= 1 || stageFrontier >= item.UnlockStage || Debug.isDebugBuild;
    }

    private VisualElement MakeCompendiumCard(CompendiumItem item, bool marginRight)
    {
        bool discovered = IsTileDiscovered(item);
        string capturedType = item.TutorialType;

        var btn = new Button(() =>
        {
            if (!discovered) return;
            onClickSfx?.Invoke();
            onOpenTileGuide?.Invoke(capturedType);
        }) { text = string.Empty };
        StyleButton(btn, discovered ? Paper : Shade, 26f, discovered ? 6f : 3f);
        btn.SetEnabled(discovered);
        btn.style.flexGrow = 1;
        btn.style.flexBasis = 0;
        btn.style.height = 148;
        btn.style.flexDirection = FlexDirection.Row;
        btn.style.alignItems = Align.Center;
        btn.style.justifyContent = Justify.FlexStart;
        btn.style.paddingLeft = 16;
        btn.style.paddingRight = 16;
        if (marginRight)
            btn.style.marginRight = 12;

        // 타일 미니 아이콘
        var tilePreview = BuildTileIcon(item, discovered);
        tilePreview.style.marginRight = 14;
        tilePreview.style.flexShrink = 0;
        btn.Add(tilePreview);

        var col = new VisualElement { pickingMode = PickingMode.Ignore };
        col.style.flexGrow = 1;
        col.style.flexShrink = 1;
        col.style.justifyContent = Justify.Center;

        string stageTag = item.UnlockStage <= 1
            ? T("tutorial_badge_basic", "기본 가이드")
            : $"STAGE {item.UnlockStage}";
        var stageLbl = MakeLabel(stageTag, 20f, discovered ? Accent : InkSoft, true);
        stageLbl.style.unityTextAlign = TextAnchor.MiddleLeft;
        col.Add(stageLbl);

        string nameStr = discovered ? T(item.TitleKey, item.TutorialType) : "???";
        var nameLbl = MakeLabel(nameStr, 28f, discovered ? Ink : InkSoft, true);
        nameLbl.style.unityTextAlign = TextAnchor.MiddleLeft;
        nameLbl.style.marginTop = 3;
        col.Add(nameLbl);

        string descStr = discovered
            ? T(item.DescKey, "")
            : T("compendium_locked_fmt", "{n}판에서 등장").Replace("{n}", item.UnlockStage.ToString());
        if (!string.IsNullOrEmpty(descStr))
        {
            var descLbl = MakeLabel(descStr, 20f, InkSoft, false);
            descLbl.style.unityTextAlign = TextAnchor.MiddleLeft;
            descLbl.style.whiteSpace = WhiteSpace.Normal;
            descLbl.style.marginTop = 4;
            col.Add(descLbl);
        }

        btn.Add(col);
        return btn;
    }

    private VisualElement BuildTileIcon(CompendiumItem item, bool discovered)
    {
        var box = new VisualElement { pickingMode = PickingMode.Ignore };
        box.style.width = 76;
        box.style.height = 76;
        box.style.alignItems = Align.Center;
        box.style.justifyContent = Justify.Center;

        if (!discovered)
        {
            if (TileTex != null)
                box.style.backgroundImage = new StyleBackground(TileTex);
            box.style.unityBackgroundImageTintColor = (Color)new Color32(0xD2, 0xCA, 0xBE, 0xFF);
            box.Add(MakeLabel("?", 34f, InkSoft, true));
            return box;
        }

        if (item.TutorialType == "BasicPath")
        {
            var body = new Image { sprite = VisualTheme.ZeroBodySprite, tintColor = Accent, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            var face = new Image { sprite = VisualTheme.ZeroFaceSprite, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            Stretch(body);
            Stretch(face);
            box.Add(body);
            box.Add(face);
            return box;
        }

        if (TileTex != null)
            box.style.backgroundImage = new StyleBackground(TileTex);
        box.style.unityBackgroundImageTintColor = item.TileColor;

        if (item.TutorialType == "TwinLink" && RingTex != null)
        {
            var ring = new VisualElement { pickingMode = PickingMode.Ignore };
            Stretch(ring);
            ring.style.backgroundImage = new StyleBackground(RingTex);
            ring.style.unityBackgroundImageTintColor = VisualTheme.LinkGroupColorForLabel("A");
            box.Add(ring);
        }
        else if (item.TutorialType == "Portal")
        {
            var vortex = new VisualElement { pickingMode = PickingMode.Ignore };
            Stretch(vortex);
            vortex.generateVisualContent += ctx => DrawPortalSpiral(ctx.painter2D, ctx.visualElement.contentRect);
            box.Add(vortex);
        }

        if (!string.IsNullOrEmpty(item.CenterGlyph))
        {
            var glyph = MakeLabel(item.CenterGlyph, 34f, Ink, true);
            glyph.style.paddingBottom = 4;
            box.Add(glyph);
        }

        if (item.CornerIcon.HasValue)
        {
            var iconImg = new Image
            {
                sprite = VisualTheme.IconSprite(item.CornerIcon.Value),
                tintColor = new Color(Ink.r, Ink.g, Ink.b, 0.88f),
                scaleMode = ScaleMode.ScaleToFit,
                pickingMode = PickingMode.Ignore
            };
            if (item.TutorialType == "Blackout")
            {
                iconImg.style.width = 36;
                iconImg.style.height = 36;
                iconImg.style.marginBottom = 4;
            }
            else
            {
                iconImg.style.position = Position.Absolute;
                iconImg.style.right = 8;
                iconImg.style.top = 7;
                iconImg.style.width = 22;
                iconImg.style.height = 22;
            }
            box.Add(iconImg);
        }

        return box;
    }

    // ------------------------------------------------------------------------------------------- helpers
    private Button MakeTabButton(string text, out Label label, Action onClick)
    {
        var btn = new Button(onClick) { text = string.Empty };
        btn.style.flexGrow = 1;
        btn.style.flexBasis = 0;
        btn.style.height = 64;
        btn.style.borderTopLeftRadius = btn.style.borderTopRightRadius = btn.style.borderBottomLeftRadius = btn.style.borderBottomRightRadius = 21;
        btn.style.borderLeftWidth = btn.style.borderRightWidth = btn.style.borderTopWidth = btn.style.borderBottomWidth = 0;
        btn.style.paddingLeft = btn.style.paddingRight = btn.style.paddingTop = btn.style.paddingBottom = 0;
        btn.style.marginLeft = btn.style.marginRight = btn.style.marginTop = btn.style.marginBottom = 0;
        btn.style.alignItems = Align.Center;
        btn.style.justifyContent = Justify.Center;
        label = MakeLabel(text, 28f, InkSoft, true);
        btn.Add(label);
        return btn;
    }

    private static void ApplyTabStyle(Button btn, Label label, bool active)
    {
        btn.style.backgroundColor = active ? Card : Color.clear;
        label.style.color = active ? Ink : InkSoft;
    }

    private static string FormatPlayTime(long totalSeconds)
    {
        long mins = totalSeconds / 60L;
        long hours = mins / 60L;
        long remMins = mins % 60L;
        return hours > 0 ? $"{hours}h {remMins}m" : $"{remMins}m";
    }

    private void PlayEntrance()
    {
        float start = Time.unscaledTime;
        style.opacity = 0f;
        style.scale = new Scale(new Vector3(0.90f, 0.90f, 1f));
        schedule.Execute(() =>
        {
            float u = Mathf.Clamp01((Time.unscaledTime - start) / 0.22f);
            float s = Mathf.Lerp(0.90f, 1f, 1f - Mathf.Pow(1f - u, 3f));
            style.scale = new Scale(new Vector3(s, s, 1f));
            style.opacity = Mathf.Clamp01(u * 3f);
        }).Every(16).Until(() => Time.unscaledTime - start >= 0.25f || panel == null);
    }

    private static void Stretch(VisualElement el)
    {
        el.style.position = Position.Absolute;
        el.style.left = el.style.right = el.style.top = el.style.bottom = 0;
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

    private static void DrawTrophyIcon(Painter2D p, Rect r, Color color)
    {
        Vector2 c = r.center;
        float s = Mathf.Min(r.width, r.height) * 0.28f;
        p.strokeColor = color;
        p.fillColor = color;
        p.lineWidth = 4.5f;
        p.lineCap = LineCap.Round;
        p.lineJoin = LineJoin.Round;
        // 컵 몸통
        p.BeginPath();
        p.MoveTo(c + new Vector2(-s, -s * 0.85f));
        p.LineTo(c + new Vector2(s, -s * 0.85f));
        p.LineTo(c + new Vector2(s * 0.65f, s * 0.25f));
        p.LineTo(c + new Vector2(-s * 0.65f, s * 0.25f));
        p.ClosePath();
        p.Fill();
        // 손잡이
        p.BeginPath();
        p.MoveTo(c + new Vector2(-s, -s * 0.55f));
        p.LineTo(c + new Vector2(-s * 1.38f, -s * 0.35f));
        p.LineTo(c + new Vector2(-s * 0.82f, s * 0.05f));
        p.MoveTo(c + new Vector2(s, -s * 0.55f));
        p.LineTo(c + new Vector2(s * 1.38f, -s * 0.35f));
        p.LineTo(c + new Vector2(s * 0.82f, s * 0.05f));
        // 받침대
        p.MoveTo(c + new Vector2(0f, s * 0.25f));
        p.LineTo(c + new Vector2(0f, s * 0.85f));
        p.MoveTo(c + new Vector2(-s * 0.62f, s * 0.88f));
        p.LineTo(c + new Vector2(s * 0.62f, s * 0.88f));
        p.Stroke();
    }

    private static void DrawPortalSpiral(Painter2D p, Rect r)
    {
        Vector2 c = r.center + new Vector2(0f, -2f);
        float maxR = Mathf.Min(r.width, r.height) * 0.30f;
        p.strokeColor = PortalTile.PortalColor;
        p.lineWidth = 4.5f;
        p.lineCap = LineCap.Round;
        for (int arm = 0; arm < 2; arm++)
        {
            p.BeginPath();
            for (int k = 0; k <= 14; k++)
            {
                float u = k / 14f;
                float a = arm * Mathf.PI + u * 2.8f;
                float rad = maxR * (0.14f + 0.86f * u);
                Vector2 pt = c + new Vector2(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad);
                if (k == 0) p.MoveTo(pt);
                else p.LineTo(pt);
            }
            p.Stroke();
        }
    }
}
