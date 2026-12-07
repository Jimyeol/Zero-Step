using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// A2 소프트 클레이 테마의 스테이지 도움말 카드.
/// - 실제 게임과 같은 점토 타일·음각 슬롯·모서리 아이콘·마스코트 "제로"가 살아 움직이는 미니 보드 데모(60fps)
/// - 애니메이션 단계에 맞춰 실시간으로 바뀌는 단계 배너 + 클릭 가능한 단계 도트 + 다시 보기 버튼
/// - 한눈에 들어오는 핵심 규칙 카드(번호 배지 + 굵은 요약 + 짧은 설명)
/// - 설정창에서 열면 이전/다음 버튼과 페이지 표시로 잠금 해제된 모든 도움말을 책장 넘기듯 볼 수 있다.
/// </summary>
public sealed class ClayTutorialSheet : VisualElement
{
    public const string ElementName = "ClayTutorialSheet";

    public sealed class Data
    {
        public string TutorialType;
        public int StageIndex;
        public string Title;
        public string Description;
        public string InstructionText;
        public string ConfirmText;
        public bool OpenedFromSettings;
        public int PageIndex;
        public int PageCount;
        public Func<string, string> T;
        public Action OnClose;
        public Action OnConfirm;
        public Action OnPrevious;
        public Action OnNext;
        public Action OnClickSfx;
        public Action OnConfirmSfx;
        public Action OnCancelSfx;
    }

    // ------------------------------------------------------------------------------------------- palette
    private static readonly Color Paper = VisualTheme.Paper;
    private static readonly Color Card = new Color32(0xFB, 0xF8, 0xF3, 0xFF);
    private static readonly Color RuleBg = new Color32(0xF5, 0xF0, 0xE7, 0xFF);
    private static readonly Color Ink = VisualTheme.Ink;
    private static readonly Color InkBody = new Color32(0x55, 0x4F, 0x47, 0xFF);
    private static readonly Color InkSoft = VisualTheme.InkSoft;
    private static readonly Color Shade = VisualTheme.PaperShade;
    private static readonly Color TrayBorder = new Color32(0xE1, 0xD8, 0xCA, 0xFF);
    private static readonly Color Accent = VisualTheme.Accent;
    private static readonly Color AccentSoftBg = new Color32(0xF8, 0xE4, 0xDA, 0xFF);
    private static readonly Color SageReady = new Color32(0xB4, 0xD3, 0xA6, 0xFF);
    private static readonly Color SageStrong = new Color32(0x4E, 0x8F, 0x4A, 0xFF);
    private static readonly Color SageSoftBg = new Color32(0xE1, 0xEE, 0xDB, 0xFF);
    private static readonly Color StoneLocked = new Color32(0xD9, 0xD1, 0xC4, 0xFF);
    private static readonly Color DangerRed = new Color32(0xD9, 0x4E, 0x4E, 0xFF);
    private static readonly Color DangerBg = new Color32(0xFC, 0xE3, 0xE3, 0xFF);
    private static readonly Color IgniterAmber = new Color32(0xDE, 0x83, 0x2F, 0xFF);
    private static readonly Color PortalPurple = PortalTile.PortalColor;
    private static readonly Color PortalSoftBg = new Color32(0xEC, 0xE6, 0xFA, 0xFF);
    private static readonly Color TwinBlue = VisualTheme.LinkGroupColorForLabel("A");
    private static readonly Color TwinSoftBg = new Color32(0xDF, 0xEB, 0xFA, 0xFF);

    private static Texture2D cachedTileTex;
    private static Texture2D cachedSlotTex;
    private static Texture2D cachedRingTex;

    private static Texture2D TileTex => cachedTileTex != null ? cachedTileTex : (cachedTileTex = Resources.Load<Texture2D>("Sprites/Clay/clay_tile"));
    private static Texture2D SlotTex => cachedSlotTex != null ? cachedSlotTex : (cachedSlotTex = Resources.Load<Texture2D>("Sprites/Clay/clay_slot"));
    private static Texture2D RingTex => cachedRingTex != null ? cachedRingTex : (cachedRingTex = Resources.Load<Texture2D>("Sprites/Clay/clay_ring"));

    // ------------------------------------------------------------------------------------------- fields
    private Data data;
    private string normalizedType;
    private Color themeColor;
    private Color themeSoftBg;

    private readonly VisualElement cardBody;
    private readonly VisualElement headerSlot;
    private readonly VisualElement summarySlot;
    private readonly VisualElement demoSlot;
    private readonly VisualElement rulesSlot;
    private readonly VisualElement footerSlot;

    private HeroBadgeView heroBadge;
    private TutorialDemoBoard demoBoard;
    private IVisualElementScheduledItem popInTicker;
    private bool disposed;

    public ClayTutorialSheet(Data initialData)
    {
        name = ElementName;
        pickingMode = PickingMode.Position;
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

        // 팝업 안쪽 터치가 게임 보드로 새지 않도록 막는다.
        RegisterCallback<PointerDownEvent>(evt => evt.StopPropagation());
        RegisterCallback<ClickEvent>(evt => evt.StopPropagation());
        RegisterCallback<DetachFromPanelEvent>(_ => StopAnimations());

        headerSlot = new VisualElement();
        Add(headerSlot);

        var scroll = new ScrollView(ScrollViewMode.Vertical)
        {
            horizontalScrollerVisibility = ScrollerVisibility.Hidden,
            verticalScrollerVisibility = ScrollerVisibility.Hidden
        };
        scroll.style.flexGrow = 0;
        scroll.style.flexShrink = 1;
        scroll.style.marginTop = 6;
        Add(scroll);

        cardBody = new VisualElement();
        scroll.Add(cardBody);

        summarySlot = new VisualElement();
        demoSlot = new VisualElement();
        rulesSlot = new VisualElement();
        cardBody.Add(summarySlot);
        cardBody.Add(demoSlot);
        cardBody.Add(rulesSlot);

        footerSlot = new VisualElement();
        footerSlot.style.marginTop = 16;
        Add(footerSlot);

        SetData(initialData, slideDirection: 0, animateOpen: true);
    }

    public void SetData(Data nextData, int slideDirection = 0, bool animateOpen = false)
    {
        if (nextData == null)
            return;

        StopAnimations();
        disposed = false;
        data = nextData;
        normalizedType = NormalizeType(nextData.TutorialType);
        ResolveThemeColors(normalizedType, out themeColor, out themeSoftBg);

        RebuildHeader();
        RebuildSummary();
        RebuildDemo();
        RebuildRules();
        RebuildFooter();

        if (animateOpen)
            PlayEntranceAnimation();
        else if (slideDirection != 0)
            PlayPageSlideAnimation(slideDirection);
    }

    public void StopAnimations()
    {
        disposed = true;
        popInTicker?.Pause();
        popInTicker = null;
        heroBadge?.Stop();
        demoBoard?.Stop();
    }

    private string Tr(string key, string fallback = "")
    {
        if (data?.T != null && !string.IsNullOrEmpty(key))
        {
            string value = data.T(key);
            if (!string.IsNullOrEmpty(value) && value != key)
                return value;
        }
        return fallback;
    }

    // ------------------------------------------------------------------------------------------- header
    private void RebuildHeader()
    {
        headerSlot.Clear();
        var row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.alignItems = Align.Center;
        row.style.minHeight = 104;

        heroBadge = new HeroBadgeView(normalizedType);
        heroBadge.style.marginRight = 22;
        heroBadge.style.flexShrink = 0;
        row.Add(heroBadge);

        var titleCol = new VisualElement { pickingMode = PickingMode.Ignore };
        titleCol.style.flexGrow = 1;
        titleCol.style.flexShrink = 1;
        titleCol.style.justifyContent = Justify.Center;

        // 상단 카테고리 배지 ("새 타일 · 51판" / "기본 가이드" / "도움말 · 3 / 10")
        var pillRow = new VisualElement { pickingMode = PickingMode.Ignore };
        pillRow.style.flexDirection = FlexDirection.Row;
        pillRow.style.alignItems = Align.Center;
        pillRow.style.marginBottom = 6;

        var badgePill = new VisualElement { pickingMode = PickingMode.Ignore };
        badgePill.style.backgroundColor = themeSoftBg;
        badgePill.style.borderTopLeftRadius = badgePill.style.borderTopRightRadius = badgePill.style.borderBottomLeftRadius = badgePill.style.borderBottomRightRadius = 18;
        badgePill.style.paddingLeft = badgePill.style.paddingRight = 16;
        badgePill.style.paddingTop = badgePill.style.paddingBottom = 4;

        string badgeText = BuildCategoryBadgeText();
        var badgeLabel = MakeLabel(badgeText, 24f, themeColor, bold: true);
        badgeLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
        badgeLabel.style.whiteSpace = WhiteSpace.NoWrap;
        badgePill.Add(badgeLabel);
        pillRow.Add(badgePill);
        titleCol.Add(pillRow);

        var titleLabel = MakeLabel(data.Title ?? string.Empty, 48f, Ink, bold: true);
        titleLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
        titleLabel.style.whiteSpace = WhiteSpace.Normal;
        titleCol.Add(titleLabel);
        row.Add(titleCol);

        var closeBtn = new Button(() =>
        {
            data.OnCancelSfx?.Invoke();
            data.OnClose?.Invoke();
        }) { text = string.Empty };
        StyleClayButton(closeBtn, Shade, 44f, bevel: 7f);
        closeBtn.style.width = 88;
        closeBtn.style.height = 88;
        closeBtn.style.flexShrink = 0;
        closeBtn.style.marginLeft = 14;
        closeBtn.Add(new VectorIcon(VectorIconKind.Close, Ink, 38f));
        AddPress(closeBtn);
        row.Add(closeBtn);

        headerSlot.Add(row);
    }

    private string BuildCategoryBadgeText()
    {
        if (data.OpenedFromSettings && data.PageCount > 1)
        {
            string helpWord = Tr("tutorial_badge_guide", "도움말");
            return $"{helpWord}  ·  {data.PageIndex + 1} / {data.PageCount}";
        }
        if (normalizedType == "BasicPath")
            return Tr("tutorial_badge_basic", "기본 가이드");
        string newTile = Tr("tutorial_badge_new_tile", "새 타일 등장");
        if (data.StageIndex > 1)
        {
            string stageFmt = Tr("tutorial_badge_stage_fmt", "STAGE {n}").Replace("{n}", data.StageIndex.ToString());
            return $"{newTile}  ·  {stageFmt}";
        }
        return newTile;
    }

    // ------------------------------------------------------------------------------------------- summary
    private void RebuildSummary()
    {
        summarySlot.Clear();
        // 상단 중복 요약 문장을 숨기고 바로 애니메이션 데모와 아래 핵심 2~3줄로 단순화한다.
        summarySlot.style.display = DisplayStyle.None;
    }

    // ------------------------------------------------------------------------------------------- demo stage
    private void RebuildDemo()
    {
        demoSlot.Clear();
        demoSlot.style.marginTop = 10;
        demoBoard = new TutorialDemoBoard(normalizedType, themeColor, themeSoftBg, Tr, () => data.OnClickSfx?.Invoke());
        demoSlot.Add(demoBoard);
    }

    // ------------------------------------------------------------------------------------------- key rules
    private void RebuildRules()
    {
        rulesSlot.Clear();
        List<RuleItem> rules = ParseRules(data.InstructionText);
        if (rules.Count == 0)
        {
            rulesSlot.style.display = DisplayStyle.None;
            return;
        }
        rulesSlot.style.display = DisplayStyle.Flex;
        rulesSlot.style.marginTop = 14;

        var box = new VisualElement { pickingMode = PickingMode.Ignore };
        box.style.backgroundColor = RuleBg;
        box.style.borderTopLeftRadius = box.style.borderTopRightRadius = box.style.borderBottomLeftRadius = box.style.borderBottomRightRadius = 26;
        box.style.paddingLeft = 18;
        box.style.paddingRight = 20;
        box.style.paddingTop = 14;
        box.style.paddingBottom = 14;

        for (int i = 0; i < rules.Count; i++)
        {
            RuleItem rule = rules[i];
            bool hasDetail = !string.IsNullOrEmpty(rule.Detail);

            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = hasDetail ? Align.FlexStart : Align.Center;
            if (i < rules.Count - 1)
                row.style.marginBottom = 10;

            var numBadge = new VisualElement { pickingMode = PickingMode.Ignore };
            numBadge.style.width = 36;
            numBadge.style.height = 36;
            numBadge.style.borderTopLeftRadius = numBadge.style.borderTopRightRadius = numBadge.style.borderBottomLeftRadius = numBadge.style.borderBottomRightRadius = 18;
            numBadge.style.backgroundColor = i == 0 ? themeColor : (i == 1 ? Ink : InkSoft);
            numBadge.style.alignItems = Align.Center;
            numBadge.style.justifyContent = Justify.Center;
            numBadge.style.marginRight = 14;
            if (hasDetail)
                numBadge.style.marginTop = 2;
            numBadge.style.flexShrink = 0;
            numBadge.Add(MakeLabel((i + 1).ToString(), 21f, Color.white, bold: true));
            row.Add(numBadge);

            var textCol = new VisualElement { pickingMode = PickingMode.Ignore };
            textCol.style.flexGrow = 1;
            textCol.style.flexShrink = 1;

            var head = MakeLabel(rule.Headline, 30f, Ink, bold: true);
            head.style.unityTextAlign = TextAnchor.MiddleLeft;
            head.style.whiteSpace = WhiteSpace.Normal;
            textCol.Add(head);

            if (hasDetail)
            {
                var body = MakeLabel(rule.Detail, 25f, InkBody, bold: false);
                body.style.unityTextAlign = TextAnchor.MiddleLeft;
                body.style.whiteSpace = WhiteSpace.Normal;
                body.style.marginTop = 3;
                textCol.Add(body);
            }

            row.Add(textCol);
            box.Add(row);
        }

        rulesSlot.Add(box);
    }

    // ------------------------------------------------------------------------------------------- footer
    private void RebuildFooter()
    {
        footerSlot.Clear();
        var row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.alignItems = Align.Center;

        bool showNav = data.OpenedFromSettings && data.PageCount > 1;
        if (showNav)
        {
            var prevBtn = new Button(() =>
            {
                data.OnClickSfx?.Invoke();
                data.OnPrevious?.Invoke();
            }) { text = string.Empty };
            StyleClayButton(prevBtn, Shade, 34f, bevel: 8f);
            prevBtn.style.width = 110;
            prevBtn.style.height = 104;
            prevBtn.style.marginRight = 16;
            prevBtn.style.flexShrink = 0;
            prevBtn.Add(new VectorIcon(VectorIconKind.ChevronLeft, Ink, 42f));
            AddPress(prevBtn);
            row.Add(prevBtn);
        }

        string confirmText = !string.IsNullOrWhiteSpace(data.ConfirmText)
            ? data.ConfirmText
            : Tr("help_close_button", "확인");

        var confirmBtn = new Button(() =>
        {
            data.OnConfirmSfx?.Invoke();
            data.OnConfirm?.Invoke();
        }) { text = string.Empty };
        StyleClayButton(confirmBtn, Accent, 36f, bevel: 9f);
        confirmBtn.style.flexGrow = 1;
        confirmBtn.style.height = 106;
        confirmBtn.style.flexDirection = FlexDirection.Row;
        var checkIcon = new VectorIcon(VectorIconKind.Check, Color.white, 34f);
        checkIcon.style.marginRight = 12;
        confirmBtn.Add(checkIcon);
        var confirmLabel = MakeLabel(confirmText, 38f, Color.white, bold: true);
        confirmBtn.Add(confirmLabel);
        AddPress(confirmBtn);
        row.Add(confirmBtn);

        if (showNav)
        {
            var nextBtn = new Button(() =>
            {
                data.OnClickSfx?.Invoke();
                data.OnNext?.Invoke();
            }) { text = string.Empty };
            StyleClayButton(nextBtn, Shade, 34f, bevel: 8f);
            nextBtn.style.width = 110;
            nextBtn.style.height = 104;
            nextBtn.style.marginLeft = 16;
            nextBtn.style.flexShrink = 0;
            nextBtn.Add(new VectorIcon(VectorIconKind.ChevronRight, Ink, 42f));
            AddPress(nextBtn);
            row.Add(nextBtn);
        }

        footerSlot.Add(row);
    }

    // ------------------------------------------------------------------------------------------- transitions
    private void PlayEntranceAnimation()
    {
        float start = Time.unscaledTime;
        style.opacity = 0f;
        style.scale = new Scale(new Vector3(0.88f, 0.88f, 1f));
        style.translate = new Translate(0f, 24f);

        popInTicker = schedule.Execute(() =>
        {
            if (disposed)
            {
                popInTicker?.Pause();
                return;
            }
            float u = Mathf.Clamp01((Time.unscaledTime - start) / 0.24f);
            float s = Mathf.LerpUnclamped(0.88f, 1f, EaseOutBack(u));
            style.scale = new Scale(new Vector3(s, s, 1f));
            style.translate = new Translate(0f, (1f - EaseOutCubic(u)) * 24f);
            style.opacity = Mathf.Clamp01(u * 3.2f);
            if (u >= 1f)
            {
                style.scale = new Scale(Vector3.one);
                style.translate = new Translate(0f, 0f);
                style.opacity = 1f;
                popInTicker?.Pause();
            }
        }).Every(16);
    }

    private void PlayPageSlideAnimation(int direction)
    {
        float start = Time.unscaledTime;
        float startX = direction > 0 ? 44f : -44f;
        cardBody.style.opacity = 0.25f;
        cardBody.style.translate = new Translate(startX, 0f);
        popInTicker = schedule.Execute(() =>
        {
            if (disposed)
            {
                popInTicker?.Pause();
                return;
            }
            float u = Mathf.Clamp01((Time.unscaledTime - start) / 0.18f);
            float e = EaseOutCubic(u);
            cardBody.style.translate = new Translate(Mathf.Lerp(startX, 0f, e), 0f);
            cardBody.style.opacity = Mathf.Lerp(0.25f, 1f, e);
            if (u >= 1f)
            {
                cardBody.style.translate = new Translate(0f, 0f);
                cardBody.style.opacity = 1f;
                popInTicker?.Pause();
            }
        }).Every(16);
    }

    // ------------------------------------------------------------------------------------------- helpers
    private struct RuleItem
    {
        public string Headline;
        public string Detail;
    }

    private static List<RuleItem> ParseRules(string raw)
    {
        var list = new List<RuleItem>();
        if (string.IsNullOrWhiteSpace(raw))
            return list;

        string[] lines = raw.Replace("\r\n", "\n").Split('\n');
        RuleItem current = default;
        bool hasCurrent = false;
        for (int i = 0; i < lines.Length; i++)
        {
            string trimmed = lines[i].Trim();
            if (string.IsNullOrEmpty(trimmed))
                continue;

            bool isNumbered = trimmed.Length >= 3 && char.IsDigit(trimmed[0]) && trimmed[1] == '.';
            if (isNumbered)
            {
                if (hasCurrent)
                    list.Add(current);
                current = new RuleItem { Headline = trimmed.Substring(2).Trim(), Detail = string.Empty };
                hasCurrent = true;
            }
            else if (hasCurrent)
            {
                current.Detail = string.IsNullOrEmpty(current.Detail) ? trimmed : (current.Detail + " " + trimmed);
            }
            else
            {
                list.Add(new RuleItem { Headline = trimmed, Detail = string.Empty });
            }
        }
        if (hasCurrent)
            list.Add(current);
        return list;
    }

    private static string NormalizeType(string type)
    {
        if (string.IsNullOrWhiteSpace(type))
            return "BasicPath";
        switch (type.Trim().ToLowerInvariant())
        {
            case "shortcircuit": return "ShortCircuit";
            case "crossblast": return "CrossBlast";
            case "fixedknot": return "FixedKnot";
            case "twinlink": return "TwinLink";
            case "igniter": return "Igniter";
            case "blindcurtain": return "BlindCurtain";
            case "blackout": return "Blackout";
            case "charge": return "Charge";
            case "portal": return "Portal";
            default: return "BasicPath";
        }
    }

    private static void ResolveThemeColors(string type, out Color accent, out Color softBg)
    {
        switch (type)
        {
            case "ShortCircuit":
                accent = new Color32(0xC9, 0x6F, 0x32, 0xFF);
                softBg = new Color32(0xF8, 0xE6, 0xD6, 0xFF);
                break;
            case "CrossBlast":
                accent = Accent;
                softBg = AccentSoftBg;
                break;
            case "FixedKnot":
                accent = SageStrong;
                softBg = SageSoftBg;
                break;
            case "TwinLink":
                accent = TwinBlue;
                softBg = TwinSoftBg;
                break;
            case "Igniter":
                accent = IgniterAmber;
                softBg = new Color32(0xFB, 0xEB, 0xD4, 0xFF);
                break;
            case "BlindCurtain":
                accent = new Color32(0x6D, 0x65, 0x5B, 0xFF);
                softBg = new Color32(0xEB, 0xE5, 0xDC, 0xFF);
                break;
            case "Blackout":
                accent = new Color32(0x4A, 0x4E, 0x6B, 0xFF);
                softBg = new Color32(0xE4, 0xE5, 0xF1, 0xFF);
                break;
            case "Charge":
                accent = SageStrong;
                softBg = SageSoftBg;
                break;
            case "Portal":
                accent = PortalPurple;
                softBg = PortalSoftBg;
                break;
            default:
                accent = Accent;
                softBg = AccentSoftBg;
                break;
        }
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

    private static void StyleClayButton(VisualElement b, Color color, float radius, float bevel)
    {
        b.style.backgroundColor = color;
        b.style.borderTopLeftRadius = b.style.borderTopRightRadius = b.style.borderBottomLeftRadius = b.style.borderBottomRightRadius = radius;
        b.style.borderLeftWidth = b.style.borderRightWidth = b.style.borderTopWidth = 0;
        b.style.borderBottomWidth = bevel;
        b.style.borderBottomColor = Darker(color, 0.80f);
        b.style.paddingLeft = b.style.paddingRight = b.style.paddingTop = b.style.paddingBottom = 0;
        b.style.marginLeft = b.style.marginRight = b.style.marginTop = b.style.marginBottom = 0;
        b.style.alignItems = Align.Center;
        b.style.justifyContent = Justify.Center;
    }

    private static Color Darker(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);

    private static void AddPress(VisualElement b)
    {
        b.RegisterCallback<PointerDownEvent>(_ =>
        {
            b.style.scale = new Scale(new Vector3(0.94f, 0.94f, 1f));
            b.style.translate = new Translate(0f, 4f);
        }, TrickleDown.TrickleDown);
        void Release()
        {
            b.style.translate = new Translate(0f, 0f);
            b.style.scale = new Scale(new Vector3(1.04f, 1.04f, 1f));
            b.schedule.Execute(() => b.style.scale = new Scale(Vector3.one)).StartingIn(100);
        }
        b.RegisterCallback<PointerUpEvent>(_ => Release());
        b.RegisterCallback<PointerLeaveEvent>(_ =>
        {
            b.style.translate = new Translate(0f, 0f);
            b.style.scale = new Scale(Vector3.one);
        });
    }

    private static float EaseOutCubic(float t)
    {
        t = Mathf.Clamp01(t);
        float u = 1f - t;
        return 1f - u * u * u;
    }

    private static float EaseInOutCubic(float t)
    {
        t = Mathf.Clamp01(t);
        return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
    }

    private static float EaseOutBack(float t)
    {
        t = Mathf.Clamp01(t);
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }

    // ===========================================================================================
    // Hero Tile Badge (머리줄 왼쪽의 살아 있는 미니 타일 / 마스코트)
    // ===========================================================================================
    private sealed class HeroBadgeView : VisualElement
    {
        private readonly string type;
        private readonly VisualElement tileBox;
        private readonly Image cornerIcon;
        private readonly VisualElement zeroWrap;
        private readonly Image zeroFace;
        private readonly VisualElement vortexLayer;
        private readonly IVisualElementScheduledItem ticker;
        private float angle;

        public HeroBadgeView(string tutorialType)
        {
            type = tutorialType;
            pickingMode = PickingMode.Ignore;
            style.width = 96;
            style.height = 96;
            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;

            if (type == "BasicPath")
            {
                zeroWrap = new VisualElement { pickingMode = PickingMode.Ignore };
                zeroWrap.style.width = 92;
                zeroWrap.style.height = 92;
                var body = new Image { sprite = VisualTheme.ZeroBodySprite, tintColor = Accent, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
                zeroFace = new Image { sprite = VisualTheme.ZeroFaceSprite, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
                Stretch(body);
                Stretch(zeroFace);
                zeroWrap.Add(body);
                zeroWrap.Add(zeroFace);
                Add(zeroWrap);
            }
            else
            {
                tileBox = new VisualElement { pickingMode = PickingMode.Ignore };
                tileBox.style.width = 92;
                tileBox.style.height = 92;
                tileBox.style.alignItems = Align.Center;
                tileBox.style.justifyContent = Justify.Center;
                if (TileTex != null)
                    tileBox.style.backgroundImage = new StyleBackground(TileTex);
                tileBox.style.unityBackgroundImageTintColor = HeroTileColor(type);
                Add(tileBox);

                if (type == "TwinLink")
                {
                    var ring = new VisualElement { pickingMode = PickingMode.Ignore };
                    Stretch(ring);
                    if (RingTex != null)
                        ring.style.backgroundImage = new StyleBackground(RingTex);
                    ring.style.unityBackgroundImageTintColor = TwinBlue;
                    tileBox.Add(ring);

                    var letterDot = new VisualElement { pickingMode = PickingMode.Ignore };
                    letterDot.style.position = Position.Absolute;
                    letterDot.style.right = 7;
                    letterDot.style.bottom = 12;
                    letterDot.style.width = 28;
                    letterDot.style.height = 28;
                    letterDot.style.borderTopLeftRadius = letterDot.style.borderTopRightRadius = letterDot.style.borderBottomLeftRadius = letterDot.style.borderBottomRightRadius = 14;
                    letterDot.style.backgroundColor = TwinBlue;
                    letterDot.style.alignItems = Align.Center;
                    letterDot.style.justifyContent = Justify.Center;
                    letterDot.Add(MakeLabel("A", 18f, Color.white, bold: true));
                    tileBox.Add(letterDot);
                }

                if (type == "Portal")
                {
                    vortexLayer = new VisualElement { pickingMode = PickingMode.Ignore };
                    Stretch(vortexLayer);
                    vortexLayer.generateVisualContent += DrawHeroVortex;
                    tileBox.Add(vortexLayer);
                }

                string centerText = HeroCenterText(type);
                if (!string.IsNullOrEmpty(centerText))
                {
                    var num = MakeLabel(centerText, 44f, Ink, bold: true);
                    num.style.paddingBottom = 6;
                    tileBox.Add(num);
                }

                if (type == "Blackout")
                {
                    cornerIcon = new Image { sprite = VisualTheme.IconSprite(VisualTheme.Icon.Moon), tintColor = new Color(Ink.r, Ink.g, Ink.b, 0.88f), scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
                    cornerIcon.style.width = 44;
                    cornerIcon.style.height = 44;
                    cornerIcon.style.marginBottom = 6;
                    tileBox.Add(cornerIcon);
                }
                else if (TryHeroCornerIcon(type, out VisualTheme.Icon icon))
                {
                    cornerIcon = new Image { sprite = VisualTheme.IconSprite(icon), tintColor = new Color(Ink.r, Ink.g, Ink.b, 0.88f), scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
                    cornerIcon.style.position = Position.Absolute;
                    cornerIcon.style.right = 10;
                    cornerIcon.style.top = 9;
                    cornerIcon.style.width = 26;
                    cornerIcon.style.height = 26;
                    tileBox.Add(cornerIcon);
                }
            }

            ticker = schedule.Execute(Animate).Every(24);
        }

        public void Stop() => ticker?.Pause();

        private void Animate()
        {
            float t = Time.unscaledTime;
            if (zeroWrap != null)
            {
                float s = 1f + Mathf.Sin(t * 2.8f) * 0.045f;
                zeroWrap.style.scale = new Scale(new Vector3(1f / s, s, 1f));
                zeroWrap.style.rotate = new Rotate(Mathf.Sin(t * 1.4f) * 4.5f);
                float blinkPhase = Mathf.Repeat(t, 3.2f);
                float eyeY = blinkPhase > 3.06f ? Mathf.Abs(((blinkPhase - 3.06f) / 0.14f) * 2f - 1f) * 0.85f + 0.15f : 1f;
                zeroFace.style.scale = new Scale(new Vector3(1f, eyeY, 1f));
                return;
            }
            if (vortexLayer != null)
            {
                angle -= 150f * 0.024f;
                vortexLayer.MarkDirtyRepaint();
            }
            if (cornerIcon == null)
                return;

            switch (type)
            {
                case "ShortCircuit":
                {
                    float u = Mathf.Repeat(t / 1.25f, 1f);
                    float push = u < 0.35f ? Mathf.Sin(u / 0.35f * Mathf.PI * 0.5f) : 1f - EaseOutCubic((u - 0.35f) / 0.65f);
                    cornerIcon.style.translate = new Translate(push * 6f, 0f);
                    break;
                }
                case "CrossBlast":
                {
                    float u = Mathf.Repeat(t, 1.8f);
                    float b = Bump(u, 0f, 0.22f) + 0.5f * Bump(u, 0.28f, 0.2f);
                    cornerIcon.style.scale = new Scale(Vector3.one * (1f + 0.2f * b));
                    cornerIcon.style.rotate = new Rotate(Mathf.Sin(t * 28f) * 7f * b);
                    break;
                }
                case "FixedKnot":
                    cornerIcon.style.rotate = new Rotate(Mathf.Sin(t * 14f) * 10f);
                    break;
                case "TwinLink":
                    cornerIcon.style.scale = new Scale(Vector3.one * (1f + 0.1f * Mathf.Sin(t * 4f)));
                    break;
                case "Igniter":
                {
                    float u = Mathf.Repeat(t, 1.6f);
                    float f = Bump(u, 0f, 0.14f) + Bump(u, 0.2f, 0.14f);
                    cornerIcon.style.scale = new Scale(Vector3.one * (1f + 0.22f * f));
                    break;
                }
                case "BlindCurtain":
                {
                    float u = Mathf.Repeat(t, 2.8f);
                    float sy = u > 2.62f ? 1f - 0.8f * Bump(u - 2.62f, 0f, 0.18f) : 1f;
                    cornerIcon.style.scale = new Scale(new Vector3(1f, sy, 1f));
                    break;
                }
                case "Blackout":
                    cornerIcon.style.rotate = new Rotate(Mathf.Sin(t * 2.4f) * 9f);
                    break;
                case "Charge":
                {
                    float g = 0.5f + 0.5f * Mathf.Sin(t * 3.6f);
                    cornerIcon.style.scale = new Scale(Vector3.one * (1f + 0.14f * g));
                    break;
                }
            }
        }

        private void DrawHeroVortex(MeshGenerationContext mgc)
        {
            Rect r = vortexLayer.contentRect;
            if (r.width < 2f)
                return;
            DrawPortalSpiral(mgc.painter2D, new Vector2(r.center.x, r.center.y - 3f), r.width * 0.30f, angle, open: 1f, alpha: 0.95f);
        }

        private static Color HeroTileColor(string type) => type switch
        {
            "FixedKnot" => SageReady,
            "BlindCurtain" => VisualTheme.ClayHiddenColor,
            "Blackout" => VisualTheme.ClayHiddenColor,
            "Charge" => VisualTheme.ClayColorForCount(2),
            _ => VisualTheme.ClayColorForCount(1),
        };

        private static string HeroCenterText(string type) => type switch
        {
            "FixedKnot" => "1",
            "BlindCurtain" => "?",
            "Blackout" => string.Empty,
            "Portal" => string.Empty,
            "TwinLink" => "2",
            "Charge" => "2",
            _ => "1",
        };

        private static bool TryHeroCornerIcon(string type, out VisualTheme.Icon icon)
        {
            switch (type)
            {
                case "ShortCircuit": icon = VisualTheme.Icon.Arrow; return true;
                case "CrossBlast": icon = VisualTheme.Icon.Burst; return true;
                case "FixedKnot": icon = VisualTheme.Icon.Lock; return true;
                case "TwinLink": icon = VisualTheme.Icon.Link; return true;
                case "Igniter": icon = VisualTheme.Icon.Bolt; return true;
                case "BlindCurtain": icon = VisualTheme.Icon.EyeOff; return true;
                case "Charge": icon = VisualTheme.Icon.Plus; return true;
                default: icon = VisualTheme.Icon.Dot; return false;
            }
        }
    }

    // ===========================================================================================
    // Interactive 60fps Animated Mini-Board Demo
    // ===========================================================================================
    private sealed class TutorialDemoBoard : VisualElement
    {
        private const int StepCount = 4;
        private static readonly float[] StepDurations = { 1.20f, 1.50f, 1.60f, 1.85f };
        private static readonly float TotalDuration = StepDurations[0] + StepDurations[1] + StepDurations[2] + StepDurations[3];

        private readonly string type;
        private readonly Color accentColor;
        private readonly Color accentSoftBg;
        private readonly Func<string, string, string> tr;
        private readonly Action onClickSfx;

        private readonly VisualElement canvas;
        private readonly VisualElement underlayFx;
        private readonly VisualElement tileBgLayer;
        private readonly VisualElement midFx;
        private readonly VisualElement tileFgLayer;
        private readonly VisualElement zeroLayer;
        private readonly VisualElement overlayFx;
        private readonly VisualElement popupLayer;

        private readonly VisualElement zeroRoot;
        private readonly Image zeroBody;
        private readonly Image zeroFace;

        private readonly MiniTileView[] tiles;
        private readonly PopBadge[] popPool = new PopBadge[6];
        private readonly List<Crumb> crumbs = new List<Crumb>(24);

        private readonly VisualElement[] stepDotTracks = new VisualElement[StepCount];
        private readonly VisualElement[] stepDotFills = new VisualElement[StepCount];
        private readonly Label captionNumLabel;
        private readonly Label captionTextLabel;
        private readonly VisualElement captionPill;
        private readonly VisualElement replayIconWrap;

        private readonly int cols;
        private readonly int rows;
        private readonly float tileSize;
        private readonly float tileGap;
        private readonly float zeroSize;
        private readonly Vector2[] cellCenters;

        private IVisualElementScheduledItem ticker;
        private float elapsed;
        private int lastStep = -1;
        private float stepCaptionPopStart = -10f;
        private float replaySpinStart = -10f;
        private float lastTickUnscaled;
        private bool stopped;

        // Per-frame render snapshot passed to Painter2D underlay & overlay
        private readonly List<Vector2> pathPoints = new List<Vector2>(8);
        private Color pathColor = Accent;
        private readonly List<BeamSpec> beams = new List<BeamSpec>(6);
        private readonly List<RingSpec> rings = new List<RingSpec>(4);
        private readonly List<DashedBoxSpec> dashedBoxes = new List<DashedBoxSpec>(4);
        private bool drawTwinArc;
        private Vector2 twinFrom;
        private Vector2 twinTo;
        private float twinPulseT;
        private bool drawBlackoutWave;
        private Vector2 blackoutCenter;
        private float blackoutRadius;
        private float blackoutAlpha;
        private bool drawPortalOnCell;
        private Vector2 portalPos;
        private float portalRadius;
        private float portalAngle;
        private float portalOpen;
        private float portalAlpha;
        private bool drawReturnCurve;
        private Vector2 returnFrom;
        private Vector2 returnTo;
        private float returnAlpha;
        private bool drawTouchRing;
        private Vector2 touchRingPos;
        private float touchRingAlpha;
        private bool drawBlockedBar;
        private Vector2 blockedPos;
        private float blockedAlpha;
        private bool drawShortCircuitAllowArrow;
        private Vector2 allowArrowFrom;
        private Vector2 allowArrowTo;
        private float allowArrowAlpha;

        private struct BeamSpec
        {
            public Vector2 From;
            public Vector2 To;
            public float Progress;
            public float Alpha;
            public Color Color;
            public float Width;
        }

        private struct RingSpec
        {
            public Vector2 Center;
            public float Radius;
            public float Alpha;
            public Color Color;
            public float Width;
        }

        private struct DashedBoxSpec
        {
            public Vector2 Center;
            public float Size;
            public float Alpha;
        }

        private struct Crumb
        {
            public Vector2 Pos;
            public Vector2 Vel;
            public float Size;
            public float Age;
            public float Life;
            public Color Color;
        }

        public TutorialDemoBoard(string tutorialType, Color accent, Color softBg, Func<string, string, string> translate, Action clickSfx)
        {
            type = tutorialType;
            accentColor = accent;
            accentSoftBg = softBg;
            tr = translate;
            onClickSfx = clickSfx;

            ResolveGridSpec(type, out cols, out rows, out tileSize, out tileGap);
            int count = cols * rows;
            tiles = new MiniTileView[count];
            cellCenters = new Vector2[count];

            style.backgroundColor = Paper;
            style.borderTopLeftRadius = style.borderTopRightRadius = style.borderBottomLeftRadius = style.borderBottomRightRadius = 36;
            style.borderLeftWidth = style.borderRightWidth = style.borderTopWidth = style.borderBottomWidth = 3;
            style.borderLeftColor = style.borderRightColor = style.borderTopColor = style.borderBottomColor = TrayBorder;
            style.paddingLeft = style.paddingRight = 18;
            style.paddingTop = 14;
            style.paddingBottom = 18;
            style.overflow = Overflow.Hidden;

            // 데모 스테이지 캔버스 (배경 FX -> 타일 몸통 -> 경로·빔 -> 타일 숫자·아이콘 -> 제로 -> 상단 FX -> 배지)
            canvas = new VisualElement { pickingMode = PickingMode.Position };
            canvas.style.height = type == "CrossBlast" ? 344 : 318;
            canvas.style.width = Length.Percent(100);
            canvas.style.overflow = Overflow.Hidden;
            canvas.RegisterCallback<GeometryChangedEvent>(_ => ComputeCellCenters());
            Add(canvas);

            underlayFx = new VisualElement { pickingMode = PickingMode.Ignore };
            Stretch(underlayFx);
            underlayFx.generateVisualContent += DrawUnderlay;
            canvas.Add(underlayFx);

            tileBgLayer = new VisualElement { pickingMode = PickingMode.Ignore };
            Stretch(tileBgLayer);
            canvas.Add(tileBgLayer);

            midFx = new VisualElement { pickingMode = PickingMode.Ignore };
            Stretch(midFx);
            midFx.generateVisualContent += DrawMidFx;
            canvas.Add(midFx);

            tileFgLayer = new VisualElement { pickingMode = PickingMode.Ignore };
            Stretch(tileFgLayer);
            canvas.Add(tileFgLayer);

            for (int i = 0; i < count; i++)
            {
                tiles[i] = new MiniTileView(tileSize);
                tileBgLayer.Add(tiles[i].BgRoot);
                tileFgLayer.Add(tiles[i].FgRoot);
            }

            zeroLayer = new VisualElement { pickingMode = PickingMode.Ignore };
            Stretch(zeroLayer);
            canvas.Add(zeroLayer);

            overlayFx = new VisualElement { pickingMode = PickingMode.Ignore };
            Stretch(overlayFx);
            overlayFx.generateVisualContent += DrawOverlay;
            canvas.Add(overlayFx);

            zeroSize = Mathf.Clamp(tileSize * 0.56f, 48f, 66f);
            zeroRoot = new VisualElement { pickingMode = PickingMode.Ignore };
            zeroRoot.style.position = Position.Absolute;
            zeroRoot.style.width = zeroSize;
            zeroRoot.style.height = zeroSize;
            zeroBody = new Image { sprite = VisualTheme.ZeroBodySprite, tintColor = Accent, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            zeroFace = new Image { sprite = VisualTheme.ZeroFaceSprite, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            Stretch(zeroBody);
            Stretch(zeroFace);
            zeroRoot.Add(zeroBody);
            zeroRoot.Add(zeroFace);
            zeroLayer.Add(zeroRoot);

            popupLayer = new VisualElement { pickingMode = PickingMode.Ignore };
            Stretch(popupLayer);
            canvas.Add(popupLayer);

            for (int i = 0; i < popPool.Length; i++)
            {
                popPool[i] = new PopBadge();
                popupLayer.Add(popPool[i]);
            }

            // 오른쪽 위 다시 보기 버튼
            var replayBtn = new Button(() =>
            {
                onClickSfx?.Invoke();
                JumpToStep(0);
                replaySpinStart = Time.unscaledTime;
            }) { text = string.Empty };
            StyleClayButton(replayBtn, Card, 28f, bevel: 4f);
            replayBtn.style.position = Position.Absolute;
            replayBtn.style.right = 4;
            replayBtn.style.top = 2;
            replayBtn.style.width = 56;
            replayBtn.style.height = 56;
            replayIconWrap = new VectorIcon(VectorIconKind.Replay, InkSoft, 28f);
            replayBtn.Add(replayIconWrap);
            AddPress(replayBtn);
            canvas.Add(replayBtn);

            // 단계 진행 도트 (클릭해 원하는 단계로 점프)
            var dotsRow = new VisualElement();
            dotsRow.style.flexDirection = FlexDirection.Row;
            dotsRow.style.justifyContent = Justify.Center;
            dotsRow.style.alignItems = Align.Center;
            dotsRow.style.marginTop = 4;
            dotsRow.style.marginBottom = 12;

            for (int i = 0; i < StepCount; i++)
            {
                int capturedStep = i;
                var hitArea = new Button(() =>
                {
                    onClickSfx?.Invoke();
                    JumpToStep(capturedStep);
                }) { text = string.Empty };
                hitArea.style.backgroundColor = Color.clear;
                hitArea.style.borderLeftWidth = hitArea.style.borderRightWidth = hitArea.style.borderTopWidth = hitArea.style.borderBottomWidth = 0;
                hitArea.style.paddingLeft = hitArea.style.paddingRight = 6;
                hitArea.style.paddingTop = hitArea.style.paddingBottom = 8;
                hitArea.style.marginLeft = hitArea.style.marginRight = hitArea.style.marginTop = hitArea.style.marginBottom = 0;

                var track = new VisualElement { pickingMode = PickingMode.Ignore };
                track.style.height = 12;
                track.style.width = 16;
                track.style.borderTopLeftRadius = track.style.borderTopRightRadius = track.style.borderBottomLeftRadius = track.style.borderBottomRightRadius = 6;
                track.style.backgroundColor = Shade;
                track.style.overflow = Overflow.Hidden;

                var fill = new VisualElement { pickingMode = PickingMode.Ignore };
                fill.style.height = Length.Percent(100);
                fill.style.width = Length.Percent(0);
                fill.style.backgroundColor = accentColor;
                fill.style.borderTopLeftRadius = fill.style.borderTopRightRadius = fill.style.borderBottomLeftRadius = fill.style.borderBottomRightRadius = 6;
                track.Add(fill);
                hitArea.Add(track);
                dotsRow.Add(hitArea);

                stepDotTracks[i] = track;
                stepDotFills[i] = fill;
            }
            Add(dotsRow);

            // 실시간 단계 설명 알약 배너
            captionPill = new VisualElement { pickingMode = PickingMode.Ignore };
            captionPill.style.flexDirection = FlexDirection.Row;
            captionPill.style.alignItems = Align.Center;
            captionPill.style.backgroundColor = Card;
            captionPill.style.borderTopLeftRadius = captionPill.style.borderTopRightRadius = captionPill.style.borderBottomLeftRadius = captionPill.style.borderBottomRightRadius = 22;
            captionPill.style.borderBottomWidth = 4;
            captionPill.style.borderBottomColor = TrayBorder;
            captionPill.style.paddingLeft = 14;
            captionPill.style.paddingRight = 18;
            captionPill.style.paddingTop = 10;
            captionPill.style.paddingBottom = 10;
            captionPill.style.minHeight = 60;

            var numCircle = new VisualElement { pickingMode = PickingMode.Ignore };
            numCircle.style.width = 36;
            numCircle.style.height = 36;
            numCircle.style.borderTopLeftRadius = numCircle.style.borderTopRightRadius = numCircle.style.borderBottomLeftRadius = numCircle.style.borderBottomRightRadius = 18;
            numCircle.style.backgroundColor = accentColor;
            numCircle.style.alignItems = Align.Center;
            numCircle.style.justifyContent = Justify.Center;
            numCircle.style.marginRight = 12;
            numCircle.style.flexShrink = 0;
            captionNumLabel = MakeLabel("1", 21f, Color.white, bold: true);
            numCircle.Add(captionNumLabel);
            captionPill.Add(numCircle);

            captionTextLabel = MakeLabel(string.Empty, 27f, Ink, bold: true);
            captionTextLabel.style.flexGrow = 1;
            captionTextLabel.style.flexShrink = 1;
            captionTextLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
            captionTextLabel.style.whiteSpace = WhiteSpace.Normal;
            captionPill.Add(captionTextLabel);
            Add(captionPill);

            ComputeCellCenters();
            lastTickUnscaled = Time.unscaledTime;
            EvaluateFrame(0f);
            ticker = schedule.Execute(Tick).Every(16);
        }

        public void Stop()
        {
            stopped = true;
            ticker?.Pause();
            ticker = null;
        }

        private void JumpToStep(int stepIndex)
        {
            stepIndex = Mathf.Clamp(stepIndex, 0, StepCount - 1);
            float t = 0f;
            for (int i = 0; i < stepIndex; i++)
                t += StepDurations[i];
            elapsed = t + 0.001f;
            lastStep = -1;
            crumbs.Clear();
            EvaluateFrame(0f);
        }

        private void ComputeCellCenters()
        {
            float w = canvas.contentRect.width;
            float h = canvas.contentRect.height;
            if (float.IsNaN(w) || w < 10f) w = 840f;
            if (float.IsNaN(h) || h < 10f) h = type == "CrossBlast" ? 344f : 318f;

            float gridW = cols * tileSize + (cols - 1) * tileGap;
            float gridH = rows * tileSize + (rows - 1) * tileGap;
            float startX = (w - gridW) * 0.5f + tileSize * 0.5f;
            // 제로가 맨 윗줄 타일 위에 걸터앉을 여유를 살짝 둔다.
            float verticalBias = type == "CrossBlast" ? 4f : 14f;
            float startY = (h - gridH) * 0.5f + tileSize * 0.5f + verticalBias;

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int idx = r * cols + c;
                    Vector2 pos = new Vector2(startX + c * (tileSize + tileGap), startY + r * (tileSize + tileGap));
                    cellCenters[idx] = pos;
                    tiles[idx].SetCenter(pos);
                }
            }
        }

        private static void ResolveGridSpec(string tutorialType, out int cols, out int rows, out float size, out float gap)
        {
            switch (tutorialType)
            {
                case "BasicPath":
                case "TwinLink":
                case "BlindCurtain":
                    cols = 3; rows = 1; size = 118f; gap = 36f;
                    break;
                case "ShortCircuit":
                case "FixedKnot":
                    cols = 2; rows = 2; size = 110f; gap = 26f;
                    break;
                case "Igniter":
                case "Blackout":
                case "Charge":
                case "Portal":
                    cols = 3; rows = 2; size = 104f; gap = 22f;
                    break;
                case "CrossBlast":
                default:
                    cols = 3; rows = 3; size = 86f; gap = 14f;
                    break;
            }
        }

        private void Tick()
        {
            if (stopped)
                return;
            float now = Time.unscaledTime;
            float dt = Mathf.Clamp(now - lastTickUnscaled, 0f, 0.05f);
            lastTickUnscaled = now;
            elapsed += dt;
            if (elapsed >= TotalDuration)
            {
                elapsed -= TotalDuration;
                lastStep = -1;
                crumbs.Clear();
            }
            EvaluateFrame(dt);
        }

        private void EvaluateFrame(float dt)
        {
            ResolveStep(elapsed, out int step, out float u);

            if (step != lastStep)
            {
                lastStep = step;
                stepCaptionPopStart = Time.unscaledTime;
                OnStepEntered(step);
                UpdateCaptionText(step);
            }

            UpdateStepDots(step, u);
            UpdateCaptionAnimation();
            UpdateReplaySpin();
            UpdateCrumbs(dt);
            ResetTransientFx();

            switch (type)
            {
                case "BasicPath": EvalBasicPath(step, u); break;
                case "ShortCircuit": EvalShortCircuit(step, u); break;
                case "CrossBlast": EvalCrossBlast(step, u); break;
                case "FixedKnot": EvalFixedKnot(step, u); break;
                case "TwinLink": EvalTwinLink(step, u); break;
                case "Igniter": EvalIgniter(step, u); break;
                case "BlindCurtain": EvalBlindCurtain(step, u); break;
                case "Blackout": EvalBlackout(step, u); break;
                case "Charge": EvalCharge(step, u); break;
                case "Portal": EvalPortal(step, u); break;
                default: EvalBasicPath(step, u); break;
            }

            underlayFx.MarkDirtyRepaint();
            midFx.MarkDirtyRepaint();
            overlayFx.MarkDirtyRepaint();
        }

        private static void ResolveStep(float t, out int step, out float u)
        {
            float acc = 0f;
            for (int i = 0; i < StepCount; i++)
            {
                float d = StepDurations[i];
                if (t < acc + d || i == StepCount - 1)
                {
                    step = i;
                    u = Mathf.Clamp01((t - acc) / d);
                    return;
                }
                acc += d;
            }
            step = 0;
            u = 0f;
        }

        private void ResetTransientFx()
        {
            pathPoints.Clear();
            pathColor = Accent;
            beams.Clear();
            rings.Clear();
            dashedBoxes.Clear();
            drawTwinArc = false;
            drawBlackoutWave = false;
            drawPortalOnCell = false;
            drawReturnCurve = false;
            drawTouchRing = false;
            drawBlockedBar = false;
            drawShortCircuitAllowArrow = false;
            for (int i = 0; i < popPool.Length; i++)
                popPool[i].Hide();
            for (int i = 0; i < tiles.Length; i++)
                tiles[i].ResetPerFrameTransforms();
        }

        private void SpawnCrumbs(int cellIdx, Color color, int count = 7)
        {
            if (cellIdx < 0 || cellIdx >= cellCenters.Length)
                return;
            Vector2 c = cellCenters[cellIdx];
            for (int i = 0; i < count; i++)
            {
                float a = (i / (float)count) * Mathf.PI * 2f + ((i * 37) % 10) * 0.05f;
                float spd = 85f + ((i * 53) % 70);
                crumbs.Add(new Crumb
                {
                    Pos = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 12f,
                    Vel = new Vector2(Mathf.Cos(a) * spd, Mathf.Sin(a) * spd - 55f),
                    Size = 9f + (i % 3) * 3f,
                    Age = 0f,
                    Life = 0.42f + (i % 3) * 0.08f,
                    Color = color
                });
            }
        }

        private void UpdateCrumbs(float dt)
        {
            if (dt <= 0f || crumbs.Count == 0)
                return;
            for (int i = crumbs.Count - 1; i >= 0; i--)
            {
                Crumb c = crumbs[i];
                c.Age += dt;
                if (c.Age >= c.Life)
                {
                    crumbs.RemoveAt(i);
                    continue;
                }
                c.Vel.y += 320f * dt;
                c.Pos += c.Vel * dt;
                crumbs[i] = c;
            }
        }

        private void OnStepEntered(int step)
        {
            if (GameplayFeedback.Intensity <= 0f)
                return;
            switch (type)
            {
                case "BasicPath":
                    if (step == 1) SpawnCrumbs(0, VisualTheme.ClayColorForCount(1));
                    if (step == 2) SpawnCrumbs(1, VisualTheme.ClayColorForCount(2), 5);
                    if (step == 3)
                    {
                        SpawnCrumbs(2, VisualTheme.ClayColorForCount(1));
                        SpawnCrumbs(1, Accent, 10);
                    }
                    break;
                case "ShortCircuit":
                    if (step == 1) SpawnCrumbs(2, VisualTheme.ClayColorForCount(2), 5);
                    if (step == 3) SpawnCrumbs(3, VisualTheme.ClayColorForCount(1));
                    break;
                case "CrossBlast":
                    if (step == 1) SpawnCrumbs(4, VisualTheme.ClayColorForCount(1));
                    if (step == 2)
                    {
                        SpawnCrumbs(1, VisualTheme.ClayColorForCount(2), 5);
                        SpawnCrumbs(3, VisualTheme.ClayColorForCount(2), 5);
                        SpawnCrumbs(7, VisualTheme.ClayColorForCount(2), 5);
                    }
                    break;
                case "FixedKnot":
                    if (step == 1) SpawnCrumbs(2, VisualTheme.ClayColorForCount(1), 5);
                    if (step == 2) SpawnCrumbs(0, VisualTheme.ClayColorForCount(1), 5);
                    if (step == 3)
                    {
                        SpawnCrumbs(1, VisualTheme.ClayColorForCount(1), 5);
                        SpawnCrumbs(3, SageReady, 9);
                    }
                    break;
                case "TwinLink":
                    if (step == 2)
                    {
                        SpawnCrumbs(0, TwinBlue, 6);
                        SpawnCrumbs(2, TwinBlue, 6);
                    }
                    if (step == 3)
                    {
                        SpawnCrumbs(1, VisualTheme.ClayColorForCount(1), 5);
                        SpawnCrumbs(0, TwinBlue, 7);
                        SpawnCrumbs(2, TwinBlue, 7);
                    }
                    break;
                case "Igniter":
                    if (step == 1) SpawnCrumbs(3, VisualTheme.ClayColorForCount(1), 5);
                    if (step == 2)
                    {
                        SpawnCrumbs(1, IgniterAmber, 6);
                        SpawnCrumbs(5, IgniterAmber, 6);
                    }
                    if (step == 3) SpawnCrumbs(4, VisualTheme.ClayColorForCount(1), 5);
                    break;
                case "BlindCurtain":
                    if (step == 1) SpawnCrumbs(0, VisualTheme.ClayColorForCount(1), 5);
                    if (step == 2) SpawnCrumbs(1, VisualTheme.ClayHiddenColor, 6);
                    if (step == 3)
                    {
                        SpawnCrumbs(2, VisualTheme.ClayColorForCount(1), 5);
                        SpawnCrumbs(1, Accent, 8);
                    }
                    break;
                case "Blackout":
                    if (step == 1) SpawnCrumbs(3, VisualTheme.ClayColorForCount(1), 5);
                    if (step == 3) SpawnCrumbs(4, VisualTheme.ClayHiddenColor, 6);
                    break;
                case "Charge":
                    if (step == 1) SpawnCrumbs(3, VisualTheme.ClayColorForCount(1), 5);
                    if (step == 2)
                    {
                        SpawnCrumbs(4, VisualTheme.ClayColorForCount(1), 5);
                        SpawnCrumbs(1, SageReady, 7);
                    }
                    break;
                case "Portal":
                    if (step == 1) SpawnCrumbs(3, VisualTheme.ClayColorForCount(1), 5);
                    if (step == 2) SpawnCrumbs(4, PortalPurple, 8);
                    if (step == 3) SpawnCrumbs(4, PortalPurple, 10);
                    break;
            }
        }

        private void UpdateStepDots(int step, float u)
        {
            for (int i = 0; i < StepCount; i++)
            {
                bool active = i == step;
                bool passed = i < step;
                stepDotTracks[i].style.width = active ? 46 : 14;
                stepDotFills[i].style.width = Length.Percent(active ? u * 100f : (passed ? 100f : 0f));
                stepDotFills[i].style.backgroundColor = active ? accentColor : Darker(Shade, 0.86f);
            }
        }

        private void UpdateCaptionText(int step)
        {
            captionNumLabel.text = (step + 1).ToString();
            captionTextLabel.text = ResolveStepCaption(type, step);
        }

        private void UpdateCaptionAnimation()
        {
            float age = Time.unscaledTime - stepCaptionPopStart;
            float u = Mathf.Clamp01(age / 0.18f);
            float y = (1f - EaseOutCubic(u)) * 8f;
            captionPill.style.translate = new Translate(0f, y);
            captionPill.style.opacity = Mathf.Lerp(0.45f, 1f, u);
        }

        private void UpdateReplaySpin()
        {
            float age = Time.unscaledTime - replaySpinStart;
            if (age >= 0f && age < 0.36f)
            {
                float u = EaseOutCubic(age / 0.36f);
                replayIconWrap.style.rotate = new Rotate(-360f * u);
            }
            else
            {
                replayIconWrap.style.rotate = new Rotate(0f);
            }
        }

        // --------------------------------------------------------------------------------------- Zero placement helpers
        private void PlaceZeroIdle(int cellIdx, float t, float alpha = 1f)
        {
            Vector2 pos = ZeroPerchForCell(cellIdx);
            float breathe = Mathf.Sin(t * 3.2f) * 0.045f;
            ApplyZeroTransform(pos, 1f - breathe * 0.5f, 1f + breathe, 0f, alpha);
        }

        private void PlaceZeroHop(int fromCell, int toCell, float hopT, float t, bool showTouch = true)
        {
            float k = Mathf.Clamp01(hopT);
            float eased = EaseInOutCubic(k);
            Vector2 from = ZeroPerchForCell(fromCell);
            Vector2 to = ZeroPerchForCell(toCell);
            Vector2 pos = Vector2.Lerp(from, to, eased);
            float arc = Mathf.Sin(k * Mathf.PI);
            pos.y -= arc * tileSize * 0.34f;

            float sx = 1f - arc * 0.16f;
            float sy = 1f + arc * 0.18f;
            if (k >= 1f)
            {
                float breathe = Mathf.Sin(t * 3.2f) * 0.04f;
                sx = 1f - breathe * 0.5f;
                sy = 1f + breathe;
            }
            ApplyZeroTransform(pos, sx, sy, 0f, 1f);

            if (showTouch && k > 0.02f && k < 0.96f)
            {
                drawTouchRing = true;
                touchRingPos = Vector2.Lerp(cellCenters[fromCell], cellCenters[toCell], eased);
                touchRingAlpha = Mathf.Sin(k * Mathf.PI) * 0.85f;
            }
        }

        private void PlaceZeroBonk(int fromCell, int blockedCell, float u)
        {
            Vector2 from = ZeroPerchForCell(fromCell);
            Vector2 blocked = ZeroPerchForCell(blockedCell);
            Vector2 mid = Vector2.Lerp(from, blocked, 0.42f);
            Vector2 pos;
            float sx = 1f, sy = 1f, rot = 0f;
            if (u < 0.28f)
            {
                float k = EaseOutCubic(u / 0.28f);
                pos = Vector2.Lerp(from, mid, k);
                pos.y -= Mathf.Sin(k * Mathf.PI) * 14f;
            }
            else if (u < 0.55f)
            {
                float k = (u - 0.28f) / 0.27f;
                pos = Vector2.Lerp(mid, from, EaseOutBack(k));
                sx = 1f + Mathf.Sin(k * Mathf.PI) * 0.18f;
                sy = 1f - Mathf.Sin(k * Mathf.PI) * 0.14f;
                rot = Mathf.Sin(k * Mathf.PI * 3f) * 12f;
            }
            else
            {
                float k = (u - 0.55f) / 0.45f;
                pos = from + new Vector2(Mathf.Sin(k * Mathf.PI * 4f) * 6f * (1f - k), 0f);
                rot = Mathf.Sin(k * Mathf.PI * 4f) * 8f * (1f - k);
            }
            ApplyZeroTransform(pos, sx, sy, rot, 1f);
        }

        private void PlaceZeroCheer(int cellIdx, float u)
        {
            Vector2 basePos = ZeroPerchForCell(cellIdx);
            float jump = Mathf.Abs(Mathf.Sin(Mathf.Min(u * 1.6f, 1f) * Mathf.PI));
            Vector2 pos = basePos + new Vector2(0f, -jump * tileSize * 0.45f);
            float spin = Mathf.Clamp01(u * 1.6f) * 360f;
            ApplyZeroTransform(pos, 1f - jump * 0.08f, 1f + jump * 0.14f, spin, 1f);
        }

        private Vector2 ZeroPerchForCell(int cellIdx)
        {
            Vector2 c = cellCenters[Mathf.Clamp(cellIdx, 0, cellCenters.Length - 1)];
            return new Vector2(c.x, c.y - tileSize * 0.46f);
        }

        private void ApplyZeroTransform(Vector2 center, float sx, float sy, float rotDeg, float alpha)
        {
            zeroRoot.style.left = center.x - zeroSize * 0.5f;
            zeroRoot.style.top = center.y - zeroSize * 0.5f;
            zeroRoot.style.scale = new Scale(new Vector3(sx, sy, 1f));
            zeroRoot.style.rotate = new Rotate(rotDeg);
            zeroRoot.style.opacity = alpha;

            float blink = Mathf.Repeat(Time.unscaledTime, 3.4f);
            float eyeY = blink > 3.26f ? Mathf.Abs(((blink - 3.26f) / 0.14f) * 2f - 1f) * 0.85f + 0.15f : 1f;
            zeroFace.style.scale = new Scale(new Vector3(1f, eyeY, 1f));
        }

        private void ShowPop(int slot, Vector2 pos, string text, Color bg, Color fg, float u, float floatDist = 32f)
        {
            if (slot < 0 || slot >= popPool.Length)
                return;
            popPool[slot].Show(pos, text, bg, fg, u, floatDist);
        }

        private static void ApplySquash(MiniTileView tile, float u, float amount = 0.14f)
        {
            if (u < 0f || u > 0.35f)
                return;
            float k = Mathf.Sin((u / 0.35f) * Mathf.PI) * amount;
            tile.SetScale(1f + k, 1f - k);
        }

        private static void ApplyPopIn(MiniTileView tile, float u)
        {
            float k = Mathf.Clamp01(u / 0.32f);
            float s = EaseOutBack(k);
            tile.SetScale(s, s);
            tile.SetOpacity(Mathf.Clamp01(k * 3f));
        }

        // =======================================================================================
        // 10 Scenario Choreographies
        // =======================================================================================

        // 1) 기본 플레이 방법: [1] - [2] - [1]
        private void EvalBasicPath(int step, float u)
        {
            float now = Time.unscaledTime;
            float hop = Mathf.Clamp01(u / 0.34f);

            if (step == 0)
            {
                tiles[0].SetCount(1);
                tiles[1].SetCount(2);
                tiles[2].SetCount(1);
                tiles[0].SetRing(Accent, 0.55f + 0.35f * Mathf.Sin(now * 6f));
                PlaceZeroIdle(0, now);

                // 부드러운 드래그 예고 표시
                float hintT = Mathf.Repeat(u * 1.4f, 1f);
                drawTouchRing = true;
                touchRingPos = Vector2.Lerp(cellCenters[0], cellCenters[1], EaseInOutCubic(hintT));
                touchRingAlpha = Mathf.Sin(hintT * Mathf.PI) * 0.65f;
                rings.Add(new RingSpec { Center = cellCenters[0], Radius = tileSize * (0.48f + 0.10f * Mathf.Sin(now * 5f)), Alpha = 0.45f, Color = Accent, Width = 4f });
            }
            else if (step == 1)
            {
                bool leftDropped = hop >= 0.45f;
                tiles[0].SetCount(leftDropped ? 0 : 1);
                tiles[1].SetCount(2);
                tiles[2].SetCount(1);
                if (leftDropped)
                {
                    ApplySquash(tiles[0], u - 0.15f);
                    ShowPop(0, cellCenters[0] + new Vector2(0, -tileSize * 0.44f), "-1", Accent, Color.white, Mathf.Clamp01((u - 0.15f) / 0.7f), floatDist: 22f);
                }
                pathPoints.Add(cellCenters[0]);
                pathPoints.Add(Vector2.Lerp(cellCenters[0], cellCenters[1], EaseInOutCubic(hop)));
                PlaceZeroHop(0, 1, hop, now);
            }
            else if (step == 2)
            {
                bool centerDropped = hop >= 0.45f;
                tiles[0].SetCount(0);
                tiles[1].SetCount(centerDropped ? 1 : 2);
                tiles[2].SetCount(1);
                if (centerDropped)
                {
                    ApplySquash(tiles[1], u - 0.15f);
                    ShowPop(0, cellCenters[1] + new Vector2(0, -tileSize * 0.44f), "-1", Accent, Color.white, Mathf.Clamp01((u - 0.15f) / 0.7f), floatDist: 22f);
                }
                pathPoints.Add(cellCenters[0]);
                pathPoints.Add(cellCenters[1]);
                pathPoints.Add(Vector2.Lerp(cellCenters[1], cellCenters[2], EaseInOutCubic(hop)));
                PlaceZeroHop(1, 2, hop, now);
            }
            else
            {
                bool rightDropped = hop >= 0.45f;
                bool cleared = u >= 0.42f;
                tiles[0].SetCount(0);
                tiles[1].SetCount(cleared ? 0 : 1);
                tiles[2].SetCount(rightDropped ? 0 : 1);
                if (rightDropped && !cleared)
                    ShowPop(0, cellCenters[2] + new Vector2(0, -tileSize * 0.44f), "-1", Accent, Color.white, Mathf.Clamp01((u - 0.15f) / 0.45f), floatDist: 20f);

                if (!cleared)
                {
                    pathPoints.Add(cellCenters[1]);
                    pathPoints.Add(Vector2.Lerp(cellCenters[2], cellCenters[1], EaseInOutCubic(hop)));
                    PlaceZeroHop(2, 1, hop, now);
                }
                else
                {
                    float cu = Mathf.Clamp01((u - 0.42f) / 0.58f);
                    rings.Add(new RingSpec { Center = cellCenters[1], Radius = tileSize * (0.35f + cu * 0.75f), Alpha = (1f - cu) * 0.85f, Color = Accent, Width = 6f });
                    PlaceZeroCheer(1, cu);
                    ShowPop(1, cellCenters[1] + new Vector2(0, 10), tr("clear_card_title", "클리어!"), Accent, Color.white, cu, floatDist: 18f);
                }
            }
        }

        // 2) 한방향 타일 (2x2: 0=TL[1], 1=TR[1], 2=BL[2→], 3=BR[1])
        private void EvalShortCircuit(int step, float u)
        {
            float now = Time.unscaledTime;
            float hop = Mathf.Clamp01(u / 0.34f);

            int blCount = step == 0 ? 2 : (step == 1 && hop < 0.45f ? 2 : 1);
            int brCount = step < 3 ? 1 : (hop < 0.45f ? 1 : 0);

            tiles[0].SetCount(1);
            tiles[1].SetCount(1);
            tiles[2].SetCount(blCount);
            tiles[2].SetCornerIcon(VisualTheme.Icon.Arrow, 0f, flowX: Mathf.Sin(now * 5f) * 4f);
            tiles[3].SetCount(brCount);

            if (step == 0)
            {
                tiles[2].SetRing(accentColor, 0.55f + 0.35f * Mathf.Sin(now * 6f));
                PlaceZeroIdle(2, now);
                allowArrowFrom = cellCenters[2] + new Vector2(tileSize * 0.25f, 0f);
                allowArrowTo = cellCenters[3] - new Vector2(tileSize * 0.25f, 0f);
                allowArrowAlpha = 0.55f + 0.4f * Mathf.Sin(now * 6f);
                drawShortCircuitAllowArrow = true;
            }
            else if (step == 1)
            {
                pathColor = accentColor;
                pathPoints.Add(cellCenters[2]);
                pathPoints.Add(Vector2.Lerp(cellCenters[2], cellCenters[3], EaseInOutCubic(hop)));
                PlaceZeroHop(2, 3, hop, now);
                if (hop >= 0.45f)
                {
                    ApplySquash(tiles[2], u - 0.15f);
                    ShowPop(0, cellCenters[2] + new Vector2(-tileSize * 0.62f, -6f), "-1", accentColor, Color.white, Mathf.Clamp01((u - 0.15f) / 0.65f), floatDist: 18f);
                }
            }
            else if (step == 2)
            {
                // 화살표 앞쪽(오른쪽)에서 거꾸로 진입 시도 → 튕겨나며 빨간 X!
                PlaceZeroBonk(3, 2, u);
                if (u > 0.18f)
                {
                    float bu = Mathf.Clamp01((u - 0.18f) / 0.75f);
                    drawBlockedBar = true;
                    blockedPos = (cellCenters[2] + cellCenters[3]) * 0.5f;
                    blockedAlpha = Mathf.Clamp01(bu * 3.5f);
                    ShowPop(0, blockedPos + new Vector2(0, -34f), "✕", DangerRed, Color.white, bu, floatDist: 14f);
                }
            }
            else
            {
                // 위로 돌아서 다른 방향에서 들어갈 수 있음을 안내
                pathColor = SageStrong;
                pathPoints.Add(cellCenters[3]);
                pathPoints.Add(Vector2.Lerp(cellCenters[3], cellCenters[1], EaseInOutCubic(hop)));
                PlaceZeroHop(3, 1, hop, now);
                if (hop >= 0.45f)
                    ApplySquash(tiles[3], u - 0.15f);
                if (u > 0.35f)
                {
                    float au = Mathf.Clamp01((u - 0.35f) / 0.65f);
                    drawReturnCurve = true;
                    returnFrom = cellCenters[0];
                    returnTo = cellCenters[2];
                    returnAlpha = au * 0.9f;
                    ShowPop(1, (cellCenters[0] + cellCenters[2]) * 0.5f + new Vector2(-tileSize * 0.66f, 0f), "OK ✓", SageStrong, Color.white, au, floatDist: 8f);
                }
            }
        }

        // 3) 십자폭발 타일 (3x3: 1=Top, 3=Left, 4=Center[Burst], 5=Right[Dest], 7=Bottom)
        private void EvalCrossBlast(int step, float u)
        {
            float now = Time.unscaledTime;
            float hop = Mathf.Clamp01(u / 0.34f);

            for (int i = 0; i < 9; i++)
                tiles[i].SetHiddenEmpty();

            bool centerLeft = step >= 2 || (step == 1 && hop >= 0.42f);
            bool hit = step >= 2 && (step > 2 || u >= 0.18f);

            tiles[1].SetCount(hit ? 1 : 2);
            tiles[3].SetCount(hit ? 1 : 2);
            tiles[4].SetCount(centerLeft ? 0 : 1);
            if (!centerLeft)
                tiles[4].SetCornerIcon(VisualTheme.Icon.Burst, 0f, scaleOverride: 1f + 0.16f * Mathf.Abs(Mathf.Sin(now * 5f)));
            tiles[5].SetCount(2); // 들어간 칸은 항상 2 유지!
            tiles[7].SetCount(hit ? 1 : 2);

            if (step == 0)
            {
                tiles[4].SetRing(Accent, 0.5f + 0.35f * Mathf.Sin(now * 6f));
                PlaceZeroIdle(4, now);
                // 십자 방향 예고 틱
                float p = 0.25f + 0.18f * Mathf.Sin(now * 5f);
                beams.Add(new BeamSpec { From = cellCenters[4], To = cellCenters[1], Progress = p, Alpha = 0.35f, Color = Accent, Width = 8f });
                beams.Add(new BeamSpec { From = cellCenters[4], To = cellCenters[3], Progress = p, Alpha = 0.35f, Color = Accent, Width = 8f });
                beams.Add(new BeamSpec { From = cellCenters[4], To = cellCenters[7], Progress = p, Alpha = 0.35f, Color = Accent, Width = 8f });
            }
            else if (step == 1)
            {
                pathPoints.Add(cellCenters[4]);
                pathPoints.Add(Vector2.Lerp(cellCenters[4], cellCenters[5], EaseInOutCubic(hop)));
                PlaceZeroHop(4, 5, hop, now);
                if (centerLeft)
                {
                    float bu = Mathf.Clamp01((u - 0.18f) / 0.45f);
                    float prog = EaseOutCubic(bu);
                    beams.Add(new BeamSpec { From = cellCenters[4], To = cellCenters[1], Progress = prog, Alpha = 0.92f, Color = Accent, Width = 12f });
                    beams.Add(new BeamSpec { From = cellCenters[4], To = cellCenters[3], Progress = prog, Alpha = 0.92f, Color = Accent, Width = 12f });
                    beams.Add(new BeamSpec { From = cellCenters[4], To = cellCenters[7], Progress = prog, Alpha = 0.92f, Color = Accent, Width = 12f });
                    rings.Add(new RingSpec { Center = cellCenters[4], Radius = tileSize * (0.28f + prog * 0.55f), Alpha = (1f - prog) * 0.85f, Color = Accent, Width = 6f });
                }
            }
            else if (step == 2)
            {
                pathPoints.Add(cellCenters[4]);
                pathPoints.Add(cellCenters[5]);
                PlaceZeroIdle(5, now);
                float fade = 1f - Mathf.Clamp01(u / 0.55f);
                if (fade > 0.01f)
                {
                    beams.Add(new BeamSpec { From = cellCenters[4], To = cellCenters[1], Progress = 1f, Alpha = fade * 0.8f, Color = Accent, Width = 10f });
                    beams.Add(new BeamSpec { From = cellCenters[4], To = cellCenters[3], Progress = 1f, Alpha = fade * 0.8f, Color = Accent, Width = 10f });
                    beams.Add(new BeamSpec { From = cellCenters[4], To = cellCenters[7], Progress = 1f, Alpha = fade * 0.8f, Color = Accent, Width = 10f });
                }
                if (hit)
                {
                    float hu = Mathf.Clamp01((u - 0.12f) / 0.75f);
                    ApplySquash(tiles[1], u - 0.12f);
                    ApplySquash(tiles[3], u - 0.12f);
                    ApplySquash(tiles[7], u - 0.12f);
                    ShowPop(0, cellCenters[1] + new Vector2(tileSize * 0.72f, 0f), "-1", Accent, Color.white, hu, floatDist: 16f);
                    ShowPop(1, cellCenters[3] + new Vector2(-tileSize * 0.72f, 0f), "-1", Accent, Color.white, hu, floatDist: 16f);
                    ShowPop(2, cellCenters[7] + new Vector2(tileSize * 0.72f, 0f), "-1", Accent, Color.white, hu, floatDist: 16f);
                }
            }
            else
            {
                pathPoints.Add(cellCenters[4]);
                pathPoints.Add(cellCenters[5]);
                PlaceZeroIdle(5, now);
                tiles[5].SetRing(SageStrong, 0.7f + 0.25f * Mathf.Sin(now * 6f));
                string safeText = tr("tutorial_badge_safe", "제외");
                ShowPop(0, cellCenters[5] + new Vector2(0, tileSize * 0.68f), safeText, SageStrong, Color.white, Mathf.Clamp01(u * 1.4f), floatDist: 4f);
            }
        }

        // 4) 순서 타일 (2x2 시계방향: 2=BL[1] -> 0=TL[1] -> 1=TR[1] -> 3=BR[3🔒])
        private void EvalFixedKnot(int step, float u)
        {
            float now = Time.unscaledTime;
            float hop = Mathf.Clamp01(u / 0.34f);

            int bl = step == 0 || (step == 1 && hop < 0.45f) ? 1 : 0;
            int tl = step < 2 || (step == 2 && hop < 0.45f) ? 1 : 0;
            int trCount = step < 3 || (step == 3 && hop < 0.45f) ? 1 : 0;

            int lockNum = step == 0 ? 3
                : step == 1 ? (hop < 0.45f ? 3 : 2)
                : step == 2 ? (hop < 0.45f ? 2 : 1)
                : (hop < 0.45f ? 1 : 0);

            tiles[0].SetCount(tl);
            tiles[1].SetCount(trCount);
            tiles[2].SetCount(bl);

            if (lockNum > 0)
            {
                bool ready = lockNum == 1;
                tiles[3].SetCustomTile(lockNum.ToString(), ready ? SageReady : StoneLocked, Ink);
                float shakeDeg = ready ? Mathf.Sin(now * 24f) * 13f : (lockNum == 2 ? Mathf.Sin(now * 12f) * 6f : 0f);
                tiles[3].SetCornerIcon(VisualTheme.Icon.Lock, shakeDeg);
                if (ready)
                    tiles[3].SetRing(SageStrong, 0.6f + 0.35f * Mathf.Sin(now * 8f));
            }
            else
            {
                tiles[3].SetCount(0);
            }

            if (step == 0)
            {
                PlaceZeroIdle(2, now);
                rings.Add(new RingSpec { Center = cellCenters[3], Radius = tileSize * 0.54f, Alpha = 0.45f, Color = InkSoft, Width = 4f });
            }
            else if (step == 1)
            {
                pathColor = InkSoft;
                pathPoints.Add(cellCenters[2]);
                pathPoints.Add(Vector2.Lerp(cellCenters[2], cellCenters[0], EaseInOutCubic(hop)));
                PlaceZeroHop(2, 0, hop, now);
                if (hop >= 0.45f)
                {
                    ApplySquash(tiles[3], u - 0.15f, 0.11f);
                    ShowPop(0, cellCenters[3] + new Vector2(tileSize * 0.86f, 0f), "3 → 2", InkSoft, Color.white, Mathf.Clamp01((u - 0.15f) / 0.7f), floatDist: 10f);
                }
            }
            else if (step == 2)
            {
                pathColor = SageStrong;
                pathPoints.Add(cellCenters[2]);
                pathPoints.Add(cellCenters[0]);
                pathPoints.Add(Vector2.Lerp(cellCenters[0], cellCenters[1], EaseInOutCubic(hop)));
                PlaceZeroHop(0, 1, hop, now);
                if (hop >= 0.45f)
                {
                    ApplySquash(tiles[3], u - 0.15f, 0.15f);
                    string nowLabel = tr("tutorial_badge_now", "지금!");
                    ShowPop(0, cellCenters[3] + new Vector2(tileSize * 0.86f, 0f), nowLabel, SageStrong, Color.white, Mathf.Clamp01((u - 0.15f) / 0.75f), floatDist: 10f);
                }
            }
            else
            {
                pathColor = SageStrong;
                pathPoints.Add(cellCenters[0]);
                pathPoints.Add(cellCenters[1]);
                pathPoints.Add(Vector2.Lerp(cellCenters[1], cellCenters[3], EaseInOutCubic(hop)));
                if (hop < 0.85f)
                    PlaceZeroHop(1, 3, hop, now);
                else
                {
                    float cu = Mathf.Clamp01((u - 0.30f) / 0.70f);
                    rings.Add(new RingSpec { Center = cellCenters[3], Radius = tileSize * (0.32f + cu * 0.68f), Alpha = (1f - cu) * 0.9f, Color = SageStrong, Width = 6f });
                    PlaceZeroCheer(3, cu);
                    ShowPop(1, cellCenters[3] + new Vector2(0, 8), "✓", SageStrong, Color.white, cu, floatDist: 18f);
                }
            }
        }

        // 5) 짝꿍 타일 (1x3: 0=A[2], 1=[1], 2=A[2])
        private void EvalTwinLink(int step, float u)
        {
            float now = Time.unscaledTime;
            float hop = Mathf.Clamp01(u / 0.34f);

            int twinCount = step < 2 ? 2 : (step == 2 ? (u < 0.15f ? 2 : 1) : (u < 0.42f ? 1 : 0));
            int midCount = step < 3 ? 1 : (hop < 0.45f ? 1 : 0);

            tiles[0].SetCount(twinCount);
            tiles[1].SetCount(midCount);
            tiles[2].SetCount(twinCount);

            if (twinCount > 0)
            {
                float breathe = 1f + 0.10f * Mathf.Sin(now * 4.5f);
                tiles[0].SetRing(TwinBlue, 0.92f);
                tiles[0].SetCornerIcon(VisualTheme.Icon.Link, 0f, scaleOverride: breathe);
                tiles[0].SetLetterBadge("A", TwinBlue);
                tiles[2].SetRing(TwinBlue, 0.92f);
                tiles[2].SetCornerIcon(VisualTheme.Icon.Link, 0f, scaleOverride: breathe);
                tiles[2].SetLetterBadge("A", TwinBlue);

                drawTwinArc = true;
                twinFrom = cellCenters[0];
                twinTo = cellCenters[2];
                twinPulseT = step == 1 ? EaseInOutCubic(Mathf.Clamp01((u - 0.15f) / 0.65f)) : -1f;
            }

            if (step == 0)
            {
                PlaceZeroIdle(0, now);
            }
            else if (step == 1)
            {
                pathColor = TwinBlue;
                pathPoints.Add(cellCenters[0]);
                pathPoints.Add(Vector2.Lerp(cellCenters[0], cellCenters[1], EaseInOutCubic(hop)));
                PlaceZeroHop(0, 1, hop, now);
            }
            else if (step == 2)
            {
                pathColor = TwinBlue;
                pathPoints.Add(cellCenters[0]);
                pathPoints.Add(cellCenters[1]);
                PlaceZeroIdle(1, now);
                if (u >= 0.15f)
                {
                    float du = Mathf.Clamp01((u - 0.15f) / 0.75f);
                    ApplySquash(tiles[0], u - 0.15f, 0.16f);
                    ApplySquash(tiles[2], u - 0.15f, 0.16f);
                    ShowPop(0, cellCenters[0] + new Vector2(0, tileSize * 0.68f), "-1", TwinBlue, Color.white, du, floatDist: 8f);
                    ShowPop(1, cellCenters[2] + new Vector2(0, tileSize * 0.68f), "-1", TwinBlue, Color.white, du, floatDist: 8f);
                }
            }
            else
            {
                pathColor = TwinBlue;
                bool cleared = u >= 0.42f;
                if (!cleared)
                {
                    pathPoints.Add(cellCenters[1]);
                    pathPoints.Add(Vector2.Lerp(cellCenters[1], cellCenters[2], EaseInOutCubic(hop)));
                    PlaceZeroHop(1, 2, hop, now);
                }
                else
                {
                    float cu = Mathf.Clamp01((u - 0.42f) / 0.58f);
                    rings.Add(new RingSpec { Center = cellCenters[0], Radius = tileSize * (0.3f + cu * 0.65f), Alpha = (1f - cu) * 0.85f, Color = TwinBlue, Width = 5f });
                    rings.Add(new RingSpec { Center = cellCenters[2], Radius = tileSize * (0.3f + cu * 0.65f), Alpha = (1f - cu) * 0.85f, Color = TwinBlue, Width = 5f });
                    PlaceZeroCheer(2, cu);
                    ShowPop(2, cellCenters[1] + new Vector2(0, -10), tr("clear_card_title", "클리어!"), TwinBlue, Color.white, cu, floatDist: 16f);
                }
            }
        }

        // 6) 켜기 타일 (2x3: 1=TopHidden, 3=BL[1], 4=BM[1⚡], 5=BRHidden)
        private void EvalIgniter(int step, float u)
        {
            float now = Time.unscaledTime;
            float hop = Mathf.Clamp01(u / 0.34f);

            tiles[0].SetHiddenEmpty();
            tiles[2].SetHiddenEmpty();

            int startCount = step == 0 || (step == 1 && hop < 0.45f) ? 1 : 0;
            int boltCount = step < 3 || (step == 3 && hop < 0.45f) ? 1 : 0;

            tiles[3].SetCount(startCount);
            tiles[4].SetCount(boltCount);
            if (boltCount > 0 && step < 2)
                tiles[4].SetCornerIcon(VisualTheme.Icon.Bolt, 0f, scaleOverride: 1f + 0.18f * Bump(Mathf.Repeat(now, 1.4f), 0f, 0.25f));

            bool revealed = step >= 2;
            if (!revealed)
            {
                tiles[1].SetHiddenEmpty();
                tiles[5].SetHiddenEmpty();
                float ghostAlpha = 0.45f + 0.22f * Mathf.Sin(now * 3.5f);
                dashedBoxes.Add(new DashedBoxSpec { Center = cellCenters[1], Size = tileSize * 0.84f, Alpha = ghostAlpha });
                dashedBoxes.Add(new DashedBoxSpec { Center = cellCenters[5], Size = tileSize * 0.84f, Alpha = ghostAlpha });
            }
            else
            {
                tiles[1].SetCount(1);
                tiles[5].SetCount(1);
                if (step == 2)
                {
                    ApplyPopIn(tiles[1], u);
                    ApplyPopIn(tiles[5], Mathf.Max(0f, u - 0.14f));
                }
            }

            if (step == 0)
            {
                PlaceZeroIdle(3, now);
            }
            else if (step == 1)
            {
                pathColor = IgniterAmber;
                pathPoints.Add(cellCenters[3]);
                pathPoints.Add(Vector2.Lerp(cellCenters[3], cellCenters[4], EaseInOutCubic(hop)));
                PlaceZeroHop(3, 4, hop, now);
                if (hop >= 0.7f)
                {
                    float ru = Mathf.Clamp01((u - 0.24f) / 0.55f);
                    rings.Add(new RingSpec { Center = cellCenters[4], Radius = tileSize * (0.28f + ru * 0.65f), Alpha = (1f - ru) * 0.9f, Color = IgniterAmber, Width = 6f });
                }
            }
            else if (step == 2)
            {
                pathColor = IgniterAmber;
                pathPoints.Add(cellCenters[3]);
                pathPoints.Add(cellCenters[4]);
                PlaceZeroIdle(4, now);
                float p1 = EaseOutCubic(Mathf.Clamp01(u / 0.35f));
                float p2 = EaseOutCubic(Mathf.Clamp01((u - 0.12f) / 0.35f));
                float fade = 1f - Mathf.Clamp01((u - 0.45f) / 0.45f);
                beams.Add(new BeamSpec { From = cellCenters[4], To = cellCenters[1], Progress = p1, Alpha = fade * 0.9f, Color = IgniterAmber, Width = 10f });
                beams.Add(new BeamSpec { From = cellCenters[4], To = cellCenters[5], Progress = p2, Alpha = fade * 0.9f, Color = IgniterAmber, Width = 10f });
                ShowPop(0, cellCenters[1] + new Vector2(tileSize * 0.72f, -4f), "ON!", IgniterAmber, Color.white, Mathf.Clamp01(u / 0.75f), floatDist: 14f);
                ShowPop(1, cellCenters[5] + new Vector2(0f, -tileSize * 0.62f), "ON!", IgniterAmber, Color.white, Mathf.Clamp01((u - 0.14f) / 0.75f), floatDist: 14f);
            }
            else
            {
                pathColor = IgniterAmber;
                pathPoints.Add(cellCenters[4]);
                pathPoints.Add(Vector2.Lerp(cellCenters[4], cellCenters[5], EaseInOutCubic(hop)));
                PlaceZeroHop(4, 5, hop, now);
            }
        }

        // 7) 가림 타일 (1x3: 0=[1], 1=[? (실제 2)], 2=[1])
        private void EvalBlindCurtain(int step, float u)
        {
            float now = Time.unscaledTime;
            float hop = Mathf.Clamp01(u / 0.34f);

            int left = step == 0 || (step == 1 && hop < 0.45f) ? 1 : 0;
            int right = step < 3 || (step == 3 && hop < 0.45f) ? 1 : 0;
            bool centerCleared = step == 3 && u >= 0.44f;

            tiles[0].SetCount(left);
            tiles[2].SetCount(right);
            if (!centerCleared)
            {
                tiles[1].SetCustomTile("?", VisualTheme.ClayHiddenColor, Ink);
                float blinkU = Mathf.Repeat(now, 2.6f);
                float eyeSy = blinkU > 2.42f ? 1f - 0.8f * Bump(blinkU - 2.42f, 0f, 0.18f) : 1f;
                tiles[1].SetCornerIcon(VisualTheme.Icon.EyeOff, 0f, scaleY: eyeSy);
            }
            else
            {
                tiles[1].SetCount(0);
            }

            if (step == 0)
            {
                tiles[1].SetRing(InkSoft, 0.4f + 0.3f * Mathf.Sin(now * 5f));
                PlaceZeroIdle(0, now);
            }
            else if (step == 1)
            {
                pathPoints.Add(cellCenters[0]);
                pathPoints.Add(Vector2.Lerp(cellCenters[0], cellCenters[1], EaseInOutCubic(hop)));
                PlaceZeroHop(0, 1, hop, now);
            }
            else if (step == 2)
            {
                pathPoints.Add(cellCenters[0]);
                pathPoints.Add(cellCenters[1]);
                pathPoints.Add(Vector2.Lerp(cellCenters[1], cellCenters[2], EaseInOutCubic(hop)));
                PlaceZeroHop(1, 2, hop, now);
                if (hop >= 0.45f)
                {
                    ApplySquash(tiles[1], u - 0.15f, 0.16f);
                    ShowPop(0, cellCenters[1] + new Vector2(0, tileSize * 0.68f), "-1", Ink, Color.white, Mathf.Clamp01((u - 0.15f) / 0.72f), floatDist: 8f);
                }
            }
            else
            {
                if (!centerCleared)
                {
                    pathPoints.Add(cellCenters[2]);
                    pathPoints.Add(Vector2.Lerp(cellCenters[2], cellCenters[1], EaseInOutCubic(hop)));
                    PlaceZeroHop(2, 1, hop, now);
                }
                else
                {
                    float cu = Mathf.Clamp01((u - 0.44f) / 0.56f);
                    rings.Add(new RingSpec { Center = cellCenters[1], Radius = tileSize * (0.3f + cu * 0.7f), Alpha = (1f - cu) * 0.85f, Color = Accent, Width = 6f });
                    PlaceZeroCheer(1, cu);
                    ShowPop(1, cellCenters[1] + new Vector2(0, 10), tr("clear_card_title", "클리어!"), Accent, Color.white, cu, floatDist: 16f);
                }
            }
        }

        // 8) 깜깜 타일 (2x3: 0=[1], 1=[2], 2=[1], 3=[1], 4=[🌙], 5=[1])
        private void EvalBlackout(int step, float u)
        {
            float now = Time.unscaledTime;
            float hop = Mathf.Clamp01(u / 0.34f);

            int[] initialCounts = { 1, 2, 1, 1, 1, 1 };
            bool waveActive = step == 1 && hop >= 0.65f;
            float waveR = step == 1 ? EaseOutCubic(Mathf.Clamp01((u - 0.22f) / 0.65f)) * 195f : (step == 2 ? EaseOutCubic(Mathf.Clamp01(u / 0.45f)) * 195f : 0f);

            for (int i = 0; i < 6; i++)
            {
                if (i == 3 && (step >= 2 || (step == 1 && hop >= 0.45f)))
                {
                    tiles[i].SetCount(0);
                    continue;
                }
                if (i == 4 && step == 3 && hop >= 0.45f)
                {
                    tiles[i].SetCount(0);
                    continue;
                }
                if (i == 4)
                {
                    tiles[i].SetCustomTile(string.Empty, VisualTheme.ClayHiddenColor, Ink);
                    tiles[i].SetCenterIcon(VisualTheme.Icon.Moon, Mathf.Sin(now * 2.6f) * 9f);
                    continue;
                }

                bool flipped = step >= 3 || (step == 2 && u >= 0.16f + (i % 3) * 0.06f);
                if (flipped)
                {
                    tiles[i].SetCustomTile("?", VisualTheme.ClayHiddenColor, Ink);
                }
                else
                {
                    tiles[i].SetCount(initialCounts[i]);
                }

                // Step 2에서 카드 뒤집기(scaleX: 1 -> 0 -> 1)
                if (step == 2)
                {
                    float delay = (i % 3) * 0.06f;
                    float fu = Mathf.Clamp01((u - delay) / 0.32f);
                    if (fu > 0f && fu < 1f)
                    {
                        float sx = Mathf.Max(0.08f, Mathf.Abs(Mathf.Cos(fu * Mathf.PI)));
                        tiles[i].SetScale(sx, 1f + (1f - sx) * 0.08f);
                    }
                }
            }

            if (step == 0)
            {
                PlaceZeroIdle(3, now);
                string mem = tr("tutorial_badge_memorize", "기억!");
                ShowPop(0, cellCenters[1] + new Vector2(0, -tileSize * 0.48f), mem, accentColor, Color.white, Mathf.Clamp01(u * 1.4f), floatDist: 6f);
            }
            else if (step == 1)
            {
                pathColor = accentColor;
                pathPoints.Add(cellCenters[3]);
                pathPoints.Add(Vector2.Lerp(cellCenters[3], cellCenters[4], EaseInOutCubic(hop)));
                PlaceZeroHop(3, 4, hop, now);
                if (waveActive)
                {
                    drawBlackoutWave = true;
                    blackoutCenter = cellCenters[4];
                    blackoutRadius = waveR;
                    blackoutAlpha = (1f - Mathf.Clamp01((u - 0.22f) / 0.78f)) * 0.55f;
                }
            }
            else if (step == 2)
            {
                PlaceZeroIdle(4, now);
                if (u < 0.65f)
                {
                    drawBlackoutWave = true;
                    blackoutCenter = cellCenters[4];
                    blackoutRadius = waveR;
                    blackoutAlpha = (1f - u / 0.65f) * 0.48f;
                }
            }
            else
            {
                pathColor = accentColor;
                pathPoints.Add(cellCenters[4]);
                pathPoints.Add(Vector2.Lerp(cellCenters[4], cellCenters[1], EaseInOutCubic(hop)));
                PlaceZeroHop(4, 1, hop, now);
                if (u > 0.35f)
                    ShowPop(1, cellCenters[1] + new Vector2(tileSize * 0.56f, -tileSize * 0.52f), "\"2\"", accentColor, Color.white, Mathf.Clamp01((u - 0.35f) / 0.65f), floatDist: 6f);
            }
        }

        // 9) 충전 타일 (2x3: 1=Top[1->2], 3=BL[1->0], 4=BM[1+], 5=BR[1 제외])
        private void EvalCharge(int step, float u)
        {
            float now = Time.unscaledTime;
            float hop = Mathf.Clamp01(u / 0.34f);

            tiles[0].SetHiddenEmpty();
            tiles[2].SetHiddenEmpty();

            int bl = step == 0 || (step == 1 && hop < 0.45f) ? 1 : 0;
            int bm = step < 2 || (step == 2 && hop < 0.45f) ? 1 : 0;
            bool charged = step >= 3 || (step == 2 && u >= 0.24f);

            tiles[1].SetCount(charged ? 2 : 1);
            tiles[3].SetCount(bl);
            tiles[4].SetCount(bm);
            if (bm > 0)
            {
                float g = 1f + 0.14f * (0.5f + 0.5f * Mathf.Sin(now * 5f));
                tiles[4].SetCornerIcon(VisualTheme.Icon.Plus, 0f, scaleOverride: g);
            }
            tiles[5].SetCount(1);

            if (step == 0)
            {
                tiles[4].SetRing(SageStrong, 0.5f + 0.35f * Mathf.Sin(now * 6f));
                PlaceZeroIdle(3, now);
            }
            else if (step == 1)
            {
                pathColor = SageStrong;
                pathPoints.Add(cellCenters[3]);
                pathPoints.Add(Vector2.Lerp(cellCenters[3], cellCenters[4], EaseInOutCubic(hop)));
                PlaceZeroHop(3, 4, hop, now);
            }
            else if (step == 2)
            {
                pathColor = SageStrong;
                pathPoints.Add(cellCenters[3]);
                pathPoints.Add(cellCenters[4]);
                pathPoints.Add(Vector2.Lerp(cellCenters[4], cellCenters[5], EaseInOutCubic(hop)));
                PlaceZeroHop(4, 5, hop, now);
                if (hop >= 0.45f)
                {
                    float cu = Mathf.Clamp01((u - 0.15f) / 0.5f);
                    beams.Add(new BeamSpec { From = cellCenters[4], To = cellCenters[1], Progress = EaseOutCubic(cu), Alpha = 0.92f, Color = SageStrong, Width = 12f });
                }
                if (charged)
                {
                    float pu = Mathf.Clamp01((u - 0.24f) / 0.72f);
                    ApplySquash(tiles[1], u - 0.24f, 0.16f);
                    rings.Add(new RingSpec { Center = cellCenters[1], Radius = tileSize * (0.34f + pu * 0.45f), Alpha = (1f - pu) * 0.85f, Color = SageStrong, Width = 5f });
                    ShowPop(0, cellCenters[1] + new Vector2(tileSize * 0.72f, -4f), "+1", SageStrong, Color.white, pu, floatDist: 16f);
                    ShowPop(1, cellCenters[5] + new Vector2(0, tileSize * 0.66f), tr("tutorial_badge_safe", "제외"), InkSoft, Color.white, pu, floatDist: 4f);
                }
            }
            else
            {
                PlaceZeroIdle(5, now);
                tiles[1].SetRing(SageStrong, 0.65f + 0.3f * Mathf.Sin(now * 6f));
                drawReturnCurve = true;
                returnFrom = cellCenters[5];
                returnTo = cellCenters[1];
                returnAlpha = 0.85f;
                ShowPop(0, cellCenters[1] + new Vector2(tileSize * 0.72f, -4f), "2", SageStrong, Color.white, Mathf.Clamp01(u * 1.4f), floatDist: 6f);
            }
        }

        // 10) 포탈 (Phase 1: 가운데 1x3 [1]-[1]-[◎] -> Phase 2: 가운데 2x2 새 판이 퐁!)
        private void EvalPortal(int step, float u)
        {
            float now = Time.unscaledTime;
            float hop = Mathf.Clamp01(u / 0.34f);
            float midY = (cellCenters[0].y + cellCenters[3].y) * 0.5f + 4f;
            float p1OffsetY = midY - cellCenters[3].y;

            if (step < 3)
            {
                tiles[0].SetHiddenEmpty();
                tiles[1].SetHiddenEmpty();
                tiles[2].SetHiddenEmpty();

                Vector2 c3Pos = cellCenters[3] + new Vector2(0f, p1OffsetY);
                Vector2 c4Pos = cellCenters[4] + new Vector2(0f, p1OffsetY);
                Vector2 c5Pos = cellCenters[5] + new Vector2(0f, p1OffsetY);
                tiles[3].SetCenter(c3Pos);
                tiles[4].SetCenter(c4Pos);
                tiles[5].SetCenter(c5Pos);

                int c3 = step == 0 || (step == 1 && hop < 0.45f) ? 1 : 0;
                int c4 = step < 2 || (step == 2 && hop < 0.45f) ? 1 : 0;
                bool portalOpenNow = step >= 2 || (step == 1 && hop >= 0.45f);

                tiles[3].SetCount(c3);
                tiles[4].SetCount(c4);
                tiles[5].SetCustomTile(string.Empty, VisualTheme.ClayColorForCount(1), Ink);

                drawPortalOnCell = true;
                portalPos = c5Pos + new Vector2(0, -3f);
                portalRadius = tileSize * (portalOpenNow ? 0.32f + 0.03f * Mathf.Sin(now * 7f) : 0.27f);
                portalOpen = portalOpenNow ? 1f : 0f;
                portalAngle = -now * (portalOpenNow ? 220f : 65f) - (step == 2 ? u * u * 700f : 0f);
                portalAlpha = step == 2 ? Mathf.Lerp(1f, 0.2f, Mathf.Clamp01((u - 0.45f) / 0.55f)) : 1f;

                if (step == 0)
                {
                    float breathe = Mathf.Sin(now * 3.2f) * 0.045f;
                    ApplyZeroTransform(c3Pos + new Vector2(0f, -tileSize * 0.46f), 1f - breathe * 0.5f, 1f + breathe, 0f, 1f);
                    tiles[5].SetOpacity(0.75f);
                }
                else if (step == 1)
                {
                    pathColor = PortalPurple;
                    pathPoints.Add(c3Pos);
                    pathPoints.Add(Vector2.Lerp(c3Pos, c4Pos, EaseInOutCubic(hop)));
                    float eased = EaseInOutCubic(hop);
                    float arc = Mathf.Sin(hop * Mathf.PI);
                    Vector2 zPos = Vector2.Lerp(c3Pos, c4Pos, eased) + new Vector2(0f, -tileSize * 0.46f - arc * tileSize * 0.34f);
                    ApplyZeroTransform(zPos, 1f - arc * 0.16f, 1f + arc * 0.18f, 0f, 1f);
                    if (portalOpenNow)
                    {
                        float ou = Mathf.Clamp01((u - 0.16f) / 0.75f);
                        rings.Add(new RingSpec { Center = c5Pos, Radius = tileSize * (0.35f + ou * 0.5f), Alpha = (1f - ou) * 0.9f, Color = PortalPurple, Width = 6f });
                        ShowPop(0, c5Pos + new Vector2(0, -tileSize * 0.62f), tr("tutorial_badge_open", "열림!"), PortalPurple, Color.white, ou, floatDist: 10f);
                    }
                }
                else
                {
                    // 포탈로 들어가며 소용돌이로 빨려 들어감
                    pathColor = PortalPurple;
                    if (hop < 0.9f)
                    {
                        pathPoints.Add(c4Pos);
                        pathPoints.Add(Vector2.Lerp(c4Pos, c5Pos, EaseInOutCubic(hop)));
                        float eased = EaseInOutCubic(hop);
                        float arc = Mathf.Sin(hop * Mathf.PI);
                        Vector2 zPos = Vector2.Lerp(c4Pos, c5Pos, eased) + new Vector2(0f, -tileSize * 0.46f - arc * tileSize * 0.34f);
                        ApplyZeroTransform(zPos, 1f - arc * 0.16f, 1f + arc * 0.18f, 0f, 1f);
                    }
                    else
                    {
                        float su = Mathf.Clamp01((u - 0.30f) / 0.62f);
                        Vector2 startOff = new Vector2(0f, -tileSize * 0.46f);
                        float turn = su * su * 540f * Mathf.Deg2Rad;
                        Vector2 rotOff = new Vector2(
                            startOff.x * Mathf.Cos(turn) - startOff.y * Mathf.Sin(turn),
                            startOff.x * Mathf.Sin(turn) + startOff.y * Mathf.Cos(turn));
                        Vector2 pos = c5Pos + rotOff * (1f - su * su);
                        float shrink = Mathf.Max(0.02f, 1f - su);
                        ApplyZeroTransform(pos, shrink, shrink, su * 720f, 1f - su);
                    }
                }
            }
            else
            {
                // Phase 2 새 보드(2×2를 가로 가운데로 정렬해 쏟아져 등장!)
                tiles[0].SetHiddenEmpty();
                tiles[3].SetHiddenEmpty();
                float shiftX = cellCenters[4].x - (cellCenters[4].x + cellCenters[5].x) * 0.5f;
                int[] p2Cells = { 1, 2, 4, 5 };
                int[] p2Counts = { 2, 1, 1, 1 };
                for (int i = 0; i < p2Cells.Length; i++)
                {
                    int idx = p2Cells[i];
                    tiles[idx].SetCenter(cellCenters[idx] + new Vector2(shiftX, 0f));
                    tiles[idx].SetCount(p2Counts[i]);
                    ApplyPopIn(tiles[idx], Mathf.Max(0f, u - i * 0.06f));
                }
                Vector2 brPos = cellCenters[5] + new Vector2(shiftX, 0f);
                if (u < 0.55f)
                {
                    drawPortalOnCell = true;
                    portalPos = brPos;
                    portalRadius = tileSize * Mathf.Lerp(0.38f, 0.62f, u / 0.55f);
                    portalOpen = 1f;
                    portalAngle = -now * 160f;
                    portalAlpha = (1f - u / 0.55f) * 0.7f;
                }
                float popZ = Mathf.Clamp01((u - 0.12f) / 0.35f);
                float zs = EaseOutBack(popZ);
                ApplyZeroTransform(brPos + new Vector2(0f, -tileSize * 0.46f), zs, zs, 0f, Mathf.Clamp01(popZ * 3f));
                Vector2 topCenter = (cellCenters[1] + cellCenters[2]) * 0.5f + new Vector2(shiftX, -tileSize * 0.62f);
                ShowPop(0, topCenter, tr("portal_phase_chip", "2페이즈!"), PortalPurple, Color.white, Mathf.Clamp01(u * 1.4f), floatDist: 6f);
            }
        }

        // --------------------------------------------------------------------------------------- Painter2D layers
        private void DrawUnderlay(MeshGenerationContext mgc)
        {
            Rect r = underlayFx.contentRect;
            if (r.width < 2f || r.height < 2f)
                return;
            Painter2D p = mgc.painter2D;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;

            // 숨은 타일 점선 외곽선
            for (int i = 0; i < dashedBoxes.Count; i++)
                DrawDashedSquare(p, dashedBoxes[i].Center, dashedBoxes[i].Size, new Color(InkSoft.r, InkSoft.g, InkSoft.b, dashedBoxes[i].Alpha));

            // 짝꿍 연결 점선 호 (위쪽으로 부드럽게)
            if (drawTwinArc)
                DrawTwinConnectorArc(p, twinFrom, twinTo, twinPulseT);
        }

        /// <summary>타일 몸통 위 · 숫자/아이콘 아래에 그리는 레이어(경로·빔·포탈·깜깜 파동). 숫자를 가리지 않는다.</summary>
        private void DrawMidFx(MeshGenerationContext mgc)
        {
            Rect r = midFx.contentRect;
            if (r.width < 2f || r.height < 2f)
                return;
            Painter2D p = mgc.painter2D;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;

            // 포탈 소용돌이 (타일 표면 위)
            if (drawPortalOnCell && portalAlpha > 0.01f)
                DrawPortalSpiral(p, portalPos, portalRadius, portalAngle, portalOpen, portalAlpha);

            // 이동 경로선 + 끝 화살촉 (실제 게임처럼 숫자 아래에 깔린다)
            if (pathPoints.Count >= 2)
            {
                p.strokeColor = new Color(pathColor.r, pathColor.g, pathColor.b, 0.62f);
                p.lineWidth = 12f;
                p.BeginPath();
                p.MoveTo(pathPoints[0]);
                for (int i = 1; i < pathPoints.Count; i++)
                    p.LineTo(pathPoints[i]);
                p.Stroke();

                Vector2 prev = pathPoints[pathPoints.Count - 2];
                Vector2 tip = pathPoints[pathPoints.Count - 1];
                Vector2 dir = tip - prev;
                if (dir.sqrMagnitude > 36f)
                {
                    dir.Normalize();
                    Vector2 side = new Vector2(-dir.y, dir.x);
                    p.BeginPath();
                    p.MoveTo(tip - dir * 16f + side * 12f);
                    p.LineTo(tip);
                    p.LineTo(tip - dir * 16f - side * 12f);
                    p.Stroke();
                }
            }

            // 한방향 출구 예고 화살표
            if (drawShortCircuitAllowArrow && allowArrowAlpha > 0.01f)
            {
                Vector2 dir = (allowArrowTo - allowArrowFrom).normalized;
                Vector2 side = new Vector2(-dir.y, dir.x);
                p.strokeColor = new Color(accentColor.r, accentColor.g, accentColor.b, allowArrowAlpha * 0.85f);
                p.lineWidth = 8f;
                p.BeginPath();
                p.MoveTo(allowArrowFrom);
                p.LineTo(allowArrowTo);
                p.Stroke();
                p.BeginPath();
                p.MoveTo(allowArrowTo - dir * 14f + side * 11f);
                p.LineTo(allowArrowTo);
                p.LineTo(allowArrowTo - dir * 14f - side * 11f);
                p.Stroke();
            }

            // 돌아가기 / 우회 점선 가이드
            if (drawReturnCurve && returnAlpha > 0.01f)
                DrawDottedGuideArrow(p, returnFrom, returnTo, SageStrong, returnAlpha);

            // 십자폭발·켜기·충전 빔 (숫자 아래를 통과해 선명하게!)
            for (int i = 0; i < beams.Count; i++)
            {
                BeamSpec b = beams[i];
                if (b.Progress <= 0.01f || b.Alpha <= 0.01f)
                    continue;
                Vector2 end = Vector2.Lerp(b.From, b.To, b.Progress);
                p.strokeColor = new Color(b.Color.r, b.Color.g, b.Color.b, b.Alpha * 0.72f);
                p.lineWidth = b.Width;
                p.BeginPath();
                p.MoveTo(b.From);
                p.LineTo(end);
                p.Stroke();

                p.fillColor = new Color(b.Color.r, b.Color.g, b.Color.b, b.Alpha * 0.78f);
                p.BeginPath();
                p.Arc(end, b.Width * 0.62f, 0f, 360f);
                p.Fill();
            }

            // 깜깜 그림자 파동 (숫자 아래, 캔버스 안에서 깔끔하게 클립)
            if (drawBlackoutWave && blackoutAlpha > 0.01f)
            {
                p.fillColor = new Color(0.18f, 0.19f, 0.28f, blackoutAlpha * 0.30f);
                p.BeginPath();
                p.Arc(blackoutCenter, blackoutRadius, 0f, 360f);
                p.Fill();
                p.strokeColor = new Color(0.24f, 0.25f, 0.38f, blackoutAlpha * 0.85f);
                p.lineWidth = 6f;
                p.BeginPath();
                p.Arc(blackoutCenter, blackoutRadius, 0f, 360f);
                p.Stroke();
            }
        }

        private void DrawOverlay(MeshGenerationContext mgc)
        {
            Rect r = overlayFx.contentRect;
            if (r.width < 2f || r.height < 2f)
                return;
            Painter2D p = mgc.painter2D;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;

            // 퍼지는 충격파 링
            for (int i = 0; i < rings.Count; i++)
            {
                RingSpec rs = rings[i];
                if (rs.Alpha <= 0.01f)
                    continue;
                p.strokeColor = new Color(rs.Color.r, rs.Color.g, rs.Color.b, rs.Alpha);
                p.lineWidth = rs.Width;
                p.BeginPath();
                p.Arc(rs.Center, rs.Radius, 0f, 360f);
                p.Stroke();
            }

            // 진입 차단 벽 표시
            if (drawBlockedBar && blockedAlpha > 0.01f)
            {
                p.strokeColor = new Color(DangerRed.r, DangerRed.g, DangerRed.b, blockedAlpha);
                p.lineWidth = 9f;
                p.BeginPath();
                p.MoveTo(blockedPos + new Vector2(0f, -34f));
                p.LineTo(blockedPos + new Vector2(0f, 34f));
                p.Stroke();
            }

            // 부드러운 손가락 터치 링
            if (drawTouchRing && touchRingAlpha > 0.01f)
            {
                p.fillColor = new Color(1f, 1f, 1f, touchRingAlpha * 0.45f);
                p.strokeColor = new Color(Ink.r, Ink.g, Ink.b, touchRingAlpha * 0.55f);
                p.lineWidth = 3.5f;
                p.BeginPath();
                p.Arc(touchRingPos, 20f, 0f, 360f);
                p.Fill();
                p.Stroke();
            }

            // 점토 부스러기 파티클
            for (int i = 0; i < crumbs.Count; i++)
            {
                Crumb c = crumbs[i];
                float k = c.Age / c.Life;
                float a = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
                float rad = c.Size * 0.5f * (1f - k * 0.55f);
                p.fillColor = new Color(c.Color.r, c.Color.g, c.Color.b, a);
                p.BeginPath();
                p.Arc(c.Pos, rad, 0f, 360f);
                p.Fill();
            }
        }

        private static void DrawTwinConnectorArc(Painter2D p, Vector2 a, Vector2 b, float pulseT)
        {
            Vector2 ctrl = (a + b) * 0.5f + new Vector2(0f, -156f);
            float scroll = Mathf.Repeat(Time.unscaledTime * 0.8f, 1f);
            const int dots = 12;
            for (int i = 0; i < dots; i++)
            {
                float t = Mathf.Repeat((i / (float)dots) + scroll / dots, 1f);
                Vector2 pt = QuadBezier(a, ctrl, b, t);
                p.fillColor = new Color(TwinBlue.r, TwinBlue.g, TwinBlue.b, 0.72f);
                p.BeginPath();
                p.Arc(pt, 5f, 0f, 360f);
                p.Fill();
            }
            if (pulseT >= 0f && pulseT <= 1f)
            {
                Vector2 head = QuadBezier(a, ctrl, b, pulseT);
                p.fillColor = TwinBlue;
                p.BeginPath();
                p.Arc(head, 11f, 0f, 360f);
                p.Fill();
            }
        }

        private static void DrawDottedGuideArrow(Painter2D p, Vector2 a, Vector2 b, Color color, float alpha)
        {
            const int dots = 6;
            for (int i = 1; i < dots; i++)
            {
                float t = i / (float)dots;
                Vector2 pt = Vector2.Lerp(a, b, t);
                p.fillColor = new Color(color.r, color.g, color.b, alpha * 0.85f);
                p.BeginPath();
                p.Arc(pt, 4.5f, 0f, 360f);
                p.Fill();
            }
            Vector2 dir = (b - a).normalized;
            Vector2 side = new Vector2(-dir.y, dir.x);
            Vector2 tip = Vector2.Lerp(a, b, 0.78f);
            p.strokeColor = new Color(color.r, color.g, color.b, alpha);
            p.lineWidth = 6f;
            p.BeginPath();
            p.MoveTo(tip - dir * 13f + side * 10f);
            p.LineTo(tip);
            p.LineTo(tip - dir * 13f - side * 10f);
            p.Stroke();
        }

        private static void DrawDashedSquare(Painter2D p, Vector2 center, float size, Color color)
        {
            float h = size * 0.5f;
            Vector2[] corners =
            {
                new Vector2(center.x - h, center.y - h),
                new Vector2(center.x + h, center.y - h),
                new Vector2(center.x + h, center.y + h),
                new Vector2(center.x - h, center.y + h),
            };
            p.strokeColor = color;
            p.lineWidth = 4.5f;
            for (int e = 0; e < 4; e++)
            {
                Vector2 s = corners[e];
                Vector2 d = corners[(e + 1) % 4];
                for (int k = 0; k < 3; k++)
                {
                    float t0 = (k + 0.14f) / 3f;
                    float t1 = (k + 0.72f) / 3f;
                    p.BeginPath();
                    p.MoveTo(Vector2.Lerp(s, d, t0));
                    p.LineTo(Vector2.Lerp(s, d, t1));
                    p.Stroke();
                }
            }
        }

        private static Vector2 QuadBezier(Vector2 a, Vector2 c, Vector2 b, float t)
        {
            float inv = 1f - t;
            return inv * inv * a + 2f * inv * t * c + t * t * b;
        }

        private string ResolveStepCaption(string tutorialType, int step)
        {
            switch (tutorialType)
            {
                case "BasicPath":
                    return step switch
                    {
                        0 => tr("tutorial_basic_live_0", "옆 칸으로 드래그"),
                        1 => tr("tutorial_basic_live_1", "지나온 칸 숫자 -1"),
                        2 => tr("tutorial_basic_live_2", "계속 이어서 이동"),
                        _ => tr("tutorial_basic_live_3", "모두 0이면 클리어!"),
                    };
                case "ShortCircuit":
                    return step switch
                    {
                        0 => tr("tutorial_short_circuit_live_0", "화살표 방향으로만 나가기"),
                        1 => tr("tutorial_short_circuit_live_1", "화살표 쪽(→)으로 이동!"),
                        2 => tr("tutorial_short_circuit_live_2", "화살표 앞쪽은 진입 불가!"),
                        _ => tr("tutorial_short_circuit_live_3", "다른 쪽으로 돌아서 입장"),
                    };
                case "CrossBlast":
                    return step switch
                    {
                        0 => tr("tutorial_cross_blast_live_0", "폭발 타일에서 나가면…"),
                        1 => tr("tutorial_cross_blast_live_1", "상하좌우 십자 폭발!"),
                        2 => tr("tutorial_cross_blast_live_2", "이웃 칸 한꺼번에 -1"),
                        _ => tr("tutorial_cross_blast_live_3", "들어간 칸(2)은 제외!"),
                    };
                case "FixedKnot":
                    return step switch
                    {
                        0 => tr("tutorial_fixed_knot_live_0", "자물쇠 = 밟을 차례(3)"),
                        1 => tr("tutorial_fixed_knot_live_1", "이동할 때마다 숫자 -1"),
                        2 => tr("tutorial_fixed_knot_live_2", "1일 때 바로 밟기!"),
                        _ => tr("tutorial_fixed_knot_live_3", "해제! 놓치면 바로 실패"),
                    };
                case "TwinLink":
                    return step switch
                    {
                        0 => tr("tutorial_twin_link_live_0", "같은 색·글자(A)는 한 팀"),
                        1 => tr("tutorial_twin_link_live_1", "한 칸에서 나가면 신호!"),
                        2 => tr("tutorial_twin_link_live_2", "짝꿍 칸도 함께 -1!"),
                        _ => tr("tutorial_twin_link_live_3", "둘 다 1이면 함께 클리어!"),
                    };
                case "Igniter":
                    return step switch
                    {
                        0 => tr("tutorial_igniter_live_0", "처음엔 안 보이는 숨은 칸"),
                        1 => tr("tutorial_igniter_live_1", "번개 타일을 밟으면 ON!"),
                        2 => tr("tutorial_igniter_live_2", "숨은 타일이 짠! 등장"),
                        _ => tr("tutorial_igniter_live_3", "새로 열린 길로 이동"),
                    };
                case "BlindCurtain":
                    return step switch
                    {
                        0 => tr("tutorial_blind_curtain_live_0", "? 뒤에 숫자가 숨어 있어요"),
                        1 => tr("tutorial_blind_curtain_live_1", "일반 칸처럼 그대로 밟기"),
                        2 => tr("tutorial_blind_curtain_live_2", "나갈 때마다 숨은 숫자 -1"),
                        _ => tr("tutorial_blind_curtain_live_3", "0이 되면 깔끔히 사라져요"),
                    };
                case "Blackout":
                    return step switch
                    {
                        0 => tr("tutorial_blackout_live_0", "밟기 전에 숫자 기억!"),
                        1 => tr("tutorial_blackout_live_1", "달 타일을 밟으면 소등!"),
                        2 => tr("tutorial_blackout_live_2", "모든 숫자가 ?로 변경"),
                        _ => tr("tutorial_blackout_live_3", "기억으로 남은 길 이어가기"),
                    };
                case "Charge":
                    return step switch
                    {
                        0 => tr("tutorial_charge_live_0", "+ 충전 타일로 들어가요"),
                        1 => tr("tutorial_charge_live_1", "충전 타일에서 나가면…"),
                        2 => tr("tutorial_charge_live_2", "이웃 +1! (들어간·0칸 제외)"),
                        _ => tr("tutorial_charge_live_3", "늘어난 칸을 다시 지워요"),
                    };
                case "Portal":
                    return step switch
                    {
                        0 => tr("tutorial_portal_live_0", "다른 칸이 남으면 잠김"),
                        1 => tr("tutorial_portal_live_1", "다 지우면 포탈 열림!"),
                        2 => tr("tutorial_portal_live_2", "마지막으로 포탈 입장!"),
                        _ => tr("tutorial_portal_live_3", "2페이즈까지 풀면 클리어!"),
                    };
                default:
                    return string.Empty;
            }
        }
    }

    // ===========================================================================================
    // Mini Clay Tile (몸통 BgRoot · 숫자/아이콘 FgRoot 분리 → 경로와 빔이 숫자 아래를 깔끔히 지나간다)
    // ===========================================================================================
    private sealed class MiniTileView
    {
        public readonly VisualElement BgRoot;
        public readonly VisualElement FgRoot;

        private readonly float size;
        private readonly VisualElement ringLayer;
        private readonly Label numberLabel;
        private readonly Image cornerIcon;
        private readonly Image centerIcon;
        private readonly VisualElement badgeDot;
        private readonly Label badgeLabel;

        public MiniTileView(float tileSize)
        {
            size = tileSize;

            BgRoot = new VisualElement { pickingMode = PickingMode.Ignore };
            BgRoot.style.position = Position.Absolute;
            BgRoot.style.width = tileSize;
            BgRoot.style.height = tileSize;
            BgRoot.style.alignItems = Align.Center;
            BgRoot.style.justifyContent = Justify.Center;

            ringLayer = new VisualElement { pickingMode = PickingMode.Ignore };
            Stretch(ringLayer);
            if (RingTex != null)
                ringLayer.style.backgroundImage = new StyleBackground(RingTex);
            ringLayer.style.display = DisplayStyle.None;
            BgRoot.Add(ringLayer);

            FgRoot = new VisualElement { pickingMode = PickingMode.Ignore };
            FgRoot.style.position = Position.Absolute;
            FgRoot.style.width = tileSize;
            FgRoot.style.height = tileSize;
            FgRoot.style.alignItems = Align.Center;
            FgRoot.style.justifyContent = Justify.Center;

            numberLabel = MakeLabel(string.Empty, tileSize * 0.46f, Ink, bold: true);
            numberLabel.style.paddingBottom = tileSize * 0.06f;
            FgRoot.Add(numberLabel);

            centerIcon = new Image { scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            centerIcon.style.position = Position.Absolute;
            centerIcon.style.width = tileSize * 0.46f;
            centerIcon.style.height = tileSize * 0.46f;
            centerIcon.style.marginBottom = tileSize * 0.06f;
            centerIcon.style.display = DisplayStyle.None;
            FgRoot.Add(centerIcon);

            cornerIcon = new Image { scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            cornerIcon.style.position = Position.Absolute;
            cornerIcon.style.right = tileSize * 0.11f;
            cornerIcon.style.top = tileSize * 0.09f;
            cornerIcon.style.width = tileSize * 0.27f;
            cornerIcon.style.height = tileSize * 0.27f;
            cornerIcon.style.display = DisplayStyle.None;
            FgRoot.Add(cornerIcon);

            float badgeSize = Mathf.Max(26f, tileSize * 0.28f);
            badgeDot = new VisualElement { pickingMode = PickingMode.Ignore };
            badgeDot.style.position = Position.Absolute;
            badgeDot.style.right = tileSize * 0.08f;
            badgeDot.style.bottom = tileSize * 0.12f;
            badgeDot.style.width = badgeSize;
            badgeDot.style.height = badgeSize;
            badgeDot.style.borderTopLeftRadius = badgeDot.style.borderTopRightRadius = badgeDot.style.borderBottomLeftRadius = badgeDot.style.borderBottomRightRadius = badgeSize * 0.5f;
            badgeDot.style.alignItems = Align.Center;
            badgeDot.style.justifyContent = Justify.Center;
            badgeDot.style.display = DisplayStyle.None;
            badgeLabel = MakeLabel(string.Empty, badgeSize * 0.64f, Color.white, bold: true);
            badgeDot.Add(badgeLabel);
            FgRoot.Add(badgeDot);
        }

        public void SetCenter(Vector2 center)
        {
            float left = center.x - size * 0.5f;
            float top = center.y - size * 0.5f;
            BgRoot.style.left = FgRoot.style.left = left;
            BgRoot.style.top = FgRoot.style.top = top;
        }

        public void ResetPerFrameTransforms()
        {
            BgRoot.style.scale = FgRoot.style.scale = new Scale(Vector3.one);
            BgRoot.style.opacity = FgRoot.style.opacity = 1f;
            ringLayer.style.display = DisplayStyle.None;
            cornerIcon.style.display = DisplayStyle.None;
            centerIcon.style.display = DisplayStyle.None;
            badgeDot.style.display = DisplayStyle.None;
        }

        public void SetScale(float sx, float sy)
        {
            var sc = new Scale(new Vector3(sx, sy, 1f));
            BgRoot.style.scale = FgRoot.style.scale = sc;
        }

        public void SetOpacity(float alpha)
        {
            BgRoot.style.opacity = FgRoot.style.opacity = alpha;
        }

        public void SetHiddenEmpty()
        {
            BgRoot.style.display = FgRoot.style.display = DisplayStyle.None;
        }

        public void SetCount(int count)
        {
            BgRoot.style.display = FgRoot.style.display = DisplayStyle.Flex;
            if (count <= 0)
            {
                if (SlotTex != null)
                    BgRoot.style.backgroundImage = new StyleBackground(SlotTex);
                BgRoot.style.unityBackgroundImageTintColor = new Color(Shade.r, Shade.g, Shade.b, 0.9f);
                numberLabel.text = string.Empty;
                return;
            }
            if (TileTex != null)
                BgRoot.style.backgroundImage = new StyleBackground(TileTex);
            BgRoot.style.unityBackgroundImageTintColor = VisualTheme.ClayColorForCount(count);
            numberLabel.text = count.ToString();
            numberLabel.style.color = Ink;
        }

        public void SetCustomTile(string text, Color clayColor, Color textColor)
        {
            BgRoot.style.display = FgRoot.style.display = DisplayStyle.Flex;
            if (TileTex != null)
                BgRoot.style.backgroundImage = new StyleBackground(TileTex);
            BgRoot.style.unityBackgroundImageTintColor = clayColor;
            numberLabel.text = text ?? string.Empty;
            numberLabel.style.color = textColor;
        }

        public void SetRing(Color color, float alpha)
        {
            ringLayer.style.display = DisplayStyle.Flex;
            ringLayer.style.unityBackgroundImageTintColor = new Color(color.r, color.g, color.b, alpha);
        }

        public void SetCornerIcon(VisualTheme.Icon icon, float rotDeg, float scaleOverride = 1f, float scaleY = 1f, float flowX = 0f)
        {
            cornerIcon.sprite = VisualTheme.IconSprite(icon);
            cornerIcon.tintColor = new Color(Ink.r, Ink.g, Ink.b, 0.88f);
            cornerIcon.style.display = DisplayStyle.Flex;
            cornerIcon.style.rotate = new Rotate(rotDeg);
            cornerIcon.style.scale = new Scale(new Vector3(scaleOverride, scaleOverride * scaleY, 1f));
            cornerIcon.style.translate = new Translate(flowX, 0f);
        }

        public void SetCenterIcon(VisualTheme.Icon icon, float rotDeg)
        {
            centerIcon.sprite = VisualTheme.IconSprite(icon);
            centerIcon.tintColor = new Color(Ink.r, Ink.g, Ink.b, 0.85f);
            centerIcon.style.display = DisplayStyle.Flex;
            centerIcon.style.rotate = new Rotate(rotDeg);
        }

        public void SetLetterBadge(string letter, Color color)
        {
            badgeDot.style.display = DisplayStyle.Flex;
            badgeDot.style.backgroundColor = color;
            badgeLabel.text = letter;
        }
    }

    // ===========================================================================================
    // Floating Pop Badge (-1, +1, ✕, 제외, 지금!, 열림!, 클리어!)
    // ===========================================================================================
    private sealed class PopBadge : VisualElement
    {
        private readonly Label label;

        public PopBadge()
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.paddingLeft = style.paddingRight = 14;
            style.paddingTop = style.paddingBottom = 4;
            style.borderTopLeftRadius = style.borderTopRightRadius = style.borderBottomLeftRadius = style.borderBottomRightRadius = 18;
            style.borderBottomWidth = 3;
            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;
            style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));
            label = MakeLabel(string.Empty, 24f, Color.white, bold: true);
            label.style.whiteSpace = WhiteSpace.NoWrap;
            Add(label);
            Hide();
        }

        public void Hide() => style.display = DisplayStyle.None;

        public void Show(Vector2 anchor, string text, Color bg, Color fg, float u, float floatDist)
        {
            if (u <= 0.001f)
            {
                Hide();
                return;
            }
            u = Mathf.Clamp01(u);
            style.display = DisplayStyle.Flex;
            label.text = text;
            label.style.color = fg;
            style.backgroundColor = bg;
            style.borderBottomColor = Darker(bg, 0.78f);

            float popIn = Mathf.Clamp01(u / 0.25f);
            float scale = Mathf.LerpUnclamped(0.45f, 1f, EaseOutBack(popIn));
            float fadeOut = u > 0.80f ? 1f - (u - 0.80f) / 0.20f : 1f;
            style.left = anchor.x;
            style.top = anchor.y - EaseOutCubic(u) * floatDist;
            style.scale = new Scale(new Vector3(scale, scale, 1f));
            style.opacity = Mathf.Clamp01(popIn * 3f) * fadeOut;
        }
    }

    // ===========================================================================================
    // Vector Icons (Painter2D)
    // ===========================================================================================
    private enum VectorIconKind { Close, Replay, ChevronLeft, ChevronRight, Check }

    private sealed class VectorIcon : VisualElement
    {
        private readonly VectorIconKind kind;
        private readonly Color tint;

        public VectorIcon(VectorIconKind kind, Color tint, float size)
        {
            this.kind = kind;
            this.tint = tint;
            pickingMode = PickingMode.Ignore;
            style.width = size;
            style.height = size;
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext mgc)
        {
            Rect r = contentRect;
            if (r.width < 2f)
                return;
            float s = Mathf.Min(r.width, r.height) / 24f;
            Vector2 o = new Vector2(r.x + (r.width - 24f * s) * 0.5f, r.y + (r.height - 24f * s) * 0.5f);
            Vector2 P(float x, float y) => o + new Vector2(x * s, y * s);
            Painter2D p = mgc.painter2D;
            p.strokeColor = tint;
            p.lineWidth = 2.8f * s;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;

            switch (kind)
            {
                case VectorIconKind.Close:
                    p.BeginPath(); p.MoveTo(P(6, 6)); p.LineTo(P(18, 18)); p.Stroke();
                    p.BeginPath(); p.MoveTo(P(18, 6)); p.LineTo(P(6, 18)); p.Stroke();
                    break;
                case VectorIconKind.ChevronLeft:
                    p.BeginPath(); p.MoveTo(P(15, 5)); p.LineTo(P(8.5f, 12)); p.LineTo(P(15, 19)); p.Stroke();
                    break;
                case VectorIconKind.ChevronRight:
                    p.BeginPath(); p.MoveTo(P(9, 5)); p.LineTo(P(15.5f, 12)); p.LineTo(P(9, 19)); p.Stroke();
                    break;
                case VectorIconKind.Check:
                    p.BeginPath(); p.MoveTo(P(4.5f, 12.5f)); p.LineTo(P(9.8f, 17.8f)); p.LineTo(P(19.5f, 6.8f)); p.Stroke();
                    break;
                case VectorIconKind.Replay:
                    p.lineWidth = 2.4f * s;
                    p.BeginPath(); p.Arc(P(12, 12), 7.4f * s, 30f, 320f); p.Stroke();
                    p.BeginPath(); p.MoveTo(P(17.5f, 4.8f)); p.LineTo(P(18.6f, 9.6f)); p.LineTo(P(13.8f, 9.2f)); p.Stroke();
                    break;
            }
        }
    }

    // ------------------------------------------------------------------------------------------- shared vortex drawer
    private static void DrawPortalSpiral(Painter2D p, Vector2 center, float radius, float angleDeg, float open, float alpha)
    {
        Color c = Color.Lerp(new Color(PortalPurple.r, PortalPurple.g, PortalPurple.b, 0.42f), PortalPurple, open);
        c.a *= alpha;
        p.strokeColor = c;
        p.lineWidth = Mathf.Lerp(4.2f, 6.5f, open);
        p.lineCap = LineCap.Round;
        p.lineJoin = LineJoin.Round;

        for (int arm = 0; arm < 2; arm++)
        {
            float baseDeg = angleDeg + arm * 180f;
            p.BeginPath();
            const int pts = 18;
            for (int k = 0; k < pts; k++)
            {
                float t = k / (float)(pts - 1);
                float r = radius * Mathf.Lerp(1f, 0.22f, t);
                float rad = (baseDeg + t * 210f) * Mathf.Deg2Rad;
                Vector2 pt = center + new Vector2(Mathf.Cos(rad) * r, Mathf.Sin(rad) * r * 0.92f);
                if (k == 0) p.MoveTo(pt); else p.LineTo(pt);
            }
            p.Stroke();
        }
    }

    private static void Stretch(VisualElement e)
    {
        e.style.position = Position.Absolute;
        e.style.left = e.style.top = e.style.right = e.style.bottom = 0;
    }

    private static float Bump(float x, float start, float length)
    {
        float u = (x - start) / length;
        return u <= 0f || u >= 1f ? 0f : Mathf.Sin(u * Mathf.PI);
    }
}
