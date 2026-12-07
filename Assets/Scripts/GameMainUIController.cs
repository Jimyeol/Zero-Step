using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
#if UNITY_EDITOR
using UnityEditor;
#endif
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
using GoogleMobileAds.Api;
#endif

/// <summary>
/// UI Toolkit 기반 게임 상단 UI 컨트롤러.
/// STAGE 텍스트와 진행도 ProgressBar를 GameManager와 연동한다.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class GameMainUIController : MonoBehaviour
{
    public static bool IsVibrationEnabled { get; private set; } = true;
    private const string SaveKeySoundOn = "SettingSoundOn";
    private const string SaveKeyVibrationOn = "SettingVibrationOn";
    private const string SaveKeyLanguageSelection = "SettingLanguageSelection";
    private const string SaveKeyRemoveAdsEntitlement = "RemoveAdsEntitled";
    private const string SaveKeyHintCharges = "AssistHintCharges";
    private const string SaveKeyHintNextRechargeUnix = "AssistHintNextRechargeUnix";
    private const string SaveKeySkipCharges = "AssistSkipCharges";
    private const string SaveKeySkipNextRechargeUnix = "AssistSkipNextRechargeUnix";
    private const string SaveKeyCurrentHearts = "CurrentHearts";
    private const string SaveKeyCurrentHeartsMax = "CurrentHeartsMax";
    private const string SaveKeyHeartWaitRefillUnix = "HeartWaitRefillUnix";
    private const string PrivacyUrl = "https://www.naver.com";
    private const string SupportEmailAddress = "mazecubestudio@gmail.com";
    private const string NeonPressBaseClass = "neon-press-button";
    private const string NeonPressWarmClass = "neon-press-button-warm";
    private const string NeonPressActiveClass = "neon-press-active";
    private const string AndroidReleaseBannerAdUnitId = "ca-app-pub-1863948941169747/1159516189";
    private const string IOSReleaseBannerAdUnitId = "ca-app-pub-1863948941169747/3645749158";
    private const string AndroidTestBannerAdUnitId = "ca-app-pub-3940256099942544/6300978111";
    private const string IOSTestBannerAdUnitId = "ca-app-pub-3940256099942544/2934735716";
    private const string AndroidReleaseInterstitialAdUnitId = "ca-app-pub-1863948941169747/3047278507";
    private const string IOSReleaseInterstitialAdUnitId = "ca-app-pub-1863948941169747/9983863158";
    private const string AndroidTestInterstitialAdUnitId = "ca-app-pub-3940256099942544/1033173712";
    private const string IOSTestInterstitialAdUnitId = "ca-app-pub-3940256099942544/4411468910";
    private const string AndroidReleaseRewardedAdUnitId = "ca-app-pub-1863948941169747/7021684124";
    private const string IOSReleaseRewardedAdUnitId = "ca-app-pub-1863948941169747/6383389878";
    private const string AndroidTestRewardedAdUnitId = "ca-app-pub-3940256099942544/5224354917";
    private const string IOSTestRewardedAdUnitId = "ca-app-pub-3940256099942544/1712485313";
    private const string AndroidReleaseStageSkipRewardedAdUnitId = "ca-app-pub-1863948941169747/4356131957";
    private const string IOSReleaseStageSkipRewardedAdUnitId = "ca-app-pub-1863948941169747/6100458466";
    private const string AndroidTestStageSkipRewardedAdUnitId = "ca-app-pub-3940256099942544/5224354917";
    private const string IOSTestStageSkipRewardedAdUnitId = "ca-app-pub-3940256099942544/1712485313";
    private const string StageSkipRewardName = "Stage Skip";
    private const int StageSkipRewardAmount = 1;
    private const string HintRewardName = "Hint Preview";
    private const int HintRewardAmount = 1;
    private const int StageTransitionInterstitialFirstEligibleStage = 12;
    private const int StageTransitionInterstitialMinStageGap = 5;
    private const float StageTransitionInterstitialCooldownSeconds = 180f;
    private const int LegacyMaxHearts = 3;
    private const int MaxHearts = 5;
    private const long HeartWaitRefillSeconds = 3L * 60L;
    private static readonly float[] RewardedLoadRetryDelaysSeconds = { 5f, 15f, 45f };
    private const int MaxHintCharges = 3;
    private const int MaxSkipCharges = 1;
    private const float SkipConfirmWindowSeconds = 2.5f;
    private const long HintRechargeSeconds = 15L * 60L;
    private const long SkipRechargeSeconds = 30L * 60L;
    private const float IdleHintBonusDelaySeconds = 40f;
    private const float IdleHintBonusDebugLogCooldownSeconds = 3f;
    private const int MaxIdleStageHintBonus = 1;
    private const float TopHudBasePaddingPx = 64f;
    private const float BannerToButtonsMinimumGapDp = 16f;
    private const float BannerRetryBaseDelaySeconds = 30f;
    private const float TopHudBackdropBaseTopPx = 26f;
    private const float CompactTopHudBasePaddingPx = 42f;
    private const float CompactTopHudBackdropBaseTopPx = 18f;
    private const float TabletTopHudBasePaddingPx = 56f;
    private const float TabletTopHudBackdropBaseTopPx = 22f;
    private const float CompactBottomBarExtraSpacingPx = 16f;
    private const float CompactBottomBarNoBannerReservePx = 48f;
    private const float TabletBottomBarExtraSpacingPx = 32f;
    private const float TallPhoneTopGameplayFloorNormalized = 0.22f;
    private const float TallPhoneBottomGameplayFloorNormalized = 0.22f;
    private const float TallPhoneTopGameplayGapNormalized = 0.02f;
    private const float TallPhoneBottomGameplayGapNormalized = 0.04f;
    private const float TabletTopGameplayFloorNormalized = 0.255f;
    private const float TabletBottomGameplayFloorNormalized = 0.3f;
    private const float TabletTopGameplayGapNormalized = 0.075f;
    private const float TabletBottomGameplayGapNormalized = 0.095f;
    private const float LargeScreenTopGameplayFloorNormalized = 0.23f;
    private const float LargeScreenBottomGameplayFloorNormalized = 0.25f;
    private const float LargeScreenTopGameplayGapNormalized = 0.035f;
    private const float LargeScreenBottomGameplayGapNormalized = 0.055f;
    private const float CompactTopGameplayFloorNormalized = 0.18f;
    private const float CompactBottomGameplayFloorNormalized = 0.255f;
    private const float CompactTopGameplayGapNormalized = 0.018f;
    private const float CompactBottomGameplayGapNormalized = 0.06f;
    private const float DefaultMinimumCenterBandNormalized = 0.42f;
    private const float ClayGameplayFloorNormalized = 0.1f;
    private const float ClayTopGameplayGapNormalized = 0.03f;
    private const float ClayBottomGameplayGapNormalized = 0.035f;
    private const float CompactMinimumCenterBandNormalized = 0.38f;
    private const float TabletPortraitMinAspect = 0.68f;
    private const float TabletPortraitMaxAspect = 0.9f;
    private const float TabletPortraitMinSafeWidthPx = 720f;
    private const float LargeScreenMinSafeWidthPx = 1250f;
    private const float LargeScreenMinSafeHeightPx = 1900f;
    private const float CompactPortraitUsableHeightPx = 1400f;
    private const float CompactLandscapeUsableHeightPx = 1700f;
    private const string LayoutTallPhoneClass = "layout-tall-phone";
    private const string LayoutTablet4By3Class = "layout-tablet-4by3";
    private const string LayoutCompactHeightClass = "layout-compact-height";
    private const string LayoutLargeScreenClass = "layout-large-screen";
    private const string TutorialScheduleResourcePath = "Tutorials/help_tutorial_schedule";
    private const string StageSnackbarScheduleResourcePath = "Tutorials/stage_snackbar_schedule";
    private const string TutorialDismissedKeyPrefix = "TutorialDismissed_";
    private const string TutorialSeenInSettingsKeyPrefix = "TutorialSeenInSettings_";
    private const string TutorialTypeBasicPath = "BasicPath";
    private const string TutorialTypeShortCircuit = "ShortCircuit";
    private const string TutorialTypeCrossBlast = "CrossBlast";
    private const string TutorialTypeFixedKnot = "FixedKnot";
    private const string TutorialTypeTwinLink = "TwinLink";
    private const string TutorialTypeIgniter = "Igniter";
    private const string TutorialTypeBlindCurtain = "BlindCurtain";
    private const string TutorialTypeBlackout = "Blackout";
    private const string TutorialTypeCharge = "Charge";
    private const string TutorialTypePortal = "Portal";
    private const string TutorialTypeBlackOutAlias = "BlackOut";
    private const string ShortCircuitTutorialDemoDirection = "Right";
    private const float TutorialHandFallbackSize = 100f;
    private const float TutorialTrailHeight = 14f;
    private const float TutorialBlockedMarkerSize = 58f;
    private const int TutorialSpecialCellCount = 9;
    private const float TutorialSpecialLineThickness = 14f;
    private const float TutorialSpecialMarkerSize = 58f;
    private const float TutorialSpecialPulseSize = 72f;
    private const string CrossBlastSpriteResourcePath = "Sprites/corss_blast_tile";
    private const string FixedKnotSpriteResourcePath = "Sprites/fixed_knot_tile";
    private const string IgniterSpriteResourcePath = "Sprites/igniter_tile";
    private const string BlindCurtainSpriteResourcePath = "Sprites/blind_curtain_tile";
    private const string DefaultUIButtonSfxResourcePath = "Sounds/click";
    private const string DefaultCancelSfxResourcePath = "Sounds/cancel";
    private const string DefaultConfirmSfxResourcePath = "Sounds/confirm";
    private const string DefaultSnackbarSfxResourcePath = "Sounds/snackbar";
    private const string DefaultHintSfxResourcePath = "Sounds/hint";
    private const string DefaultSkipSfxResourcePath = "Sounds/skip";
    private const float UISfxVolumeMultiplier = 0.5f;
    private const string IntroSeenPreferenceKey = "ZeroStep.IntroSeen";
    private const float FinalCreditsSkipHoldSeconds = 2f;
    private const float FinalCreditsRollDurationSeconds = 28f;
    private const float FinalCreditsSkipBaseBottomPx = 42f;
    private const float FinalCreditsSkipBaseRightPx = 34f;
    private const float FinalCreditsButtonPanelBaseBottomPx = 118f;
    private const float FinalCreditsUpdatePanelBaseBottomPx = 218f;
    private const float FinalCreditsFinaleIntroSeconds = 1.55f;
    private const float FinalCreditsFinaleFadeSeconds = 1.25f;

    private static readonly Color[] TutorialNumberPalette =
    {
        new Color32(0x70, 0xDF, 0xF8, 0xFF),
        new Color32(0x54, 0xF5, 0xA4, 0xFF),
        new Color32(0xFA, 0xA1, 0x66, 0xFF),
        new Color32(0xF5, 0x5F, 0xD5, 0xFF),
        new Color32(0xA7, 0x7C, 0xFF, 0xFF),
        new Color32(0xF7, 0xE7, 0x5C, 0xFF),
        new Color32(0xFF, 0x5D, 0x73, 0xFF),
        new Color32(0xB6, 0xF8, 0x5C, 0xFF),
        new Color32(0x5B, 0x8C, 0xFF, 0xFF),
        new Color32(0xF4, 0xF0, 0xFF, 0xFF)
    };

    private static readonly string[] TutorialSpecialCellThemeClasses =
    {
        "tutorial-special-cell-cross",
        "tutorial-special-cell-fixed",
        "tutorial-special-cell-twin",
        "tutorial-special-cell-igniter",
        "tutorial-special-cell-blind",
        "tutorial-special-cell-blackout",
        "tutorial-special-cell-hidden"
    };

    [Serializable]
    private class HelpTutorialScheduleData
    {
        public HelpTutorialEntryData[] entries;
    }

    [Serializable]
    private class HelpTutorialEntryData
    {
        public string id;
        public int stageIndex;
        public string tutorialType = TutorialTypeBasicPath;
        public string titleKey;
        public string title = "기본 플레이 방법";
        public string descriptionKey;
        public string description = "왼쪽(1) → 중앙(2) → 오른쪽(1) → 중앙으로 이동하면 카운트가 줄어들며 클리어됩니다.";
        public string instructionTextKey;
        public string instructionText;
        public string closeButtonTextKey;
        public string closeButtonText = "확인";
    }

    private class SpecialTutorialPreset
    {
        public readonly string tutorialType;
        public readonly string themeClass;
        public readonly string spritePath;
        public readonly string initialHintKey;
        public readonly int focusCell;

        public SpecialTutorialPreset(string tutorialType, string themeClass, string spritePath, string initialHintKey, int focusCell)
        {
            this.tutorialType = tutorialType;
            this.themeClass = themeClass;
            this.spritePath = spritePath;
            this.initialHintKey = initialHintKey;
            this.focusCell = focusCell;
        }
    }

    [Serializable]
    private class StageSnackbarScheduleData
    {
        public StageSnackbarEntryData[] entries;
    }

    [Serializable]
    private class StageSnackbarEntryData
    {
        public string id;
        public int stageIndex;
        public int targetStageIndex;
        public string messageKey;
        public string message = "새로운 타입의 타일이 열립니다! {remainingStages}스테이지 남았습니다.";
        public float duration = 2.8f;
    }

    private enum HeartRefillMode
    {
        RewardedAd,
        SessionPlayReward
    }

    private enum ResponsiveLayoutProfile
    {
        Unknown,
        TallPhone,
        Tablet4By3,
        CompactHeight,
        LargeScreen
    }

    [Header("UI Toolkit 참조 (자동 캐싱)")]
    [SerializeField] private UIDocument uiDocument;
    [Header("배너 레이아웃")]
    [SerializeField] private float bottomBarExtraSpacing = 26f;
    [SerializeField] private float bottomBarNoBannerReservePx = 80f;
    [SerializeField] [Range(0.1f, 1f)] private float bannerHeightPollInterval = 0.25f;
    [Header("스테이지 스낵바")]
    [SerializeField] private float stageSnackbarExtraSpacing = 220f;
    [SerializeField] [Range(1f, 8f)] private float stageSnackbarDefaultDuration = 2.8f;
    [Header("UI 버튼 사운드")]
    [SerializeField] private string uiButtonSfxResourcePath = DefaultUIButtonSfxResourcePath;
    [SerializeField] private AudioClip clickSfxClip;
    [SerializeField] private AudioClip cancelSfxClip;
    [SerializeField] private AudioClip confirmSfxClip;
    [SerializeField] private AudioClip snackbarSfxClip;
    [SerializeField] private AudioClip hintSfxClip;
    [SerializeField] private AudioClip skipSfxClip;
    [SerializeField] [Range(0f, 1f)] private float uiButtonSfxVolume = 1f;
    [Header("스플래시")]
    [SerializeField] [Range(2f, 20f)] private float splashMaximumWait = 8f;
    [SerializeField] [Range(0.05f, 1f)] private float splashFadeOutDuration = 0.35f;

    private Label stageTitleLabel;
    private Label stageNumberLabel;
    private VisualElement stageContainer;
    private VisualElement debugStageJumpOverlay;
    private TextField debugStageJumpInput;
    private Label debugStageJumpStatusLabel;
    private Button debugStageJumpCancelButton;
    private Button debugStageJumpConfirmButton;
    private ProgressBar gameProgressBar;
    private Button settingButton;
    private Image settingIcon;
    private VisualElement topBar;
    private VisualElement topHudBackdrop;

    private Button hintButton;
    private Image hintIcon;
    private VisualElement hintBadge;
    private Label hintBadgeText;
    private VisualElement hintLoadingOverlay;
    private ProgressBar hintLoadingProgress;
    private Label hintLoadingLabel;
    private Coroutine hintLoadingRoutine;
    private bool isHintLoadingVisible;
    private Button skipButton;
    private Image skipIcon;
    private VisualElement skipBadge;
    private Label skipBadgeText;
    private Button resetButton;
    private Image resetIcon;
    private Button undoButton;
    private Image undoIcon;
    private float nextUndoButtonRefreshTime;
    private Button blockAdsButton;
    private Image blockIcon;
    private VisualElement settingPopupOverlay;
    private Button settingCloseButton;
    private Image settingCloseIcon;
    private bool isSettingPopupOpen;
    private VisualElement resetConfirmOverlay;
    private Button resetConfirmCancelButton;
    private Button resetConfirmOkButton;

    private Button soundSwitchButton;
    private Label soundSwitchLabel;
    private Button vibrationSwitchButton;
    private Label vibrationSwitchLabel;
    private Image soundIcon;
    private Image vibrationIcon;
    private Image helpIcon;
    private Image languageIcon;
    private ScrollView settingScrollView;
    private VisualElement effectLevelRow;
    private Label effectLevelRowLabel;
    private Button effectLevelFullButton;
    private Button effectLevelReducedButton;
    private Button effectLevelMinimalButton;

    private Button helpButton;
    private Button languageButton;
    private Button rateButton;
    private Button removeAdsButton;
    private Button emailButton;
    private Button resetDataButton;
    private Button privacyPolicyButton;
    private Button termsButton;
    private Label settingTitleTextLabel;
    private Label gameSettingSectionLabel;
    private Label helpLanguageSectionLabel;
    private Label recommendServiceSectionLabel;
    private Label dataPolicySectionLabel;
    private Label soundRowLabel;
    private Label vibrationRowLabel;
    private Label helpMenuLabel;
    private Label languageMenuLabel;
    private Label resetConfirmTitleLabel;
    private Label resetConfirmMessageLabel;
    private VisualElement languageSelectOverlay;
    private VisualElement languageSelectDialog;
    private Label languageSelectTitleLabel;
    private Button languageSelectCloseButton;
    private Image languageSelectCloseIcon;
    private VisualElement languageOptionList;
    private VisualElement tutorialOverlay;
    private VisualElement tutorialDialog;
    private VisualElement tutorialBasicDemoBoard;
    private VisualElement tutorialBasicTrailLeftCenter;
    private VisualElement tutorialBasicTrailCenterRight;
    private VisualElement tutorialShortCircuitDemoBoard;
    private VisualElement tutorialShortCircuitExitTrail;
    private VisualElement tutorialShortCircuitBlockedEntry;
    private VisualElement tutorialSpecialDemoBoard;
    private VisualElement tutorialSpecialTrailA;
    private VisualElement tutorialSpecialTrailB;
    private VisualElement tutorialSpecialTrailC;
    private VisualElement tutorialSpecialBeamHorizontal;
    private VisualElement tutorialSpecialBeamVertical;
    private VisualElement tutorialSpecialPairLine;
    private VisualElement tutorialSpecialPulse;
    private VisualElement tutorialSpecialRevealPulseA;
    private VisualElement tutorialSpecialRevealPulseB;
    private VisualElement tutorialSpecialBlockedMarker;
    private Label tutorialTitleLabel;
    private Label tutorialDescriptionLabel;
    private Label tutorialStepHintLabel;
    private Button tutorialCloseButton;
    private Image tutorialCloseIcon;
    private Button tutorialConfirmButton;
    private Button tutorialPreviousButton;
    private Label tutorialPreviousButtonLabel;
    private Button tutorialNextButton;
    private Label tutorialNextButtonLabel;
    private VisualElement tutorialTileLeft;
    private VisualElement tutorialTileCenter;
    private VisualElement tutorialTileRight;
    private VisualElement tutorialShortTileTopLeft;
    private VisualElement tutorialShortTileTopRight;
    private VisualElement tutorialShortTileBottomLeft;
    private VisualElement tutorialShortTileBottomRight;
    private Label tutorialTileLeftCount;
    private Label tutorialTileCenterCount;
    private Label tutorialTileRightCount;
    private Label tutorialShortTileTopLeftCount;
    private Label tutorialShortTileTopRightCount;
    private Label tutorialShortTileBottomLeftCount;
    private Label tutorialShortTileBottomRightCount;
    private Label tutorialShortTileBottomLeftArrow;
    private Label tutorialShortCircuitBlockedEntryLabel;
    private Label tutorialSpecialBlockedLabel;
    private Image tutorialHandImage;
    private Image tutorialShortCircuitTileImage;
    private Image tutorialShortCircuitHandImage;
    private Image tutorialSpecialHandImage;
    private readonly VisualElement[] tutorialSpecialCells = new VisualElement[TutorialSpecialCellCount];
    private readonly Image[] tutorialSpecialSprites = new Image[TutorialSpecialCellCount];
    private readonly Label[] tutorialSpecialCounts = new Label[TutorialSpecialCellCount];
    private readonly Label[] tutorialSpecialBadges = new Label[TutorialSpecialCellCount];
    private readonly Dictionary<string, Sprite> tutorialSpriteCache = new Dictionary<string, Sprite>();
    private Image heart1Image;
    private Image heart2Image;
    private Image heart3Image;
    private Image heart4Image;
    private Image heart5Image;
    private VisualElement heartDepletedOverlay;
    private VisualElement heartDepletedDialog;
    private Label heartDepletedTitleLabel;
    private Label heartDepletedMessageLabel;
    private Label heartRefillRewardHintLabel;
    private Button heartRefillAdButton;
    private Button heartWaitRefillButton;
    private float skipConfirmDeadline = -1f;
    private int bannerLoadRetryCount;
    private float nextBannerRetryTime = -1f;
    private bool pendingBannerShowAfterSplash;
    private long heartWaitRefillUnix;
    private float nextHeartWaitButtonRefreshTime;
    private bool rewardedAdLastLoadFailed;
    private int rewardedAdLoadRetryCount;
    private float nextRewardedAdRetryTime = -1f;
    private Label heartRefillStatusLabel;
    private VisualElement bottomBar;
    private VisualElement stageSnackbar;
    private Label stageSnackbarLabel;
    private VisualElement bannerAdContainer;
    private Label bannerAdPlaceholder;
    private VisualElement finalCreditsOverlay;
    private Label finalCreditsTitleLabel;
    private ScrollView finalCreditsScrollView;
    private VisualElement finalCreditsContent;
    private Button finalCreditsSkipButton;
    private VisualElement finalCreditsSkipProgressTop;
    private VisualElement finalCreditsSkipProgressRight;
    private VisualElement finalCreditsSkipProgressBottom;
    private VisualElement finalCreditsSkipProgressLeft;
    private VisualElement finalCreditsButtonPanel;
    private Button finalCreditsMainButton;
    private Button finalCreditsReplayButton;
    private Button finalCreditsUpdateButton;
    private VisualElement finalCreditsUpdatePanel;
    private Button finalCreditsUpdateCloseButton;
    private Label finalCreditsUpdateTitleLabel;
    private Label finalCreditsUpdateMessageLabel;
    private VisualElement finalCreditsFadePanel;
    private VisualElement finalCreditsFinaleLayer;
    private VisualElement finalCreditsFinaleRingOuter;
    private VisualElement finalCreditsFinaleRingInner;
    private Label finalCreditsFinaleTitleLabel;
    private Label finalCreditsFinaleSubtitleLabel;
    private AudioSource uiButtonSfxAudioSource;
    private AudioClip uiButtonSfxClip;
    private bool uiButtonSfxMissingLogged;
    private Sprite heartFilledSprite;
    private Sprite heartEmptySprite;
    private bool isSoundOn = true;
    private bool isVibrationOn = true;
    private string selectedLanguageCode = GameLocalization.LanguageAuto;
    private string activeLanguageCode = "en";
    public string ActiveLanguageCode => activeLanguageCode;
    private bool isDebugBuildCached;
    private volatile bool pendingBannerLoadFromInitialize;
    private volatile bool pendingRewardedAdLoadFromInitialize;
    private volatile bool pendingStageSkipRewardedAdLoadFromInitialize;
    private volatile bool pendingInterstitialLoadFromInitialize;
    private volatile bool pendingShowRewardedAd;
    private float reservedBannerHeightPx;
    private float nextBannerHeightPollTime;
    private int cachedScreenWidth = -1;
    private int cachedScreenHeight = -1;
    private Rect cachedSafeArea;
    private float topGameplayMarginNormalized;
    private float bottomGameplayMarginNormalized;
    private bool hasResolvedGameplayLayout;
    private ResponsiveLayoutProfile activeResponsiveLayoutProfile = ResponsiveLayoutProfile.Unknown;
    private ResponsiveLayoutProfile lastLoggedResponsiveLayoutProfile = ResponsiveLayoutProfile.Unknown;
    private float topGameplayGapNormalized = TallPhoneTopGameplayGapNormalized;
    private float bottomGameplayGapNormalized = TallPhoneBottomGameplayGapNormalized;
    private float topGameplayFloorNormalized = TallPhoneTopGameplayFloorNormalized;
    private float bottomGameplayFloorNormalized = TallPhoneBottomGameplayFloorNormalized;
    private float minimumCenterBandNormalized = DefaultMinimumCenterBandNormalized;
    private float responsiveTopHudBasePaddingPx = TopHudBasePaddingPx;
    private float responsiveTopHudBackdropBaseTopPx = TopHudBackdropBaseTopPx;
    private float responsiveBottomBarExtraSpacingPx = -1f;
    private float responsiveBottomBarNoBannerReservePx = -1f;
    private bool gameplayLayoutMeasurementScheduled;
    private float lastLoggedTopGameplayMarginNormalized = -1f;
    private float lastLoggedBottomGameplayMarginNormalized = -1f;
    private float lastLoggedCenterBandNormalized = -1f;
    private int currentHearts = MaxHearts;
    private int hintCharges = MaxHintCharges;
    private long hintNextRechargeUnix;
    private int idleStageHintBonus;
    private bool idleHintBonusGrantedThisStage;
    private bool idleHintBonusSuppressedUntilActivity;
    private bool idleHintBonusCheckRunning;
    private float lastGameplayActivityTime;
    private float nextIdleHintBonusDebugLogTime;
    private Coroutine idleHintBonusBounceRoutine;
    private int skipCharges = MaxSkipCharges;
    private long skipNextRechargeUnix;
    private float nextAssistEconomyUiRefreshTime;
    private bool isWaitingForHeartRefill;
    private bool isDebugStageJumpPopupOpen;
    private bool isLanguageSelectionPopupOpen;
    private bool isTutorialPopupOpen;
    private bool activeTutorialOpenedFromSettings;
    private bool hasStaticTutorialInstructionText;
    private int currentStageIndexForUI = 1;
    private Coroutine tutorialAnimationRoutine;
    private HelpTutorialEntryData activeTutorialEntry;
    private readonly List<HelpTutorialEntryData> helpTutorialEntries = new List<HelpTutorialEntryData>();
    private readonly Dictionary<int, List<HelpTutorialEntryData>> helpTutorialEntriesByStage = new Dictionary<int, List<HelpTutorialEntryData>>();
    private readonly Dictionary<int, List<StageSnackbarEntryData>> stageSnackbarEntriesByStage = new Dictionary<int, List<StageSnackbarEntryData>>();
    private readonly HashSet<string> shownStageSnackbarIdsThisSession = new HashSet<string>();
    private int tutorialAnimationVersion;
    private int stageSnackbarAnimationVersion;
    private Coroutine splashFadeRoutine;
    private bool isSplashActive;
    private bool isSplashClosing;
    private float splashStartTime;
    private bool splashStageReady;
    private bool splashBannerReady;
    private bool splashHeartRewardedReady;
    private bool splashStageSkipRewardedReady;
    private bool splashInterstitialReady;
    private bool splashTimerStarted;
    private bool endingBootstrapForcesSplashReady;
    private float stageTransitionInterstitialSessionStartRealtime;
    private float lastStageTransitionInterstitialShownRealtime;
    private int lastStageTransitionInterstitialShownStage;
    private bool hasShownStageTransitionInterstitialThisSession;
    private VisualElement splashOverlay;
    private VisualElement splashIntro;
    private System.Action<float> splashIntroSetTime;
    private bool splashSkipRequested;
    private Label splashLoadingLabel;
    private VisualElement splashLoadingProgressFill;
    private HeartRefillMode currentHeartRefillMode = HeartRefillMode.RewardedAd;
    private int currentSessionPlayRewardMinutes;
    private Coroutine stageSnackbarRoutine;
    private Coroutine finalCreditsRollRoutine;
    private Coroutine finalCreditsFinaleRoutine;
    private FinalEndingSnapshot activeFinalEndingSnapshot;
    private GameManager finalEndingGameManager;
    private bool isEndingOverlayOpen;
    private bool isFinalCreditsReplay;
    private bool isFinalCreditsSkipHolding;
    private bool isFinalCreditsUpdateOpen;
    private bool isFinalCreditsButtonPanelOpen;
    private float finalCreditsSkipHoldElapsed;
    private int finalCreditsSkipPointerId = -1;
    private int finalCreditsAnimationVersion;
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
    private BannerView bannerView;
    private RewardedAd rewardedAd;
    private bool isRewardedAdLoading;
    private bool rewardEarnedThisShow;
    private RewardedAd stageSkipRewardedAd;
    private bool isStageSkipRewardedAdLoading;
    private bool stageSkipRewardEarnedThisShow;
    private Action pendingStageSkipRewardCompletionAction;
    private string pendingStageSkipRewardEventPrefix = "stage_skip";
    private InterstitialAd stageTransitionInterstitialAd;
    private bool isStageTransitionInterstitialAdLoading;
    private bool isStageTransitionInterstitialShowing;
    private Action pendingStageTransitionInterstitialCompletionAction;
    private int pendingStageTransitionInterstitialCompletedStage;
#endif
    [Header("ProgressBar Animation")]
    [SerializeField] private float progressAnimDuration = 0.25f;
    private float displayedProgressValue;
    private Coroutine progressAnimRoutine;
    private readonly Dictionary<VisualElement, int> buttonPressAnimationVersion = new Dictionary<VisualElement, int>();

    private enum UISfxKind
    {
        Click,
        Cancel,
        Confirm,
        Hint,
        Skip
    }
    private readonly Dictionary<VisualElement, int> heartAnimationVersion = new Dictionary<VisualElement, int>();
    private int heartPopupAnimationVersion;
    private int stageClearAnimationVersion;
    private int gameplayFeedbackAnimationVersion;

    /// <summary>현재 스테이지 시작 시 전체 타일 카운트(합).</summary>
    private int initialTileCount;

    private void Awake()
    {
        isDebugBuildCached = Debug.isDebugBuild;
        stageTransitionInterstitialSessionStartRealtime = Time.realtimeSinceStartup;
        lastStageTransitionInterstitialShownRealtime = stageTransitionInterstitialSessionStartRealtime;
        lastStageTransitionInterstitialShownStage = 0;
        hasShownStageTransitionInterstitialThisSession = false;
        LoadSavedSettings();
        LoadAssistEconomyState();
        LoadHeartState();
        IsVibrationEnabled = isVibrationOn;

        // UIDocument 자동 캐싱
        if (uiDocument == null)
            uiDocument = GetComponent<UIDocument>();

        if (uiDocument == null)
        {
            Debug.LogWarning("[GameMainUIController] UIDocument를 찾을 수 없습니다.");
            return;
        }

        VisualElement root = uiDocument.rootVisualElement;
        StyleSheet mainStyleSheet = Resources.Load<StyleSheet>("GameMainUI");
        if (mainStyleSheet != null && !root.styleSheets.Contains(mainStyleSheet))
            root.styleSheets.Add(mainStyleSheet);
        ApplyVisualThemeStyles(root);
        InitializeSplashState();

        topBar = root.Q<VisualElement>("TopBar");
        topHudBackdrop = root.Q<VisualElement>("TopHudBackdrop");
        stageContainer = root.Q<VisualElement>("StageContainer");
        stageTitleLabel = root.Q<Label>("StageTitle");
        stageNumberLabel = root.Q<Label>("StageNumber");
        debugStageJumpOverlay = root.Q<VisualElement>("DebugStageJumpOverlay");
        debugStageJumpInput = root.Q<TextField>("DebugStageJumpInput");
        debugStageJumpStatusLabel = root.Q<Label>("DebugStageJumpStatusLabel");
        debugStageJumpCancelButton = root.Q<Button>("DebugStageJumpCancelButton");
        debugStageJumpConfirmButton = root.Q<Button>("DebugStageJumpConfirmButton");
        gameProgressBar = root.Q<ProgressBar>("GameProgress");
        settingButton = root.Q<Button>("SettingButton");
        settingIcon = root.Q<Image>("SettingIcon");

        hintButton = root.Q<Button>("HintButton");
        hintIcon = root.Q<Image>("HintIcon");
        hintBadge = root.Q<VisualElement>("HintBadge");
        hintBadgeText = root.Q<Label>("HintBadgeText");
        hintLoadingOverlay = root.Q<VisualElement>("HintLoadingOverlay");
        hintLoadingProgress = root.Q<ProgressBar>("HintLoadingProgress");
        hintLoadingLabel = root.Q<Label>("HintLoadingLabel");
        skipButton = root.Q<Button>("SkipButton");
        skipIcon = root.Q<Image>("SkipIcon");
        skipBadge = root.Q<VisualElement>("SkipAdBadge");
        skipBadgeText = root.Q<Label>("SkipAdBadgeText");
        resetButton = root.Q<Button>("ResetButton");
        resetIcon = root.Q<Image>("ResetIcon");
        undoButton = root.Q<Button>("UndoButton");
        undoIcon = root.Q<Image>("UndoIcon");
        blockAdsButton = root.Q<Button>("BlockAdsButton");
        blockIcon = root.Q<Image>("BlockIcon");
        settingPopupOverlay = root.Q<VisualElement>("SettingPopupOverlay");
        settingCloseButton = root.Q<Button>("SettingCloseButton");
        settingCloseIcon = root.Q<Image>("SettingCloseIcon");
        resetConfirmOverlay = root.Q<VisualElement>("ResetConfirmOverlay");
        resetConfirmCancelButton = root.Q<Button>("ResetConfirmCancelButton");
        resetConfirmOkButton = root.Q<Button>("ResetConfirmOkButton");
        resetConfirmTitleLabel = root.Q<Label>("ResetConfirmTitle");
        resetConfirmMessageLabel = root.Q<Label>("ResetConfirmMessage");
        languageSelectOverlay = root.Q<VisualElement>("LanguageSelectOverlay");
        languageSelectDialog = root.Q<VisualElement>("LanguageSelectDialog");
        languageSelectTitleLabel = root.Q<Label>("LanguageSelectTitleLabel");
        languageSelectCloseButton = root.Q<Button>("LanguageSelectCloseButton");
        languageSelectCloseIcon = root.Q<Image>("LanguageSelectCloseIcon");
        languageOptionList = root.Q<VisualElement>("LanguageOptionList");
        soundSwitchButton = root.Q<Button>("SoundSwitchButton");
        soundSwitchLabel = root.Q<Label>("SoundSwitchLabel");
        vibrationSwitchButton = root.Q<Button>("VibrationSwitchButton");
        vibrationSwitchLabel = root.Q<Label>("VibrationSwitchLabel");
        soundIcon = root.Q<Image>("SoundIcon");
        vibrationIcon = root.Q<Image>("VibrationIcon");
        helpIcon = root.Q<Image>("HelpIcon");
        languageIcon = root.Q<Image>("LanguageIcon");
        settingScrollView = root.Q<ScrollView>("SettingScrollView");
        helpButton = root.Q<Button>("HelpButton");
        languageButton = root.Q<Button>("LanguageButton");
        rateButton = root.Q<Button>("RateButton");
        removeAdsButton = root.Q<Button>("RemoveAdsButton");
        emailButton = root.Q<Button>("EmailButton");
        resetDataButton = root.Q<Button>("ResetDataButton");
        privacyPolicyButton = root.Q<Button>("PrivacyPolicyButton");
        termsButton = root.Q<Button>("TermsButton");
        settingTitleTextLabel = root.Q<Label>("SettingTitleLabel");
        gameSettingSectionLabel = root.Q<Label>("GameSettingSectionLabel");
        helpLanguageSectionLabel = root.Q<Label>("HelpLanguageSectionLabel");
        recommendServiceSectionLabel = root.Q<Label>("RecommendServiceSectionLabel");
        dataPolicySectionLabel = root.Q<Label>("DataPolicySectionLabel");
        soundRowLabel = root.Q<Label>("SoundRowLabel");
        vibrationRowLabel = root.Q<Label>("VibrationRowLabel");
        helpMenuLabel = root.Q<Label>("HelpMenuLabel");
        languageMenuLabel = root.Q<Label>("LanguageMenuLabel");
        tutorialOverlay = root.Q<VisualElement>("TutorialOverlay");
        tutorialDialog = root.Q<VisualElement>("TutorialDialog");
        tutorialBasicDemoBoard = root.Q<VisualElement>("TutorialBasicDemoBoard");
        tutorialBasicTrailLeftCenter = root.Q<VisualElement>("TutorialBasicTrailLeftCenter");
        tutorialBasicTrailCenterRight = root.Q<VisualElement>("TutorialBasicTrailCenterRight");
        tutorialShortCircuitDemoBoard = root.Q<VisualElement>("TutorialShortCircuitDemoBoard");
        tutorialShortCircuitExitTrail = root.Q<VisualElement>("TutorialShortCircuitExitTrail");
        tutorialShortCircuitBlockedEntry = root.Q<VisualElement>("TutorialShortCircuitBlockedEntry");
        tutorialSpecialDemoBoard = root.Q<VisualElement>("TutorialSpecialDemoBoard");
        tutorialSpecialTrailA = root.Q<VisualElement>("TutorialSpecialTrailA");
        tutorialSpecialTrailB = root.Q<VisualElement>("TutorialSpecialTrailB");
        tutorialSpecialTrailC = root.Q<VisualElement>("TutorialSpecialTrailC");
        tutorialSpecialBeamHorizontal = root.Q<VisualElement>("TutorialSpecialBeamHorizontal");
        tutorialSpecialBeamVertical = root.Q<VisualElement>("TutorialSpecialBeamVertical");
        tutorialSpecialPairLine = root.Q<VisualElement>("TutorialSpecialPairLine");
        tutorialSpecialPulse = root.Q<VisualElement>("TutorialSpecialPulse");
        tutorialSpecialRevealPulseA = root.Q<VisualElement>("TutorialSpecialRevealPulseA");
        tutorialSpecialRevealPulseB = root.Q<VisualElement>("TutorialSpecialRevealPulseB");
        tutorialSpecialBlockedMarker = root.Q<VisualElement>("TutorialSpecialBlockedMarker");
        tutorialTitleLabel = root.Q<Label>("TutorialTitleLabel");
        tutorialDescriptionLabel = root.Q<Label>("TutorialDescriptionLabel");
        tutorialStepHintLabel = root.Q<Label>("TutorialStepHintLabel");
        tutorialCloseButton = root.Q<Button>("TutorialCloseButton");
        tutorialCloseIcon = root.Q<Image>("TutorialCloseIcon");
        tutorialConfirmButton = root.Q<Button>("TutorialConfirmButton");
        tutorialPreviousButton = root.Q<Button>("TutorialPreviousButton");
        tutorialPreviousButtonLabel = root.Q<Label>("TutorialPreviousButtonLabel");
        tutorialNextButton = root.Q<Button>("TutorialNextButton");
        tutorialNextButtonLabel = root.Q<Label>("TutorialNextButtonLabel");
        tutorialTileLeft = root.Q<VisualElement>("TutorialTileLeft");
        tutorialTileCenter = root.Q<VisualElement>("TutorialTileCenter");
        tutorialTileRight = root.Q<VisualElement>("TutorialTileRight");
        tutorialShortTileTopLeft = root.Q<VisualElement>("TutorialShortTileTopLeft");
        tutorialShortTileTopRight = root.Q<VisualElement>("TutorialShortTileTopRight");
        tutorialShortTileBottomLeft = root.Q<VisualElement>("TutorialShortTileBottomLeft");
        tutorialShortTileBottomRight = root.Q<VisualElement>("TutorialShortTileBottomRight");
        tutorialTileLeftCount = root.Q<Label>("TutorialTileLeftCount");
        tutorialTileCenterCount = root.Q<Label>("TutorialTileCenterCount");
        tutorialTileRightCount = root.Q<Label>("TutorialTileRightCount");
        tutorialShortTileTopLeftCount = root.Q<Label>("TutorialShortTileTopLeftCount");
        tutorialShortTileTopRightCount = root.Q<Label>("TutorialShortTileTopRightCount");
        tutorialShortTileBottomLeftCount = root.Q<Label>("TutorialShortTileBottomLeftCount");
        tutorialShortTileBottomRightCount = root.Q<Label>("TutorialShortTileBottomRightCount");
        tutorialShortTileBottomLeftArrow = root.Q<Label>("TutorialShortTileBottomLeftArrow");
        tutorialShortCircuitBlockedEntryLabel = root.Q<Label>("TutorialShortCircuitBlockedEntryLabel");
        tutorialSpecialBlockedLabel = root.Q<Label>("TutorialSpecialBlockedLabel");
        tutorialHandImage = root.Q<Image>("TutorialHandImage");
        tutorialShortCircuitTileImage = root.Q<Image>("TutorialShortCircuitTileImage");
        tutorialShortCircuitHandImage = root.Q<Image>("TutorialShortCircuitHandImage");
        tutorialSpecialHandImage = root.Q<Image>("TutorialSpecialHandImage");
        for (int i = 0; i < TutorialSpecialCellCount; i++)
        {
            tutorialSpecialCells[i] = root.Q<VisualElement>($"TutorialSpecialCell{i}");
            tutorialSpecialSprites[i] = root.Q<Image>($"TutorialSpecialSprite{i}");
            tutorialSpecialCounts[i] = root.Q<Label>($"TutorialSpecialCount{i}");
            tutorialSpecialBadges[i] = root.Q<Label>($"TutorialSpecialBadge{i}");
        }
        heart1Image = root.Q<Image>("Heart1Image");
        heart2Image = root.Q<Image>("Heart2Image");
        heart3Image = root.Q<Image>("Heart3Image");
        heart4Image = root.Q<Image>("Heart4Image");
        heart5Image = root.Q<Image>("Heart5Image");
        heartDepletedOverlay = root.Q<VisualElement>("HeartDepletedOverlay");
        heartDepletedDialog = root.Q<VisualElement>("HeartDepletedDialog");
        heartDepletedTitleLabel = root.Q<Label>("HeartDepletedTitle");
        heartDepletedMessageLabel = root.Q<Label>("HeartDepletedMessage");
        heartRefillRewardHintLabel = root.Q<Label>("HeartRefillRewardHint");
        heartRefillAdButton = root.Q<Button>("HeartRefillAdButton");
        heartWaitRefillButton = root.Q<Button>("HeartWaitRefillButton");
        heartRefillStatusLabel = root.Q<Label>("HeartRefillStatusLabel");
        bottomBar = root.Q<VisualElement>("BottomBar");
        stageSnackbar = root.Q<VisualElement>("StageSnackbar");
        stageSnackbarLabel = root.Q<Label>("StageSnackbarLabel");
        bannerAdContainer = root.Q<VisualElement>("BannerAdContainer");
        bannerAdPlaceholder = root.Q<Label>("BannerAdPlaceholder");
        finalCreditsOverlay = root.Q<VisualElement>("FinalCreditsOverlay");
        finalCreditsTitleLabel = root.Q<Label>("FinalCreditsTitleLabel");
        finalCreditsScrollView = root.Q<ScrollView>("FinalCreditsScrollView");
        finalCreditsContent = root.Q<VisualElement>("FinalCreditsContent");
        finalCreditsSkipButton = root.Q<Button>("FinalCreditsSkipButton");
        finalCreditsSkipProgressTop = root.Q<VisualElement>("FinalCreditsSkipProgressTop");
        finalCreditsSkipProgressRight = root.Q<VisualElement>("FinalCreditsSkipProgressRight");
        finalCreditsSkipProgressBottom = root.Q<VisualElement>("FinalCreditsSkipProgressBottom");
        finalCreditsSkipProgressLeft = root.Q<VisualElement>("FinalCreditsSkipProgressLeft");
        finalCreditsButtonPanel = root.Q<VisualElement>("FinalCreditsButtonPanel");
        finalCreditsMainButton = root.Q<Button>("FinalCreditsMainButton");
        finalCreditsReplayButton = root.Q<Button>("FinalCreditsReplayButton");
        finalCreditsUpdateButton = root.Q<Button>("FinalCreditsUpdateButton");
        finalCreditsUpdatePanel = root.Q<VisualElement>("FinalCreditsUpdatePanel");
        finalCreditsUpdateCloseButton = root.Q<Button>("FinalCreditsUpdateCloseButton");
        finalCreditsUpdateTitleLabel = root.Q<Label>("FinalCreditsUpdateTitleLabel");
        finalCreditsUpdateMessageLabel = root.Q<Label>("FinalCreditsUpdateMessageLabel");
        finalCreditsFadePanel = root.Q<VisualElement>("FinalCreditsFadePanel");
        finalCreditsFinaleLayer = root.Q<VisualElement>("FinalCreditsFinaleLayer");
        finalCreditsFinaleRingOuter = root.Q<VisualElement>("FinalCreditsFinaleRingOuter");
        finalCreditsFinaleRingInner = root.Q<VisualElement>("FinalCreditsFinaleRingInner");
        finalCreditsFinaleTitleLabel = root.Q<Label>("FinalCreditsFinaleTitleLabel");
        finalCreditsFinaleSubtitleLabel = root.Q<Label>("FinalCreditsFinaleSubtitleLabel");

        if (settingPopupOverlay != null)
            settingPopupOverlay.style.display = DisplayStyle.None;
        if (debugStageJumpOverlay != null)
            debugStageJumpOverlay.style.display = DisplayStyle.None;
        if (resetConfirmOverlay != null)
            resetConfirmOverlay.style.display = DisplayStyle.None;
        if (languageSelectOverlay != null)
            languageSelectOverlay.style.display = DisplayStyle.None;
        if (heartDepletedOverlay != null)
            heartDepletedOverlay.style.display = DisplayStyle.None;
        if (tutorialOverlay != null)
            tutorialOverlay.style.display = DisplayStyle.None;
        if (hintLoadingOverlay != null)
            hintLoadingOverlay.style.display = DisplayStyle.None;
        if (finalCreditsOverlay != null)
        {
            finalCreditsOverlay.pickingMode = PickingMode.Position;
            finalCreditsOverlay.style.display = DisplayStyle.None;
        }
        if (finalCreditsButtonPanel != null)
            finalCreditsButtonPanel.style.display = DisplayStyle.None;
        if (finalCreditsUpdatePanel != null)
            finalCreditsUpdatePanel.style.display = DisplayStyle.None;
        if (finalCreditsSkipButton != null)
        {
            finalCreditsSkipButton.pickingMode = PickingMode.Position;
            finalCreditsSkipButton.style.display = DisplayStyle.Flex;
        }
        ConfigureFinalCreditsNonInteractivePicking(root);
        SetFinalCreditsSkipProgressPickingMode(PickingMode.Ignore);
        if (finalCreditsFinaleLayer != null)
            finalCreditsFinaleLayer.style.display = DisplayStyle.None;
        if (finalCreditsScrollView != null)
            finalCreditsScrollView.pickingMode = PickingMode.Ignore;
        if (stageSnackbar != null)
        {
            stageSnackbar.style.display = DisplayStyle.None;
            stageSnackbar.style.opacity = 0f;
            stageSnackbar.style.scale = new StyleScale(new Scale(new Vector3(0.96f, 0.96f, 1f)));
        }
        if (languageSelectDialog != null)
        {
            languageSelectDialog.style.opacity = 1f;
            languageSelectDialog.style.scale = new StyleScale(new Scale(Vector3.one));
        }

        if (gameProgressBar != null)
        {
            // 기본값 초기화
            gameProgressBar.lowValue = 0f;
            gameProgressBar.highValue = 1f;
            gameProgressBar.value = 0f;
            displayedProgressValue = 0f;
            gameProgressBar.title = string.Empty;
            gameProgressBar.style.backgroundColor = new StyleColor(new Color(0f, 0f, 0f, 0f));
            gameProgressBar.style.borderLeftColor = new StyleColor(new Color32(0x00, 0xE5, 0xFF, 0x00));
            gameProgressBar.style.borderRightColor = new StyleColor(new Color32(0x00, 0xE5, 0xFF, 0x00));
            gameProgressBar.style.borderTopColor = new StyleColor(new Color32(0x00, 0xE5, 0xFF, 0x00));
            gameProgressBar.style.borderBottomColor = new StyleColor(new Color32(0x00, 0xE5, 0xFF, 0x00));
            gameProgressBar.style.borderLeftWidth = 0f;
            gameProgressBar.style.borderRightWidth = 0f;
            gameProgressBar.style.borderTopWidth = 0f;
            gameProgressBar.style.borderBottomWidth = 0f;

            VisualElement progressBackground = gameProgressBar.Q(className: ProgressBar.backgroundUssClassName);
            if (progressBackground != null)
            {
                progressBackground.style.backgroundColor = VisualTheme.IsSoftClay
                    ? new StyleColor(VisualTheme.PaperShade)
                    : new StyleColor(new Color32(0x02, 0x13, 0x1F, 0xD9));
                progressBackground.style.marginTop = 0f;
                progressBackground.style.marginBottom = 0f;
                progressBackground.style.marginLeft = 0f;
                progressBackground.style.marginRight = 0f;
                progressBackground.style.paddingTop = 0f;
                progressBackground.style.paddingBottom = 0f;
                progressBackground.style.paddingLeft = 0f;
                progressBackground.style.paddingRight = 0f;
                progressBackground.style.height = Length.Percent(100);
            }

            VisualElement progressFill = gameProgressBar.Q(className: ProgressBar.progressUssClassName);
            if (progressFill != null)
            {
                progressFill.style.backgroundColor = VisualTheme.IsSoftClay
                    ? new StyleColor(VisualTheme.Accent)
                    : new StyleColor(ProgressFillRestColor);
                progressFill.style.marginTop = 0f;
                progressFill.style.marginBottom = 0f;
                progressFill.style.marginLeft = 0f;
                progressFill.style.marginRight = 0f;
                progressFill.style.paddingTop = 0f;
                progressFill.style.paddingBottom = 0f;
                progressFill.style.height = Length.Percent(100);
            }

            Label progressTitle = gameProgressBar.Q<Label>(className: ProgressBar.titleUssClassName);
            if (progressTitle != null)
                progressTitle.style.display = DisplayStyle.None;
        }

        // 설정 버튼: 아이콘 스프라이트 로드 + 클릭 이벤트
        if (settingIcon != null)
        {
            // Resources/Sprites/setting.png 로드
            Sprite sprite = Resources.Load<Sprite>("Sprites/setting");
            if (sprite != null)
            {
                settingIcon.sprite = sprite;
            }
            else
            {
                Debug.LogWarning("[GameMainUIController] Resources/Sprites/setting.png 스프라이트를 찾을 수 없습니다.");
            }
        }

        if (settingButton != null)
        {
            // 보이는 크기(약 116px)는 그대로 두고 터치 영역만 48dp로 넓힌다.
            ClayTouch.Extend(settingButton, maxExtendX: 16f, maxExtendY: 16f);
            settingButton.clicked += () =>
            {
                ShowSettingPopup();
            };
        }

        if (stageContainer != null)
        {
            stageContainer.EnableInClassList("top-stage-panel-debug-jump", isDebugBuildCached);
            // 점토 테마: STAGE를 누르면 챕터 지도가 열린다(디버그 이동은 지도 안의 DBG 버튼). 네온 테마는 예전처럼 디버그 빌드에서만 이동 창.
            if (VisualTheme.IsSoftClay)
            {
                stageContainer.RegisterCallback<ClickEvent>(OnStageContainerClickedForMap);
                AddStageMapHintIcon();
            }
            else if (isDebugBuildCached)
                stageContainer.RegisterCallback<ClickEvent>(OnDebugStageContainerClicked);
        }

        if (settingCloseButton != null)
            settingCloseButton.clicked += HideSettingPopup;
        if (debugStageJumpCancelButton != null)
            debugStageJumpCancelButton.clicked += HideDebugStageJumpPopup;
        if (debugStageJumpConfirmButton != null)
            debugStageJumpConfirmButton.clicked += ConfirmDebugStageJump;
        AddDebugFeverButton();
        if (debugStageJumpInput != null)
            debugStageJumpInput.RegisterCallback<KeyDownEvent>(OnDebugStageJumpInputKeyDown);
        if (debugStageJumpOverlay != null)
            debugStageJumpOverlay.RegisterCallback<ClickEvent>(OnDebugStageJumpOverlayClicked);
        if (resetConfirmCancelButton != null)
            resetConfirmCancelButton.clicked += HideResetDataConfirmPopup;
        if (resetConfirmOkButton != null)
            resetConfirmOkButton.clicked += ConfirmResetData;
        if (languageSelectCloseButton != null)
            languageSelectCloseButton.clicked += HideLanguageSelectionPopup;

        AssignSprite(settingCloseIcon, "Sprites/close", "close.png");
        AssignSprite(languageSelectCloseIcon, "Sprites/close", "close.png");
        AssignSprite(tutorialCloseIcon, "Sprites/close", "close.png");
        AssignSprite(tutorialHandImage, "Sprites/hand", "hand.png");
        AssignSprite(tutorialShortCircuitTileImage, "Sprites/short_circuit_tile", "short_circuit_tile.png");
        if (VisualTheme.IsSoftClay && tutorialShortCircuitTileImage != null)
        {
            Sprite arrow = VisualTheme.IconSprite(VisualTheme.Icon.Arrow);
            if (arrow != null)
                tutorialShortCircuitTileImage.image = arrow.texture;
            ApplyClayTutorialIconLayout(tutorialShortCircuitTileImage);
        }
        ApplyShortCircuitTutorialSpriteRotation();
        AssignSprite(tutorialShortCircuitHandImage, "Sprites/hand", "hand.png");
        AssignSprite(tutorialSpecialHandImage, "Sprites/hand", "hand.png");
        AssignSprite(soundIcon, "Sprites/sound", "sound.png");
        AssignSprite(vibrationIcon, "Sprites/vibrate", "vibrate.png");
        AssignSprite(helpIcon, "Sprites/help", "help.png");
        AssignSprite(languageIcon, "Sprites/global", "global.png");
        heartFilledSprite = Resources.Load<Sprite>("Sprites/heart");
        heartEmptySprite = Resources.Load<Sprite>("Sprites/heart_empty");
        LoadHelpTutorialSchedule();
        LoadStageSnackbarSchedule();
        InitializeUIButtonSfx();
        EnsureEffectLevelSettingsRow(root);

        RefreshSoundSwitchVisual();
        RefreshVibrationSwitchVisual();
        RefreshEffectLevelSettingsVisual();
        ApplySoundSwitchToAudioListener();

        if (soundSwitchButton != null)
            soundSwitchButton.clicked += ToggleSoundSwitch;
        if (vibrationSwitchButton != null)
            vibrationSwitchButton.clicked += ToggleVibrationSwitch;

        if (helpButton != null)
            helpButton.clicked += OpenHelpTutorialFromSettings;
        if (languageButton != null)
            languageButton.clicked += OpenLanguageSelectionPopup;
        if (rateButton != null)
            rateButton.clicked += () => DevLog.Log("평가하기 클릭");
        if (removeAdsButton != null)
            removeAdsButton.clicked += () => DevLog.Log("광고 제거 클릭");
        if (emailButton != null)
            emailButton.clicked += OpenSupportEmail;
        if (resetDataButton != null)
            resetDataButton.clicked += ShowResetDataConfirmPopup;
        if (privacyPolicyButton != null)
            privacyPolicyButton.clicked += OpenPrivacyPolicy;
        if (termsButton != null)
            termsButton.clicked += OpenTerms;
        if (tutorialCloseButton != null)
            tutorialCloseButton.clicked += CloseTutorialPopup;
        if (tutorialConfirmButton != null)
            tutorialConfirmButton.clicked += CloseTutorialPopup;
        if (tutorialPreviousButton != null)
            tutorialPreviousButton.clicked += ShowPreviousSettingsTutorial;
        if (tutorialNextButton != null)
            tutorialNextButton.clicked += ShowNextSettingsTutorial;
        if (heartRefillAdButton != null)
            heartRefillAdButton.clicked += OnHeartRefillAdButtonClicked;
        if (heartWaitRefillButton != null)
            heartWaitRefillButton.clicked += OnHeartWaitRefillButtonClicked;
        RegisterFinalCreditsCallbacks();

        // 하단 힌트/리셋/스킵/광고제거 버튼 아이콘 및 클릭 로그
        AssignTexture(hintIcon, "Sprites/hint", "hint.png");
        if (skipIcon != null)
        {
            Sprite sprite = Resources.Load<Sprite>("Sprites/skip");
            if (sprite != null)
                skipIcon.sprite = sprite;
            else
                Debug.LogWarning("[GameMainUIController] Resources/Sprites/skip.png 스프라이트를 찾을 수 없습니다.");
        }
        if (resetIcon != null)
        {
            Sprite sprite = Resources.Load<Sprite>("Sprites/reset");
            if (sprite != null)
                resetIcon.sprite = sprite;
            else
                Debug.LogWarning("[GameMainUIController] Resources/Sprites/reset.png 스프라이트를 찾을 수 없습니다.");
        }
        if (blockIcon != null)
        {
            Sprite sprite = Resources.Load<Sprite>("Sprites/block");
            if (sprite != null)
                blockIcon.sprite = sprite;
            else
                Debug.LogWarning("[GameMainUIController] Resources/Sprites/block.png 스프라이트를 찾을 수 없습니다.");
        }

        if (hintButton != null)
            hintButton.clicked += OnHintClicked;
        if (skipButton != null)
            skipButton.clicked += OnSkipClicked;
        if (resetButton != null)
            resetButton.clicked += OnResetClicked;
        if (undoIcon != null)
        {
            Sprite sprite = Resources.Load<Sprite>("Sprites/undo");
            if (sprite != null)
                undoIcon.sprite = sprite;
        }
        if (undoButton != null)
            undoButton.clicked += OnUndoClicked;
        if (blockAdsButton != null)
            blockAdsButton.clicked += () => DevLog.Log("광고 제거");
        ApplyClayHudIconTints(root);

        ApplyLocalizationForCurrentLanguage();
        SetupButtonClickAnimations();
        ConfigureHeartDepletedPopupForRewardedAd();
        RefreshHeartVisuals();
        RefillAssistChargesFromElapsedTime();
        RefreshAssistButtons();
        reservedBannerHeightPx = EstimateInitialBannerHeightPx();
        RefreshBottomLayout(force: true);
        InitializeBannerAd();
    }

    private void Start()
    {
        EnsureSplashOverlayAttached();
    }

    private float nextClayRemapTime;

    /// <summary>점토 테마: 팝업 등 인라인 네온 색을 주기적으로 종이·점토 색으로 맞춘다(코드가 나중에 색을 다시 넣어도 따라감).</summary>
    private void UpdateClayUiRemap()
    {
        if (!VisualTheme.IsSoftClay || uiDocument == null || Time.unscaledTime < nextClayRemapTime)
            return;
        nextClayRemapTime = Time.unscaledTime + 0.25f;
        ClayUiRemapper.Apply(uiDocument.rootVisualElement);
    }

    private float lastBackPressTime = -10f;

    // Android 뒤로가기(Esc): 맨 위 창 하나만 닫고, 창이 없으면 두 번 눌러 종료한다.
    private void HandleBackKey()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
            return;

        // 닫으면 안 되는 상태: 스플래시/인트로, 하트 소진 팝업, 엔딩, 홈 화면.
        if (isSplashActive || isWaitingForHeartRefill || isEndingOverlayOpen)
            return;

        if (resetConfirmOverlay != null && resetConfirmOverlay.style.display.value == DisplayStyle.Flex)
        {
            HideResetDataConfirmPopup();
            return;
        }
        if (isLanguageSelectionPopupOpen)
        {
            HideLanguageSelectionPopup();
            return;
        }
        if (isTutorialPopupOpen)
        {
            CloseTutorialPopup();
            return;
        }
        if (isDailySheetOpen)
        {
            CloseDailyChallengeSheet();
            return;
        }
        if (isCollectionSheetOpen)
        {
            CloseCollectionSheet();
            return;
        }
        if (isDebugStageJumpPopupOpen)
        {
            HideDebugStageJumpPopup();
            return;
        }
        if (isSettingPopupOpen)
        {
            HideSettingPopup();
            return;
        }
        if (isStageMapOpen)
        {
            CloseStageMap();
            return;
        }
        if (isHomeScreenOpen)
            return;

        // 에디터에서 Esc가 테스트를 방해하지 않도록 종료 안내는 Android에서만 동작한다.
        if (Application.platform != RuntimePlatform.Android)
            return;

        if (Time.unscaledTime - lastBackPressTime <= 2f)
        {
            Application.Quit();
            return;
        }
        lastBackPressTime = Time.unscaledTime;
        ShowGameplaySnackbar("snackbar_back_again_to_exit", 2f);
    }

    private void Update()
    {
        HandleBackKey();
        UpdateClayUiRemap();
        UpdatePendingChallengeChip();
        UpdatePendingHomeScreen();
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        if (pendingBannerLoadFromInitialize)
        {
            pendingBannerLoadFromInitialize = false;
            LoadBannerAd();
        }
        if (pendingRewardedAdLoadFromInitialize)
        {
            pendingRewardedAdLoadFromInitialize = false;
            LoadRewardedAd();
        }
        if (pendingStageSkipRewardedAdLoadFromInitialize)
        {
            pendingStageSkipRewardedAdLoadFromInitialize = false;
            LoadStageSkipRewardedAd();
        }
        if (pendingInterstitialLoadFromInitialize)
        {
            pendingInterstitialLoadFromInitialize = false;
            LoadStageTransitionInterstitialAd();
        }
        if (pendingShowRewardedAd)
        {
            pendingShowRewardedAd = false;
            ShowRewardedAdInternal();
        }
        if (nextBannerRetryTime > 0f && Time.unscaledTime >= nextBannerRetryTime)
        {
            nextBannerRetryTime = -1f;
            LoadBannerAd();
        }
        if (pendingBannerShowAfterSplash && !isSplashActive && bannerView != null)
        {
            pendingBannerShowAfterSplash = false;
            bannerView.Show();
        }
#endif
        RefreshBottomLayout(force: false);
        UpdateFinalCreditsSkipHold();
        RefreshAssistEconomyIfNeeded();
        RefreshUndoButtonState();
        UpdateHeartRefillWaitState();
        UpdateIdleHintBonus();
        EnsureSplashOverlayAttached();
        UpdateSplashVisual();
        TryCloseSplashIfReady();
    }

    private void OnDisable()
    {
        ResetTransientStageClearVisuals();
    }

    private void OnDestroy()
    {
        StopStageSnackbarPlayback();
        StopTutorialAnimation();
        if (clayTutorialSheet != null)
        {
            clayTutorialSheet.StopAnimations();
            clayTutorialSheet.RemoveFromHierarchy();
            clayTutorialSheet = null;
        }
        StopIdleHintBonusBounce();
        ResetGameplayFeedbackPulseVisuals();
        StopFinalCreditsPlayback(resetVisuals: true);
        HideHintLoading();
        if (splashFadeRoutine != null)
            StopCoroutine(splashFadeRoutine);
        splashFadeRoutine = null;
        DestroyBannerAd();
        DestroyRewardedAd();
        DestroyStageSkipRewardedAd();
        DestroyStageTransitionInterstitialAd();
        isSplashActive = false;
        isSplashClosing = false;
        splashOverlay = null;
        splashIntro = null;
        splashIntroSetTime = null;
        splashLoadingLabel = null;
        splashLoadingProgressFill = null;
    }

    private void InitializeUIButtonSfx()
    {
        if (uiButtonSfxAudioSource == null)
        {
            Transform existing = transform.Find("UIButtonSfxAudioSource");
            GameObject child = existing != null ? existing.gameObject : new GameObject("UIButtonSfxAudioSource");
            if (existing == null)
                child.transform.SetParent(transform, false);
            uiButtonSfxAudioSource = child.GetComponent<AudioSource>();
            if (uiButtonSfxAudioSource == null)
                uiButtonSfxAudioSource = child.AddComponent<AudioSource>();
        }

        uiButtonSfxAudioSource.playOnAwake = false;
        uiButtonSfxAudioSource.loop = false;
        uiButtonSfxAudioSource.spatialBlend = 0f;
        uiButtonSfxAudioSource.dopplerLevel = 0f;
        uiButtonSfxAudioSource.rolloffMode = AudioRolloffMode.Linear;

        string clickResourcePath = string.IsNullOrWhiteSpace(uiButtonSfxResourcePath)
            ? DefaultUIButtonSfxResourcePath
            : uiButtonSfxResourcePath;
        if (string.Equals(clickResourcePath, "Sounds/ui_button", StringComparison.OrdinalIgnoreCase))
            clickResourcePath = DefaultUIButtonSfxResourcePath;

        clickSfxClip = ResolveUISfxClip(clickSfxClip, clickResourcePath);
        cancelSfxClip = ResolveUISfxClip(cancelSfxClip, DefaultCancelSfxResourcePath);
        confirmSfxClip = ResolveUISfxClip(confirmSfxClip, DefaultConfirmSfxResourcePath);
        snackbarSfxClip = ResolveUISfxClip(snackbarSfxClip, DefaultSnackbarSfxResourcePath);
        hintSfxClip = ResolveUISfxClip(hintSfxClip, DefaultHintSfxResourcePath);
        skipSfxClip = ResolveUISfxClip(skipSfxClip, DefaultSkipSfxResourcePath);

        uiButtonSfxClip = clickSfxClip;
        if (uiButtonSfxClip == null && !uiButtonSfxMissingLogged)
        {
            uiButtonSfxMissingLogged = true;
            Debug.LogWarning("[GameMainUIController] 기본 클릭 사운드를 찾을 수 없습니다: Resources/Sounds/click.wav");
        }
    }

    private AudioClip ResolveUISfxClip(AudioClip assignedClip, string resourcePath)
    {
        if (assignedClip != null)
            return assignedClip;
        if (!string.IsNullOrWhiteSpace(resourcePath))
        {
            AudioClip resourceClip = Resources.Load<AudioClip>(resourcePath);
            if (resourceClip != null)
                return resourceClip;
        }
        return null;
    }

    private void SetupButtonClickAnimations()
    {
        RegisterButtonClickAnimation(settingButton);
        RegisterButtonClickAnimation(settingCloseButton, sfxKind: UISfxKind.Cancel);
        RegisterButtonClickAnimation(debugStageJumpCancelButton, sfxKind: UISfxKind.Cancel);
        RegisterButtonClickAnimation(debugStageJumpConfirmButton, useWarmPulse: true, sfxKind: UISfxKind.Confirm);
        RegisterButtonClickAnimation(hintButton, sfxKind: UISfxKind.Hint);
        RegisterButtonClickAnimation(skipButton, sfxKind: UISfxKind.Skip);
        RegisterButtonClickAnimation(resetButton);
        RegisterButtonClickAnimation(undoButton);
        RegisterButtonClickAnimation(blockAdsButton, useWarmPulse: true);

        RegisterButtonClickAnimation(soundSwitchButton);
        RegisterButtonClickAnimation(vibrationSwitchButton);
        RegisterButtonClickAnimation(effectLevelFullButton);
        RegisterButtonClickAnimation(effectLevelReducedButton);
        RegisterButtonClickAnimation(effectLevelMinimalButton);
        RegisterButtonClickAnimation(helpButton);
        RegisterButtonClickAnimation(languageButton);
        RegisterButtonClickAnimation(rateButton);
        RegisterButtonClickAnimation(removeAdsButton, useWarmPulse: true);
        RegisterButtonClickAnimation(emailButton);
        RegisterButtonClickAnimation(resetDataButton, useWarmPulse: true);
        RegisterButtonClickAnimation(privacyPolicyButton);
        RegisterButtonClickAnimation(termsButton);
        RegisterButtonClickAnimation(tutorialCloseButton, sfxKind: UISfxKind.Cancel);
        RegisterButtonClickAnimation(tutorialPreviousButton);
        RegisterButtonClickAnimation(tutorialNextButton);
        RegisterButtonClickAnimation(tutorialConfirmButton, useWarmPulse: true, sfxKind: UISfxKind.Confirm);
        RegisterButtonClickAnimation(resetConfirmCancelButton, sfxKind: UISfxKind.Cancel);
        RegisterButtonClickAnimation(resetConfirmOkButton, useWarmPulse: true, sfxKind: UISfxKind.Confirm);
        RegisterButtonClickAnimation(languageSelectCloseButton, sfxKind: UISfxKind.Cancel);
        RegisterButtonClickAnimation(heartRefillAdButton, useWarmPulse: true);
    }

    private void RegisterButtonClickAnimation(Button button, bool useWarmPulse = false, UISfxKind sfxKind = UISfxKind.Click)
    {
        if (button == null)
            return;

        button.AddToClassList(NeonPressBaseClass);
        if (useWarmPulse)
            button.AddToClassList(NeonPressWarmClass);

        button.clicked += () => PlayButtonClickAnimation(button, sfxKind);
        // 손가락이 닿는 순간 바로 눌린 느낌을 준다(예전에는 손을 뗀 뒤에야 반응해 늦게 느껴졌다).
        button.RegisterCallback<PointerDownEvent>(_ =>
        {
            if (!button.enabledInHierarchy)
                return;
            button.style.scale = new StyleScale(new Scale(new Vector3(0.92f, 0.92f, 1f)));
        }, TrickleDown.TrickleDown);
        button.RegisterCallback<PointerLeaveEvent>(_ => ResetPressedScaleIfIdle(button));
        button.RegisterCallback<PointerCancelEvent>(_ => ResetPressedScaleIfIdle(button));
    }

    private void ResetPressedScaleIfIdle(VisualElement button)
    {
        if (button == null || button.ClassListContains(NeonPressActiveClass))
            return;
        button.style.scale = new StyleScale(new Scale(Vector3.one));
    }

    private void PlayButtonClickAnimation(VisualElement button, UISfxKind sfxKind)
    {
        if (button == null)
            return;

        PlayUIButtonSfx(sfxKind);

        int version = 1;
        if (buttonPressAnimationVersion.TryGetValue(button, out int previousVersion))
            version = previousVersion + 1;
        buttonPressAnimationVersion[button] = version;

        button.RemoveFromClassList(NeonPressActiveClass);
        button.style.scale = new StyleScale(new Scale(new Vector3(0.9f, 0.9f, 1f)));
        button.AddToClassList(NeonPressActiveClass);

        button.schedule.Execute(() =>
        {
            if (!IsCurrentButtonAnimationVersion(button, version))
                return;
            button.style.scale = new StyleScale(new Scale(new Vector3(1.05f, 1.05f, 1f)));
        }).StartingIn(55);

        button.schedule.Execute(() =>
        {
            if (!IsCurrentButtonAnimationVersion(button, version))
                return;
            button.style.scale = new StyleScale(new Scale(Vector3.one));
            button.RemoveFromClassList(NeonPressActiveClass);
        }).StartingIn(140);
    }

    private bool IsCurrentButtonAnimationVersion(VisualElement button, int expectedVersion)
    {
        return buttonPressAnimationVersion.TryGetValue(button, out int currentVersion) && currentVersion == expectedVersion;
    }

    private void EnsureEffectLevelSettingsRow(VisualElement root)
    {
        if (effectLevelRow != null)
            return;

        VisualElement parent = settingScrollView != null ? settingScrollView.contentContainer : null;
        if (parent == null && root != null)
            parent = root.Q<VisualElement>("SettingScrollView");
        if (parent == null)
            return;

        effectLevelRow = new VisualElement { name = "EffectLevelRow" };
        effectLevelRow.AddToClassList("settings-effect-row");

        effectLevelRowLabel = new Label { name = "EffectLevelRowLabel" };
        effectLevelRowLabel.AddToClassList("settings-effect-label");
        effectLevelRow.Add(effectLevelRowLabel);

        VisualElement buttonGroup = new VisualElement { name = "EffectLevelButtonGroup" };
        buttonGroup.AddToClassList("settings-effect-button-group");
        effectLevelRow.Add(buttonGroup);

        effectLevelFullButton = CreateEffectLevelButton(GameplayFeedback.EffectLevel.Full);
        effectLevelReducedButton = CreateEffectLevelButton(GameplayFeedback.EffectLevel.Reduced);
        effectLevelMinimalButton = CreateEffectLevelButton(GameplayFeedback.EffectLevel.Minimal);
        buttonGroup.Add(effectLevelFullButton);
        buttonGroup.Add(effectLevelReducedButton);
        buttonGroup.Add(effectLevelMinimalButton);

        VisualElement vibrationRow = root != null ? root.Q<VisualElement>("VibrationRow") : null;
        int insertIndex = vibrationRow != null ? parent.IndexOf(vibrationRow) + 1 : -1;
        if (insertIndex > 0 && insertIndex <= parent.childCount)
            parent.Insert(insertIndex, effectLevelRow);
        else
            parent.Add(effectLevelRow);
    }

    private Button CreateEffectLevelButton(GameplayFeedback.EffectLevel level)
    {
        Button button = new Button();
        button.name = $"EffectLevel{level}Button";
        button.AddToClassList("settings-effect-button");
        button.clicked += () => ApplyEffectLevelSelection(level);
        return button;
    }

    private void ApplyEffectLevelSelection(GameplayFeedback.EffectLevel level)
    {
        GameplayFeedback.Level = level;
        ResetTransientStageClearVisuals();
        RefreshEffectLevelSettingsVisual();
    }

    private void RefreshEffectLevelSettingsVisual()
    {
        if (effectLevelRowLabel != null)
            effectLevelRowLabel.text = T("label_effect_level");

        RefreshEffectLevelButton(effectLevelFullButton, GameplayFeedback.EffectLevel.Full, "effect_level_full");
        RefreshEffectLevelButton(effectLevelReducedButton, GameplayFeedback.EffectLevel.Reduced, "effect_level_reduced");
        RefreshEffectLevelButton(effectLevelMinimalButton, GameplayFeedback.EffectLevel.Minimal, "effect_level_minimal");
    }

    private void RefreshEffectLevelButton(Button button, GameplayFeedback.EffectLevel level, string localizationKey)
    {
        if (button == null)
            return;

        bool selected = GameplayFeedback.Level == level;
        button.text = T(localizationKey);
        button.EnableInClassList("settings-effect-button-selected", selected);
    }

    private void PlayUIButtonSfx(UISfxKind sfxKind = UISfxKind.Click)
    {
        if (uiButtonSfxAudioSource == null)
            return;

        AudioClip clip = GetUISfxClip(sfxKind);
        if (clip == null)
            return;
        uiButtonSfxAudioSource.PlayOneShot(clip, GetUISfxVolume());
    }

    private void PlayUISfx(UISfxKind sfxKind = UISfxKind.Click)
    {
        PlayUIButtonSfx(sfxKind);
    }

    private void PlaySnackbarSfx()
    {
        if (uiButtonSfxAudioSource == null || snackbarSfxClip == null)
            return;
        uiButtonSfxAudioSource.PlayOneShot(snackbarSfxClip, GetUISfxVolume());
    }

    private float GetUISfxVolume()
    {
        return Mathf.Clamp01(uiButtonSfxVolume * UISfxVolumeMultiplier);
    }

    private AudioClip GetUISfxClip(UISfxKind sfxKind)
    {
        switch (sfxKind)
        {
            case UISfxKind.Cancel:
                return cancelSfxClip != null ? cancelSfxClip : uiButtonSfxClip;
            case UISfxKind.Confirm:
                return confirmSfxClip != null ? confirmSfxClip : uiButtonSfxClip;
            case UISfxKind.Hint:
                return hintSfxClip != null ? hintSfxClip : uiButtonSfxClip;
            case UISfxKind.Skip:
                return skipSfxClip != null ? skipSfxClip : uiButtonSfxClip;
            case UISfxKind.Click:
            default:
                return uiButtonSfxClip;
        }
    }

    private bool ShouldDisableAdsForDevelopmentBuild()
    {
        return isDebugBuildCached;
    }

    private bool ShouldLoadStageTransitionInterstitials()
    {
#if UNITY_EDITOR || (!UNITY_ANDROID && !UNITY_IOS)
        return false;
#else
        return !ShouldDisableAdsForDevelopmentBuild() && !IsRemoveAdsEntitled();
#endif
    }

    private int GetStageTransitionInterstitialFirstEligibleStage()
    {
        long value = FirebaseBootstrap.GetRemoteLong(
            FirebaseBootstrap.RcStageInterstitialFirstEligibleStage,
            StageTransitionInterstitialFirstEligibleStage);
        return Mathf.Max(1, (int)value);
    }

    private int GetStageTransitionInterstitialMinStageGap()
    {
        long value = FirebaseBootstrap.GetRemoteLong(
            FirebaseBootstrap.RcStageInterstitialMinStageGap,
            StageTransitionInterstitialMinStageGap);
        return Mathf.Max(1, (int)value);
    }

    private float GetStageTransitionInterstitialCooldownSeconds()
    {
        double value = FirebaseBootstrap.GetRemoteDouble(
            FirebaseBootstrap.RcStageInterstitialCooldownSeconds,
            StageTransitionInterstitialCooldownSeconds);
        return Mathf.Max(0f, (float)value);
    }

    private float GetIdleHintBonusDelaySeconds()
    {
        double value = FirebaseBootstrap.GetRemoteDouble(
            FirebaseBootstrap.RcIdleHintBonusDelaySeconds,
            IdleHintBonusDelaySeconds);
        float delay = Mathf.Max(5f, (float)value);
        // 301판부터는 판이 어려워지므로 무료 힌트를 더 빨리 준다.
        if (currentStageIndexForUI > LateStageThreshold)
            delay = Mathf.Min(delay, LateStageIdleHintBonusDelaySeconds);
        return delay;
    }

    private const int LateStageThreshold = 300;
    private const float LateStageIdleHintBonusDelaySeconds = 25f;

    private float GetStageTransitionInterstitialCooldownElapsedSeconds()
    {
        float baseline = hasShownStageTransitionInterstitialThisSession
            ? lastStageTransitionInterstitialShownRealtime
            : stageTransitionInterstitialSessionStartRealtime;
        return Mathf.Max(0f, Time.realtimeSinceStartup - baseline);
    }

    private int GetStageTransitionInterstitialStageGap(int completedStageIndex)
    {
        int baselineStage = hasShownStageTransitionInterstitialThisSession
            ? lastStageTransitionInterstitialShownStage
            : 0;
        return Mathf.Max(0, completedStageIndex - baselineStage);
    }

    private Dictionary<string, object> BuildStageTransitionInterstitialEventData(int completedStageIndex, string reason = null)
    {
        float cooldownElapsed = GetStageTransitionInterstitialCooldownElapsedSeconds();
        float cooldownSeconds = GetStageTransitionInterstitialCooldownSeconds();
        int firstEligibleStage = GetStageTransitionInterstitialFirstEligibleStage();
        int minStageGap = GetStageTransitionInterstitialMinStageGap();
        int stageGap = GetStageTransitionInterstitialStageGap(completedStageIndex);
        var eventData = new Dictionary<string, object>
        {
            { "stage_index", completedStageIndex },
            { "first_eligible_stage", firstEligibleStage },
            { "cooldown_seconds", cooldownSeconds },
            { "cooldown_elapsed_seconds", cooldownElapsed },
            { "cooldown_remaining_seconds", Mathf.Max(0f, cooldownSeconds - cooldownElapsed) },
            { "min_stage_gap", minStageGap },
            { "stage_gap", stageGap }
        };

        if (!string.IsNullOrEmpty(reason))
            eventData["reason"] = reason;

        return eventData;
    }

    private bool ShouldAttemptStageTransitionInterstitial(int completedStageIndex, out string reason)
    {
#if UNITY_EDITOR
        reason = "editor";
        return false;
#else

        if (ShouldDisableAdsForDevelopmentBuild())
        {
            reason = "development_build";
            return false;
        }

#if !UNITY_ANDROID && !UNITY_IOS
        reason = "unsupported_platform";
        return false;
#else
        if (IsRemoveAdsEntitled())
        {
            reason = "remove_ads_entitled";
            return false;
        }

        if (completedStageIndex < GetStageTransitionInterstitialFirstEligibleStage())
        {
            reason = "below_first_eligible_stage";
            return false;
        }

        if (GetStageTransitionInterstitialCooldownElapsedSeconds() < GetStageTransitionInterstitialCooldownSeconds())
        {
            reason = "cooldown";
            return false;
        }

        if (GetStageTransitionInterstitialStageGap(completedStageIndex) < GetStageTransitionInterstitialMinStageGap())
        {
            reason = "stage_gap";
            return false;
        }

        reason = null;
        return true;
#endif
#endif
    }

    private void MarkAdsReadyWithoutLoading(string reason)
    {
        pendingBannerLoadFromInitialize = false;
        pendingRewardedAdLoadFromInitialize = false;
        pendingStageSkipRewardedAdLoadFromInitialize = false;
        pendingInterstitialLoadFromInitialize = false;
        splashBannerReady = true;
        splashHeartRewardedReady = true;
        splashStageSkipRewardedReady = true;
        splashInterstitialReady = true;
        reservedBannerHeightPx = 0f;
        nextBannerHeightPollTime = 0f;

        DestroyBannerAd();
        DestroyRewardedAd();
        DestroyStageSkipRewardedAd();
        DestroyStageTransitionInterstitialAd();

        if (bannerAdPlaceholder != null)
        {
            bannerAdPlaceholder.text = string.Empty;
            bannerAdPlaceholder.style.display = DisplayStyle.None;
        }

        if (bannerAdContainer != null)
        {
            bannerAdContainer.style.display = DisplayStyle.None;
            bannerAdContainer.style.backgroundColor = new StyleColor(new Color(0f, 0f, 0f, 0f));
        }

        RefreshBottomLayout(force: true);
        DevLog.Log($"[GameMainUIController] Ads disabled for Development Build. reason={reason}");
    }

    private void OnHintClicked()
    {
        FirebaseBootstrap.LogEvent("ui_button_click", new Dictionary<string, object>
        {
            { "button_name", "hint" }
        });

        var gm = FindFirstObjectByType<GameManager>();
        if (gm == null)
            return;
        if (gm.IsHintPreviewRequestRunning)
            return;

        StopIdleHintBonusBounce();
        NotifyGameplayActivity();
        RefillAssistChargesFromElapsedTime();
        DevLog.Log($"[힌트 버튼] pressed stage={currentStageIndexForUI} charges={hintCharges}/{MaxHintCharges} idleBonus={idleStageHintBonus}/{MaxIdleStageHintBonus} removeAds={IsRemoveAdsEntitled()} solving=True");

        gm.CheckHintPreviewAvailabilityWithLoading(hasAvailableHint =>
        {
            DevLog.Log($"[힌트 버튼] solved stage={currentStageIndexForUI} charges={hintCharges}/{MaxHintCharges} idleBonus={idleStageHintBonus}/{MaxIdleStageHintBonus} removeAds={IsRemoveAdsEntitled()} hasPath={hasAvailableHint}");
            if (gm == null || !hasAvailableHint)
                return;

            if (idleStageHintBonus > 0)
            {
                if (ShowTrackedHintPreview(gm))
                    ConsumeIdleStageHintBonus();
                return;
            }

            if (hintCharges > 0)
            {
                if (ShowTrackedHintPreview(gm))
                    ConsumeHintCharge();
                return;
            }

            if (ShouldDisableAdsForDevelopmentBuild())
            {
                FirebaseBootstrap.LogEvent("hint_reward_earned", new Dictionary<string, object>
                {
                    { "reward_name", HintRewardName },
                    { "reward_amount", HintRewardAmount },
                    { "source", "development_build" }
                });
                ShowTrackedHintPreview(gm);
                return;
            }

            if (IsRemoveAdsEntitled())
            {
                ShowGameplaySnackbar("snackbar_hint_recharging", ("time", FormatAssistTimer(GetRemainingRechargeSeconds(hintNextRechargeUnix))));
                return;
            }

#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
            TryShowAssistRewardedAd("hint", HintRewardName, HintRewardAmount, () =>
            {
                if (gm != null)
                    ShowTrackedHintPreview(gm);
            });
#else
            FirebaseBootstrap.LogEvent("hint_reward_earned", new Dictionary<string, object>
            {
                { "reward_name", HintRewardName },
                { "reward_amount", HintRewardAmount },
                { "source", "editor" }
            });
            ShowTrackedHintPreview(gm);
#endif
        });
    }

    private bool ShowTrackedHintPreview(GameManager gm)
    {
        if (gm == null)
            return false;

        bool shown = gm.ShowHintPreview();
        if (shown)
        {
            FinalEndingProgressStore.RecordHintShown(currentStageIndexForUI);
            AchievementProgressStore.RecordHintShown(currentStageIndexForUI);
        }
        return shown;
    }

    /// <summary>스킵 버튼 클릭: 충전분을 사용하거나 보상형 광고를 시청하면 현재 스테이지를 건너뛴다.</summary>
    private void OnSkipClicked()
    {
        FirebaseBootstrap.LogEvent("ui_button_click", new Dictionary<string, object>
        {
            { "button_name", "skip" }
        });

        var gm = FindFirstObjectByType<GameManager>();
        if (gm == null)
        {
            DevLog.Log("스테이지 스킵됨 (GameManager 없음)");
            return;
        }

        NotifyGameplayActivity();
        if (gm.IsFeverActive)
        {
            ShowFeverSkipBlocked();
            return;
        }
        // 무한 연구소의 스킵은 메인과 같은 규칙이다(충전분 → 광고). 넘기는 처리는 GameManager.LoadNextStageImmediate가 한다.
        if (gm.IsOnFinalStage)
        {
            ShowGameplaySnackbar("snackbar_skip_final_stage");
            return;
        }

        // 스킵은 되돌릴 수 없으므로 짧은 시간 안에 한 번 더 눌러야 실행한다.
        if (Time.unscaledTime > skipConfirmDeadline)
        {
            skipConfirmDeadline = Time.unscaledTime + SkipConfirmWindowSeconds;
            ShowGameplaySnackbar("snackbar_skip_confirm", SkipConfirmWindowSeconds);
            return;
        }
        skipConfirmDeadline = -1f;

        RefillAssistChargesFromElapsedTime();
        // 같은 판에서 4번 실패하면 그 판의 스킵은 무료다(충전·광고를 쓰지 않는다).
        if (freeSkipStage > 0 && freeSkipStage == gm.CurrentStageIndex && !gm.IsLabActive)
        {
            int skippedStage = freeSkipStage;
            if (gm.LoadNextStageImmediate())
            {
                freeSkipStage = 0;
                StopSkipButtonBounce();
                FirebaseBootstrap.LogEvent("help_free_skip_use", new Dictionary<string, object> { { "stage_index", skippedStage } });
            }
            return;
        }
        if (skipCharges > 0)
        {
            if (gm.LoadNextStageImmediate())
                ConsumeSkipCharge();
            return;
        }

        if (ShouldDisableAdsForDevelopmentBuild())
        {
            FirebaseBootstrap.LogEvent("stage_skip_reward_earned", new Dictionary<string, object>
            {
                { "reward_name", StageSkipRewardName },
                { "reward_amount", StageSkipRewardAmount },
                { "source", "development_build" }
            });
            gm.LoadNextStageImmediate();
            return;
        }

        if (IsRemoveAdsEntitled())
        {
            ShowGameplaySnackbar("snackbar_skip_recharging", ("time", FormatAssistTimer(GetRemainingRechargeSeconds(skipNextRechargeUnix))));
            return;
        }

#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        TryShowAssistRewardedAd("stage_skip", StageSkipRewardName, StageSkipRewardAmount, () =>
        {
            if (gm != null)
                gm.LoadNextStageImmediate();
        });
#else
        // 에디터에서는 광고 없이 즉시 동작.
        FirebaseBootstrap.LogEvent("stage_skip_reward_earned", new Dictionary<string, object>
        {
            { "reward_name", StageSkipRewardName },
            { "reward_amount", StageSkipRewardAmount },
            { "source", "editor" }
        });
        if (gm != null)
            gm.LoadNextStageImmediate();
#endif
    }

    private void RegisterFinalCreditsCallbacks()
    {
        if (finalCreditsOverlay != null)
        {
            finalCreditsOverlay.RegisterCallback<PointerDownEvent>(BlockFinalCreditsRollPointerEvent);
            finalCreditsOverlay.RegisterCallback<PointerMoveEvent>(BlockFinalCreditsRollPointerEvent);
            finalCreditsOverlay.RegisterCallback<PointerUpEvent>(BlockFinalCreditsRollPointerEvent);
            finalCreditsOverlay.RegisterCallback<PointerCancelEvent>(BlockFinalCreditsRollPointerEvent);
            finalCreditsOverlay.RegisterCallback<WheelEvent>(BlockFinalCreditsRollWheelEvent);
        }

        if (finalCreditsSkipButton != null)
        {
            finalCreditsSkipButton.RegisterCallback<PointerDownEvent>(OnFinalCreditsSkipPointerDown, TrickleDown.TrickleDown);
            finalCreditsSkipButton.RegisterCallback<PointerUpEvent>(OnFinalCreditsSkipPointerUp, TrickleDown.TrickleDown);
            finalCreditsSkipButton.RegisterCallback<PointerLeaveEvent>(OnFinalCreditsSkipPointerLeave);
            finalCreditsSkipButton.RegisterCallback<PointerCaptureOutEvent>(OnFinalCreditsSkipPointerCaptureOut);
        }

        if (finalCreditsMainButton != null)
            finalCreditsMainButton.clicked += OnFinalCreditsMainClicked;
        if (finalCreditsReplayButton != null)
            finalCreditsReplayButton.clicked += OnFinalCreditsReplayClicked;
        if (finalCreditsUpdateButton != null)
            finalCreditsUpdateButton.clicked += OnFinalCreditsUpdateClicked;
        if (finalCreditsUpdateCloseButton != null)
            finalCreditsUpdateCloseButton.clicked += HideFinalCreditsUpdatePanel;
    }

    public void ShowFinalEndingFromResume(FinalEndingSnapshot snapshot, GameManager gameManager)
    {
        NotifyEndingBootstrapCompleted();
        ShowFinalEnding(snapshot, gameManager, replay: false);
    }

    public void ShowFinalEndingWithFinale(FinalEndingSnapshot snapshot, GameManager gameManager)
    {
        ShowFinalEnding(snapshot, gameManager, replay: false, playFinaleIntro: true);
    }

    public void ShowFinalEnding(FinalEndingSnapshot snapshot, GameManager gameManager)
    {
        ShowFinalEnding(snapshot, gameManager, replay: false);
    }

    public void ShowFinalEnding(FinalEndingSnapshot snapshot, GameManager gameManager, bool replay)
    {
        ShowFinalEnding(snapshot, gameManager, replay, playFinaleIntro: false);
    }

    private void ShowFinalEnding(FinalEndingSnapshot snapshot, GameManager gameManager, bool replay, bool playFinaleIntro)
    {
        activeFinalEndingSnapshot = snapshot ?? FinalEndingProgressStore.TryGetReplaySnapshot() ?? new FinalEndingSnapshot();
        finalEndingGameManager = gameManager != null ? gameManager : FindFirstObjectByType<GameManager>();
        isFinalCreditsReplay = replay;
        isEndingOverlayOpen = true;
        isFinalCreditsUpdateOpen = false;
        isFinalCreditsButtonPanelOpen = false;
        finalCreditsAnimationVersion++;
        ResetFinalCreditsSkipProgress();

        if (finalCreditsOverlay != null)
        {
            finalCreditsOverlay.pickingMode = PickingMode.Position;
            finalCreditsOverlay.style.display = DisplayStyle.Flex;
            finalCreditsOverlay.style.opacity = 1f;
            finalCreditsOverlay.style.backgroundColor = new StyleColor(new Color(0f, 0f, 0f, playFinaleIntro ? 0f : 1f));
        }
        if (finalCreditsTitleLabel != null)
            finalCreditsTitleLabel.text = T("final_credits_intro_title");
        if (finalCreditsFinaleTitleLabel != null)
            finalCreditsFinaleTitleLabel.text = T("final_credits_finale_title");
        if (finalCreditsFinaleSubtitleLabel != null)
            finalCreditsFinaleSubtitleLabel.text = T("final_credits_finale_subtitle");
        if (finalCreditsButtonPanel != null)
            finalCreditsButtonPanel.style.display = DisplayStyle.None;
        if (finalCreditsUpdatePanel != null)
            finalCreditsUpdatePanel.style.display = DisplayStyle.None;
        if (finalCreditsTitleLabel != null)
            finalCreditsTitleLabel.style.display = DisplayStyle.None;
        if (finalCreditsScrollView != null)
            finalCreditsScrollView.style.display = DisplayStyle.None;
        if (finalCreditsSkipButton != null)
            finalCreditsSkipButton.style.display = DisplayStyle.None;
        if (finalCreditsFadePanel != null)
        {
            finalCreditsFadePanel.style.display = DisplayStyle.Flex;
            finalCreditsFadePanel.style.opacity = playFinaleIntro ? 0f : 1f;
        }
        if (finalCreditsFinaleLayer != null)
            finalCreditsFinaleLayer.style.display = playFinaleIntro ? DisplayStyle.Flex : DisplayStyle.None;

        BuildFinalCreditsRows(activeFinalEndingSnapshot);
        RefreshBottomLayout(force: true);
        if (playFinaleIntro)
            StartFinalCreditsFinaleIntro();
        else
            ShowFinalCreditsContentAndRoll();

        FirebaseBootstrap.LogEvent("stage1000_credits_shown", new Dictionary<string, object>
        {
            { "final_stage_index", FinalEndingProgressStore.FinalStageIndex },
            { "replay", replay }
        });
    }

    private void BuildFinalCreditsRows(FinalEndingSnapshot snapshot)
    {
        if (finalCreditsContent == null)
            return;

        finalCreditsContent.Clear();
        AddFinalCreditsRow("final_credits_first_played", FormatFinalCreditsDate(snapshot.firstPlayedUnix, snapshot.firstPlayedKnown));
        AddFinalCreditsRow("final_credits_stage1000_clear", FormatFinalCreditsDate(snapshot.stage1000ClearUnix, snapshot.stage1000ClearKnown));
        AddFinalCreditsRow("final_credits_total_play_time", FormatDuration(snapshot.totalPlaySeconds));
        AddFinalCreditsRow("final_credits_total_play_days", T("final_credits_days_value", ("count", Mathf.Max(0, snapshot.uniquePlayDays).ToString())));
        AddFinalCreditsRow("final_credits_days_to_1000", T("final_credits_days_value", ("count", Mathf.Max(0, (int)snapshot.daysToStage1000).ToString())));
        AddFinalCreditsRow("final_credits_fastest_stage", FormatStageSeconds(snapshot.fastestStageNumber, snapshot.fastestStageSeconds));
        AddFinalCreditsRow("final_credits_longest_stage", FormatStageSeconds(snapshot.longestStageNumber, snapshot.longestStageSeconds));
        AddFinalCreditsRow("final_credits_first_try", snapshot.firstTryClearCount.ToString());
        AddFinalCreditsRow("final_credits_no_hint", snapshot.noHintClearCount.ToString());
        AddFinalCreditsRow("final_credits_best_streak", snapshot.bestClearStreak.ToString());
        AddFinalCreditsRow("final_credits_best_no_reset", snapshot.bestNoResetStreak.ToString());
        AddFinalCreditsRow("final_credits_most_retried", FormatStageCount(snapshot.mostRetriedStageNumber, snapshot.mostRetriedStageCount));
        AddFinalCreditsRow("final_credits_total_restarts", snapshot.totalRetries.ToString());
        AddFinalCreditsRow("final_credits_total_gameovers", snapshot.totalGameOvers.ToString());
        AddFinalCreditsRow("final_credits_heart_depleted", snapshot.heartDepletedCount.ToString());
        AddFinalCreditsRow("final_credits_player_title", T(string.IsNullOrEmpty(snapshot.titleKey) ? FinalEndingProgressStore.TitleNeonMasterKey : snapshot.titleKey));
    }

    private void AddFinalCreditsLocalizedRow(string titleKey, string valueKey)
    {
        AddFinalCreditsRow(titleKey, T(valueKey));
    }

    private void AddFinalCreditsRow(string titleKey, string value)
    {
        if (finalCreditsContent == null)
            return;

        VisualElement row = new VisualElement();
        row.AddToClassList("final-credits-entry");
        Label title = new Label(T(titleKey));
        title.AddToClassList("final-credits-entry-title");
        Label valueLabel = new Label(string.IsNullOrEmpty(value) ? T("final_credits_unknown") : value);
        valueLabel.AddToClassList("final-credits-entry-value");
        row.Add(title);
        row.Add(valueLabel);
        finalCreditsContent.Add(row);
    }

    private void StartFinalCreditsRoll()
    {
        StopFinalCreditsRollOnly();
        int version = finalCreditsAnimationVersion;
        finalCreditsRollRoutine = StartCoroutine(FinalCreditsRollRoutine(version));
    }

    private void StartFinalCreditsFinaleIntro()
    {
        StopFinalCreditsFinaleOnly();
        int version = finalCreditsAnimationVersion;
        finalCreditsFinaleRoutine = StartCoroutine(FinalCreditsFinaleRoutine(version));
    }

    private IEnumerator FinalCreditsFinaleRoutine(int version)
    {
        float elapsed = 0f;
        while (elapsed < FinalCreditsFinaleIntroSeconds)
        {
            if (version != finalCreditsAnimationVersion || !isEndingOverlayOpen)
                yield break;

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / FinalCreditsFinaleIntroSeconds);
            float pulse = Mathf.Sin(t * Mathf.PI);
            ApplyFinaleElementScale(finalCreditsFinaleLayer, Mathf.Lerp(0.88f, 1.04f, pulse));
            ApplyFinaleElementScale(finalCreditsFinaleRingOuter, Mathf.Lerp(0.82f, 1.22f, t));
            ApplyFinaleElementScale(finalCreditsFinaleRingInner, Mathf.Lerp(0.72f, 1.08f, t));
            if (finalCreditsFinaleRingOuter != null)
                finalCreditsFinaleRingOuter.style.opacity = Mathf.Lerp(0.15f, 0.9f, pulse);
            if (finalCreditsFinaleRingInner != null)
                finalCreditsFinaleRingInner.style.opacity = Mathf.Lerp(0.2f, 0.95f, pulse);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < FinalCreditsFinaleFadeSeconds)
        {
            if (version != finalCreditsAnimationVersion || !isEndingOverlayOpen)
                yield break;

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / FinalCreditsFinaleFadeSeconds));
            if (finalCreditsFadePanel != null)
                finalCreditsFadePanel.style.opacity = t;
            if (finalCreditsFinaleLayer != null)
                finalCreditsFinaleLayer.style.opacity = 1f - t;
            yield return null;
        }

        if (version != finalCreditsAnimationVersion || !isEndingOverlayOpen)
            yield break;

        if (finalCreditsOverlay != null)
            finalCreditsOverlay.style.backgroundColor = new StyleColor(Color.black);
        if (finalCreditsFadePanel != null)
            finalCreditsFadePanel.style.opacity = 1f;
        if (finalCreditsFinaleLayer != null)
            finalCreditsFinaleLayer.style.display = DisplayStyle.None;
        ResetFinaleElementScale(finalCreditsFinaleLayer);
        ResetFinaleElementScale(finalCreditsFinaleRingOuter);
        ResetFinaleElementScale(finalCreditsFinaleRingInner);
        yield return new WaitForSecondsRealtime(0.2f);
        finalCreditsFinaleRoutine = null;
        ShowFinalCreditsContentAndRoll();
    }

    private static void ApplyFinaleElementScale(VisualElement element, float scale)
    {
        if (element == null)
            return;
        element.style.scale = new StyleScale(new Scale(new Vector3(scale, scale, 1f)));
    }

    private static void ResetFinaleElementScale(VisualElement element)
    {
        if (element == null)
            return;
        element.style.scale = new StyleScale(new Scale(Vector3.one));
        element.style.opacity = 1f;
    }

    private void ShowFinalCreditsContentAndRoll()
    {
        if (finalCreditsTitleLabel != null)
            finalCreditsTitleLabel.style.display = DisplayStyle.Flex;
        if (finalCreditsScrollView != null)
        {
            finalCreditsScrollView.style.display = DisplayStyle.Flex;
            finalCreditsScrollView.scrollOffset = Vector2.zero;
        }
        SetFinalCreditsScrollInteractivity(false);
        if (finalCreditsSkipButton != null)
            finalCreditsSkipButton.style.display = DisplayStyle.Flex;
        if (finalCreditsButtonPanel != null)
            finalCreditsButtonPanel.style.display = DisplayStyle.None;
        if (finalCreditsUpdatePanel != null)
            finalCreditsUpdatePanel.style.display = DisplayStyle.None;
        if (finalCreditsFadePanel != null)
            finalCreditsFadePanel.style.opacity = 1f;

        StartFinalCreditsRoll();
    }

    private IEnumerator FinalCreditsRollRoutine(int version)
    {
        if (finalCreditsScrollView != null)
            finalCreditsScrollView.scrollOffset = Vector2.zero;

        yield return null;
        yield return null;

        ApplyFinalCreditsRollPosition(0f);

        float elapsed = 0f;
        while (elapsed < FinalCreditsRollDurationSeconds)
        {
            if (version != finalCreditsAnimationVersion || !isEndingOverlayOpen)
                yield break;

            elapsed += Time.unscaledDeltaTime;
            ApplyFinalCreditsRollPosition(Mathf.Clamp01(elapsed / FinalCreditsRollDurationSeconds));
            yield return null;
        }

        ShowFinalCreditsButtonPanel(skipped: false);
    }

    private void ApplyFinalCreditsRollPosition(float progress)
    {
        if (finalCreditsScrollView == null || finalCreditsContent == null)
            return;

        float viewportHeight = Mathf.Max(1f, finalCreditsScrollView.contentViewport.resolvedStyle.height);
        float contentHeight = Mathf.Max(viewportHeight, finalCreditsContent.resolvedStyle.height);
        float startY = viewportHeight + 48f;
        float endY = -contentHeight - 120f;
        finalCreditsScrollView.scrollOffset = Vector2.zero;
        finalCreditsContent.style.translate = new StyleTranslate(new Translate(
            new Length(0f, LengthUnit.Pixel),
            new Length(Mathf.Lerp(startY, endY, Mathf.Clamp01(progress)), LengthUnit.Pixel),
            0f));
    }

    private void ShowFinalCreditsButtonPanel(bool skipped)
    {
        StopFinalCreditsRollOnly();
        ResetFinalCreditsSkipProgress();
        isFinalCreditsButtonPanelOpen = true;
        ResetFinalCreditsContentForManualScroll();
        if (finalCreditsButtonPanel != null)
            finalCreditsButtonPanel.style.display = DisplayStyle.Flex;
        if (finalCreditsSkipButton != null)
            finalCreditsSkipButton.style.display = DisplayStyle.None;

        FinalEndingProgressStore.MarkEndingCompletedReplayable();
        FirebaseBootstrap.LogEvent(skipped ? "stage1000_credits_skipped" : "stage1000_credits_completed_natural", new Dictionary<string, object>
        {
            { "final_stage_index", FinalEndingProgressStore.FinalStageIndex },
            { "replay", isFinalCreditsReplay }
        });
    }

    private void ResetFinalCreditsContentForManualScroll()
    {
        SetFinalCreditsScrollInteractivity(true);
        if (finalCreditsScrollView != null)
            finalCreditsScrollView.scrollOffset = Vector2.zero;
        if (finalCreditsContent != null)
            finalCreditsContent.style.translate = new StyleTranslate(new Translate(
                new Length(0f, LengthUnit.Pixel),
                new Length(0f, LengthUnit.Pixel),
                0f));
    }

    private void SetFinalCreditsScrollInteractivity(bool interactive)
    {
        PickingMode pickingMode = interactive ? PickingMode.Position : PickingMode.Ignore;
        if (finalCreditsScrollView != null)
            finalCreditsScrollView.pickingMode = pickingMode;
        if (finalCreditsContent != null)
            finalCreditsContent.pickingMode = pickingMode;
    }

    private void OnFinalCreditsSkipPointerDown(PointerDownEvent evt)
    {
        if (!isEndingOverlayOpen || isFinalCreditsButtonPanelOpen || finalCreditsSkipButton == null)
            return;
        isFinalCreditsSkipHolding = true;
        finalCreditsSkipPointerId = evt.pointerId;
        finalCreditsSkipHoldElapsed = 0f;
        UpdateFinalCreditsSkipProgressVisual(0f);
        finalCreditsSkipButton.CapturePointer(evt.pointerId);
        evt.StopPropagation();
    }

    private void BlockFinalCreditsRollPointerEvent<TEvent>(TEvent evt) where TEvent : PointerEventBase<TEvent>, new()
    {
        BlockFinalCreditsRollInput(evt);
    }

    private void BlockFinalCreditsRollWheelEvent(WheelEvent evt)
    {
        BlockFinalCreditsRollInput(evt);
    }

    private void BlockFinalCreditsRollInput(EventBase evt)
    {
        if (!isEndingOverlayOpen || isFinalCreditsButtonPanelOpen || isFinalCreditsUpdateOpen)
            return;

        evt.StopPropagation();
    }

    private void OnFinalCreditsSkipPointerUp(PointerUpEvent evt)
    {
        if (finalCreditsSkipPointerId >= 0 && evt.pointerId != finalCreditsSkipPointerId)
            return;

        ReleaseFinalCreditsSkipPointer(evt.pointerId);
        ResetFinalCreditsSkipProgress();
        evt.StopPropagation();
    }

    private void OnFinalCreditsSkipPointerLeave(PointerLeaveEvent evt)
    {
        if (finalCreditsSkipPointerId >= 0 && finalCreditsSkipButton != null && finalCreditsSkipButton.HasPointerCapture(finalCreditsSkipPointerId))
            return;

        ResetFinalCreditsSkipProgress();
    }

    private void OnFinalCreditsSkipPointerCaptureOut(PointerCaptureOutEvent evt)
    {
        if (finalCreditsSkipPointerId >= 0 && evt.pointerId != finalCreditsSkipPointerId)
            return;

        ResetFinalCreditsSkipProgress();
    }

    private void UpdateFinalCreditsSkipHold()
    {
        if (!isFinalCreditsSkipHolding || !isEndingOverlayOpen)
            return;

        finalCreditsSkipHoldElapsed += Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01(finalCreditsSkipHoldElapsed / FinalCreditsSkipHoldSeconds);
        UpdateFinalCreditsSkipProgressVisual(progress);

        if (progress < 1f)
            return;

        ReleaseFinalCreditsSkipPointer(finalCreditsSkipPointerId);
        ShowFinalCreditsButtonPanel(skipped: true);
    }

    private void ResetFinalCreditsSkipProgress()
    {
        isFinalCreditsSkipHolding = false;
        finalCreditsSkipPointerId = -1;
        finalCreditsSkipHoldElapsed = 0f;
        UpdateFinalCreditsSkipProgressVisual(0f);
    }

    private void ReleaseFinalCreditsSkipPointer(int pointerId)
    {
        if (pointerId < 0 || finalCreditsSkipButton == null || !finalCreditsSkipButton.HasPointerCapture(pointerId))
            return;

        finalCreditsSkipButton.ReleasePointer(pointerId);
    }

    private void UpdateFinalCreditsSkipProgressVisual(float progress)
    {
        float clamped = Mathf.Clamp01(progress);
        SetSkipProgressSegment(finalCreditsSkipProgressTop, Mathf.Clamp01(clamped / 0.25f), horizontal: true);
        SetSkipProgressSegment(finalCreditsSkipProgressRight, Mathf.Clamp01((clamped - 0.25f) / 0.25f), horizontal: false);
        SetSkipProgressSegment(finalCreditsSkipProgressBottom, Mathf.Clamp01((clamped - 0.5f) / 0.25f), horizontal: true);
        SetSkipProgressSegment(finalCreditsSkipProgressLeft, Mathf.Clamp01((clamped - 0.75f) / 0.25f), horizontal: false);
    }

    private static void SetSkipProgressSegment(VisualElement segment, float progress, bool horizontal)
    {
        if (segment == null)
            return;

        float percent = Mathf.Clamp01(progress) * 100f;
        if (horizontal)
            segment.style.width = Length.Percent(percent);
        else
            segment.style.height = Length.Percent(percent);
        segment.style.opacity = progress > 0f ? 1f : 0f;
    }

    private void SetFinalCreditsSkipProgressPickingMode(PickingMode pickingMode)
    {
        if (finalCreditsSkipProgressTop != null)
            finalCreditsSkipProgressTop.pickingMode = pickingMode;
        if (finalCreditsSkipProgressRight != null)
            finalCreditsSkipProgressRight.pickingMode = pickingMode;
        if (finalCreditsSkipProgressBottom != null)
            finalCreditsSkipProgressBottom.pickingMode = pickingMode;
        if (finalCreditsSkipProgressLeft != null)
            finalCreditsSkipProgressLeft.pickingMode = pickingMode;
    }

    private void ConfigureFinalCreditsNonInteractivePicking(VisualElement root)
    {
        VisualElement backdrop = root?.Q<VisualElement>("FinalCreditsBackdrop");
        if (backdrop != null)
            backdrop.pickingMode = PickingMode.Ignore;
        if (finalCreditsFadePanel != null)
            finalCreditsFadePanel.pickingMode = PickingMode.Ignore;
        if (finalCreditsFinaleLayer != null)
            finalCreditsFinaleLayer.pickingMode = PickingMode.Ignore;
        if (finalCreditsFinaleRingOuter != null)
            finalCreditsFinaleRingOuter.pickingMode = PickingMode.Ignore;
        if (finalCreditsFinaleRingInner != null)
            finalCreditsFinaleRingInner.pickingMode = PickingMode.Ignore;
        if (finalCreditsFinaleTitleLabel != null)
            finalCreditsFinaleTitleLabel.pickingMode = PickingMode.Ignore;
        if (finalCreditsFinaleSubtitleLabel != null)
            finalCreditsFinaleSubtitleLabel.pickingMode = PickingMode.Ignore;
        if (finalCreditsTitleLabel != null)
            finalCreditsTitleLabel.pickingMode = PickingMode.Ignore;
        if (finalCreditsScrollView != null)
            finalCreditsScrollView.pickingMode = PickingMode.Ignore;
        if (finalCreditsContent != null)
            finalCreditsContent.pickingMode = PickingMode.Ignore;
    }

    private void OnFinalCreditsMainClicked()
    {
        PlayUISfx(UISfxKind.Confirm);
        FinalEndingProgressStore.MarkEndingCompletedReplayable();
        HideFinalCreditsOverlay();
        GameManager gm = finalEndingGameManager != null ? finalEndingGameManager : FindFirstObjectByType<GameManager>();
        gm?.ReturnToFirstStageFromFinalEnding();
        // 엔딩을 보고 돌아오면 무한 연구소가 열렸다는 걸 홈 화면으로 알린다.
        pendingHomeScreen = true;
        pendingHomeScreenIsNewUnlock = true;
    }

    private void OnFinalCreditsReplayClicked()
    {
        PlayUISfx(UISfxKind.Click);
        FinalEndingSnapshot snapshot = activeFinalEndingSnapshot ?? FinalEndingProgressStore.TryGetReplaySnapshot();
        ShowFinalEnding(snapshot, finalEndingGameManager, replay: true);
    }

    private void OnFinalCreditsUpdateClicked()
    {
        PlayUISfx(UISfxKind.Click);
        ResetFinalCreditsSkipProgress();
        isFinalCreditsUpdateOpen = true;
        if (finalCreditsUpdateTitleLabel != null)
            finalCreditsUpdateTitleLabel.text = T("final_credits_update_title");
        if (finalCreditsUpdateMessageLabel != null)
            finalCreditsUpdateMessageLabel.text = T("final_credits_update_message");
        if (finalCreditsUpdatePanel != null)
            finalCreditsUpdatePanel.style.display = DisplayStyle.Flex;
        RefreshBottomLayout(force: true);
        FirebaseBootstrap.LogEvent("stage1000_update_coming_open", new Dictionary<string, object>
        {
            { "final_stage_index", FinalEndingProgressStore.FinalStageIndex }
        });
    }

    private void HideFinalCreditsUpdatePanel()
    {
        PlayUISfx(UISfxKind.Cancel);
        isFinalCreditsUpdateOpen = false;
        if (finalCreditsUpdatePanel != null)
            finalCreditsUpdatePanel.style.display = DisplayStyle.None;
    }

    private void HideFinalCreditsOverlay()
    {
        StopFinalCreditsPlayback(resetVisuals: true);
        isEndingOverlayOpen = false;
        isFinalCreditsUpdateOpen = false;
        isFinalCreditsButtonPanelOpen = false;
        if (finalCreditsOverlay != null)
            finalCreditsOverlay.style.display = DisplayStyle.None;
        RefreshBottomLayout(force: true);
    }

    private void StopFinalCreditsPlayback(bool resetVisuals)
    {
        finalCreditsAnimationVersion++;
        StopFinalCreditsFinaleOnly();
        StopFinalCreditsRollOnly();
        ResetFinalCreditsSkipProgress();
        if (!resetVisuals)
            return;
        isFinalCreditsButtonPanelOpen = false;
        if (finalCreditsButtonPanel != null)
            finalCreditsButtonPanel.style.display = DisplayStyle.None;
        if (finalCreditsUpdatePanel != null)
            finalCreditsUpdatePanel.style.display = DisplayStyle.None;
        if (finalCreditsSkipButton != null)
            finalCreditsSkipButton.style.display = DisplayStyle.Flex;
        if (finalCreditsScrollView != null)
        {
            finalCreditsScrollView.style.display = DisplayStyle.Flex;
            finalCreditsScrollView.scrollOffset = Vector2.zero;
        }
        if (finalCreditsContent != null)
            finalCreditsContent.style.translate = new StyleTranslate(new Translate(
                new Length(0f, LengthUnit.Pixel),
                new Length(0f, LengthUnit.Pixel),
                0f));
        if (finalCreditsFadePanel != null)
            finalCreditsFadePanel.style.opacity = 0f;
        if (finalCreditsFinaleLayer != null)
            finalCreditsFinaleLayer.style.display = DisplayStyle.None;
        if (finalCreditsOverlay != null)
            finalCreditsOverlay.style.backgroundColor = new StyleColor(new Color(1f / 255f, 7f / 255f, 12f / 255f, 0.96f));
    }

    private void StopFinalCreditsRollOnly()
    {
        if (finalCreditsRollRoutine != null)
        {
            StopCoroutine(finalCreditsRollRoutine);
            finalCreditsRollRoutine = null;
        }
    }

    private void StopFinalCreditsFinaleOnly()
    {
        if (finalCreditsFinaleRoutine != null)
        {
            StopCoroutine(finalCreditsFinaleRoutine);
            finalCreditsFinaleRoutine = null;
        }
    }

    private string FormatFinalCreditsDate(long unixSeconds, bool known)
    {
        if (!known || unixSeconds <= 0L)
            return T("final_credits_unknown");
        try
        {
            return DateTimeOffset.FromUnixTimeSeconds(unixSeconds).ToLocalTime().ToString("yyyy.MM.dd");
        }
        catch
        {
            return T("final_credits_unknown");
        }
    }

    private string FormatDuration(long seconds)
    {
        if (seconds <= 0L)
            return T("final_credits_unknown");
        long hours = seconds / 3600L;
        long minutes = (seconds % 3600L) / 60L;
        if (hours > 0L)
            return T("final_credits_duration_hours", ("hours", hours.ToString()), ("minutes", minutes.ToString()));
        return T("final_credits_duration_minutes", ("minutes", Mathf.Max(1, (int)minutes).ToString()));
    }

    private string FormatStageSeconds(int stageNumber, int seconds)
    {
        if (stageNumber <= 0 || seconds <= 0)
            return T("final_credits_unknown");
        return T("final_credits_stage_seconds", ("stage", stageNumber.ToString()), ("time", FormatDuration(seconds)));
    }

    private string FormatStageCount(int stageNumber, int count)
    {
        if (stageNumber <= 0 || count <= 0)
            return T("final_credits_unknown");
        return T("final_credits_stage_count", ("stage", stageNumber.ToString()), ("count", count.ToString()));
    }

    public void ShowStageTransitionInterstitialIfNeeded(int completedStageIndex, Action onCompleted)
    {
        Action completion = onCompleted ?? (() => { });
        if (!ShouldAttemptStageTransitionInterstitial(completedStageIndex, out string skipReason))
        {
            FirebaseBootstrap.LogEvent(
                "stage_transition_interstitial_skipped",
                BuildStageTransitionInterstitialEventData(completedStageIndex, skipReason));
            completion.Invoke();
            return;
        }

#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        if (stageTransitionInterstitialAd == null || !stageTransitionInterstitialAd.CanShowAd())
        {
            FirebaseBootstrap.LogEvent(
                "stage_transition_interstitial_not_ready",
                BuildStageTransitionInterstitialEventData(completedStageIndex, "not_ready"));
            LoadStageTransitionInterstitialAd();
            completion.Invoke();
            return;
        }

        if (TryShowStageTransitionInterstitial(completedStageIndex, completion))
            return;
#endif
        completion.Invoke();
    }

    /// <summary>리셋 버튼 클릭: 현재 스테이지를 초기 상태로 복원.</summary>
    /// <summary>튜토리얼을 읽는 동안에는 배너를 숨겨 첫 경험에 광고가 끼어들지 않게 한다.</summary>
    private void SetBannerHiddenForOverlay(bool hidden)
    {
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        if (bannerView == null)
            return;
        if (hidden)
        {
            bannerView.Hide();
        }
        else if (!isSplashActive)
        {
            bannerView.Show();
        }
#endif
    }

    /// <summary>클리어 순간 별점(★)과 한붓 보너스를 짧게 보여준다.</summary>
    private ClayClearCard activeClearCard;

    private ClayStarFlight activeStarFlight;

    private void DismissClearCard()
    {
        activeClearCard?.Dismiss();
        activeClearCard = null;
    }

    private bool IsStarFlightRunning => activeStarFlight != null && activeStarFlight.IsRunning;

    /// <summary>
    /// 점토 테마 클리어: 부서진 칸 자리(월드 좌표)에서 별이 상단 하트로 날아가 하트를 왼쪽부터 "뿅뿅뿅" 다시 채운다(약 0.8초).
    /// 하트는 다음 스테이지에서 어차피 가득 차므로, 여기서 미리 채워 연출과 규칙을 맞춘다.
    /// </summary>
    public void PlayClearStarsToHearts(IReadOnlyList<Vector3> worldSources, Camera worldCamera)
    {
        if (!VisualTheme.IsSoftClay || uiDocument == null || worldCamera == null || worldSources == null || worldSources.Count == 0)
            return;
        VisualElement root = uiDocument.rootVisualElement;
        if (root?.panel == null)
            return;

        var heartIndices = new List<int>(MaxHearts);
        var targets = new List<Vector2>(MaxHearts);
        for (int i = 0; i < MaxHearts; i++)
        {
            Image heart = GetHeartImageByIndex(i);
            if (heart == null || heart.resolvedStyle.display == DisplayStyle.None)
                continue;
            Rect bound = heart.worldBound;
            if (bound.width <= 1f || float.IsNaN(bound.width))
                continue;
            heartIndices.Add(i);
            targets.Add(root.WorldToLocal(bound.center));
        }
        if (heartIndices.Count == 0)
            return;

        var sources = new List<Vector2>(worldSources.Count);
        for (int i = 0; i < worldSources.Count; i++)
            sources.Add(WorldToRootLocal(root, worldSources[i], worldCamera));

        // 저장 값은 바로 가득 채우고, 화면의 하트는 별이 닿을 때 하나씩 채운다.
        currentHearts = MaxHearts;
        SaveHeartState();

        activeStarFlight?.Finish();
        ClayClearCard card = activeClearCard;
        activeStarFlight = new ClayStarFlight(sources, targets.ToArray(), index =>
        {
            // 연출 도중 하트를 잃었다면(드문 경우) 그 칸은 채우지 않는다.
            int heartIndex = heartIndices[index];
            if (heartIndex < currentHearts)
            {
                PopHeartFilled(GetHeartImageByIndex(heartIndex));
                PlayHeartPopSfx(heartIndex);
            }
        }, () => card != null && card.panel != null ? card.CardRectIn(root) : Rect.zero);
        root.Add(activeStarFlight);
    }

    /// <summary>
    /// 월드 좌표를 UI 루트 좌표로 옮긴다. 카메라와 UI가 같은 화면 전체를 덮으므로 뷰포트 비율로 옮긴다(렌더 텍스처로 찍을 때도 맞는다).
    /// </summary>
    private static Vector2 WorldToRootLocal(VisualElement root, Vector3 world, Camera worldCamera)
    {
        Rect panelRect = root.panel.visualTree.layout;
        Vector3 viewport = worldCamera.WorldToViewportPoint(world);
        Vector2 panelPoint = new Vector2(panelRect.x + viewport.x * panelRect.width, panelRect.y + (1f - viewport.y) * panelRect.height);
        return root.WorldToLocal(panelPoint);
    }

    /// <summary>점토 테마 콤보: 터진 칸 위에 "x3"이 튀어오르고, 이정표(5·10·15·20…)에서는 화면이 살짝 번쩍인다.</summary>
    public void ShowComboPopup(Vector3 world, Camera worldCamera, int combo)
    {
        if (!VisualTheme.IsSoftClay || uiDocument == null || worldCamera == null || combo < 2)
            return;
        VisualElement root = uiDocument.rootVisualElement;
        if (root?.panel == null)
            return;
        bool milestone = ClayComboPopup.IsMilestone(combo);
        root.Add(new ClayComboPopup(ClampPopupX(root, WorldToRootLocal(root, world, worldCamera), milestone ? 0.34f : 0.1f), ClayComboPopup.TextFor(combo), combo));
        if (milestone)
            root.Add(new ClayScreenFlash(combo >= 10 ? 0.26f : 0.18f));
    }

    private ClayToastChip activeChallengeChip;

    /// <summary>점토 테마: 스테이지를 시작할 때 이 판의 도전 목표(세 번째 별 조건)를 상단 바 바로 아래에 잠깐 보여준다.</summary>
    public void ShowStageChallengeChip(StageChallengeKind kind)
    {
        if (!VisualTheme.IsSoftClay || uiDocument == null)
            return;
        // 인트로·튜토리얼·설정 창이 떠 있으면 닫힌 뒤에 보여준다(UpdateClayUiRemap에서 확인).
        if (IsModalOverlayOpen)
        {
            pendingChallengeChip = kind;
            return;
        }
        pendingChallengeChip = null;
        VisualElement root = uiDocument.rootVisualElement;
        if (root?.panel == null)
            return;
        activeChallengeChip?.RemoveFromHierarchy();
        float top = root.layout.height * 0.14f;
        if (topBar != null && topBar.panel != null)
        {
            Rect bar = root.WorldToLocal(topBar.worldBound);
            if (!float.IsNaN(bar.yMax) && bar.height > 1f)
                top = bar.yMax + 14f;
        }
        string text = T("challenge_label") + " · " + T(StageChallenge.LocalizationKey(kind));
        activeChallengeChip = new ClayToastChip(new Vector2(root.layout.width * 0.5f, top), text, true, 2.2f, activeClearCard != null ? 0.45f : 0.1f);
        root.Add(activeChallengeChip);
    }

    private StageChallengeKind? pendingChallengeChip;

    private void UpdatePendingChallengeChip()
    {
        if (pendingChallengeChip.HasValue && !IsModalOverlayOpen)
            ShowStageChallengeChip(pendingChallengeChip.Value);
    }

    public void HideStageChallengeChip()
    {
        pendingChallengeChip = null;
        activeChallengeChip?.RemoveFromHierarchy();
        activeChallengeChip = null;
    }

    // ===== 무한 연구소 HUD =====
    // 상단 STAGE 자리를 빌린다: 제목 → "LAB", 큰 숫자 → 판 번호. 변주가 붙은 판만 시작할 때 칩으로 알린다.
    public void SetupLabBoard(int totalCount, int labStage, GameManager.LabVariant variant, bool announce)
    {
        ResetTransientStageClearVisuals();
        DismissClearCard();
        if (stageTitleLabel != null)
            stageTitleLabel.text = T("lab_title");
        if (stageNumberLabel != null)
            stageNumberLabel.text = Mathf.Max(1, labStage).ToString("D2");
        initialTileCount = Mathf.Max(1, totalCount);
        UpdateProgress(totalCount);
        if (announce && variant != GameManager.LabVariant.Normal)
            ShowCenterChip(T(LabVariantKey(variant)), 2.4f);
    }

    private static string LabVariantKey(GameManager.LabVariant variant)
    {
        switch (variant)
        {
            case GameManager.LabVariant.OneStroke: return "lab_variant_one_stroke";
            case GameManager.LabVariant.Heavy: return "lab_variant_heavy";
            case GameManager.LabVariant.Memory: return "lab_variant_memory";
            default: return "lab_variant_normal";
        }
    }

    public void ShowLabBoardResult(int clearedLabStage)
    {
        ShowCenterChip(T("lab_clear", ("n", clearedLabStage.ToString())), 0.9f, true);
    }

    /// <summary>한붓 변주에서 손을 떼어 실패했을 때 이유를 알려 준다.</summary>
    public void ShowLabRetry(bool lifted)
    {
        if (lifted)
            ShowCenterChip(T("lab_retry_lifted"), 1.2f);
    }

    // ===== 데일리 챌린지 HUD =====
    public void SetupDailyBoard(int totalCount, DateTime date, int tier, bool announce)
    {
        ResetTransientStageClearVisuals();
        DismissClearCard();
        string tierKey = tier == 0 ? "daily_tier_easy" : (tier == 1 ? "daily_tier_medium" : "daily_tier_hard");
        if (stageTitleLabel != null)
        {
            stageTitleLabel.text = T("daily_hud_title");
            if (VisualTheme.IsSoftClay)
                stageTitleLabel.style.color = (Color)new Color32(0xB5, 0x6B, 0x16, 0xFF);
        }
        if (stageNumberLabel != null)
            stageNumberLabel.text = $"{date.Month:D2}.{date.Day:D2}";
        ApplyActiveChapterAccentToHud();
        initialTileCount = Mathf.Max(1, totalCount);
        UpdateProgress(totalCount);
        if (announce)
            ShowCenterChip($"{T("daily_title")} · {T(tierKey)}", 2.0f, true);
    }

    public void EndDailyHud()
    {
        if (stageTitleLabel != null)
        {
            stageTitleLabel.text = T("stage_title");
            if (VisualTheme.IsSoftClay)
                stageTitleLabel.style.color = VisualTheme.InkSoft;
        }
    }

    public void ShowDailyBoardResult(DateTime date, int tier, bool newlyStamped, int streakHints, int reachedMilestone)
    {
        if (!VisualTheme.IsSoftClay || uiDocument == null)
            return;
        DismissClearCard();
        string tierKey = tier == 0 ? "daily_tier_easy" : (tier == 1 ? "daily_tier_medium" : "daily_tier_hard");
        string subtitle = newlyStamped
            ? T("daily_stamp_earned")
            : $"{date.Month}/{date.Day} · {T(tierKey)}";
        string rewardBadge = streakHints > 0
            ? T("daily_streak_reward_fmt", ("d", reachedMilestone.ToString()), ("h", streakHints.ToString()))
            : (newlyStamped ? T("daily_stamp_badge") : null);
        activeClearCard = new ClayClearCard(
            T("daily_clear_title"),
            subtitle,
            T("clear_card_tap"),
            3,
            false,
            0,
            rewardBadge);
        uiDocument.rootVisualElement.Add(activeClearCard);
    }

    // ===== 데일리 챌린지 & 도감·트로피 시트 =====
    private VisualElement activeDailyOverlay;
    private bool isDailySheetOpen;
    private VisualElement activeCollectionOverlay;
    private bool isCollectionSheetOpen;

    public bool IsDailySheetOpen => isDailySheetOpen;
    public bool IsCollectionSheetOpen => isCollectionSheetOpen;

    public bool OpenDailyChallengeSheet(DateTime? initialDate = null)
    {
        if (!VisualTheme.IsSoftClay || uiDocument == null || IsModalOverlayOpen)
            return false;
        VisualElement root = uiDocument.rootVisualElement;
        if (root?.panel == null)
            return false;

        NotifyGameplayActivity();
        HideStageChallengeChip();
        var backdrop = CreateModalSheetBackdrop("ClayDailyOverlay", CloseDailyChallengeSheet);
        var sheet = new ClayDailySheet(
            T,
            (date, tier) =>
            {
                CloseDailyChallengeSheet();
                GameManager gm = FindFirstObjectByType<GameManager>();
                gm?.StartDailyChallenge(date, tier);
            },
            CloseDailyChallengeSheet,
            () => PlayUIButtonSfx(),
            initialDate);
        backdrop.Add(sheet);
        root.Add(backdrop);
        activeDailyOverlay = backdrop;
        isDailySheetOpen = true;
        return true;
    }

    public void CloseDailyChallengeSheet()
    {
        activeDailyOverlay?.RemoveFromHierarchy();
        activeDailyOverlay = null;
        isDailySheetOpen = false;
        NotifyGameplayActivity();
    }

    public bool OpenCollectionSheet(int initialTab = 0)
    {
        if (!VisualTheme.IsSoftClay || uiDocument == null || IsModalOverlayOpen)
            return false;
        VisualElement root = uiDocument.rootVisualElement;
        if (root?.panel == null)
            return false;

        GameManager gm = FindFirstObjectByType<GameManager>();
        int frontier = gm != null ? gm.StageFrontier : 1;

        NotifyGameplayActivity();
        HideStageChallengeChip();
        var backdrop = CreateModalSheetBackdrop("ClayCollectionOverlay", CloseCollectionSheet);
        var sheet = new ClayCollectionSheet(
            T,
            frontier,
            OpenTutorialForTypeFromCompendium,
            CloseCollectionSheet,
            () => PlayUIButtonSfx(),
            initialTab);
        backdrop.Add(sheet);
        root.Add(backdrop);
        activeCollectionOverlay = backdrop;
        isCollectionSheetOpen = true;
        return true;
    }

    public void CloseCollectionSheet()
    {
        activeCollectionOverlay?.RemoveFromHierarchy();
        activeCollectionOverlay = null;
        isCollectionSheetOpen = false;
        NotifyGameplayActivity();
    }

    private void OpenTutorialForTypeFromCompendium(string tutorialType)
    {
        CloseCollectionSheet();
        List<HelpTutorialEntryData> entries = GetSettingsHelpTutorialEntries();
        if (entries == null || entries.Count == 0)
            return;
        HelpTutorialEntryData match = null;
        for (int i = 0; i < entries.Count; i++)
        {
            if (string.Equals(entries[i].tutorialType, tutorialType, StringComparison.OrdinalIgnoreCase))
            {
                match = entries[i];
                break;
            }
        }
        ShowTutorialPopup(match ?? entries[0], ignoreDismissed: true, openedFromSettings: true);
    }

    private VisualElement CreateModalSheetBackdrop(string overlayName, Action onBackdropClick)
    {
        var backdrop = new VisualElement { name = overlayName, pickingMode = PickingMode.Position };
        backdrop.AddToClassList("clay-keep");
        backdrop.style.position = Position.Absolute;
        backdrop.style.left = 0f;
        backdrop.style.right = 0f;
        backdrop.style.top = 0f;
        backdrop.style.bottom = 0f;
        backdrop.style.backgroundColor = new Color(0.24f, 0.20f, 0.16f, 0.48f);
        backdrop.style.alignItems = Align.Center;
        backdrop.style.justifyContent = Justify.Center;
        backdrop.RegisterCallback<ClickEvent>(evt =>
        {
            if (evt.target == backdrop)
            {
                PlayUIButtonSfx();
                onBackdropClick?.Invoke();
            }
        });
        return backdrop;
    }

    // ===== 시작 홈 화면 =====
    // 1000판 엔딩을 본 유저에게만 인트로 뒤에 뜬다. 아직 다 깨지 못했으면 홈 화면 없이 바로 게임이 시작된다.
    private ClayHomeScreen activeHomeScreen;
    private bool isHomeScreenOpen;
    private bool homeScreenChecked;
    private bool pendingHomeScreen;
    private bool pendingHomeScreenIsNewUnlock;

    public bool IsHomeScreenOpen => isHomeScreenOpen;

    private void UpdatePendingHomeScreen()
    {
        if (!VisualTheme.IsSoftClay || isSplashActive)
            return;
        if (!homeScreenChecked)
        {
            homeScreenChecked = true;
            pendingHomeScreen = pendingHomeScreen || GameManager.HasSeenFinalEnding;
        }
        if (!pendingHomeScreen || IsModalOverlayOpen)
            return;
        GameManager gm = FindFirstObjectByType<GameManager>();
        if (gm == null || !gm.CanOpenStageMap || gm.IsLabActive)
            return;
        ShowHomeScreen(pendingHomeScreenIsNewUnlock);
    }

    public bool ShowHomeScreen(bool newUnlock)
    {
        pendingHomeScreen = false;
        pendingHomeScreenIsNewUnlock = false;
        if (!VisualTheme.IsSoftClay || uiDocument == null || isHomeScreenOpen)
            return false;
        VisualElement root = uiDocument.rootVisualElement;
        if (root?.panel == null)
            return false;
        HideStageChallengeChip();
        var texts = new ClayHomeScreen.Texts
        {
            title = T("home_title"),
            subtitle = T(newUnlock ? "home_subtitle_new" : "home_subtitle"),
            labButton = T("home_lab_button"),
            labProgress = T("lab_title") + " " + GameManager.SavedLabStage,
            stageButton = T("home_stage_button")
        };
        activeHomeScreen = new ClayHomeScreen(texts, root.layout,
            () =>
            {
                PlayUIButtonSfx();
                CloseHomeScreen();
                GameManager manager = FindFirstObjectByType<GameManager>();
                if (manager != null)
                    manager.StartLab();
            },
            () =>
            {
                PlayUIButtonSfx();
                CloseHomeScreen();
            });
        root.Add(activeHomeScreen);
        isHomeScreenOpen = true;
        FirebaseBootstrap.LogEvent("home_screen_open", new Dictionary<string, object>
        {
            { "new_unlock", newUnlock ? 1 : 0 },
            { "lab_stage", GameManager.SavedLabStage }
        });
        return true;
    }

    public void CloseHomeScreen()
    {
        activeHomeScreen?.RemoveFromHierarchy();
        activeHomeScreen = null;
        isHomeScreenOpen = false;
        NotifyGameplayActivity();
    }

    public void EndLabHud()
    {
        activeChallengeChip?.RemoveFromHierarchy();
        activeChallengeChip = null;
        if (stageTitleLabel != null)
            stageTitleLabel.text = T("stage_title");
    }

    /// <summary>상단 바 바로 아래에 한 줄 안내 칩을 띄운다(도전 목표 칩과 같은 자리, 하나만 보인다).</summary>
    private void ShowCenterChip(string text, float holdSeconds, bool showStar = false)
    {
        if (!VisualTheme.IsSoftClay || uiDocument == null)
            return;
        VisualElement root = uiDocument.rootVisualElement;
        if (root?.panel == null)
            return;
        pendingChallengeChip = null;
        activeChallengeChip?.RemoveFromHierarchy();
        float top = root.layout.height * 0.14f;
        if (topBar != null && topBar.panel != null)
        {
            Rect bar = root.WorldToLocal(topBar.worldBound);
            if (!float.IsNaN(bar.yMax) && bar.height > 1f)
                top = bar.yMax + 14f;
        }
        activeChallengeChip = new ClayToastChip(new Vector2(root.layout.width * 0.5f, top), text, showStar, holdSeconds);
        root.Add(activeChallengeChip);
    }

    // ===== 피버 보드 HUD =====
    // 10스테이지마다 오는 보너스 판. 새 요소를 끼우면 상단 배치가 밀려 하트·보드와 겹치므로 기존 자리를 빌려 쓴다:
    // STAGE 제목 → "FEVER 12"(남은 초), 큰 숫자 → 터뜨린 칸 수, 진행 막대 → 남은 시간(줄어듦).
    private int feverCounterBumpVersion;
    private ClayFeverOverlay feverOverlay;

    public void BeginFeverHud()
    {
        DismissClearCard();
        if (stageTitleLabel != null)
            stageTitleLabel.text = T("fever_title");
        if (stageNumberLabel != null)
            stageNumberLabel.text = "00";
        SetFeverTimeFraction(1f);
        if (uiDocument == null)
            return;
        VisualElement root = uiDocument.rootVisualElement;
        if (root?.panel == null)
            return;
        // 무지개 네온 테두리 + "FEVER TIME!" 제목(가운데에서 튀어나와 상단 바 아래로 올라간다).
        float headerTop = root.layout.height * 0.14f;
        if (topBar != null && topBar.panel != null)
        {
            Rect bar = root.WorldToLocal(topBar.worldBound);
            if (!float.IsNaN(bar.yMax) && bar.height > 1f)
                headerTop = bar.yMax + 10f;
        }
        feverOverlay?.RemoveFromHierarchy();
        feverOverlay = new ClayFeverOverlay(headerTop);
        root.Add(feverOverlay);
        root.Add(new ClayScreenFlash(0.32f));
    }

    private void EndFeverOverlay()
    {
        feverOverlay?.End();
        feverOverlay = null;
    }

    public void SetupFeverBoard(int totalCount, int remainingCount)
    {
        ResetTransientStageClearVisuals();
    }

    /// <summary>진행 막대를 남은 시간 비율(1→0)로 바로 채운다(애니메이션 없이 매 프레임).</summary>
    public void SetFeverTimeFraction(float fraction)
    {
        if (gameProgressBar == null)
            return;
        if (progressAnimRoutine != null)
        {
            StopCoroutine(progressAnimRoutine);
            progressAnimRoutine = null;
        }
        gameProgressBar.lowValue = 0f;
        gameProgressBar.highValue = 1000f;
        gameProgressBar.title = string.Empty;
        displayedProgressValue = Mathf.Clamp01(fraction) * 1000f;
        gameProgressBar.value = displayedProgressValue;
    }

    public void UpdateFeverHud(int secondsLeft, int pops, bool bump)
    {
        feverOverlay?.SetSecondsLeft(secondsLeft);
        if (stageTitleLabel != null)
        {
            stageTitleLabel.text = T("fever_title") + " " + Mathf.Max(0, secondsLeft);
            stageTitleLabel.style.color = secondsLeft <= 5 ? VisualTheme.Accent : StyleKeyword.Null;
        }
        if (stageNumberLabel == null)
            return;
        stageNumberLabel.text = pops.ToString("D2");
        if (!bump)
            return;
        int version = ++feverCounterBumpVersion;
        stageNumberLabel.style.scale = new Scale(new Vector3(1.25f, 1.25f, 1f));
        stageNumberLabel.schedule.Execute(() =>
        {
            if (version == feverCounterBumpVersion && stageNumberLabel != null)
                stageNumberLabel.style.scale = new Scale(Vector3.one);
        }).StartingIn(90);
    }

    private void ResetFeverHudStyle()
    {
        feverCounterBumpVersion++;
        if (stageTitleLabel != null)
            stageTitleLabel.style.color = StyleKeyword.Null;
        if (stageNumberLabel != null)
            stageNumberLabel.style.scale = new Scale(Vector3.one);
    }

    public void ShowFeverResult(int pops, int rewardHints)
    {
        ResetFeverHudStyle();
        EndFeverOverlay();
        GrantBonusHints(rewardHints);
        if (uiDocument == null)
            return;
        DismissClearCard();
        int stars = pops >= 45 ? 3 : pops >= 25 ? 2 : 1;
        string subtitle = T("fever_result_sub", ("pops", pops.ToString()), ("hints", rewardHints.ToString()));
        activeClearCard = new ClayClearCard(T("fever_result_title"), subtitle, T("clear_card_tap"), stars);
        uiDocument.rootVisualElement.Add(activeClearCard);
    }

    public void CancelFeverHud()
    {
        ResetFeverHudStyle();
        EndFeverOverlay();
        if (stageTitleLabel != null)
            stageTitleLabel.text = T("stage_title");
    }

    public void ShowFeverSkipBlocked() => ShowGameplaySnackbar("fever_skip_blocked");

    /// <summary>보상 힌트(피버·챕터 보스·데일리 연속 보상 등)를 지급한다.</summary>
    public void GrantRewardHints(int amount, string source = "bonus")
    {
        if (amount <= 0)
            return;
        RefillAssistChargesFromElapsedTime();
        int room = Mathf.Max(0, MaxHintCharges - hintCharges);
        int toCharges = Mathf.Min(room, amount);
        hintCharges += toCharges;
        if (hintCharges >= MaxHintCharges)
            hintNextRechargeUnix = 0L;
        idleStageHintBonus = Mathf.Min(MaxIdleStageHintBonus, idleStageHintBonus + (amount - toCharges));
        FirebaseBootstrap.LogEvent("bonus_hint_reward", new Dictionary<string, object>
        {
            { "amount", amount },
            { "source", string.IsNullOrEmpty(source) ? "bonus" : source }
        });
        SaveAssistEconomyState();
        RefreshAssistButtons();
    }

    private void GrantBonusHints(int amount) => GrantRewardHints(amount, "fever");

    private VisualElement activeFailureSpotlightBadge;

    /// <summary>실패 원인 타일 바로 위에 짧은 원인 배지("놓침!", "고립!" 등)를 스포트라이트와 함께 띄운다.</summary>
    public void ShowFailureSpotlightBadge(Vector3 worldPos, Camera worldCamera, string labelKey)
    {
        HideFailureSpotlightBadge();
        if (!VisualTheme.IsSoftClay || uiDocument == null || worldCamera == null || string.IsNullOrEmpty(labelKey))
            return;
        VisualElement root = uiDocument.rootVisualElement;
        if (root?.panel == null)
            return;

        string text = T(labelKey);
        if (string.IsNullOrEmpty(text) || text == labelKey)
            return;

        Vector2 pt = ClampPopupX(root, WorldToRootLocal(root, worldPos, worldCamera), 0.16f);
        var badge = new VisualElement { name = "FailureSpotlightBadge", pickingMode = PickingMode.Ignore };
        badge.AddToClassList("clay-keep");
        badge.style.position = Position.Absolute;
        badge.style.left = pt.x - 96f;
        badge.style.top = Mathf.Max(140f, pt.y - 196f);
        badge.style.width = 192f;
        badge.style.alignItems = Align.Center;
        badge.style.justifyContent = Justify.Center;

        var pill = new VisualElement { pickingMode = PickingMode.Ignore };
        pill.AddToClassList("clay-keep");
        pill.style.backgroundColor = (Color)new Color32(0xD9, 0x4E, 0x4E, 0xFF);
        pill.style.borderTopLeftRadius = pill.style.borderTopRightRadius = pill.style.borderBottomLeftRadius = pill.style.borderBottomRightRadius = 22f;
        pill.style.borderBottomWidth = 4f;
        pill.style.borderBottomColor = (Color)new Color32(0xA6, 0x35, 0x35, 0xFF);
        pill.style.paddingLeft = pill.style.paddingRight = 20f;
        pill.style.paddingTop = pill.style.paddingBottom = 7f;
        var label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.AddToClassList("clay-keep");
        VisualTheme.ApplyClayFont(label, bold: true);
        label.style.fontSize = 27f;
        label.style.color = Color.white;
        label.style.unityFontStyleAndWeight = FontStyle.Bold;
        label.style.unityTextAlign = TextAnchor.MiddleCenter;
        label.style.whiteSpace = WhiteSpace.NoWrap;
        pill.Add(label);
        badge.Add(pill);

        badge.style.scale = new Scale(new Vector3(0.65f, 0.65f, 1f));
        badge.style.opacity = 0f;
        float start = Time.unscaledTime;
        badge.schedule.Execute(() =>
        {
            if (badge.panel == null)
                return;
            float u = Mathf.Clamp01((Time.unscaledTime - start) / 0.16f);
            float s = Mathf.LerpUnclamped(0.65f, 1f, 1f + 2.1f * Mathf.Pow(u - 1f, 3f) + 1.1f * Mathf.Pow(u - 1f, 2f));
            badge.style.scale = new Scale(new Vector3(s, s, 1f));
            badge.style.opacity = Mathf.Clamp01(u * 2.5f);
        }).Every(16).Until(() => badge.panel == null || Time.unscaledTime - start >= 0.22f);

        root.Add(badge);
        activeFailureSpotlightBadge = badge;
    }

    public void HideFailureSpotlightBadge()
    {
        activeFailureSpotlightBadge?.RemoveFromHierarchy();
        activeFailureSpotlightBadge = null;
    }

    public void ShowChapterBossChip(int chapterOneBased)
    {
        ShowCenterChip(T("boss_stage_announce", ("n", chapterOneBased.ToString())), 2.0f, true);
    }

    public void ShowLabUnlockedToast()
    {
        ShowCenterChip(T("lab_unlocked_chip"), 2.8f, true);
    }

    /// <summary>넓은 글자가 화면 밖으로 잘리지 않게 가로 위치를 안쪽으로 당기고, 상단 바 아래로 내린다(margin은 화면 폭 비율).</summary>
    private Vector2 ClampPopupX(VisualElement root, Vector2 point, float margin)
    {
        float width = root.layout.width;
        if (width <= 1f || float.IsNaN(width))
            return point;
        point.x = Mathf.Clamp(point.x, width * margin, width * (1f - margin));
        // 떠오르는 글자가 상단 하트·숫자 줄을 덮지 않게, 상단 바 아래에서 시작하도록 내린다(글자 높이 + 떠오르는 거리).
        if (topBar != null && topBar.panel != null)
        {
            Rect bar = root.WorldToLocal(topBar.worldBound);
            if (!float.IsNaN(bar.yMax) && bar.height > 1f)
                point.y = Mathf.Max(point.y, bar.yMax + 150f);
        }
        return point;
    }

    /// <summary>점토 테마: 한 획으로 깼을 때 마지막 칸 위에 큼직한 "PERFECT!".</summary>
    public void ShowPerfectPopup(Vector3 world, Camera worldCamera)
    {
        if (!VisualTheme.IsSoftClay || uiDocument == null || worldCamera == null)
            return;
        VisualElement root = uiDocument.rootVisualElement;
        if (root?.panel == null)
            return;
        root.Add(new ClayComboPopup(ClampPopupX(root, WorldToRootLocal(root, world, worldCamera), 0.3f), "PERFECT!", ClayComboPopup.PerfectTier));
        root.Add(new ClayScreenFlash(0.3f));
    }

    // 별이 하트에 닿을 때: 하트마다 한 음씩 올라가는 짧은 소리(도-레-미-솔-높은 도).
    private AudioClip[] heartPopClips;

    private void PlayHeartPopSfx(int heartIndex)
    {
        if (uiButtonSfxAudioSource == null)
            return;
        if (heartPopClips == null)
        {
            heartPopClips = new AudioClip[MaxHearts];
            for (int i = 0; i < MaxHearts; i++)
                heartPopClips[i] = Resources.Load<AudioClip>("Sounds/sfx_heart_pop_" + (i + 1));
        }
        AudioClip clip = heartPopClips[Mathf.Clamp(heartIndex, 0, MaxHearts - 1)];
        if (clip != null)
            uiButtonSfxAudioSource.PlayOneShot(clip, GetUISfxVolume() * 0.8f);
    }

    private void PopHeartFilled(Image heartImage)
    {
        if (heartImage == null)
            return;
        int nextVersion = heartAnimationVersion.TryGetValue(heartImage, out int previousVersion) ? previousVersion + 1 : 1;
        heartAnimationVersion[heartImage] = nextVersion;
        ApplyHeartSprite(heartImage, heartFilledSprite);
        heartImage.style.opacity = 1f;
        heartImage.style.scale = new StyleScale(new Scale(new Vector3(1.45f, 1.45f, 1f)));
        heartImage.schedule.Execute(() =>
        {
            if (IsCurrentHeartAnimationVersion(heartImage, nextVersion))
                heartImage.style.scale = new StyleScale(new Scale(Vector3.one));
        }).StartingIn(120);
    }

    public void ShowStageClearResult(
        int stars,
        bool oneStroke,
        bool improved,
        StageChallengeKind challenge,
        bool challengeMet,
        int chapterMosaicNumber = 0,
        string rewardBadgeText = null)
    {
        if (VisualTheme.IsSoftClay && uiDocument != null)
        {
            // 점토 테마: 한 줄 스낵바 대신 가운데 클리어 카드(별이 하나씩 펑 채워짐). 챕터 보스면 모자이크 완성 축하와 보상 배지 함께 표시.
            DismissClearCard();
            string title = chapterMosaicNumber > 0
                ? T("boss_chapter_clear_title", ("n", chapterMosaicNumber.ToString()))
                : T("clear_card_title");
            string goal = T(StageChallenge.LocalizationKey(challenge));
            string subtitle = challengeMet ? T("challenge_done") + " · " + goal : T("challenge_label") + " · " + goal;
            string badgeText = !string.IsNullOrEmpty(rewardBadgeText)
                ? (rewardBadgeText == "__boss_hint__" ? T("boss_reward_hint") : rewardBadgeText)
                : null;
            activeClearCard = new ClayClearCard(
                title,
                subtitle,
                T("clear_card_tap"),
                Mathf.Clamp(stars, 1, 3),
                !challengeMet,
                chapterMosaicNumber,
                badgeText);
            uiDocument.rootVisualElement.Add(activeClearCard);
            return;
        }
        int clamped = Mathf.Clamp(stars, 1, 3);
        string starText = new string('★', clamped) + new string('☆', 3 - clamped);
        string key = oneStroke ? "snackbar_stage_stars_one_stroke" : "snackbar_stage_stars";
        ShowGameplaySnackbar(key, 1.4f, ("stars", starText));
    }

    private void OnUndoClicked()
    {
        FirebaseBootstrap.LogEvent("ui_button_click", new Dictionary<string, object>
        {
            { "button_name", "undo" }
        });

        NotifyGameplayActivity();
        var gm = FindFirstObjectByType<GameManager>();
        if (gm == null || !gm.TryUndoLastMove())
            ShowGameplaySnackbar("snackbar_undo_unavailable");
    }

    private void RefreshUndoButtonState()
    {
        if (undoButton == null || Time.unscaledTime < nextUndoButtonRefreshTime)
            return;

        nextUndoButtonRefreshTime = Time.unscaledTime + 0.1f;
        var gm = cachedGameManagerForUndo != null ? cachedGameManagerForUndo : (cachedGameManagerForUndo = FindFirstObjectByType<GameManager>());
        bool canUndo = gm != null && gm.CanUndo;
        if (undoButton.enabledSelf != canUndo)
            undoButton.SetEnabled(canUndo);
    }

    private GameManager cachedGameManagerForUndo;

    private void OnResetClicked()
    {
        FirebaseBootstrap.LogEvent("ui_button_click", new Dictionary<string, object>
        {
            { "button_name", "reset_stage" }
        });
        var gm = FindFirstObjectByType<GameManager>();
        NotifyGameplayActivity();
        if (gm != null)
            gm.ResetCurrentStage();
        else
            DevLog.Log("스테이지 리셋됨 (GameManager 없음)");
    }

    private void LoadAssistEconomyState()
    {
        hintCharges = Mathf.Clamp(LoadSettingInt(SaveKeyHintCharges, MaxHintCharges), 0, MaxHintCharges);
        hintNextRechargeUnix = Math.Max(0L, LoadSettingLong(SaveKeyHintNextRechargeUnix, 0L));
        skipCharges = Mathf.Clamp(LoadSettingInt(SaveKeySkipCharges, MaxSkipCharges), 0, MaxSkipCharges);
        skipNextRechargeUnix = Math.Max(0L, LoadSettingLong(SaveKeySkipNextRechargeUnix, 0L));
        NormalizeAssistRechargeTimers(GetUnixNowSeconds());
    }

    private void SaveAssistEconomyState()
    {
        SaveSettingInt(SaveKeyHintCharges, hintCharges);
        SaveSettingLong(SaveKeyHintNextRechargeUnix, hintNextRechargeUnix);
        SaveSettingInt(SaveKeySkipCharges, skipCharges);
        SaveSettingLong(SaveKeySkipNextRechargeUnix, skipNextRechargeUnix);
    }

    private void RefreshAssistEconomyIfNeeded()
    {
        if (Time.unscaledTime < nextAssistEconomyUiRefreshTime)
            return;

        nextAssistEconomyUiRefreshTime = Time.unscaledTime + 0.5f;
        RefillAssistChargesFromElapsedTime();
    }

    private void RefillAssistChargesFromElapsedTime()
    {
        long now = GetUnixNowSeconds();
        bool changed = false;
        changed |= RefillAssistCharge(ref hintCharges, MaxHintCharges, HintRechargeSeconds, ref hintNextRechargeUnix, now, "hint");
        changed |= RefillAssistCharge(ref skipCharges, MaxSkipCharges, SkipRechargeSeconds, ref skipNextRechargeUnix, now, "skip");
        if (changed)
            SaveAssistEconomyState();
        RefreshAssistButtons();
    }

    private bool RefillAssistCharge(ref int charges, int maxCharges, long rechargeSeconds, ref long nextRechargeUnix, long now, string assistType)
    {
        int before = charges;
        if (charges >= maxCharges)
        {
            nextRechargeUnix = 0L;
            return before != charges;
        }

        // 기기 시계를 앞으로 돌렸다 되돌린 경우 충전이 먼 미래로 막히지 않도록 상한을 둔다.
        // 고친 시각은 저장해야 다음 실행에서 타이머가 처음부터 다시 돌지 않는다.
        bool clockCorrected = false;
        if (nextRechargeUnix <= 0L)
            nextRechargeUnix = now + rechargeSeconds;
        else if (nextRechargeUnix - now > rechargeSeconds)
        {
            nextRechargeUnix = now + rechargeSeconds;
            clockCorrected = true;
        }

        while (charges < maxCharges && nextRechargeUnix > 0L && now >= nextRechargeUnix)
        {
            charges++;
            FirebaseBootstrap.LogEvent("assist_recharge_complete", new Dictionary<string, object>
            {
                { "assist_type", assistType },
                { "charges", charges }
            });

            if (charges < maxCharges)
                nextRechargeUnix += rechargeSeconds;
            else
                nextRechargeUnix = 0L;
        }

        return before != charges || clockCorrected;
    }

    private void NormalizeAssistRechargeTimers(long now)
    {
        if (hintCharges >= MaxHintCharges)
            hintNextRechargeUnix = 0L;
        else if (hintNextRechargeUnix <= 0L)
            hintNextRechargeUnix = now + HintRechargeSeconds;

        if (skipCharges >= MaxSkipCharges)
            skipNextRechargeUnix = 0L;
        else if (skipNextRechargeUnix <= 0L)
            skipNextRechargeUnix = now + SkipRechargeSeconds;
    }

    public void NotifyGameplayActivity()
    {
        lastGameplayActivityTime = Time.unscaledTime;
        idleHintBonusSuppressedUntilActivity = false;
    }

    private void ResetIdleHintBonusForCurrentStage()
    {
        idleStageHintBonus = 0;
        idleHintBonusGrantedThisStage = false;
        // 막혀서 받은 무료 힌트는 다시 시작해도 그 판에서는 남아 있다.
        if (stuckHintStage > 0 && stuckHintStage == currentStageIndexForUI)
        {
            idleStageHintBonus = MaxIdleStageHintBonus;
            idleHintBonusGrantedThisStage = true;
        }
        idleHintBonusSuppressedUntilActivity = false;
        idleHintBonusCheckRunning = false;
        lastGameplayActivityTime = Time.unscaledTime;
        nextIdleHintBonusDebugLogTime = 0f;
        StopIdleHintBonusBounce();
        RefreshAssistButtons();
    }

    private void UpdateIdleHintBonus()
    {
        if (idleHintBonusGrantedThisStage || idleStageHintBonus > 0 || idleHintBonusSuppressedUntilActivity || idleHintBonusCheckRunning)
            return;

        float idleHintBonusDelaySeconds = GetIdleHintBonusDelaySeconds();
        float idleSeconds = Time.unscaledTime - lastGameplayActivityTime;
        if (idleSeconds < idleHintBonusDelaySeconds)
            return;

        if (!FirebaseBootstrap.GetRemoteBool(FirebaseBootstrap.RcIdleHintBonusEnabled, true))
        {
            LogIdleHintBonusBlocked("remote_disabled", idleSeconds, idleHintBonusDelaySeconds, null);
            return;
        }

        if (isStageMapOpen || isHomeScreenOpen || isSplashActive || isSettingPopupOpen || isDebugStageJumpPopupOpen || isLanguageSelectionPopupOpen || isTutorialPopupOpen || isDailySheetOpen || isCollectionSheetOpen || isWaitingForHeartRefill || isHintLoadingVisible)
        {
            LogIdleHintBonusBlocked(GetIdleHintBonusModalBlockReason(), idleSeconds, idleHintBonusDelaySeconds, null);
            return;
        }

        GameManager gm = FindFirstObjectByType<GameManager>();
        if (gm == null)
        {
            LogIdleHintBonusBlocked("game_manager_missing", idleSeconds, idleHintBonusDelaySeconds, null);
            return;
        }

        // 방치 힌트 보너스는 스테이지에서만 준다. 연구소·피버·데일리는 자유 플레이라 알림(효과음)만 거슬린다.
        if (gm.IsLabActive || gm.IsFeverActive || gm.IsDailyActive)
        {
            lastGameplayActivityTime = Time.unscaledTime;
            return;
        }

        if (!gm.CanCheckIdleHintBonus)
        {
            LogIdleHintBonusBlocked("game_manager_not_ready", idleSeconds, idleHintBonusDelaySeconds, gm);
            return;
        }

        idleHintBonusCheckRunning = true;
        gm.CheckHintPreviewAvailabilitySilently(hasAvailableHint =>
        {
            idleHintBonusCheckRunning = false;
            if (!hasAvailableHint)
            {
                if (gm.WasLastHintSolverBudgetExhausted)
                {
                    lastGameplayActivityTime = Time.unscaledTime;
                    DevLog.Log($"[방치 힌트 보너스 재검사 대기] stage={currentStageIndexForUI} solver={gm.LastHintSolverStatus} retryAfter={Mathf.RoundToInt(GetIdleHintBonusDelaySeconds())}s");
                    return;
                }

                idleHintBonusSuppressedUntilActivity = true;
                DevLog.Log($"[방치 힌트 보너스 없음] stage={currentStageIndexForUI} solver={gm.LastHintSolverStatus}");
                return;
            }

            GrantIdleStageHintBonus();
        });
    }

    private string GetIdleHintBonusModalBlockReason()
    {
        if (isSplashActive)
            return "splash_active";
        if (isSettingPopupOpen)
            return "settings_open";
        if (isDebugStageJumpPopupOpen)
            return "stage_jump_open";
        if (isLanguageSelectionPopupOpen)
            return "language_open";
        if (isTutorialPopupOpen)
            return "tutorial_open";
        if (isWaitingForHeartRefill)
            return "heart_popup_open";
        if (isHintLoadingVisible)
            return "hint_loading";
        return "modal_open";
    }

    private void LogIdleHintBonusBlocked(string reason, float idleSeconds, float requiredSeconds, GameManager gm)
    {
        if (Time.unscaledTime < nextIdleHintBonusDebugLogTime)
            return;

        nextIdleHintBonusDebugLogTime = Time.unscaledTime + IdleHintBonusDebugLogCooldownSeconds;
        string gameState = gm == null
            ? "gm=null"
            : $"gmCanCheck={gm.CanCheckIdleHintBonus} {gm.IdleHintBonusBlockState} solver={gm.LastHintSolverStatus}";
        DevLog.Log($"[방치 힌트 보너스 대기] stage={currentStageIndexForUI} reason={reason} idle={idleSeconds:F1}/{requiredSeconds:F1} {gameState}");
    }

    private void GrantIdleStageHintBonus()
    {
        if (idleHintBonusGrantedThisStage)
            return;

        idleHintBonusGrantedThisStage = true;
        idleStageHintBonus = MaxIdleStageHintBonus;
        FirebaseBootstrap.LogEvent("idle_hint_bonus_granted", new Dictionary<string, object>
        {
            { "stage_index", currentStageIndexForUI },
            { "idle_seconds", Mathf.RoundToInt(GetIdleHintBonusDelaySeconds()) }
        });
        DevLog.Log($"[방치 힌트 보너스 지급] stage={currentStageIndexForUI} bonus={idleStageHintBonus}");
        RefreshAssistButtons();
        ShowGameplaySnackbar("snackbar_idle_hint_bonus_granted");
        PlayIdleHintBonusBounce();
    }

    // ===== 막혔을 때 먼저 도와주기 =====
    // 같은 판에서 2번째 실패: 무료 힌트 1개(그 판에서 쓸 때까지 남음). 4번째 실패: 그 판의 스킵이 무료.
    private int stuckHintStage;
    private int freeSkipStage;
    private IVisualElementScheduledItem skipBounceItem;

    public void OfferStuckHelp(int stageIndex, int failStreak)
    {
        if (stageIndex <= 0)
            return;
        if (failStreak == 2 && idleStageHintBonus <= 0)
        {
            stuckHintStage = stageIndex;
            idleStageHintBonus = MaxIdleStageHintBonus;
            idleHintBonusGrantedThisStage = true;
            RefreshAssistButtons();
            ShowCenterChip(T("help_free_hint"), 2.4f, true);
            PlayIdleHintBonusBounce();
            FirebaseBootstrap.LogEvent("help_free_hint_granted", new Dictionary<string, object> { { "stage_index", stageIndex } });
        }
        else if (failStreak == 4 && freeSkipStage != stageIndex)
        {
            freeSkipStage = stageIndex;
            ShowCenterChip(T("help_free_skip"), 2.6f, true);
            PlaySkipButtonBounce();
            FirebaseBootstrap.LogEvent("help_free_skip_granted", new Dictionary<string, object> { { "stage_index", stageIndex } });
        }
    }

    /// <summary>실패했을 때 남은 칸이 몇 개 안 되면 "거의 다 왔어요"를 알려 준다.</summary>
    /// <summary>포탈 판에서 페이즈가 바뀌었을 때: 진행 바를 새 보드 기준으로 맞추고 "2페이즈" 칩을 띄운다.</summary>
    public void SetupPortalPhase(int totalCount, int remainingCount, int phase)
    {
        initialTileCount = Mathf.Max(1, totalCount);
        UpdateProgress(remainingCount);
        if (phase >= 2)
            ShowCenterChip(T("portal_phase_chip"), 1.4f);
    }

    public void ShowNearMissChip(int remainingTiles)
    {
        ShowCenterChip(T("help_almost", ("n", remainingTiles.ToString())), 1.8f);
    }

    public bool HasFreeSkipForStage(int stageIndex) => freeSkipStage > 0 && freeSkipStage == stageIndex;
    public bool HasStuckHintForStage(int stageIndex) => stuckHintStage > 0 && stuckHintStage == stageIndex && idleStageHintBonus > 0;

    private void PlaySkipButtonBounce()
    {
        if (skipButton == null)
            return;
        StopSkipButtonBounce();
        int beat = 0;
        skipBounceItem = skipButton.schedule.Execute(() =>
        {
            if (skipButton == null)
                return;
            int phase = beat++ % 6;
            float scale = phase == 0 ? 1.16f : phase == 1 ? 0.96f : 1f;
            skipButton.style.scale = new StyleScale(new Scale(new Vector3(scale, scale, 1f)));
        }).Every(110);
    }

    private void StopSkipButtonBounce()
    {
        skipBounceItem?.Pause();
        skipBounceItem = null;
        if (skipButton != null)
            skipButton.style.scale = new StyleScale(new Scale(Vector3.one));
    }

    private void PlayIdleHintBonusBounce()
    {
        if (hintButton == null)
            return;
        if (idleHintBonusBounceRoutine != null)
            StopCoroutine(idleHintBonusBounceRoutine);
        idleHintBonusBounceRoutine = StartCoroutine(PlayIdleHintBonusBounceRoutine());
    }

    private IEnumerator PlayIdleHintBonusBounceRoutine()
    {
        while (idleStageHintBonus > 0)
        {
            if (hintButton == null)
                yield break;
            hintButton.style.scale = new StyleScale(new Scale(new Vector3(1.16f, 1.16f, 1f)));
            yield return new WaitForSecondsRealtime(0.11f);
            if (idleStageHintBonus <= 0)
                break;
            hintButton.style.scale = new StyleScale(new Scale(new Vector3(0.96f, 0.96f, 1f)));
            yield return new WaitForSecondsRealtime(0.08f);
            if (idleStageHintBonus <= 0)
                break;
            hintButton.style.scale = new StyleScale(new Scale(Vector3.one));
            yield return new WaitForSecondsRealtime(0.45f);
        }

        if (hintButton != null)
            hintButton.style.scale = new StyleScale(new Scale(Vector3.one));
        idleHintBonusBounceRoutine = null;
    }

    private void StopIdleHintBonusBounce()
    {
        if (idleHintBonusBounceRoutine != null)
        {
            StopCoroutine(idleHintBonusBounceRoutine);
            idleHintBonusBounceRoutine = null;
        }
        if (hintButton != null)
            hintButton.style.scale = new StyleScale(new Scale(Vector3.one));
    }

    private void ConsumeHintCharge()
    {
        hintCharges = Mathf.Max(0, hintCharges - 1);
        if (hintCharges < MaxHintCharges && hintNextRechargeUnix <= 0L)
            hintNextRechargeUnix = GetUnixNowSeconds() + HintRechargeSeconds;
        FirebaseBootstrap.LogEvent("hint_charge_use", new Dictionary<string, object>
        {
            { "remaining_charges", hintCharges }
        });
        SaveAssistEconomyState();
        RefreshAssistButtons();
    }

    private void ConsumeIdleStageHintBonus()
    {
        stuckHintStage = 0;
        idleStageHintBonus = Mathf.Max(0, idleStageHintBonus - 1);
        if (idleStageHintBonus <= 0)
            StopIdleHintBonusBounce();
        FirebaseBootstrap.LogEvent("idle_hint_bonus_use", new Dictionary<string, object>
        {
            { "stage_index", currentStageIndexForUI },
            { "remaining_idle_bonus", idleStageHintBonus }
        });
        RefreshAssistButtons();
    }

    private void ConsumeSkipCharge()
    {
        skipCharges = Mathf.Max(0, skipCharges - 1);
        if (skipCharges < MaxSkipCharges && skipNextRechargeUnix <= 0L)
            skipNextRechargeUnix = GetUnixNowSeconds() + SkipRechargeSeconds;
        FirebaseBootstrap.LogEvent("skip_charge_use", new Dictionary<string, object>
        {
            { "remaining_charges", skipCharges }
        });
        SaveAssistEconomyState();
        RefreshAssistButtons();
    }

    private void RefreshAssistButtons()
    {
        int visibleHintCharges = hintCharges + idleStageHintBonus;
        RefreshAssistBadge(hintBadge, hintBadgeText, visibleHintCharges, MaxHintCharges + MaxIdleStageHintBonus, hintNextRechargeUnix, "hint");
        RefreshAssistBadge(skipBadge, skipBadgeText, skipCharges, MaxSkipCharges, skipNextRechargeUnix, "skip");
    }

    public void ShowHintLoading(float durationSeconds)
    {
        isHintLoadingVisible = true;
        if (hintButton != null)
            hintButton.SetEnabled(false);
        if (hintLoadingOverlay == null)
            return;

        if (hintLoadingRoutine != null)
        {
            StopCoroutine(hintLoadingRoutine);
            hintLoadingRoutine = null;
        }

        hintLoadingOverlay.style.display = DisplayStyle.Flex;
        hintLoadingOverlay.style.opacity = 1f;
        if (hintLoadingLabel != null)
            hintLoadingLabel.text = T("hint_loading");
        if (hintLoadingProgress != null)
        {
            hintLoadingProgress.lowValue = 0f;
            hintLoadingProgress.highValue = 100f;
            hintLoadingProgress.value = 4f;
        }

        hintLoadingRoutine = StartCoroutine(PlayHintLoadingProgress(Mathf.Max(0.3f, durationSeconds)));
    }

    public void HideHintLoading()
    {
        isHintLoadingVisible = false;
        if (hintLoadingRoutine != null)
        {
            StopCoroutine(hintLoadingRoutine);
            hintLoadingRoutine = null;
        }

        if (hintLoadingProgress != null)
            hintLoadingProgress.value = 100f;
        if (hintLoadingOverlay != null)
        {
            hintLoadingOverlay.style.opacity = 0f;
            hintLoadingOverlay.style.display = DisplayStyle.None;
        }

        RefreshAssistButtons();
    }

    private IEnumerator PlayHintLoadingProgress(float durationSeconds)
    {
        float elapsed = 0f;
        while (isHintLoadingVisible)
        {
            elapsed += Time.unscaledDeltaTime;
            if (hintLoadingProgress != null)
            {
                float normalized = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, durationSeconds));
                hintLoadingProgress.value = Mathf.Lerp(4f, 96f, normalized);
            }

            yield return null;
        }
    }

    private void RefreshAssistBadge(VisualElement badge, Label label, int charges, int maxCharges, long nextRechargeUnix, string assistType)
    {
        if (badge == null || label == null)
            return;

        if (charges > 0)
        {
            label.text = $"x{Mathf.Clamp(charges, 0, maxCharges)}";
            badge.RemoveFromClassList("neon-ad-badge-timer");
        }
        else if (IsRemoveAdsEntitled())
        {
            long remaining = GetRemainingRechargeSeconds(nextRechargeUnix);
            label.text = ShouldUseCompactAssistBadge() && remaining >= 60L ? "◷" : FormatAssistTimer(remaining);
            badge.AddToClassList("neon-ad-badge-timer");
        }
        else
        {
            label.text = "AD";
            badge.RemoveFromClassList("neon-ad-badge-timer");
        }

        if (hintButton != null && assistType == "hint")
            hintButton.SetEnabled(!isHintLoadingVisible);
        if (skipButton != null && assistType == "skip")
            skipButton.SetEnabled(!FinalEndingProgressStore.IsFinalStageIndex(currentStageIndexForUI));
    }

    // 0.5초마다 불리는 경로라 매번 저장 파일을 열지 않도록 처음 한 번만 읽어 캐시한다.
    private bool removeAdsEntitledCached;
    private bool removeAdsEntitledCacheValid;

    private bool IsRemoveAdsEntitled()
    {
        if (!removeAdsEntitledCacheValid)
        {
            removeAdsEntitledCached = LoadSettingBool(SaveKeyRemoveAdsEntitlement, false);
            removeAdsEntitledCacheValid = true;
        }
        return removeAdsEntitledCached;
    }

    // 결제 연동 등으로 권한 값이 바뀌면 호출해 다음 조회 때 다시 읽게 한다.
    private void InvalidateRemoveAdsEntitlementCache()
    {
        removeAdsEntitledCacheValid = false;
    }

    private long GetRemainingRechargeSeconds(long nextRechargeUnix)
    {
        if (nextRechargeUnix <= 0L)
            return 0L;
        return Math.Max(0L, nextRechargeUnix - GetUnixNowSeconds());
    }

    /// <summary>테스트가 하트 대기·힌트/스킵 충전 타이머의 시계를 대신 넣는 자리. 평소에는 null이라 기기 시계를 쓴다.</summary>
    public static Func<long> UnixNowOverrideForTests;

    private static long GetUnixNowSeconds()
    {
        if (UnixNowOverrideForTests != null)
            return UnixNowOverrideForTests();
        return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    private string FormatAssistTimer(long seconds)
    {
        seconds = Math.Max(0L, seconds);
        long minutes = seconds / 60L;
        long remainderSeconds = seconds % 60L;
        return $"{minutes:00}:{remainderSeconds:00}";
    }

    private bool ShouldUseCompactAssistBadge()
    {
        return Screen.width > 0 && Screen.width < 720;
    }

    private ClaySettingsSheet claySettingsSheet;

    /// <summary>
    /// 점토 테마: 예전 네온 설정 목록(머리줄·스크롤 목록)은 숨기고 말랑한 점토 설정 카드를 같은 패널 안에 올린다.
    /// 언어 선택·초기화 확인 창은 같은 패널의 위층이라 그대로 쓴다. 동작은 기존 함수를 그대로 부른다.
    /// </summary>
    private void BuildClaySettingsSheet()
    {
        if (!VisualTheme.IsSoftClay || settingPopupOverlay == null)
            return;
        VisualElement panel = settingPopupOverlay.Q<VisualElement>("SettingPopupPanel");
        if (panel == null)
            return;
        VisualElement oldHeader = panel.Q<VisualElement>("SettingHeader");
        VisualElement oldScroll = panel.Q<VisualElement>("SettingScrollView");
        if (oldHeader != null)
            oldHeader.style.display = DisplayStyle.None;
        if (oldScroll != null)
            oldScroll.style.display = DisplayStyle.None;
        panel.style.backgroundColor = new Color(0f, 0f, 0f, 0f);
        panel.style.borderLeftWidth = panel.style.borderRightWidth = panel.style.borderTopWidth = panel.style.borderBottomWidth = 0;
        panel.style.paddingLeft = panel.style.paddingRight = panel.style.paddingTop = panel.style.paddingBottom = 0;
        // 내용만큼만 높이를 잡고(빈 공간 없이), 화면이 작으면 88%까지 늘어난 뒤 스크롤한다.
        panel.style.height = StyleKeyword.Auto;
        panel.style.maxHeight = Length.Percent(88);

        claySettingsSheet?.RemoveFromHierarchy();
        claySettingsSheet = new ClaySettingsSheet(new ClaySettingsSheet.Actions
        {
            T = key => T(key),
            SoundOn = () => isSoundOn,
            VibrationOn = () => isVibrationOn,
            EffectLevel = () => (int)GameplayFeedback.Level,
            LanguageName = () => BuildLanguageOptionDisplayName(selectedLanguageCode),
            ToggleSound = ToggleSoundSwitch,
            ToggleVibration = ToggleVibrationSwitch,
            SetEffectLevel = level => ApplyEffectLevelSelection((GameplayFeedback.EffectLevel)level),
            Help = OpenHelpTutorialFromSettings,
            Language = OpenLanguageSelectionPopup,
            Rate = () => DevLog.Log("평가하기 클릭"),
            Email = OpenSupportEmail,
            RemoveAds = () => DevLog.Log("광고 제거 클릭"),
            ResetData = ShowResetDataConfirmPopup,
            Privacy = OpenPrivacyPolicy,
            Terms = OpenTerms,
            Close = HideSettingPopup,
            Click = () => PlayUIButtonSfx(),
            Version = Application.version
        });
        panel.Insert(0, claySettingsSheet);
    }

    private void ShowSettingPopup()
    {
        NotifyGameplayActivity();
        if (settingPopupOverlay != null)
        {
            BuildClaySettingsSheet();
            settingPopupOverlay.style.display = DisplayStyle.Flex;
            AnimatePopupIn(settingPopupOverlay.Q<VisualElement>("SettingPopupPanel"));
            isSettingPopupOpen = true;
            FirebaseBootstrap.LogEvent("settings_popup_open");
            FirebaseBootstrap.LogBreadcrumb("settings_popup_open");
        }
    }

    private void HideSettingPopup()
    {
        HideLanguageSelectionPopup();
        HideResetDataConfirmPopup();
        NotifyGameplayActivity();
        if (settingPopupOverlay != null)
        {
            settingPopupOverlay.style.display = DisplayStyle.None;
            isSettingPopupOpen = false;
            FirebaseBootstrap.LogEvent("settings_popup_close");
        }
    }

    /// <summary>다른 팝업과 같은 0.14초 페이드·스케일로 열리게 한다(설정 팝업만 즉시 열리던 불일치 해소).</summary>
    private void AnimatePopupIn(VisualElement panel)
    {
        if (panel == null)
            return;

        int version = ++popupInAnimationVersion;
        panel.style.transitionProperty = new List<StylePropertyName> { new StylePropertyName("opacity"), new StylePropertyName("scale") };
        panel.style.transitionDuration = new List<TimeValue> { new TimeValue(0.14f, TimeUnit.Second), new TimeValue(0.14f, TimeUnit.Second) };
        panel.style.transitionTimingFunction = new List<EasingFunction> { new EasingFunction(EasingMode.EaseOut), new EasingFunction(EasingMode.EaseOut) };
        panel.style.opacity = 0f;
        panel.style.scale = new StyleScale(new Scale(new Vector3(0.94f, 0.94f, 1f)));
        panel.schedule.Execute(() =>
        {
            if (version != popupInAnimationVersion)
                return;
            panel.style.opacity = 1f;
            panel.style.scale = new StyleScale(new Scale(Vector3.one));
        }).StartingIn(16);
    }

    private int popupInAnimationVersion;

    /// <summary>설정 팝업이 열려 있으면 게임 입력 차단에 사용.</summary>
    public bool IsSettingPopupOpen => isSettingPopupOpen;
    public bool IsDebugStageJumpPopupOpen => isDebugStageJumpPopupOpen;
    public bool IsTutorialPopupOpen => isTutorialPopupOpen;
    public bool IsWaitingForHeartRefill => isWaitingForHeartRefill;
    public bool IsSplashActive => isSplashActive;
    public bool IsEndingOverlayOpen => isEndingOverlayOpen;
    public bool IsModalOverlayOpen =>
        isStageMapOpen ||
        isHomeScreenOpen ||
        isSettingPopupOpen ||
        isDebugStageJumpPopupOpen ||
        isLanguageSelectionPopupOpen ||
        isTutorialPopupOpen ||
        isDailySheetOpen ||
        isCollectionSheetOpen ||
        isWaitingForHeartRefill ||
        isSplashActive ||
        isEndingOverlayOpen;
    public bool HasResolvedGameplayLayout => hasResolvedGameplayLayout;
    public float TopGameplayMarginNormalized => topGameplayMarginNormalized;
    public float BottomGameplayMarginNormalized => bottomGameplayMarginNormalized;
    public event Action GameplayLayoutChanged;

    public void NotifyStageBootstrapCompleted()
    {
        splashStageReady = true;
    }

    public void NotifyEndingBootstrapCompleted()
    {
        endingBootstrapForcesSplashReady = true;
        splashStageReady = true;
        splashBannerReady = true;
        splashHeartRewardedReady = true;
        splashStageSkipRewardedReady = true;
        splashInterstitialReady = true;
        splashSkipRequested = true;
    }

    private void InitializeSplashState()
    {
        splashStartTime = 0f;
        splashTimerStarted = false;
        isSplashActive = true;
        isSplashClosing = false;
        splashStageReady = false;
        splashSkipRequested = false;
        endingBootstrapForcesSplashReady = false;

#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        splashBannerReady = false;
        splashHeartRewardedReady = false;
        splashStageSkipRewardedReady = false;
        splashInterstitialReady = false;
#else
        splashBannerReady = true;
        splashHeartRewardedReady = true;
        splashStageSkipRewardedReady = true;
        splashInterstitialReady = true;
#endif
    }

    private void EnsureSplashOverlayAttached()
    {
        if (!isSplashActive || uiDocument == null)
            return;

        if (splashOverlay != null && splashOverlay.parent != null)
        {
            splashOverlay.BringToFront();
            return;
        }

        VisualElement root = uiDocument.rootVisualElement;
        if (root == null)
            return;

        CreateSplashOverlay(root);
        splashOverlay?.BringToFront();
    }

    private void CreateSplashOverlay(VisualElement root)
    {
        if (root == null)
            return;

        if (splashOverlay != null)
            splashOverlay.RemoveFromHierarchy();

        splashOverlay = new VisualElement
        {
            name = "RuntimeSplashOverlay",
            pickingMode = PickingMode.Position
        };
        splashOverlay.style.position = Position.Absolute;
        splashOverlay.style.left = 0f;
        splashOverlay.style.top = 0f;
        splashOverlay.style.right = 0f;
        splashOverlay.style.bottom = 0f;
        splashOverlay.style.backgroundColor = new StyleColor(new Color(0.01f, 0.02f, 0.04f, 1f));
        splashOverlay.style.opacity = 1f;

        // 영상 대신 코드로 그리는 네온 인트로(약 1.9초). 두 번째 실행부터는 탭하면 바로 넘어간다.
        // 점토 테마는 종이·점토 인트로, 네온 테마는 네온 인트로(길이·SetTime 방식 동일).
        if (VisualTheme.IsSoftClay)
        {
            var clayIntro = new ClayIntroElement();
            splashIntro = clayIntro;
            splashIntroSetTime = clayIntro.SetTime;
            splashOverlay.style.backgroundColor = new StyleColor(VisualTheme.Paper);
        }
        else
        {
            var neonIntro = new NeonIntroElement();
            splashIntro = neonIntro;
            splashIntroSetTime = neonIntro.SetTime;
        }
        splashOverlay.Add(splashIntro);
        splashOverlay.RegisterCallback<PointerDownEvent>(_ =>
        {
            if (PlayerPrefs.GetInt(IntroSeenPreferenceKey, 0) == 1)
                splashSkipRequested = true;
        });

        // 스테이지 준비가 인트로보다 늦어질 때만 보이는 작은 로딩 표시
        VisualElement loadingWrap = new VisualElement { pickingMode = PickingMode.Ignore };
        loadingWrap.style.position = Position.Absolute;
        loadingWrap.style.left = 0f;
        loadingWrap.style.right = 0f;
        loadingWrap.style.bottom = 64f;
        loadingWrap.style.alignItems = Align.Center;
        splashLoadingLabel = new Label(T("splash_loading")) { pickingMode = PickingMode.Ignore };
        splashLoadingLabel.style.fontSize = 26f;
        splashLoadingLabel.style.color = new StyleColor(new Color(0.82f, 0.92f, 1f, 0.8f));
        splashLoadingLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
        splashLoadingLabel.style.letterSpacing = 0.8f;
        splashLoadingLabel.style.opacity = 0f;
        loadingWrap.Add(splashLoadingLabel);
        splashLoadingProgressFill = null;

        splashOverlay.Add(loadingWrap);
        root.Add(splashOverlay);
        if (!splashTimerStarted)
        {
            splashStartTime = Time.unscaledTime;
            splashTimerStarted = true;
        }
    }

    private void UpdateSplashVisual()
    {
        if (!isSplashActive || splashOverlay == null)
            return;

        float elapsed = Time.unscaledTime - splashStartTime;
        splashIntroSetTime?.Invoke(elapsed);

        if (splashLoadingLabel != null)
        {
            bool waitingForStage = !splashStageReady && elapsed > NeonIntroElement.ContentDuration + 0.3f;
            splashLoadingLabel.style.opacity = waitingForStage ? 0.8f : 0f;
            if (waitingForStage)
            {
                int dotCount = Mathf.FloorToInt((Time.unscaledTime * 2.4f) % 4f);
                splashLoadingLabel.text = T("splash_loading") + new string('.', dotCount);
            }
        }
    }

    private bool IsSplashReady()
    {
        // 광고 준비는 기다리지 않는다. 광고는 백그라운드에서 계속 로드된다.
        return splashStageReady;
    }

    private void TryCloseSplashIfReady()
    {
        if (!isSplashActive || isSplashClosing)
            return;
        if (!splashTimerStarted)
            return;

        float elapsed = Time.unscaledTime - splashStartTime;
        bool isReady = IsSplashReady();
        bool introDone = splashSkipRequested || elapsed >= NeonIntroElement.ContentDuration;
        bool timeout = elapsed >= Mathf.Max(NeonIntroElement.ContentDuration, splashMaximumWait);

        if ((isReady && introDone) || timeout)
        {
            if (timeout && !isReady)
                Debug.LogWarning("[GameMainUIController] Splash timeout reached before stage bootstrap; continue to gameplay.");

            PlayerPrefs.SetInt(IntroSeenPreferenceKey, 1);
            isSplashClosing = true;
            splashFadeRoutine = StartCoroutine(CloseSplashRoutine());
        }
    }

    private IEnumerator CloseSplashRoutine()
    {
        float duration = Mathf.Max(0.01f, splashFadeOutDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            if (splashOverlay != null)
                splashOverlay.style.opacity = 1f - t;
            yield return null;
        }

        if (splashOverlay != null)
            splashOverlay.RemoveFromHierarchy();

        splashOverlay = null;
        splashIntro = null;
        splashIntroSetTime = null;
        splashLoadingLabel = null;
        splashLoadingProgressFill = null;
        splashFadeRoutine = null;
        isSplashActive = false;
        isSplashClosing = false;
        splashTimerStarted = false;
        endingBootstrapForcesSplashReady = false;
    }

    public void ResetHeartsForNewStage()
    {
        // 클리어 별이 아직 하트로 날아가는 중이면(다음 스테이지는 0.5초 뒤 시작) 화면 하트는 별이 하나씩 채운다.
        if (IsStarFlightRunning)
        {
            currentHearts = MaxHearts;
            SaveHeartState();
        }
        else
        {
            SetHeartCount(MaxHearts, animated: false);
        }
        isWaitingForHeartRefill = false;
        ConfigureHeartDepletedPopupForRewardedAd();
        HideHeartDepletedPopup();
    }

    public void RestoreHeartsForSavedSession()
    {
        SetHeartCount(LoadSavedHeartCount(), animated: false, persist: true);
        isWaitingForHeartRefill = false;
        ConfigureHeartDepletedPopupForRewardedAd();
        HideHeartDepletedPopup();
    }

    public bool ConsumeHeartOnGameOver()
    {
        ConsumeHeartAndHandleDepletion("game_over", -1, out bool hasHeartsRemaining);
        return hasHeartsRemaining;
    }

    public bool ConsumeHeartOnManualRetry(int moveCount)
    {
        return ConsumeHeartAndHandleDepletion("manual_retry", moveCount, out _);
    }

    private bool ConsumeHeartAndHandleDepletion(string consumeReason, int moveCount, out bool hasHeartsRemaining)
    {
        hasHeartsRemaining = false;
        if (currentHearts <= 0)
        {
            PrepareHeartRefillOffer(consumeReason);
            ShowHeartDepletedPopup();
            return false;
        }

        int nextHeartCount = Mathf.Max(0, currentHearts - 1);
        SetHeartCount(nextHeartCount, animated: true);
        ShowFirstHeartLossTipIfNeeded(nextHeartCount);
        var eventData = new Dictionary<string, object>
        {
            { "reason", consumeReason },
            { "remaining_hearts", currentHearts }
        };
        if (moveCount >= 0)
            eventData["move_count"] = moveCount;
        FirebaseBootstrap.LogEvent("heart_consumed", eventData);

        hasHeartsRemaining = currentHearts > 0;
        if (hasHeartsRemaining)
            return true;

        FinalEndingProgressStore.RecordHeartDepleted();
        AchievementProgressStore.RecordHeartDepleted();
        PrepareHeartRefillOffer(consumeReason);
        ShowHeartDepletedPopup();
        return true;
    }

    private const string HeartTipShownPreferenceKey = "ZeroStep.HeartTipShown";

    /// <summary>처음 하트를 잃었을 때 한 번만 하트 규칙(실패에만 차감, 리셋·되돌리기는 무료)을 알려준다.</summary>
    private void ShowFirstHeartLossTipIfNeeded(int remainingHearts)
    {
        if (remainingHearts <= 0 || PlayerPrefs.GetInt(HeartTipShownPreferenceKey, 0) == 1)
            return;

        PlayerPrefs.SetInt(HeartTipShownPreferenceKey, 1);
        // 실패 원인 안내(약 2.2초)가 먼저 보이도록 뒤이어 띄운다.
        rootElementForSchedule?.schedule.Execute(() => ShowGameplaySnackbar("snackbar_heart_first_loss", 3.6f)).StartingIn(2400);
    }

    private VisualElement rootElementForSchedule => uiDocument != null ? uiDocument.rootVisualElement : null;

    private void PrepareHeartRefillOffer(string offerContext)
    {
        isWaitingForHeartRefill = true;
        EnsureHeartWaitRefillTimerStarted();
        GameManager gm = FindFirstObjectByType<GameManager>();
        if (gm != null && gm.TryPeekSessionFreeHeartRefill(out int thresholdMinutes))
        {
            ConfigureHeartDepletedPopupForSessionReward(thresholdMinutes);
            FirebaseBootstrap.LogEvent("heart_refill_offer", new Dictionary<string, object>
            {
                { "context", offerContext },
                { "type", "session_play_reward" },
                { "threshold_minutes", thresholdMinutes },
                { "pending_free_refills", gm.PendingSessionFreeHeartRefillCount }
            });
        }
        else
        {
            ConfigureHeartDepletedPopupForRewardedAd();
            FirebaseBootstrap.LogEvent("heart_refill_offer", new Dictionary<string, object>
            {
                { "context", offerContext },
                { "type", "rewarded_ad" }
            });

#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
            if (!ShouldDisableAdsForDevelopmentBuild() && (rewardedAd == null || !rewardedAd.CanShowAd()))
                LoadRewardedAd();
#endif
        }
    }

    private void SetHeartCount(int newHeartCount, bool animated, bool persist = true)
    {
        int clampedHeartCount = Mathf.Clamp(newHeartCount, 0, MaxHearts);
        int previousHeartCount = currentHearts;
        currentHearts = clampedHeartCount;
        if (persist)
            SaveHeartState();

        if (!animated || previousHeartCount == clampedHeartCount)
        {
            RefreshHeartVisuals();
            return;
        }

        for (int i = 0; i < MaxHearts; i++)
        {
            bool wasFilled = previousHeartCount >= i + 1;
            bool isFilled = clampedHeartCount >= i + 1;
            Image heartImage = GetHeartImageByIndex(i);
            if (wasFilled != isFilled)
                AnimateHeartStateChange(heartImage, isFilled);
            else
                ApplyHeartVisual(heartImage, isFilled);
        }
    }

    private Image GetHeartImageByIndex(int index)
    {
        switch (index)
        {
            case 0: return heart1Image;
            case 1: return heart2Image;
            case 2: return heart3Image;
            case 3: return heart4Image;
            case 4: return heart5Image;
            default: return null;
        }
    }

    private void RefreshHeartVisuals()
    {
        ApplyHeartVisual(heart1Image, currentHearts >= 1);
        ApplyHeartVisual(heart2Image, currentHearts >= 2);
        ApplyHeartVisual(heart3Image, currentHearts >= 3);
        ApplyHeartVisual(heart4Image, currentHearts >= 4);
        ApplyHeartVisual(heart5Image, currentHearts >= 5);
    }

    private void LoadHeartState()
    {
        currentHearts = LoadSavedHeartCount();
    }

    private int LoadSavedHeartCount()
    {
        int savedHeartCount = LoadSettingInt(SaveKeyCurrentHearts, MaxHearts);
        int savedMaxHearts = LoadSettingInt(SaveKeyCurrentHeartsMax, 0);
        if (savedMaxHearts > 0 && savedMaxHearts < MaxHearts && savedHeartCount >= savedMaxHearts)
            return MaxHearts;
        if (savedMaxHearts <= 0 && LegacyMaxHearts < MaxHearts && savedHeartCount >= LegacyMaxHearts)
            return MaxHearts;

        return Mathf.Clamp(savedHeartCount, 0, MaxHearts);
    }

    private void SaveHeartState()
    {
        SaveSettingInt(SaveKeyCurrentHearts, currentHearts);
        SaveSettingInt(SaveKeyCurrentHeartsMax, MaxHearts);
    }

    private void ApplyHeartVisual(Image targetImage, bool isFilled)
    {
        ApplyHeartSprite(targetImage, isFilled ? heartFilledSprite : heartEmptySprite);
        if (targetImage == null)
            return;

        targetImage.style.opacity = isFilled ? 1f : 0.58f;
        targetImage.style.scale = new StyleScale(new Scale(Vector3.one));
    }

    private void AnimateHeartStateChange(Image heartImage, bool isFilled)
    {
        if (heartImage == null)
            return;

        int nextVersion = 1;
        if (heartAnimationVersion.TryGetValue(heartImage, out int previousVersion))
            nextVersion = previousVersion + 1;
        heartAnimationVersion[heartImage] = nextVersion;

        heartImage.style.opacity = 0.34f;
        heartImage.style.scale = new StyleScale(new Scale(new Vector3(0.78f, 0.78f, 1f)));

        heartImage.schedule.Execute(() =>
        {
            if (!IsCurrentHeartAnimationVersion(heartImage, nextVersion))
                return;

            ApplyHeartSprite(heartImage, isFilled ? heartFilledSprite : heartEmptySprite);
            heartImage.style.opacity = isFilled ? 1f : 0.58f;
            float popScale = isFilled ? 1.22f : 0.92f;
            heartImage.style.scale = new StyleScale(new Scale(new Vector3(popScale, popScale, 1f)));
        }).StartingIn(72);

        heartImage.schedule.Execute(() =>
        {
            if (!IsCurrentHeartAnimationVersion(heartImage, nextVersion))
                return;

            heartImage.style.scale = new StyleScale(new Scale(Vector3.one));
        }).StartingIn(182);
    }

    private bool IsCurrentHeartAnimationVersion(VisualElement heartElement, int expectedVersion)
    {
        return heartAnimationVersion.TryGetValue(heartElement, out int currentVersion) && currentVersion == expectedVersion;
    }

    /// <summary>A2 소프트 클레이 테마: 덮어쓰기 스타일시트와 루트 클래스를 붙인다.</summary>
    private static void ApplyVisualThemeStyles(VisualElement root)
    {
        if (root == null || !VisualTheme.IsSoftClay)
            return;
        StyleSheet claySheet = Resources.Load<StyleSheet>("GameMainUI_SoftClay");
        if (claySheet != null && !root.styleSheets.Contains(claySheet))
            root.styleSheets.Add(claySheet);
        root.AddToClassList("theme-clay");
        VisualTheme.ApplyClayFont(root, bold: false);
    }

    /// <summary>점토 테마: 스프라이트로 바로 넣은 HUD 아이콘(설정·리셋·스킵·광고 제거·되돌리기)도 잉크색으로 맞춘다.</summary>
    private static void ApplyClayHudIconTints(VisualElement root)
    {
        if (root == null || !VisualTheme.IsSoftClay)
            return;
        root.Query<Image>(className: "neon-button-icon").ForEach(image => image.tintColor = VisualTheme.Ink);
        root.Query<Image>(className: "top-setting-icon").ForEach(image => image.tintColor = VisualTheme.Ink);
    }

    /// <summary>아이콘 색: 네온은 흰색, 점토 테마는 하트 = 테라코타, 나머지 아이콘 = 잉크색.</summary>
    private static Color ResolveIconTint(Image targetImage)
    {
        if (!VisualTheme.IsSoftClay || targetImage == null)
            return Color.white;
        if (targetImage.ClassListContains("heart-icon"))
            return VisualTheme.Accent;
        // 점토 HUD 버튼 아이콘만 잉크색. 팝업 등 아직 어두운 패널 위 이미지는 흰색 그대로 둔다.
        if (targetImage.ClassListContains("neon-button-icon") || targetImage.ClassListContains("top-setting-icon"))
            return VisualTheme.Ink;
        return Color.white;
    }

    private static void ApplyHeartSprite(Image targetImage, Sprite sprite)
    {
        if (targetImage == null || sprite == null)
            return;
        targetImage.tintColor = ResolveIconTint(targetImage);

        targetImage.sprite = null;
        targetImage.image = sprite.texture;
        targetImage.scaleMode = ScaleMode.ScaleToFit;
        targetImage.style.overflow = Overflow.Visible;
        targetImage.uv = new Rect(0f, 0f, 1f, 1f);
    }

    private void ShowHeartDepletedPopup()
    {
        if (heartDepletedOverlay != null)
            heartDepletedOverlay.style.display = DisplayStyle.Flex;

        heartPopupAnimationVersion++;
        int popupVersion = heartPopupAnimationVersion;
        if (heartDepletedDialog != null)
        {
            heartDepletedDialog.style.opacity = 0f;
            heartDepletedDialog.style.scale = new StyleScale(new Scale(new Vector3(0.92f, 0.92f, 1f)));
            heartDepletedDialog.schedule.Execute(() =>
            {
                if (popupVersion != heartPopupAnimationVersion)
                    return;
                heartDepletedDialog.style.opacity = 1f;
                heartDepletedDialog.style.scale = new StyleScale(new Scale(Vector3.one));
            }).StartingIn(12);
        }

        UpdateHeartRefillButtonState();
        RefreshHeartWaitRefillButton();
    }

    private void HideHeartDepletedPopup()
    {
        heartPopupAnimationVersion++;
        currentHeartRefillMode = HeartRefillMode.RewardedAd;
        currentSessionPlayRewardMinutes = 0;

        if (heartDepletedDialog != null)
        {
            heartDepletedDialog.style.opacity = 1f;
            heartDepletedDialog.style.scale = new StyleScale(new Scale(Vector3.one));
        }

        if (heartDepletedOverlay != null)
            heartDepletedOverlay.style.display = DisplayStyle.None;
        SetHeartRefillStatus(string.Empty);
    }

    private void SetHeartRefillStatus(string message)
    {
        if (heartRefillStatusLabel != null)
            heartRefillStatusLabel.text = message;
    }

    private void UpdateHeartRefillButtonState()
    {
        if (heartRefillAdButton == null)
            return;

        if (currentHeartRefillMode == HeartRefillMode.SessionPlayReward)
        {
            heartRefillAdButton.SetEnabled(true);
            int rewardMinutes = Mathf.Max(1, currentSessionPlayRewardMinutes);
            SetHeartRefillStatus(T("heart_status_session_reward", ("minutes", rewardMinutes.ToString())));
            return;
        }

#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        if (ShouldDisableAdsForDevelopmentBuild())
        {
            heartRefillAdButton.SetEnabled(true);
            SetHeartRefillStatus(T("heart_status_editor"));
            return;
        }

        bool canShow = rewardedAd != null && rewardedAd.CanShowAd();
        heartRefillAdButton.SetEnabled(canShow);
        if (canShow)
            SetHeartRefillStatus(T("heart_status_reward_ready"));
        else if (Application.internetReachability == NetworkReachability.NotReachable)
            SetHeartRefillStatus(T("heart_status_offline"));
        else if (rewardedAdLastLoadFailed && !isRewardedAdLoading)
            SetHeartRefillStatus(T("heart_status_load_failed_retrying"));
        else
            SetHeartRefillStatus(T("heart_status_loading_ad"));
#else
        heartRefillAdButton.SetEnabled(true);
        SetHeartRefillStatus(T("heart_status_editor"));
#endif
    }

    private void EnsureHeartWaitRefillTimerStarted()
    {
        if (heartWaitRefillUnix <= 0L)
            heartWaitRefillUnix = LoadSettingLong(SaveKeyHeartWaitRefillUnix, 0L);
        if (heartWaitRefillUnix > 0L)
            return;

        heartWaitRefillUnix = GetUnixNowSeconds() + HeartWaitRefillSeconds;
        SaveSettingLong(SaveKeyHeartWaitRefillUnix, heartWaitRefillUnix);
    }

    private void ClearHeartWaitRefillTimer()
    {
        heartWaitRefillUnix = 0L;
        SaveSettingLong(SaveKeyHeartWaitRefillUnix, 0L);
    }

    private long GetHeartWaitRefillRemainingSeconds()
    {
        if (heartWaitRefillUnix <= 0L)
            return HeartWaitRefillSeconds;
        long remaining = heartWaitRefillUnix - GetUnixNowSeconds();
        // 기기 시계를 되돌린 경우 대기 시간이 무한히 늘어나지 않도록 상한을 둔다.
        if (remaining > HeartWaitRefillSeconds)
        {
            heartWaitRefillUnix = GetUnixNowSeconds() + HeartWaitRefillSeconds;
            SaveSettingLong(SaveKeyHeartWaitRefillUnix, heartWaitRefillUnix);
            remaining = HeartWaitRefillSeconds;
        }
        return Math.Max(0L, remaining);
    }

    private void UpdateHeartRefillWaitState()
    {
        if (!isWaitingForHeartRefill)
            return;

        if (Time.unscaledTime >= nextHeartWaitButtonRefreshTime)
        {
            nextHeartWaitButtonRefreshTime = Time.unscaledTime + 0.25f;
            RefreshHeartWaitRefillButton();
        }

#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        if (currentHeartRefillMode == HeartRefillMode.RewardedAd &&
            nextRewardedAdRetryTime > 0f &&
            Time.unscaledTime >= nextRewardedAdRetryTime &&
            !isRewardedAdLoading &&
            (rewardedAd == null || !rewardedAd.CanShowAd()) &&
            !ShouldDisableAdsForDevelopmentBuild())
        {
            nextRewardedAdRetryTime = -1f;
            LoadRewardedAd();
            UpdateHeartRefillButtonState();
        }
#endif
    }

    private void RefreshHeartWaitRefillButton()
    {
        if (heartWaitRefillButton == null)
            return;

        bool showWaitOption = currentHeartRefillMode == HeartRefillMode.RewardedAd;
        heartWaitRefillButton.style.display = showWaitOption ? DisplayStyle.Flex : DisplayStyle.None;
        if (!showWaitOption)
            return;

        long remaining = GetHeartWaitRefillRemainingSeconds();
        bool ready = remaining <= 0L;
        heartWaitRefillButton.SetEnabled(ready);
        heartWaitRefillButton.text = ready
            ? T("heart_wait_button_ready")
            : T("heart_wait_button_waiting", ("time", FormatAssistTimer(remaining)));
    }

    private void ScheduleRewardedAdRetry()
    {
        rewardedAdLastLoadFailed = true;
        int index = Mathf.Clamp(rewardedAdLoadRetryCount, 0, RewardedLoadRetryDelaysSeconds.Length - 1);
        nextRewardedAdRetryTime = Time.unscaledTime + RewardedLoadRetryDelaysSeconds[index];
        rewardedAdLoadRetryCount++;
    }

    private void OnHeartWaitRefillButtonClicked()
    {
        if (!isWaitingForHeartRefill || GetHeartWaitRefillRemainingSeconds() > 0L)
            return;

        heartWaitRefillButton?.SetEnabled(false);
        CompleteHeartRefill("wait_timer");
    }

    private void OnHeartRefillAdButtonClicked()
    {
        if (!isWaitingForHeartRefill)
            return;

        FirebaseBootstrap.LogEvent("heart_refill_button_click", new Dictionary<string, object>
        {
            { "mode", currentHeartRefillMode == HeartRefillMode.SessionPlayReward ? "session_play_reward" : "rewarded_ad" }
        });

        if (currentHeartRefillMode == HeartRefillMode.SessionPlayReward)
        {
            TryCompleteSessionPlayRewardHeartRefill();
            return;
        }

#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        if (ShouldDisableAdsForDevelopmentBuild())
        {
            CompleteHeartRefillAfterReward();
            return;
        }

        if (rewardedAd != null && rewardedAd.CanShowAd())
        {
            heartRefillAdButton?.SetEnabled(false);
            SetHeartRefillStatus(T("heart_status_opening_ad"));
            pendingShowRewardedAd = true;
            return;
        }

        SetHeartRefillStatus(T("heart_status_prepare_retry"));
        LoadRewardedAd();
#else
        CompleteHeartRefillAfterReward();
#endif
    }

    private void TryCompleteSessionPlayRewardHeartRefill()
    {
        GameManager gm = FindFirstObjectByType<GameManager>();
        if (gm == null || !gm.TryConsumeSessionFreeHeartRefill(out int thresholdMinutes))
        {
            ConfigureHeartDepletedPopupForRewardedAd();
            UpdateHeartRefillButtonState();
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
            if (!ShouldDisableAdsForDevelopmentBuild() && (rewardedAd == null || !rewardedAd.CanShowAd()))
                LoadRewardedAd();
#endif
            return;
        }

        heartRefillAdButton?.SetEnabled(false);
        CompleteHeartRefill("session_play_reward", thresholdMinutes);
    }

    private void CompleteHeartRefillAfterReward()
    {
        CompleteHeartRefill("rewarded_ad");
    }

    private void CompleteHeartRefill(string source, int sessionRewardMinutes = 0)
    {
        ClearHeartWaitRefillTimer();
        SetHeartCount(MaxHearts, animated: true);
        isWaitingForHeartRefill = false;
        HideHeartDepletedPopup();
        Dictionary<string, object> eventData = new Dictionary<string, object>
        {
            { "source", source }
        };
        if (sessionRewardMinutes > 0)
            eventData["session_reward_minutes"] = sessionRewardMinutes;

        FirebaseBootstrap.LogEvent("heart_refilled", eventData);
    }

    private void ConfigureHeartDepletedPopupForRewardedAd()
    {
        currentHeartRefillMode = HeartRefillMode.RewardedAd;
        currentSessionPlayRewardMinutes = 0;
        SetHeartDepletedPopupCopy(
            T("heart_rewarded_title"),
            T("heart_rewarded_message"),
            T("heart_rewarded_hint"),
            T("heart_rewarded_button"));
    }

    private void ConfigureHeartDepletedPopupForSessionReward(int thresholdMinutes)
    {
        currentHeartRefillMode = HeartRefillMode.SessionPlayReward;
        currentSessionPlayRewardMinutes = Mathf.Max(1, thresholdMinutes);
        SetHeartDepletedPopupCopy(
            T("heart_session_title"),
            T("heart_session_message", ("minutes", currentSessionPlayRewardMinutes.ToString())),
            T("heart_session_hint"),
            T("heart_session_button"));
    }

    private void SetHeartDepletedPopupCopy(string title, string message, string rewardHint, string buttonText)
    {
        if (heartDepletedTitleLabel != null)
            heartDepletedTitleLabel.text = title;
        if (heartDepletedMessageLabel != null)
            heartDepletedMessageLabel.text = message;
        if (heartRefillRewardHintLabel != null)
            heartRefillRewardHintLabel.text = rewardHint;
        if (heartRefillAdButton != null)
            heartRefillAdButton.text = buttonText;
    }

    private void LoadHelpTutorialSchedule()
    {
        helpTutorialEntries.Clear();
        helpTutorialEntriesByStage.Clear();

        TextAsset scheduleAsset = Resources.Load<TextAsset>(TutorialScheduleResourcePath);
        if (scheduleAsset == null)
        {
            Debug.LogWarning($"[GameMainUIController] 도움말 스케줄 JSON 없음: Resources/{TutorialScheduleResourcePath}.json");
            AddFallbackHelpTutorialEntry();
            return;
        }

        HelpTutorialScheduleData scheduleData = null;
        try
        {
            scheduleData = JsonUtility.FromJson<HelpTutorialScheduleData>(scheduleAsset.text);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[GameMainUIController] 도움말 스케줄 파싱 실패: {e.Message}");
            FirebaseBootstrap.LogNonFatalException(e, "Help tutorial schedule parse failed");
        }

        if (scheduleData == null || scheduleData.entries == null || scheduleData.entries.Length == 0)
        {
            AddFallbackHelpTutorialEntry();
            return;
        }

        for (int i = 0; i < scheduleData.entries.Length; i++)
        {
            HelpTutorialEntryData entry = scheduleData.entries[i];
            if (entry == null)
                continue;

            if (entry.stageIndex <= 0)
                continue;

            if (string.IsNullOrWhiteSpace(entry.id))
                entry.id = $"tutorial_stage_{entry.stageIndex}_{i + 1}";

            if (string.IsNullOrWhiteSpace(entry.tutorialType))
                entry.tutorialType = TutorialTypeBasicPath;

            if (string.IsNullOrWhiteSpace(entry.titleKey) && string.IsNullOrWhiteSpace(entry.title))
                entry.titleKey = "help_generic_title";

            if (string.IsNullOrWhiteSpace(entry.descriptionKey) && string.IsNullOrWhiteSpace(entry.description))
                entry.descriptionKey = "help_generic_description";

            if (string.IsNullOrWhiteSpace(entry.closeButtonTextKey) && string.IsNullOrWhiteSpace(entry.closeButtonText))
                entry.closeButtonTextKey = "help_close_button";

            helpTutorialEntries.Add(entry);
            if (!helpTutorialEntriesByStage.TryGetValue(entry.stageIndex, out List<HelpTutorialEntryData> list))
            {
                list = new List<HelpTutorialEntryData>();
                helpTutorialEntriesByStage[entry.stageIndex] = list;
            }

            list.Add(entry);
        }

        if (helpTutorialEntries.Count == 0)
            AddFallbackHelpTutorialEntry();
    }

    private void AddFallbackHelpTutorialEntry()
    {
        HelpTutorialEntryData fallback = new HelpTutorialEntryData
        {
            id = "basic_stage_1",
            stageIndex = 1,
            tutorialType = TutorialTypeBasicPath,
            titleKey = "tutorial_basic_title",
            descriptionKey = "tutorial_basic_description",
            instructionTextKey = "tutorial_basic_instructions",
            closeButtonTextKey = "help_close_button"
        };
        helpTutorialEntries.Add(fallback);
        helpTutorialEntriesByStage[1] = new List<HelpTutorialEntryData> { fallback };
    }

    private void LoadStageSnackbarSchedule()
    {
        stageSnackbarEntriesByStage.Clear();
        shownStageSnackbarIdsThisSession.Clear();

        TextAsset scheduleAsset = Resources.Load<TextAsset>(StageSnackbarScheduleResourcePath);
        if (scheduleAsset == null)
        {
            Debug.LogWarning($"[GameMainUIController] 스낵바 스케줄 JSON 없음: Resources/{StageSnackbarScheduleResourcePath}.json");
            return;
        }

        StageSnackbarScheduleData scheduleData = null;
        try
        {
            scheduleData = JsonUtility.FromJson<StageSnackbarScheduleData>(scheduleAsset.text);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[GameMainUIController] 스낵바 스케줄 파싱 실패: {e.Message}");
            FirebaseBootstrap.LogNonFatalException(e, "Stage snackbar schedule parse failed");
        }

        if (scheduleData == null || scheduleData.entries == null || scheduleData.entries.Length == 0)
            return;

        for (int i = 0; i < scheduleData.entries.Length; i++)
        {
            StageSnackbarEntryData entry = scheduleData.entries[i];
            if (entry == null || entry.stageIndex <= 0)
                continue;

            if (string.IsNullOrWhiteSpace(entry.id))
                entry.id = $"stage_snackbar_{entry.stageIndex}_{i + 1}";
            if (string.IsNullOrWhiteSpace(entry.messageKey) && string.IsNullOrWhiteSpace(entry.message))
                entry.messageKey = "snackbar_default_new_tile_unlock";
            if (entry.duration <= 0f)
                entry.duration = stageSnackbarDefaultDuration;

            if (!stageSnackbarEntriesByStage.TryGetValue(entry.stageIndex, out List<StageSnackbarEntryData> list))
            {
                list = new List<StageSnackbarEntryData>();
                stageSnackbarEntriesByStage[entry.stageIndex] = list;
            }

            list.Add(entry);
        }
    }

    private void TryShowScheduledSnackbarForStage(int stageIndex)
    {
        if (isTutorialPopupOpen || isSettingPopupOpen || isWaitingForHeartRefill)
            return;
        if (!stageSnackbarEntriesByStage.TryGetValue(stageIndex, out List<StageSnackbarEntryData> entries) || entries == null || entries.Count == 0)
            return;

        List<StageSnackbarEntryData> pendingEntries = new List<StageSnackbarEntryData>();
        for (int i = 0; i < entries.Count; i++)
        {
            StageSnackbarEntryData entry = entries[i];
            if (entry == null)
                continue;

            if (!string.IsNullOrEmpty(entry.id) && shownStageSnackbarIdsThisSession.Contains(entry.id))
                continue;

            pendingEntries.Add(entry);
        }

        if (pendingEntries.Count == 0)
            return;

        for (int i = 0; i < pendingEntries.Count; i++)
        {
            StageSnackbarEntryData entry = pendingEntries[i];
            if (entry != null && !string.IsNullOrEmpty(entry.id))
                shownStageSnackbarIdsThisSession.Add(entry.id);
        }

        StartStageSnackbarPlayback(pendingEntries, stageIndex);
    }

    private void StartStageSnackbarPlayback(List<StageSnackbarEntryData> entries, int currentStageIndex)
    {
        if (entries == null || entries.Count == 0)
            return;

        StopStageSnackbarPlayback();
        stageSnackbarRoutine = StartCoroutine(PlayStageSnackbarSequence(entries, currentStageIndex));
    }

    private IEnumerator PlayStageSnackbarSequence(List<StageSnackbarEntryData> entries, int currentStageIndex)
    {
        if (stageSnackbar == null || stageSnackbarLabel == null || entries == null || entries.Count == 0)
            yield break;

        stageSnackbarAnimationVersion++;
        int animationVersion = stageSnackbarAnimationVersion;

        for (int i = 0; i < entries.Count; i++)
        {
            if (!IsCurrentStageSnackbarAnimationVersion(animationVersion))
                yield break;

            StageSnackbarEntryData entry = entries[i];
            string message = BuildStageSnackbarMessage(entry, currentStageIndex);
            if (string.IsNullOrWhiteSpace(message))
                continue;

            ShowStageSnackbar(message, animationVersion);
            float duration = Mathf.Max(1f, entry != null && entry.duration > 0f ? entry.duration : stageSnackbarDefaultDuration);
            yield return new WaitForSecondsRealtime(duration);

            if (!IsCurrentStageSnackbarAnimationVersion(animationVersion))
                yield break;

            HideStageSnackbar(animationVersion);
            yield return new WaitForSecondsRealtime(0.2f);
        }

        if (IsCurrentStageSnackbarAnimationVersion(animationVersion))
            stageSnackbarRoutine = null;
    }

    private string BuildStageSnackbarMessage(StageSnackbarEntryData entry, int currentStageIndex)
    {
        string messageTemplate = ResolveStageSnackbarTemplate(entry);
        if (string.IsNullOrWhiteSpace(messageTemplate))
            return string.Empty;

        int targetStageIndex = entry.targetStageIndex > 0 ? entry.targetStageIndex : currentStageIndex;
        int remainingStages = Mathf.Max(0, targetStageIndex - currentStageIndex);

        string message = messageTemplate;
        message = message.Replace("{currentStage}", currentStageIndex.ToString());
        message = message.Replace("{targetStage}", targetStageIndex.ToString());
        message = message.Replace("{remainingStages}", remainingStages.ToString());
        return message.Trim();
    }

    public void ShowGameplaySnackbar(string localizationKey, params (string key, string value)[] replacements)
    {
        ShowGameplaySnackbar(localizationKey, 1.6f, replacements);
    }

    public void ShowGameplaySnackbar(string localizationKey, float durationSeconds, params (string key, string value)[] replacements)
    {
        if (string.IsNullOrWhiteSpace(localizationKey))
            return;

        string message = replacements != null && replacements.Length > 0
            ? T(localizationKey, replacements)
            : T(localizationKey);
        if (string.IsNullOrWhiteSpace(message))
            return;

        PlaySnackbarSfx();
        StopStageSnackbarPlayback();
        stageSnackbarRoutine = StartCoroutine(PlayGameplaySnackbar(message.Trim(), durationSeconds));
    }

    private IEnumerator PlayGameplaySnackbar(string message, float durationSeconds)
    {
        if (stageSnackbar == null || stageSnackbarLabel == null)
            yield break;

        stageSnackbarAnimationVersion++;
        int animationVersion = stageSnackbarAnimationVersion;

        ShowStageSnackbar(message, animationVersion, logAnalytics: false);
        yield return new WaitForSecondsRealtime(Mathf.Max(0.8f, durationSeconds));

        if (!IsCurrentStageSnackbarAnimationVersion(animationVersion))
            yield break;

        HideStageSnackbar(animationVersion);
        yield return new WaitForSecondsRealtime(0.2f);

        if (IsCurrentStageSnackbarAnimationVersion(animationVersion))
            stageSnackbarRoutine = null;
    }

    private void ShowStageSnackbar(string message, int animationVersion, bool logAnalytics = true)
    {
        if (stageSnackbar == null || stageSnackbarLabel == null)
            return;

        stageSnackbarLabel.text = message;
        stageSnackbar.style.display = DisplayStyle.Flex;
        stageSnackbar.style.opacity = 0f;
        stageSnackbar.style.scale = new StyleScale(new Scale(new Vector3(0.96f, 0.96f, 1f)));
        stageSnackbar.schedule.Execute(() =>
        {
            if (!IsCurrentStageSnackbarAnimationVersion(animationVersion))
                return;

            stageSnackbar.style.opacity = 1f;
            stageSnackbar.style.scale = new StyleScale(new Scale(Vector3.one));
        }).StartingIn(12);

        if (logAnalytics)
        {
            FirebaseBootstrap.LogEvent("stage_snackbar_show", new Dictionary<string, object>
            {
                { "stage_index", currentStageIndexForUI },
                { "message", message }
            });
        }
    }

    private void HideStageSnackbar(int animationVersion)
    {
        if (stageSnackbar == null)
            return;

        stageSnackbar.style.opacity = 0f;
        stageSnackbar.style.scale = new StyleScale(new Scale(new Vector3(0.97f, 0.97f, 1f)));
        stageSnackbar.schedule.Execute(() =>
        {
            if (!IsCurrentStageSnackbarAnimationVersion(animationVersion))
                return;

            stageSnackbar.style.display = DisplayStyle.None;
        }).StartingIn(160);
    }

    private void StopStageSnackbarPlayback()
    {
        stageSnackbarAnimationVersion++;
        if (stageSnackbarRoutine != null)
        {
            StopCoroutine(stageSnackbarRoutine);
            stageSnackbarRoutine = null;
        }

        if (stageSnackbar != null)
        {
            stageSnackbar.style.display = DisplayStyle.None;
            stageSnackbar.style.opacity = 0f;
            stageSnackbar.style.scale = new StyleScale(new Scale(new Vector3(0.96f, 0.96f, 1f)));
        }
    }

    private bool IsCurrentStageSnackbarAnimationVersion(int expectedVersion)
    {
        return stageSnackbarAnimationVersion == expectedVersion;
    }

    private void TryShowScheduledTutorialForStage(int stageIndex)
    {
        if (isTutorialPopupOpen || isSettingPopupOpen || isWaitingForHeartRefill)
            return;

        HelpTutorialEntryData entry = GetNextAutoTutorialEntryForStage(stageIndex);
        if (entry == null)
            return;

        ShowTutorialPopup(entry, ignoreDismissed: false, openedFromSettings: false);
    }

    private HelpTutorialEntryData GetNextAutoTutorialEntryForStage(int stageIndex)
    {
        if (!helpTutorialEntriesByStage.TryGetValue(stageIndex, out List<HelpTutorialEntryData> entries) || entries == null)
            return null;

        for (int i = 0; i < entries.Count; i++)
        {
            HelpTutorialEntryData entry = entries[i];
            if (entry == null || string.IsNullOrEmpty(entry.id))
                continue;

            if (!IsTutorialDismissed(entry.id))
                return entry;
        }

        return null;
    }

    private HelpTutorialEntryData GetHelpTutorialForSettings()
    {
        List<HelpTutorialEntryData> visibleEntries = GetSettingsHelpTutorialEntries();
        if (visibleEntries.Count <= 0)
            return null;

        HelpTutorialEntryData stageEntry = GetFirstTutorialEntryForStage(currentStageIndexForUI);
        if (stageEntry != null && IsTutorialVisibleInSettings(stageEntry))
            return stageEntry;

        return visibleEntries[0];
    }

    private List<HelpTutorialEntryData> GetSettingsHelpTutorialEntries()
    {
        List<HelpTutorialEntryData> visibleEntries = new List<HelpTutorialEntryData>();
        for (int i = 0; i < helpTutorialEntries.Count; i++)
        {
            HelpTutorialEntryData entry = helpTutorialEntries[i];
            if (IsTutorialVisibleInSettings(entry))
                visibleEntries.Add(entry);
        }

        return visibleEntries;
    }

    private static bool IsTutorialVisibleInSettings(HelpTutorialEntryData entry)
    {
        if (entry == null)
            return false;

        if (IsBasicTutorialEntry(entry))
            return true;

        return IsTutorialSeenInSettings(entry.id) || IsTutorialDismissed(entry.id);
    }

    private int GetHelpTutorialEntryIndex(HelpTutorialEntryData targetEntry, List<HelpTutorialEntryData> entries)
    {
        if (targetEntry == null)
            return -1;
        if (entries == null)
            return -1;

        for (int i = 0; i < entries.Count; i++)
        {
            HelpTutorialEntryData entry = entries[i];
            if (ReferenceEquals(entry, targetEntry))
                return i;
        }

        if (string.IsNullOrEmpty(targetEntry.id))
            return -1;

        for (int i = 0; i < entries.Count; i++)
        {
            HelpTutorialEntryData entry = entries[i];
            if (entry != null && string.Equals(entry.id, targetEntry.id, StringComparison.Ordinal))
                return i;
        }

        return -1;
    }

    private HelpTutorialEntryData GetFirstTutorialEntryForStage(int stageIndex)
    {
        if (!helpTutorialEntriesByStage.TryGetValue(stageIndex, out List<HelpTutorialEntryData> entries) || entries == null)
            return null;
        return entries.Count > 0 ? entries[0] : null;
    }

    private static string GetTutorialDismissedKey(string tutorialId)
    {
        return TutorialDismissedKeyPrefix + tutorialId;
    }

    private static string GetTutorialSeenInSettingsKey(string tutorialId)
    {
        return TutorialSeenInSettingsKeyPrefix + tutorialId;
    }

    private static bool IsTutorialDismissed(string tutorialId)
    {
        if (string.IsNullOrEmpty(tutorialId))
            return false;
        return LoadSettingBool(GetTutorialDismissedKey(tutorialId), false);
    }

    private static void MarkTutorialDismissed(string tutorialId)
    {
        if (string.IsNullOrEmpty(tutorialId))
            return;
        SaveSettingBool(GetTutorialDismissedKey(tutorialId), true);
    }

    private static bool IsTutorialSeenInSettings(string tutorialId)
    {
        if (string.IsNullOrEmpty(tutorialId))
            return false;
        return LoadSettingBool(GetTutorialSeenInSettingsKey(tutorialId), false);
    }

    private static void MarkTutorialSeenInSettings(string tutorialId)
    {
        if (string.IsNullOrEmpty(tutorialId))
            return;
        SaveSettingBool(GetTutorialSeenInSettingsKey(tutorialId), true);
    }

    private void OpenHelpTutorialFromSettings()
    {
        HelpTutorialEntryData entry = GetHelpTutorialForSettings();
        if (entry == null)
        {
            Debug.LogWarning("[GameMainUIController] 표시할 도움말 항목이 없습니다.");
            return;
        }

        HideSettingPopup();
        ShowTutorialPopup(entry, ignoreDismissed: true, openedFromSettings: true);
    }

    private ClayTutorialSheet clayTutorialSheet;

    private ClayTutorialSheet.Data BuildClayTutorialData(HelpTutorialEntryData entry)
    {
        int pageIndex = 0;
        int pageCount = 1;
        if (activeTutorialOpenedFromSettings)
        {
            List<HelpTutorialEntryData> visible = GetSettingsHelpTutorialEntries();
            pageCount = Mathf.Max(1, visible.Count);
            int idx = GetHelpTutorialEntryIndex(entry, visible);
            pageIndex = idx >= 0 ? idx : 0;
        }

        return new ClayTutorialSheet.Data
        {
            TutorialType = entry != null ? entry.tutorialType : TutorialTypeBasicPath,
            StageIndex = entry != null ? entry.stageIndex : currentStageIndexForUI,
            Title = ResolveTutorialTitle(entry),
            Description = ResolveTutorialDescription(entry),
            InstructionText = ResolveTutorialInstructionText(entry),
            ConfirmText = ResolveTutorialCloseButtonText(entry),
            OpenedFromSettings = activeTutorialOpenedFromSettings,
            PageIndex = pageIndex,
            PageCount = pageCount,
            T = key => T(key),
            OnClose = CloseTutorialPopup,
            OnConfirm = CloseTutorialPopup,
            OnPrevious = ShowPreviousSettingsTutorial,
            OnNext = ShowNextSettingsTutorial,
            OnClickSfx = () => PlayUIButtonSfx(UISfxKind.Click),
            OnConfirmSfx = () => PlayUIButtonSfx(UISfxKind.Confirm),
            OnCancelSfx = () => PlayUIButtonSfx(UISfxKind.Cancel)
        };
    }

    private void ShowTutorialPopup(HelpTutorialEntryData entry, bool ignoreDismissed, bool openedFromSettings)
    {
        if (entry == null)
            return;

        if (!ignoreDismissed && IsTutorialDismissed(entry.id))
            return;

        NotifyGameplayActivity();
        if (!openedFromSettings)
            MarkTutorialSeenInSettings(entry.id);

        isTutorialPopupOpen = true;
        SetBannerHiddenForOverlay(true);
        activeTutorialOpenedFromSettings = openedFromSettings;

        if (tutorialOverlay != null)
            tutorialOverlay.style.display = DisplayStyle.Flex;

        if (VisualTheme.IsSoftClay && tutorialOverlay != null)
        {
            StopTutorialAnimation();
            activeTutorialEntry = entry;
            tutorialOverlay.AddToClassList("clay-keep");
            tutorialOverlay.style.backgroundColor = new Color(0.22f, 0.19f, 0.16f, 0.52f);
            if (tutorialDialog != null)
                tutorialDialog.style.display = DisplayStyle.None;
            if (clayTutorialSheet != null)
            {
                clayTutorialSheet.StopAnimations();
                clayTutorialSheet.RemoveFromHierarchy();
                clayTutorialSheet = null;
            }
            clayTutorialSheet = new ClayTutorialSheet(BuildClayTutorialData(entry));
            tutorialOverlay.Add(clayTutorialSheet);
        }
        else
        {
            if (tutorialDialog != null)
            {
                tutorialDialog.style.display = DisplayStyle.Flex;
                tutorialDialog.style.opacity = 0f;
                tutorialDialog.style.scale = new StyleScale(new Scale(new Vector3(0.94f, 0.94f, 1f)));
                tutorialDialog.schedule.Execute(() =>
                {
                    if (!isTutorialPopupOpen)
                        return;
                    tutorialDialog.style.opacity = 1f;
                    tutorialDialog.style.scale = new StyleScale(new Scale(Vector3.one));
                }).StartingIn(14);
            }

            ApplyTutorialEntryToOpenPopup(entry);
        }

        FirebaseBootstrap.LogEvent("help_tutorial_open", new Dictionary<string, object>
        {
            { "tutorial_id", entry.id },
            { "stage_index", entry.stageIndex },
            { "open_type", openedFromSettings ? "settings_button" : "stage_auto" }
        });
    }

    private void ApplyTutorialEntryToOpenPopup(HelpTutorialEntryData entry)
    {
        if (entry == null)
            return;

        activeTutorialEntry = entry;
        if (VisualTheme.IsSoftClay && clayTutorialSheet != null)
        {
            clayTutorialSheet.SetData(BuildClayTutorialData(entry), slideDirection: 0, animateOpen: false);
            return;
        }

        if (tutorialTitleLabel != null)
            tutorialTitleLabel.text = ResolveTutorialTitle(entry);
        ApplyTutorialDescriptionText(entry);
        if (tutorialConfirmButton != null)
            tutorialConfirmButton.text = ResolveTutorialCloseButtonText(entry);
        ApplyTutorialInstructionText(entry);
        ConfigureTutorialDemo(entry);
        StartTutorialAnimation(entry);
        RefreshTutorialNavigation();
    }

    private void ShowNextSettingsTutorial()
    {
        ShowSettingsTutorialByOffset(1, "help_tutorial_next");
    }

    private void ShowPreviousSettingsTutorial()
    {
        ShowSettingsTutorialByOffset(-1, "help_tutorial_previous");
    }

    private void ShowSettingsTutorialByOffset(int offset, string eventName)
    {
        List<HelpTutorialEntryData> visibleEntries = GetSettingsHelpTutorialEntries();
        if (!isTutorialPopupOpen || !activeTutorialOpenedFromSettings || visibleEntries.Count <= 1)
            return;

        int currentIndex = GetHelpTutorialEntryIndex(activeTutorialEntry, visibleEntries);
        int nextIndex = currentIndex < 0 ? 0 : (currentIndex + offset + visibleEntries.Count) % visibleEntries.Count;
        HelpTutorialEntryData nextEntry = visibleEntries[nextIndex];
        if (nextEntry == null)
            return;

        if (VisualTheme.IsSoftClay && clayTutorialSheet != null)
        {
            activeTutorialEntry = nextEntry;
            clayTutorialSheet.SetData(BuildClayTutorialData(nextEntry), slideDirection: offset >= 0 ? 1 : -1, animateOpen: false);
        }
        else
        {
            ApplyTutorialEntryToOpenPopup(nextEntry);
        }

        FirebaseBootstrap.LogEvent(eventName, new Dictionary<string, object>
        {
            { "tutorial_id", nextEntry.id },
            { "stage_index", nextEntry.stageIndex },
            { "tutorial_index", nextIndex + 1 },
            { "tutorial_count", visibleEntries.Count }
        });
    }

    private void RefreshTutorialNavigation()
    {
        bool showNavigation = isTutorialPopupOpen && activeTutorialOpenedFromSettings && GetSettingsHelpTutorialEntries().Count > 1;
        if (tutorialPreviousButton != null)
            tutorialPreviousButton.style.display = showNavigation ? DisplayStyle.Flex : DisplayStyle.None;
        if (tutorialPreviousButtonLabel != null)
            tutorialPreviousButtonLabel.text = "‹";
        if (tutorialNextButton != null)
            tutorialNextButton.style.display = showNavigation ? DisplayStyle.Flex : DisplayStyle.None;
        if (tutorialNextButtonLabel != null)
            tutorialNextButtonLabel.text = "›";
    }

    private void CloseTutorialPopup()
    {
        if (!isTutorialPopupOpen)
            return;

        string tutorialId = activeTutorialEntry != null ? activeTutorialEntry.id : string.Empty;
        bool openedFromSettings = activeTutorialOpenedFromSettings;
        if (!openedFromSettings && !string.IsNullOrEmpty(tutorialId))
            MarkTutorialDismissed(tutorialId);

        StopTutorialAnimation();
        if (clayTutorialSheet != null)
        {
            clayTutorialSheet.StopAnimations();
            clayTutorialSheet.RemoveFromHierarchy();
            clayTutorialSheet = null;
        }
        isTutorialPopupOpen = false;
        SetBannerHiddenForOverlay(false);
        activeTutorialOpenedFromSettings = false;
        RefreshTutorialNavigation();

        if (tutorialDialog != null)
        {
            tutorialDialog.style.opacity = 1f;
            tutorialDialog.style.scale = new StyleScale(new Scale(Vector3.one));
        }

        if (tutorialOverlay != null)
            tutorialOverlay.style.display = DisplayStyle.None;

        activeTutorialEntry = null;
        hasStaticTutorialInstructionText = false;
        if (tutorialStepHintLabel != null)
            tutorialStepHintLabel.text = string.Empty;

        NotifyGameplayActivity();
        FirebaseBootstrap.LogEvent("help_tutorial_close", new Dictionary<string, object>
        {
            { "tutorial_id", string.IsNullOrEmpty(tutorialId) ? "unknown" : tutorialId }
        });
    }

    private void StartTutorialAnimation(HelpTutorialEntryData entry)
    {
        StopTutorialAnimation();
        if (entry == null)
            return;

        string tutorialType = NormalizeTutorialType(entry.tutorialType);
        if (string.Equals(tutorialType, TutorialTypeBasicPath, StringComparison.OrdinalIgnoreCase))
        {
            tutorialAnimationVersion++;
            tutorialAnimationRoutine = StartCoroutine(PlayBasicTutorialAnimationLoop(tutorialAnimationVersion));
        }
        else if (string.Equals(tutorialType, TutorialTypeShortCircuit, StringComparison.OrdinalIgnoreCase))
        {
            tutorialAnimationVersion++;
            tutorialAnimationRoutine = StartCoroutine(PlayShortCircuitTutorialAnimationLoop(tutorialAnimationVersion));
        }
        else if (string.Equals(tutorialType, TutorialTypeCrossBlast, StringComparison.OrdinalIgnoreCase))
        {
            tutorialAnimationVersion++;
            tutorialAnimationRoutine = StartCoroutine(PlayCrossBlastTutorialAnimationLoop(tutorialAnimationVersion));
        }
        else if (string.Equals(tutorialType, TutorialTypeFixedKnot, StringComparison.OrdinalIgnoreCase))
        {
            tutorialAnimationVersion++;
            tutorialAnimationRoutine = StartCoroutine(PlayFixedKnotTutorialAnimationLoop(tutorialAnimationVersion));
        }
        else if (string.Equals(tutorialType, TutorialTypeTwinLink, StringComparison.OrdinalIgnoreCase))
        {
            tutorialAnimationVersion++;
            tutorialAnimationRoutine = StartCoroutine(PlayTwinLinkTutorialAnimationLoop(tutorialAnimationVersion));
        }
        else if (string.Equals(tutorialType, TutorialTypeIgniter, StringComparison.OrdinalIgnoreCase))
        {
            tutorialAnimationVersion++;
            tutorialAnimationRoutine = StartCoroutine(PlayIgniterTutorialAnimationLoop(tutorialAnimationVersion));
        }
        else if (string.Equals(tutorialType, TutorialTypeBlindCurtain, StringComparison.OrdinalIgnoreCase))
        {
            tutorialAnimationVersion++;
            tutorialAnimationRoutine = StartCoroutine(PlayBlindCurtainTutorialAnimationLoop(tutorialAnimationVersion));
        }
        else if (string.Equals(tutorialType, TutorialTypeBlackout, StringComparison.OrdinalIgnoreCase))
        {
            tutorialAnimationVersion++;
            tutorialAnimationRoutine = StartCoroutine(PlayBlackoutTutorialAnimationLoop(tutorialAnimationVersion));
        }
        else if (string.Equals(tutorialType, TutorialTypeCharge, StringComparison.OrdinalIgnoreCase))
        {
            tutorialAnimationVersion++;
            tutorialAnimationRoutine = StartCoroutine(PlayFourPhaseTutorialLoop(tutorialAnimationVersion, ApplyChargeTutorialState, new[] { 3, 4, 5, 1 }));
        }
        else if (string.Equals(tutorialType, TutorialTypePortal, StringComparison.OrdinalIgnoreCase))
        {
            tutorialAnimationVersion++;
            tutorialAnimationRoutine = StartCoroutine(PlayFourPhaseTutorialLoop(tutorialAnimationVersion, ApplyPortalTutorialState, new[] { 3, 4, 5, 1 }));
        }
        else
        {
            tutorialAnimationVersion++;
            tutorialAnimationRoutine = StartCoroutine(PlayBasicTutorialAnimationLoop(tutorialAnimationVersion));
        }
    }

    private static string NormalizeTutorialType(string tutorialType)
    {
        if (string.IsNullOrWhiteSpace(tutorialType))
            return TutorialTypeBasicPath;

        if (string.Equals(tutorialType, TutorialTypeBlackOutAlias, StringComparison.OrdinalIgnoreCase))
            return TutorialTypeBlackout;
        if (string.Equals(tutorialType, TutorialTypeBlackout, StringComparison.OrdinalIgnoreCase))
            return TutorialTypeBlackout;
        if (string.Equals(tutorialType, TutorialTypeShortCircuit, StringComparison.OrdinalIgnoreCase))
            return TutorialTypeShortCircuit;
        if (string.Equals(tutorialType, TutorialTypeCrossBlast, StringComparison.OrdinalIgnoreCase))
            return TutorialTypeCrossBlast;
        if (string.Equals(tutorialType, TutorialTypeFixedKnot, StringComparison.OrdinalIgnoreCase))
            return TutorialTypeFixedKnot;
        if (string.Equals(tutorialType, TutorialTypeTwinLink, StringComparison.OrdinalIgnoreCase))
            return TutorialTypeTwinLink;
        if (string.Equals(tutorialType, TutorialTypeIgniter, StringComparison.OrdinalIgnoreCase))
            return TutorialTypeIgniter;
        if (string.Equals(tutorialType, TutorialTypeBlindCurtain, StringComparison.OrdinalIgnoreCase))
            return TutorialTypeBlindCurtain;
        if (string.Equals(tutorialType, TutorialTypeCharge, StringComparison.OrdinalIgnoreCase))
            return TutorialTypeCharge;
        if (string.Equals(tutorialType, TutorialTypePortal, StringComparison.OrdinalIgnoreCase))
            return TutorialTypePortal;
        if (string.Equals(tutorialType, TutorialTypeBasicPath, StringComparison.OrdinalIgnoreCase))
            return TutorialTypeBasicPath;

        return TutorialTypeBasicPath;
    }

    private static bool IsSpecialTutorialType(string tutorialType)
    {
        string normalized = NormalizeTutorialType(tutorialType);
        return string.Equals(normalized, TutorialTypeCrossBlast, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normalized, TutorialTypeFixedKnot, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normalized, TutorialTypeTwinLink, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normalized, TutorialTypeIgniter, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normalized, TutorialTypeBlindCurtain, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normalized, TutorialTypeBlackout, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normalized, TutorialTypeCharge, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normalized, TutorialTypePortal, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsBasicTutorialEntry(HelpTutorialEntryData entry)
    {
        if (entry == null)
            return false;
        return string.Equals(NormalizeTutorialType(entry.tutorialType), TutorialTypeBasicPath, StringComparison.OrdinalIgnoreCase);
    }

    private void StopTutorialAnimation()
    {
        tutorialAnimationVersion++;
        if (tutorialAnimationRoutine != null)
        {
            StopCoroutine(tutorialAnimationRoutine);
            tutorialAnimationRoutine = null;
        }
    }

    private IEnumerator PlayBasicTutorialAnimationLoop(int animationVersion)
    {
        WaitForSecondsRealtime introWait = new WaitForSecondsRealtime(0.55f);
        WaitForSecondsRealtime stepWait = new WaitForSecondsRealtime(0.72f);
        WaitForSecondsRealtime cycleWait = new WaitForSecondsRealtime(1f);

        while (isTutorialPopupOpen && animationVersion == tutorialAnimationVersion)
        {
            ApplyBasicTutorialStepState(1, 2, 1, T("tutorial_step_start"), trailPhase: 0);
            SetTutorialHandPosition(0, instant: true);
            yield return introWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            SetTutorialHandPosition(1, instant: false);
            ApplyBasicTutorialStepState(0, 2, 1, T("tutorial_step_left"), pulseLeft: true, trailPhase: 1);
            yield return stepWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            SetTutorialHandPosition(2, instant: false);
            ApplyBasicTutorialStepState(0, 1, 1, T("tutorial_step_center"), pulseCenter: true, trailPhase: 2);
            yield return stepWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            SetTutorialHandPosition(1, instant: false);
            ApplyBasicTutorialStepState(0, 1, 0, T("tutorial_step_right"), pulseRight: true, trailPhase: 3);
            yield return stepWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            ApplyBasicTutorialStepState(0, 0, 0, T("tutorial_step_clear"), pulseCenter: true, trailPhase: 4);
            yield return cycleWait;
        }

        tutorialAnimationRoutine = null;
    }

    private IEnumerator PlayShortCircuitTutorialAnimationLoop(int animationVersion)
    {
        WaitForSecondsRealtime introWait = new WaitForSecondsRealtime(0.62f);
        WaitForSecondsRealtime stepWait = new WaitForSecondsRealtime(0.76f);
        WaitForSecondsRealtime cycleWait = new WaitForSecondsRealtime(1.05f);

        while (isTutorialPopupOpen && animationVersion == tutorialAnimationVersion)
        {
            ApplyShortCircuitTutorialStepState(
                1, 1, 1, 1,
                T("tutorial_short_circuit_hint_intro"),
                pulseBottomLeft: true,
                pulseArrow: true,
                pathPhase: 0);
            SetShortCircuitTutorialHandPosition(0, instant: true);
            yield return introWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            SetShortCircuitTutorialHandPosition(1, instant: false);
            ApplyShortCircuitTutorialStepState(
                1, 1, 0, 1,
                T("tutorial_short_circuit_step_exit"),
                pulseBottomLeft: true,
                pulseBottomRight: true,
                pulseArrow: true,
                pathPhase: 1);
            yield return stepWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            SetShortCircuitTutorialHandPosition(3, instant: false);
            ApplyShortCircuitTutorialStepState(
                1, 1, 0, 1,
                T("tutorial_short_circuit_step_blocked_entry"),
                pulseBottomRight: true,
                pulseArrow: true,
                pathPhase: 2);
            yield return stepWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            SetShortCircuitTutorialHandPosition(2, instant: false);
            ApplyShortCircuitTutorialStepState(
                1, 1, 0, 0,
                T("tutorial_short_circuit_step_follow"),
                pulseTopRight: true,
                pathPhase: 2);
            yield return stepWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            ApplyShortCircuitTutorialStepState(
                1, 1, 0, 0,
                T("tutorial_short_circuit_step_remember"),
                pulseTopRight: true,
                pulseArrow: true,
                pathPhase: 2);
            yield return cycleWait;
        }

        tutorialAnimationRoutine = null;
    }

    private IEnumerator PlayCrossBlastTutorialAnimationLoop(int animationVersion)
    {
        WaitForSecondsRealtime stepWait = new WaitForSecondsRealtime(0.76f);
        WaitForSecondsRealtime cycleWait = new WaitForSecondsRealtime(1.05f);

        while (isTutorialPopupOpen && animationVersion == tutorialAnimationVersion)
        {
            ApplyCrossBlastTutorialState(0);
            SetSpecialTutorialHandToCell(4, instant: true);
            yield return stepWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            ApplyCrossBlastTutorialState(1);
            SetSpecialTutorialHandToCell(4, instant: false);
            yield return stepWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            ApplyCrossBlastTutorialState(2);
            SetSpecialTutorialHandToCell(5, instant: false);
            yield return stepWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            ApplyCrossBlastTutorialState(3);
            yield return cycleWait;
        }

        tutorialAnimationRoutine = null;
    }

    private IEnumerator PlayFixedKnotTutorialAnimationLoop(int animationVersion)
    {
        WaitForSecondsRealtime stepWait = new WaitForSecondsRealtime(0.76f);
        WaitForSecondsRealtime cycleWait = new WaitForSecondsRealtime(1.05f);

        while (isTutorialPopupOpen && animationVersion == tutorialAnimationVersion)
        {
            ApplyFixedKnotTutorialState(0);
            SetSpecialTutorialHandToCell(3, instant: true);
            yield return stepWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            ApplyFixedKnotTutorialState(1);
            SetSpecialTutorialHandToCell(4, instant: false);
            yield return stepWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            ApplyFixedKnotTutorialState(2);
            SetSpecialTutorialHandToCell(5, instant: false);
            yield return stepWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            ApplyFixedKnotTutorialState(3);
            yield return cycleWait;
        }

        tutorialAnimationRoutine = null;
    }

    private IEnumerator PlayTwinLinkTutorialAnimationLoop(int animationVersion)
    {
        WaitForSecondsRealtime stepWait = new WaitForSecondsRealtime(0.76f);
        WaitForSecondsRealtime cycleWait = new WaitForSecondsRealtime(1.05f);

        while (isTutorialPopupOpen && animationVersion == tutorialAnimationVersion)
        {
            ApplyTwinLinkTutorialState(0);
            SetSpecialTutorialHandToCell(3, instant: true);
            yield return stepWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            ApplyTwinLinkTutorialState(1);
            SetSpecialTutorialHandToCell(4, instant: false);
            yield return cycleWait;
        }

        tutorialAnimationRoutine = null;
    }

    private IEnumerator PlayIgniterTutorialAnimationLoop(int animationVersion)
    {
        WaitForSecondsRealtime stepWait = new WaitForSecondsRealtime(0.76f);
        WaitForSecondsRealtime cycleWait = new WaitForSecondsRealtime(1.05f);

        while (isTutorialPopupOpen && animationVersion == tutorialAnimationVersion)
        {
            ApplyIgniterTutorialState(0);
            SetSpecialTutorialHandToCell(3, instant: true);
            yield return stepWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            ApplyIgniterTutorialState(1);
            SetSpecialTutorialHandToCell(4, instant: false);
            yield return stepWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            ApplyIgniterTutorialState(2);
            yield return stepWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            ApplyIgniterTutorialState(3);
            SetSpecialTutorialHandToCell(5, instant: false);
            yield return cycleWait;
        }

        tutorialAnimationRoutine = null;
    }

    private IEnumerator PlayBlindCurtainTutorialAnimationLoop(int animationVersion)
    {
        WaitForSecondsRealtime stepWait = new WaitForSecondsRealtime(0.76f);
        WaitForSecondsRealtime cycleWait = new WaitForSecondsRealtime(1.05f);

        while (isTutorialPopupOpen && animationVersion == tutorialAnimationVersion)
        {
            ApplyBlindCurtainTutorialState(0);
            SetSpecialTutorialHandToCell(3, instant: true);
            yield return stepWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            ApplyBlindCurtainTutorialState(1);
            SetSpecialTutorialHandToCell(4, instant: false);
            yield return stepWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            ApplyBlindCurtainTutorialState(2);
            SetSpecialTutorialHandToCell(5, instant: false);
            yield return cycleWait;
        }

        tutorialAnimationRoutine = null;
    }

    private IEnumerator PlayBlackoutTutorialAnimationLoop(int animationVersion)
    {
        WaitForSecondsRealtime stepWait = new WaitForSecondsRealtime(0.76f);
        WaitForSecondsRealtime cycleWait = new WaitForSecondsRealtime(1.05f);

        while (isTutorialPopupOpen && animationVersion == tutorialAnimationVersion)
        {
            ApplyBlackoutTutorialState(0);
            SetSpecialTutorialHandToCell(3, instant: true);
            yield return stepWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            ApplyBlackoutTutorialState(1);
            SetSpecialTutorialHandToCell(4, instant: false);
            yield return stepWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            ApplyBlackoutTutorialState(2);
            yield return stepWait;

            if (!IsTutorialAnimationActive(animationVersion))
                yield break;
            ApplyBlackoutTutorialState(3);
            yield return cycleWait;
        }

        tutorialAnimationRoutine = null;
    }

    private bool IsTutorialAnimationActive(int animationVersion)
    {
        return isTutorialPopupOpen && animationVersion == tutorialAnimationVersion;
    }

    private void ApplyBasicTutorialStepState(
        int leftCount,
        int centerCount,
        int rightCount,
        string hint,
        bool pulseLeft = false,
        bool pulseCenter = false,
        bool pulseRight = false,
        int trailPhase = 0)
    {
        ApplyBasicTutorialTileState(tutorialTileLeft, tutorialTileLeftCount, leftCount, pulseLeft);
        ApplyBasicTutorialTileState(tutorialTileCenter, tutorialTileCenterCount, centerCount, pulseCenter);
        ApplyBasicTutorialTileState(tutorialTileRight, tutorialTileRightCount, rightCount, pulseRight);
        ApplyBasicTutorialTrailState(trailPhase);

        SetTutorialStepHint(hint);
    }

    private void ApplyShortCircuitTutorialStepState(
        int topLeftCount,
        int topRightCount,
        int bottomLeftCount,
        int bottomRightCount,
        string hint,
        bool pulseTopLeft = false,
        bool pulseTopRight = false,
        bool pulseBottomLeft = false,
        bool pulseBottomRight = false,
        bool pulseArrow = false,
        int pathPhase = 0,
        bool showBlockedEntry = false)
    {
        ApplyTutorialTileState(tutorialShortTileTopLeft, tutorialShortTileTopLeftCount, topLeftCount, pulseTopLeft);
        ApplyTutorialTileState(tutorialShortTileTopRight, tutorialShortTileTopRightCount, topRightCount, pulseTopRight);
        ApplyShortCircuitTileState(tutorialShortTileBottomLeft, tutorialShortTileBottomLeftCount, bottomLeftCount, pulseBottomLeft, pulseArrow);
        ApplyTutorialTileState(tutorialShortTileBottomRight, tutorialShortTileBottomRightCount, bottomRightCount, pulseBottomRight);
        ApplyShortCircuitTutorialPathState(pathPhase, showBlockedEntry);

        SetTutorialStepHint(hint);
    }

    private void ApplyShortCircuitTutorialPathState(int pathPhase, bool showBlockedEntry)
    {
        UpdateShortCircuitTutorialGeometry();

        bool exitActive = pathPhase >= 1;
        ApplyShortCircuitExitTrail(tutorialShortCircuitExitTrail, exitActive, pathPhase == 1);
        ApplyShortCircuitBlockedEntry(showBlockedEntry);
    }

    private void ApplyShortCircuitBlockedEntry(bool showBlockedEntry)
    {
        if (tutorialShortCircuitBlockedEntry == null)
            return;

        tutorialShortCircuitBlockedEntry.style.opacity = showBlockedEntry ? 1f : 0f;
        tutorialShortCircuitBlockedEntry.style.scale = new StyleScale(
            new Scale(showBlockedEntry ? new Vector3(1.08f, 1.08f, 1f) : Vector3.one));

        if (tutorialShortCircuitBlockedEntryLabel != null)
            tutorialShortCircuitBlockedEntryLabel.style.opacity = showBlockedEntry ? 1f : 0f;
    }

    private static void ApplyShortCircuitExitTrail(VisualElement trail, bool active, bool pulse)
    {
        if (trail == null)
            return;

        trail.style.opacity = active ? 0.9f : 0.16f;
        trail.style.backgroundColor = active
            ? new StyleColor(new Color(1f, 0.72f, 0.31f, 0.32f))
            : new StyleColor(new Color(0.45f, 0.32f, 0.18f, 0.12f));
        SetElementBorderColor(trail, active
            ? new Color(1f, 0.92f, 0.64f, 0.92f)
            : new Color(0.68f, 0.54f, 0.36f, 0.36f));

        if (pulse)
        {
            trail.style.scale = new StyleScale(new Scale(new Vector3(1f, 1.45f, 1f)));
            trail.schedule.Execute(() =>
            {
                trail.style.scale = new StyleScale(new Scale(Vector3.one));
            }).StartingIn(150);
        }
        else
        {
            trail.style.scale = new StyleScale(new Scale(Vector3.one));
        }
    }

    private void ApplyCrossBlastTutorialState(int phase)
    {
        ResetSpecialTutorialBoard();

        bool exploded = phase >= 2;
        SetSpecialCell(1, exploded ? "1" : "2", null, string.Empty, active: true);
        SetSpecialCell(3, exploded ? "1" : "2", null, string.Empty, active: true);
        SetSpecialCell(4, exploded ? "0" : "1", CrossBlastSpriteResourcePath, "tutorial-special-cell-cross", active: true, pulse: phase == 1);
        SetSpecialCell(5, "2", null, string.Empty, active: true, pulse: phase == 2);
        SetSpecialCell(7, exploded ? "1" : "2", null, string.Empty, active: true);

        if (phase >= 1)
        {
            ShowSpecialLineBetween(tutorialSpecialBeamHorizontal, 3, 5, new Color(0.55f, 1f, 1f, 0.95f), pulse: phase == 1);
            ShowSpecialLineBetween(tutorialSpecialBeamVertical, 1, 7, new Color(0.55f, 1f, 1f, 0.95f), pulse: phase == 1);
            ShowSpecialPulseAtCell(tutorialSpecialPulse, 4, new Color(0.55f, 1f, 1f, 0.92f), phase == 1);
        }

        if (phase >= 2)
            ShowSpecialLineBetween(tutorialSpecialTrailA, 4, 5, new Color(0.94f, 1f, 0.64f, 0.92f), pulse: phase == 2);

        string hintKey = phase == 0 ? "tutorial_cross_blast_step_intro" :
            phase == 1 ? "tutorial_cross_blast_step_blast" :
            phase == 2 ? "tutorial_cross_blast_step_adjacent" :
            "tutorial_cross_blast_step_exclude";
        SetSpecialHint(T(hintKey));
    }

    private void ApplyFixedKnotTutorialState(int phase)
    {
        ResetSpecialTutorialBoard();

        SetSpecialCell(3, phase >= 1 ? "0" : "1", null, string.Empty, active: true, pulse: phase == 0);
        SetSpecialCell(4, phase >= 2 ? "0" : "1", null, string.Empty, active: true, pulse: phase == 1);

        string fixedCount = phase == 0 ? "3" : phase == 1 ? "2" : phase == 2 ? "1" : "0";
        SetSpecialCell(5, fixedCount, FixedKnotSpriteResourcePath, "tutorial-special-cell-fixed", active: true, pulse: phase == 2, badge: "3");

        if (phase >= 1)
            ShowSpecialLineBetween(tutorialSpecialTrailA, 3, 4, new Color(1f, 0.82f, 0.48f, 0.92f), pulse: phase == 1);
        if (phase >= 2)
            ShowSpecialLineBetween(tutorialSpecialTrailB, 4, 5, new Color(1f, 0.82f, 0.48f, 0.92f), pulse: phase == 2);
        string hintKey = phase == 0 ? "tutorial_fixed_knot_step_intro" :
            phase == 1 ? "tutorial_fixed_knot_step_countdown" :
            phase == 2 ? "tutorial_fixed_knot_step_exact" :
            "tutorial_fixed_knot_step_missed";
        SetSpecialHint(T(hintKey));
    }

    private void ApplyTwinLinkTutorialState(int phase)
    {
        ResetSpecialTutorialBoard();

        string twinCount = phase >= 1 ? "1" : "2";

        SetSpecialCell(3, twinCount, null, "tutorial-special-cell-twin", active: true, pulse: phase == 1, badge: "A");
        SetSpecialCell(5, twinCount, null, "tutorial-special-cell-twin", active: true, pulse: phase == 1, badge: "A");
        SetSpecialCell(4, "1", null, string.Empty, active: true, pulse: phase == 1);

        ShowSpecialLineBetween(tutorialSpecialPairLine, 3, 5, new Color(0.72f, 0.48f, 1f, 0.96f), pulse: phase == 1);
        if (phase >= 1)
            ShowSpecialLineBetween(tutorialSpecialTrailA, 3, 4, new Color(0.72f, 0.48f, 1f, 0.76f), pulse: phase == 1);

        string hintKey = phase == 0 ? "tutorial_twin_link_step_intro" :
            "tutorial_twin_link_step_pair";
        SetSpecialHint(T(hintKey));
    }

    private void ApplyIgniterTutorialState(int phase)
    {
        ResetSpecialTutorialBoard();

        SetSpecialCell(3, phase >= 1 ? "0" : "1", null, string.Empty, active: true);
        SetSpecialCell(4, "1", IgniterSpriteResourcePath, "tutorial-special-cell-igniter", active: true, pulse: phase == 1);
        SetSpecialCell(1, phase >= 2 ? "1" : string.Empty, null, string.Empty, active: phase >= 2, pulse: phase == 2, hidden: phase < 2);
        SetSpecialCell(5, phase >= 2 ? "1" : string.Empty, null, string.Empty, active: phase >= 2, pulse: phase == 2, hidden: phase < 2);

        if (phase >= 1)
            ShowSpecialPulseAtCell(tutorialSpecialPulse, 4, new Color(1f, 0.66f, 0.26f, 0.94f), phase == 1);
        if (phase >= 2)
        {
            ShowSpecialLineBetween(tutorialSpecialTrailA, 4, 1, new Color(1f, 0.66f, 0.26f, 0.82f), pulse: phase == 2);
            ShowSpecialLineBetween(tutorialSpecialTrailB, 4, 5, new Color(1f, 0.66f, 0.26f, 0.82f), pulse: phase == 2);
            ShowSpecialPulseAtCell(tutorialSpecialRevealPulseA, 1, new Color(1f, 0.72f, 0.34f, 0.86f), phase == 2);
            ShowSpecialPulseAtCell(tutorialSpecialRevealPulseB, 5, new Color(1f, 0.72f, 0.34f, 0.86f), phase == 2);
        }

        string hintKey = phase == 0 ? "tutorial_igniter_step_intro" :
            phase == 1 ? "tutorial_igniter_step_trigger" :
            phase == 2 ? "tutorial_igniter_step_reveal" :
            "tutorial_igniter_step_continue";
        SetSpecialHint(T(hintKey));
    }

    private void ApplyBlindCurtainTutorialState(int phase)
    {
        ResetSpecialTutorialBoard();

        SetSpecialCell(3, phase >= 1 ? "0" : "1", null, string.Empty, active: true);
        SetSpecialCell(4, "?", BlindCurtainSpriteResourcePath, "tutorial-special-cell-blind", active: phase < 2, pulse: phase == 1);
        SetSpecialCell(5, "1", null, string.Empty, active: true, pulse: phase == 2);

        if (phase >= 1)
            ShowSpecialLineBetween(tutorialSpecialTrailA, 3, 4, new Color(0.75f, 0.9f, 1f, 0.82f), pulse: phase == 1);
        if (phase >= 2)
            ShowSpecialLineBetween(tutorialSpecialTrailB, 4, 5, new Color(0.75f, 0.9f, 1f, 0.82f), pulse: phase == 2);

        string hintKey = phase == 0 ? "tutorial_blind_curtain_step_intro" :
            phase == 1 ? "tutorial_blind_curtain_step_unknown" :
            "tutorial_blind_curtain_step_normal";
        SetSpecialHint(T(hintKey));
    }

    // ===== 충전 튜토리얼 =====

    private IEnumerator PlayFourPhaseTutorialLoop(int animationVersion, Action<int> applyState, int[] handCells)
    {
        WaitForSecondsRealtime stepWait = new WaitForSecondsRealtime(0.8f);
        WaitForSecondsRealtime cycleWait = new WaitForSecondsRealtime(1.1f);
        while (isTutorialPopupOpen && animationVersion == tutorialAnimationVersion)
        {
            for (int phase = 0; phase < 4; phase++)
            {
                if (!IsTutorialAnimationActive(animationVersion))
                    yield break;
                applyState(phase);
                SetSpecialTutorialHandToCell(handCells[Mathf.Min(phase, handCells.Length - 1)], instant: phase == 0);
                yield return phase == 3 ? cycleWait : stepWait;
            }
        }

        tutorialAnimationRoutine = null;
    }

    /// <summary>충전: 4에서 5로 나가면 들어가는 5를 뺀 이웃(1)이 +1 된다.</summary>
    private void ApplyChargeTutorialState(int phase)
    {
        ResetSpecialTutorialBoard();

        SetSpecialCell(3, phase >= 1 ? "0" : "1", null, string.Empty, active: true);
        SetSpecialCell(4, phase >= 2 ? "0" : "1", null, string.Empty, active: true, pulse: phase == 1, badge: "+");
        SetSpecialCell(5, "1", null, string.Empty, active: true, pulse: phase == 2);
        SetSpecialCell(1, phase >= 2 ? "2" : "1", null, string.Empty, active: true, pulse: phase == 2);

        Color trail = new Color(0.75f, 0.9f, 1f, 0.82f);
        Color charge = new Color(0.5f, 1f, 0.66f, 0.9f);
        if (phase >= 1)
            ShowSpecialLineBetween(tutorialSpecialTrailA, 3, 4, trail, pulse: phase == 1);
        if (phase >= 2)
        {
            ShowSpecialLineBetween(tutorialSpecialTrailB, 4, 5, trail, pulse: phase == 2);
            ShowSpecialLineBetween(tutorialSpecialTrailC, 4, 1, charge, pulse: phase == 2);
            ShowSpecialPulseAtCell(tutorialSpecialRevealPulseA, 1, charge, phase == 2);
        }

        string hintKey = phase == 0 ? "tutorial_charge_step_intro" :
            phase == 1 ? "tutorial_charge_step_enter" :
            phase == 2 ? "tutorial_charge_step_charge" :
            "tutorial_charge_step_return";
        SetSpecialHint(T(hintKey));
    }

    /// <summary>포탈: 1-1을 지운 뒤 마지막으로 포탈(◎)에 들어가면 새 판이 나온다.</summary>
    private void ApplyPortalTutorialState(int phase)
    {
        ResetSpecialTutorialBoard();

        Color trail = new Color(0.75f, 0.9f, 1f, 0.82f);
        Color portal = PortalTile.PortalColor;
        if (phase < 3)
        {
            SetSpecialCell(3, phase >= 1 ? "0" : "1", null, string.Empty, active: true);
            SetSpecialCell(4, phase >= 2 ? "0" : "1", null, string.Empty, active: true, pulse: phase == 1);
            SetSpecialCell(5, "1", null, string.Empty, active: phase >= 1, pulse: phase == 2, badge: "◎");
            if (phase >= 1)
                ShowSpecialLineBetween(tutorialSpecialTrailA, 3, 4, trail, pulse: phase == 1);
            if (phase >= 2)
            {
                ShowSpecialLineBetween(tutorialSpecialTrailB, 4, 5, portal, pulse: true);
                ShowSpecialPulseAtCell(tutorialSpecialRevealPulseA, 5, portal, true);
            }
        }
        else
        {
            SetSpecialCell(0, "2", null, string.Empty, active: true, pulse: true);
            SetSpecialCell(1, "1", null, string.Empty, active: true, pulse: true);
            SetSpecialCell(2, "1", null, string.Empty, active: true, pulse: true);
            SetSpecialCell(4, "1", null, string.Empty, active: true, pulse: true);
        }

        string hintKey = phase == 0 ? "tutorial_portal_step_intro" :
            phase == 1 ? "tutorial_portal_step_clear" :
            phase == 2 ? "tutorial_portal_step_enter" :
            "tutorial_portal_step_phase2";
        SetSpecialHint(T(hintKey));
    }

    private void ApplyBlackoutTutorialState(int phase)
    {
        ResetSpecialTutorialBoard();

        for (int i = 0; i < TutorialSpecialCellCount; i++)
        {
            bool center = i == 4;
            bool question = phase >= 2 || center;
            string text = question ? "?" : ((i % 3) + 1).ToString();
            string theme = center || phase >= 2 ? "tutorial-special-cell-blackout" : string.Empty;
            string sprite = null;
            SetSpecialCell(i, text, sprite, theme, active: true, pulse: center && phase == 1);
        }

        string hintKey = phase == 0 ? "tutorial_blackout_step_intro" :
            phase == 1 ? "tutorial_blackout_step_trigger" :
            phase == 2 ? "tutorial_blackout_step_flip" :
            "tutorial_blackout_step_memory";
        SetSpecialHint(T(hintKey));
    }

    private void ResetSpecialTutorialBoard()
    {
        for (int i = 0; i < TutorialSpecialCellCount; i++)
        {
            VisualElement cell = tutorialSpecialCells[i];
            if (cell != null)
            {
                foreach (string themeClass in TutorialSpecialCellThemeClasses)
                    cell.RemoveFromClassList(themeClass);
                cell.style.opacity = 0.16f;
                cell.style.scale = new StyleScale(new Scale(Vector3.one));
                cell.style.backgroundColor = new StyleColor(new Color(0.04f, 0.1f, 0.14f, 0.5f));
                SetElementBorderColor(cell, new Color(0.38f, 0.58f, 0.68f, 0.32f));
            }

            if (tutorialSpecialSprites[i] != null)
            {
                tutorialSpecialSprites[i].image = null;
                tutorialSpecialSprites[i].style.opacity = 0f;
                tutorialSpecialSprites[i].style.scale = new StyleScale(new Scale(Vector3.one));
                tutorialSpecialSprites[i].style.rotate = new StyleRotate(new Rotate(0f));
            }

            if (tutorialSpecialCounts[i] != null)
            {
                tutorialSpecialCounts[i].text = string.Empty;
                tutorialSpecialCounts[i].style.opacity = 1f;
                tutorialSpecialCounts[i].style.color = new StyleColor(new Color(0.86f, 0.98f, 1f, 0.34f));
            }

            if (tutorialSpecialBadges[i] != null)
            {
                tutorialSpecialBadges[i].text = string.Empty;
                tutorialSpecialBadges[i].style.opacity = 0f;
            }
        }

        ResetSpecialEffect(tutorialSpecialTrailA);
        ResetSpecialEffect(tutorialSpecialTrailB);
        ResetSpecialEffect(tutorialSpecialTrailC);
        ResetSpecialEffect(tutorialSpecialBeamHorizontal);
        ResetSpecialEffect(tutorialSpecialBeamVertical);
        ResetSpecialEffect(tutorialSpecialPairLine);
        ResetSpecialEffect(tutorialSpecialPulse);
        ResetSpecialEffect(tutorialSpecialRevealPulseA);
        ResetSpecialEffect(tutorialSpecialRevealPulseB);
        ResetSpecialEffect(tutorialSpecialBlockedMarker);

        if (tutorialSpecialBlockedLabel != null)
            tutorialSpecialBlockedLabel.style.opacity = 0f;
        if (tutorialSpecialHandImage != null)
        {
            tutorialSpecialHandImage.style.opacity = 0f;
            tutorialSpecialHandImage.style.scale = new StyleScale(new Scale(Vector3.one));
        }
    }

    private static void ResetSpecialEffect(VisualElement element)
    {
        if (element == null)
            return;

        element.style.opacity = 0f;
        element.style.scale = new StyleScale(new Scale(Vector3.one));
        element.style.rotate = new StyleRotate(new Rotate(0f));
    }

    private void SetSpecialCell(
        int index,
        string countText,
        string spritePath,
        string themeClass,
        bool active,
        bool pulse = false,
        string badge = "",
        bool hidden = false)
    {
        if (index < 0 || index >= TutorialSpecialCellCount)
            return;

        VisualElement cell = tutorialSpecialCells[index];
        if (cell != null)
        {
            if (!string.IsNullOrEmpty(themeClass))
                cell.AddToClassList(themeClass);
            if (hidden)
                cell.AddToClassList("tutorial-special-cell-hidden");

            ApplySpecialCellTheme(cell, themeClass, active, hidden);
            cell.style.opacity = hidden ? 0.24f : active ? 1f : 0.36f;
            if (pulse)
            {
                cell.style.scale = new StyleScale(new Scale(new Vector3(1.13f, 1.13f, 1f)));
                cell.schedule.Execute(() =>
                {
                    cell.style.scale = new StyleScale(new Scale(Vector3.one));
                }).StartingIn(140);
            }
        }

        Label countLabel = tutorialSpecialCounts[index];
        if (countLabel != null)
        {
            countLabel.text = countText ?? string.Empty;
            countLabel.style.opacity = string.IsNullOrEmpty(countLabel.text) ? 0f : 1f;
            countLabel.style.color = new StyleColor(countLabel.text == "?"
                ? new Color(0.92f, 0.97f, 1f, 0.72f)
                : new Color(0.86f, 0.98f, 1f, active ? 0.36f : 0.18f));
        }

        Label badgeLabel = tutorialSpecialBadges[index];
        if (badgeLabel != null)
        {
            badgeLabel.text = badge ?? string.Empty;
            badgeLabel.style.opacity = string.IsNullOrEmpty(badgeLabel.text) ? 0f : 1f;
        }

        Image spriteImage = tutorialSpecialSprites[index];
        if (spriteImage != null)
        {
            Sprite sprite = LoadTutorialSprite(spritePath);
            if (sprite != null)
            {
                spriteImage.image = sprite.texture;
                spriteImage.scaleMode = ScaleMode.ScaleToFit;
                spriteImage.style.overflow = Overflow.Visible;
                spriteImage.uv = new Rect(0f, 0f, 1f, 1f);
                spriteImage.style.opacity = active ? 0.94f : 0.28f;
                if (VisualTheme.IsSoftClay)
                    ApplyClayTutorialIconLayout(spriteImage);
            }
            else
            {
                spriteImage.image = null;
                spriteImage.style.opacity = 0f;
            }
        }
    }

    private static void ApplySpecialCellTheme(VisualElement cell, string themeClass, bool active, bool hidden)
    {
        if (cell == null)
            return;
        if (VisualTheme.IsSoftClay)
        {
            // 점토 테마: 특수 칸도 게임과 같은 점토 타일(모래색) + 모서리 아이콘. 꺼진 칸은 음각 자리.
            cell.AddToClassList("clay-keep");
            Color slot = VisualTheme.SlotTint;
            slot.a = 0.14f;
            cell.style.backgroundColor = hidden ? slot : (active ? VisualTheme.ClayColorForCount(1) : slot);
            Color edge = new Color(0f, 0f, 0f, 0f);
            cell.style.borderLeftColor = edge;
            cell.style.borderRightColor = edge;
            cell.style.borderTopColor = edge;
            cell.style.borderBottomColor = edge;
            return;
        }

        Color backgroundColor = new Color(0.1f, 0.22f, 0.29f, 0.8f);
        Color borderColor = new Color(0.6f, 0.9f, 1f, 0.84f);

        if (hidden)
        {
            backgroundColor = new Color(0.02f, 0.04f, 0.07f, 0.88f);
            borderColor = new Color(0.16f, 0.22f, 0.3f, 0.72f);
        }
        else
        {
            switch (themeClass)
            {
                case "tutorial-special-cell-cross":
                    backgroundColor = new Color(0.05f, 0.29f, 0.34f, 0.82f);
                    borderColor = new Color(0.36f, 0.96f, 1f, 0.96f);
                    break;
                case "tutorial-special-cell-fixed":
                    backgroundColor = new Color(0.32f, 0.09f, 0.12f, 0.82f);
                    borderColor = new Color(1f, 0.48f, 0.48f, 0.96f);
                    break;
                case "tutorial-special-cell-twin":
                    backgroundColor = new Color(0.22f, 0.11f, 0.4f, 0.82f);
                    borderColor = new Color(0.72f, 0.52f, 1f, 0.98f);
                    break;
                case "tutorial-special-cell-igniter":
                    backgroundColor = new Color(0.36f, 0.18f, 0.04f, 0.84f);
                    borderColor = new Color(1f, 0.78f, 0.22f, 0.98f);
                    break;
                case "tutorial-special-cell-blind":
                    backgroundColor = new Color(0.03f, 0.09f, 0.14f, 0.9f);
                    borderColor = new Color(0.6f, 0.78f, 0.92f, 0.92f);
                    break;
                case "tutorial-special-cell-blackout":
                    backgroundColor = new Color(0.01f, 0.015f, 0.025f, 0.94f);
                    borderColor = new Color(0.8f, 0.85f, 1f, 0.8f);
                    break;
            }

            if (!active)
            {
                backgroundColor.a *= 0.55f;
                borderColor.a *= 0.55f;
            }
        }

        cell.style.backgroundColor = new StyleColor(backgroundColor);
        SetElementBorderColor(cell, borderColor);
    }

    /// <summary>점토 테마: 튜토리얼의 네온 타일 그림 대신 게임과 같은 모서리 아이콘을 쓴다.</summary>
    private static bool TryGetClayTutorialIcon(string resourcePath, out VisualTheme.Icon icon)
    {
        switch (resourcePath)
        {
            case CrossBlastSpriteResourcePath: icon = VisualTheme.Icon.Burst; return true;
            case FixedKnotSpriteResourcePath: icon = VisualTheme.Icon.Lock; return true;
            case IgniterSpriteResourcePath: icon = VisualTheme.Icon.Bolt; return true;
            case BlindCurtainSpriteResourcePath: icon = VisualTheme.Icon.EyeOff; return true;
            case "Sprites/short_circuit_tile": icon = VisualTheme.Icon.Arrow; return true;
            case "Sprites/black_out_tile": icon = VisualTheme.Icon.Moon; return true;
            default: icon = VisualTheme.Icon.Dot; return false;
        }
    }

    /// <summary>점토 테마: 튜토리얼 칸 안 아이콘을 오른쪽 위 작은 잉크색 아이콘으로 놓는다(게임 타일과 같은 자리).</summary>
    private static void ApplyClayTutorialIconLayout(Image image)
    {
        if (image == null)
            return;
        image.style.position = Position.Absolute;
        image.style.right = Length.Percent(7);
        image.style.top = Length.Percent(7);
        image.style.left = StyleKeyword.Auto;
        image.style.bottom = StyleKeyword.Auto;
        image.style.width = Length.Percent(30);
        image.style.height = Length.Percent(30);
        image.tintColor = VisualTheme.Ink;
    }

    private Sprite LoadTutorialSprite(string resourcePath)
    {
        if (string.IsNullOrEmpty(resourcePath))
            return null;

        if (tutorialSpriteCache.TryGetValue(resourcePath, out Sprite cachedSprite))
            return cachedSprite;
        if (VisualTheme.IsSoftClay && TryGetClayTutorialIcon(resourcePath, out VisualTheme.Icon clayIcon))
        {
            Sprite icon = VisualTheme.IconSprite(clayIcon);
            tutorialSpriteCache[resourcePath] = icon;
            return icon;
        }

        Sprite sprite = Resources.Load<Sprite>(resourcePath);
        if (sprite == null)
            Debug.LogWarning($"[GameMainUIController] Resources/{resourcePath} 도움말 스프라이트를 찾을 수 없습니다.");

        tutorialSpriteCache[resourcePath] = sprite;
        return sprite;
    }

    private void SetSpecialHint(string hint)
    {
        SetTutorialStepHint(hint);
    }

    private void SetTutorialStepHint(string hint)
    {
        if (tutorialStepHintLabel != null && !hasStaticTutorialInstructionText)
            tutorialStepHintLabel.text = hint;
    }

    private void ShowSpecialBlockedMarkerAtCell(int cellIndex)
    {
        PositionSpecialElementAtCell(tutorialSpecialBlockedMarker, cellIndex, TutorialSpecialMarkerSize, TutorialSpecialMarkerSize);
        if (tutorialSpecialBlockedMarker != null)
        {
            tutorialSpecialBlockedMarker.style.opacity = 1f;
            tutorialSpecialBlockedMarker.style.scale = new StyleScale(new Scale(new Vector3(1.08f, 1.08f, 1f)));
        }
        if (tutorialSpecialBlockedLabel != null)
            tutorialSpecialBlockedLabel.style.opacity = 1f;
    }

    private void ShowSpecialPulseAtCell(VisualElement pulseElement, int cellIndex, Color color, bool pulse)
    {
        PositionSpecialElementAtCell(pulseElement, cellIndex, TutorialSpecialPulseSize, TutorialSpecialPulseSize);
        if (pulseElement == null)
            return;

        pulseElement.style.opacity = 0.9f;
        pulseElement.style.backgroundColor = new StyleColor(new Color(color.r, color.g, color.b, 0.14f));
        SetElementBorderColor(pulseElement, color);
        pulseElement.style.scale = new StyleScale(new Scale(pulse ? new Vector3(1.24f, 1.24f, 1f) : Vector3.one));
    }

    private void ShowSpecialLineBetween(VisualElement line, int fromCellIndex, int toCellIndex, Color color, bool pulse)
    {
        PositionSpecialLineBetween(line, fromCellIndex, toCellIndex);
        if (line == null)
            return;

        line.style.opacity = 0.88f;
        line.style.backgroundColor = new StyleColor(new Color(color.r, color.g, color.b, 0.22f));
        SetElementBorderColor(line, color);
        line.style.scale = new StyleScale(new Scale(pulse ? new Vector3(1f, 1.35f, 1f) : Vector3.one));
    }

    private void PositionSpecialLineBetween(VisualElement line, int fromCellIndex, int toCellIndex)
    {
        if (line == null || !TryGetSpecialCellBounds(fromCellIndex, out Rect fromBounds) || !TryGetSpecialCellBounds(toCellIndex, out Rect toBounds) || tutorialSpecialDemoBoard == null)
            return;

        Rect boardBounds = tutorialSpecialDemoBoard.worldBound;
        if (boardBounds.width <= 0f || boardBounds.height <= 0f)
            return;

        Vector2 fromCenter = fromBounds.center;
        Vector2 toCenter = toBounds.center;
        bool horizontal = Mathf.Abs(toCenter.x - fromCenter.x) >= Mathf.Abs(toCenter.y - fromCenter.y);

        if (horizontal)
        {
            float left = Mathf.Min(fromCenter.x, toCenter.x) - boardBounds.x;
            float top = ((fromCenter.y + toCenter.y) * 0.5f) - boardBounds.y - TutorialSpecialLineThickness * 0.5f;
            line.style.left = Mathf.Clamp(left, 0f, Mathf.Max(0f, boardBounds.width));
            line.style.top = Mathf.Clamp(top, 0f, Mathf.Max(0f, boardBounds.height - TutorialSpecialLineThickness));
            line.style.width = Mathf.Abs(toCenter.x - fromCenter.x);
            line.style.height = TutorialSpecialLineThickness;
        }
        else
        {
            float left = ((fromCenter.x + toCenter.x) * 0.5f) - boardBounds.x - TutorialSpecialLineThickness * 0.5f;
            float top = Mathf.Min(fromCenter.y, toCenter.y) - boardBounds.y;
            line.style.left = Mathf.Clamp(left, 0f, Mathf.Max(0f, boardBounds.width - TutorialSpecialLineThickness));
            line.style.top = Mathf.Clamp(top, 0f, Mathf.Max(0f, boardBounds.height));
            line.style.width = TutorialSpecialLineThickness;
            line.style.height = Mathf.Abs(toCenter.y - fromCenter.y);
        }
    }

    private void PositionSpecialElementAtCell(VisualElement element, int cellIndex, float width, float height)
    {
        if (element == null || !TryGetSpecialCellBounds(cellIndex, out Rect cellBounds) || tutorialSpecialDemoBoard == null)
            return;

        Rect boardBounds = tutorialSpecialDemoBoard.worldBound;
        if (boardBounds.width <= 0f || boardBounds.height <= 0f)
            return;

        element.style.left = Mathf.Clamp(cellBounds.center.x - boardBounds.x - width * 0.5f, 0f, Mathf.Max(0f, boardBounds.width - width));
        element.style.top = Mathf.Clamp(cellBounds.center.y - boardBounds.y - height * 0.5f, 0f, Mathf.Max(0f, boardBounds.height - height));
        element.style.width = width;
        element.style.height = height;
    }

    private bool TryGetSpecialCellBounds(int cellIndex, out Rect bounds)
    {
        bounds = default(Rect);
        if (cellIndex < 0 || cellIndex >= TutorialSpecialCellCount)
            return false;

        VisualElement cell = tutorialSpecialCells[cellIndex];
        if (cell == null || cell.panel == null)
            return false;

        bounds = cell.worldBound;
        return bounds.width > 0f && bounds.height > 0f;
    }

    private void SetSpecialTutorialHandToCell(int cellIndex, bool instant)
    {
        if (tutorialSpecialHandImage == null)
            return;

        if (TrySetSpecialTutorialHandToCell(cellIndex, instant))
            return;

        int col = Mathf.Clamp(cellIndex % 3, 0, 2);
        int row = Mathf.Clamp(cellIndex / 3, 0, 2);
        tutorialSpecialHandImage.style.left = Length.Percent(31f + col * 17f);
        tutorialSpecialHandImage.style.top = 38f + row * 96f;
        tutorialSpecialHandImage.style.opacity = 1f;
        tutorialSpecialHandImage.style.scale = new StyleScale(new Scale(instant ? Vector3.one : new Vector3(1.04f, 1.04f, 1f)));

        if (tutorialSpecialDemoBoard != null)
        {
            tutorialSpecialDemoBoard.schedule.Execute(() =>
            {
                TrySetSpecialTutorialHandToCell(cellIndex, instant);
            }).StartingIn(32);
        }
    }

    private bool TrySetSpecialTutorialHandToCell(int cellIndex, bool instant)
    {
        if (tutorialSpecialDemoBoard == null || tutorialSpecialHandImage == null || !TryGetSpecialCellBounds(cellIndex, out Rect cellBounds))
            return false;
        if (tutorialSpecialDemoBoard.panel == null)
            return false;

        Rect boardBounds = tutorialSpecialDemoBoard.worldBound;
        if (boardBounds.width <= 0f || boardBounds.height <= 0f)
            return false;

        float handWidth = GetResolvedDimension(tutorialSpecialHandImage, useWidth: true, 88f);
        float handHeight = GetResolvedDimension(tutorialSpecialHandImage, useWidth: false, 88f);
        float left = cellBounds.center.x - boardBounds.x - handWidth * 0.5f;
        float top = cellBounds.yMax - boardBounds.y - handHeight * 0.34f;

        tutorialSpecialHandImage.style.left = Mathf.Clamp(left, 0f, Mathf.Max(0f, boardBounds.width - handWidth));
        tutorialSpecialHandImage.style.top = Mathf.Clamp(top, 0f, Mathf.Max(0f, boardBounds.height - handHeight));
        tutorialSpecialHandImage.style.opacity = 1f;
        tutorialSpecialHandImage.style.scale = new StyleScale(new Scale(instant ? Vector3.one : new Vector3(1.04f, 1.04f, 1f)));
        return true;
    }

    private SpecialTutorialPreset GetSpecialTutorialPreset(string tutorialType)
    {
        string normalized = NormalizeTutorialType(tutorialType);
        switch (normalized)
        {
            case TutorialTypeCrossBlast:
                return new SpecialTutorialPreset(normalized, "tutorial-special-cell-cross", CrossBlastSpriteResourcePath, "tutorial_cross_blast_step_intro", 4);
            case TutorialTypeFixedKnot:
                return new SpecialTutorialPreset(normalized, "tutorial-special-cell-fixed", FixedKnotSpriteResourcePath, "tutorial_fixed_knot_step_intro", 5);
            case TutorialTypeTwinLink:
                return new SpecialTutorialPreset(normalized, "tutorial-special-cell-twin", null, "tutorial_twin_link_step_intro", 3);
            case TutorialTypeIgniter:
                return new SpecialTutorialPreset(normalized, "tutorial-special-cell-igniter", IgniterSpriteResourcePath, "tutorial_igniter_step_intro", 4);
            case TutorialTypeBlindCurtain:
                return new SpecialTutorialPreset(normalized, "tutorial-special-cell-blind", null, "tutorial_blind_curtain_step_intro", 4);
            case TutorialTypeBlackout:
                return new SpecialTutorialPreset(normalized, "tutorial-special-cell-blackout", null, "tutorial_blackout_step_intro", 4);
            case TutorialTypeCharge:
                return new SpecialTutorialPreset(normalized, string.Empty, null, "tutorial_charge_step_intro", 3);
            default:
                return null;
        }
    }

    private void ConfigureSpecialTutorialDemo(string tutorialType)
    {
        SpecialTutorialPreset preset = GetSpecialTutorialPreset(tutorialType);
        ResetSpecialTutorialBoard();
        if (preset == null)
            return;

        SetSpecialHint(T(preset.initialHintKey));
        switch (preset.tutorialType)
        {
            case TutorialTypeCrossBlast:
                ApplyCrossBlastTutorialState(0);
                break;
            case TutorialTypeFixedKnot:
                ApplyFixedKnotTutorialState(0);
                break;
            case TutorialTypeTwinLink:
                ApplyTwinLinkTutorialState(0);
                break;
            case TutorialTypeIgniter:
                ApplyIgniterTutorialState(0);
                break;
            case TutorialTypeBlindCurtain:
                ApplyBlindCurtainTutorialState(0);
                break;
            case TutorialTypeBlackout:
                ApplyBlackoutTutorialState(0);
                break;
            case TutorialTypeCharge:
                ApplyChargeTutorialState(0);
                break;
        }

        SetSpecialTutorialHandToCell(preset.focusCell, instant: true);
    }

    private void ApplyBasicTutorialTrailState(int trailPhase)
    {
        UpdateBasicTutorialTrailGeometry();

        bool leftActive = trailPhase >= 1;
        bool rightActive = trailPhase >= 2;
        bool complete = trailPhase >= 4;

        ApplyBasicTrailElement(tutorialBasicTrailLeftCenter, leftActive, complete, trailPhase == 1);
        ApplyBasicTrailElement(tutorialBasicTrailCenterRight, rightActive, complete, trailPhase == 2 || trailPhase == 3);
    }

    private static void ApplyBasicTutorialTileState(VisualElement tile, Label countLabel, int count, bool pulse)
    {
        int shownCount = Mathf.Max(0, count);
        if (countLabel != null)
        {
            countLabel.text = shownCount.ToString();

            Color countColor = GetTutorialNumberColor(shownCount);
            countLabel.style.color = new StyleColor(count > 0
                ? new Color(countColor.r, countColor.g, countColor.b, 0.34f)
                : new Color(0.62f, 0.72f, 0.78f, 0.18f));
        }

        if (tile == null)
            return;

        bool active = count > 0;
        Color displayColor = GetTutorialNumberColor(shownCount);
        tile.style.opacity = active ? 1f : 0.42f;
        tile.style.backgroundColor = active
            ? new StyleColor(new Color(displayColor.r, displayColor.g, displayColor.b, 0.14f))
            : new StyleColor(new Color(0.05f, 0.08f, 0.11f, 0.72f));

        Color borderColor = active
            ? new Color(displayColor.r, displayColor.g, displayColor.b, 0.94f)
            : new Color(0.34f, 0.47f, 0.55f, 0.58f);
        SetElementBorderColor(tile, borderColor);

        if (pulse)
        {
            tile.style.scale = new StyleScale(new Scale(new Vector3(1.14f, 1.14f, 1f)));
            tile.schedule.Execute(() =>
            {
                tile.style.scale = new StyleScale(new Scale(Vector3.one));
            }).StartingIn(130);
        }
        else
        {
            tile.style.scale = new StyleScale(new Scale(Vector3.one));
        }
    }

    private static void ApplyBasicTrailElement(VisualElement trail, bool active, bool complete, bool pulse)
    {
        if (trail == null)
            return;

        trail.style.opacity = complete ? 0.62f : active ? 0.92f : 0.16f;
        trail.style.backgroundColor = active || complete
            ? new StyleColor(new Color(0.44f, 0.92f, 1f, complete ? 0.22f : 0.32f))
            : new StyleColor(new Color(0.24f, 0.48f, 0.56f, 0.12f));
        SetElementBorderColor(trail, active || complete
            ? new Color(0.74f, 0.97f, 1f, complete ? 0.62f : 0.92f)
            : new Color(0.46f, 0.68f, 0.76f, 0.36f));

        if (pulse)
        {
            trail.style.scale = new StyleScale(new Scale(new Vector3(1f, 1.45f, 1f)));
            trail.schedule.Execute(() =>
            {
                trail.style.scale = new StyleScale(new Scale(Vector3.one));
            }).StartingIn(150);
        }
        else
        {
            trail.style.scale = new StyleScale(new Scale(Vector3.one));
        }
    }

    private static void ApplyTutorialTileState(VisualElement tile, Label countLabel, int count, bool pulse)
    {
        if (countLabel != null)
            countLabel.text = Mathf.Max(0, count).ToString();
        if (tile == null)
            return;

        bool active = count > 0;
        if (VisualTheme.IsSoftClay)
        {
            // 점토 테마: 남은 횟수 색 점토 타일, 0이 되면 숫자 없는 음각 자리. 런타임 색 보정(ClayUiRemapper) 대상에서 뺀다.
            tile.AddToClassList("clay-keep");
            tile.style.opacity = 1f;
            Color slot = VisualTheme.SlotTint;
            slot.a = 0.14f;
            tile.style.backgroundColor = active ? VisualTheme.ClayColorForCount(count) : slot;
            Color edge = active ? VisualTheme.ClayColorForCount(count) * 0.82f : new Color(0f, 0f, 0f, 0.06f);
            edge.a = active ? 1f : 0.06f;
            SetElementBorderColor(tile, edge);
            if (countLabel != null)
            {
                countLabel.text = active ? count.ToString() : string.Empty;
                countLabel.style.color = VisualTheme.Ink;
            }
        }
        else
        {
            tile.style.opacity = active ? 1f : 0.3f;
            tile.style.backgroundColor = active ? new StyleColor(new Color(0.24f, 0.72f, 0.99f, 0.23f)) : new StyleColor(new Color(0.08f, 0.13f, 0.2f, 0.46f));
            Color borderColor = active ? new Color(0.73f, 0.93f, 1f, 0.95f) : new Color(0.45f, 0.61f, 0.72f, 0.58f);
            SetElementBorderColor(tile, borderColor);
        }

        if (pulse)
        {
            tile.style.scale = new StyleScale(new Scale(new Vector3(1.16f, 1.16f, 1f)));
            tile.schedule.Execute(() =>
            {
                tile.style.scale = new StyleScale(new Scale(Vector3.one));
            }).StartingIn(120);
        }
        else
        {
            tile.style.scale = new StyleScale(new Scale(Vector3.one));
        }
    }

    private static Color GetTutorialNumberColor(int count)
    {
        if (VisualTheme.IsSoftClay)
            return count > 0 ? VisualTheme.Ink : VisualTheme.InkSoft;
        if (count <= 0)
            return new Color(0.42f, 0.5f, 0.56f, 1f);

        int paletteIndex = Mathf.Clamp(count, 1, TutorialNumberPalette.Length) - 1;
        return TutorialNumberPalette[paletteIndex];
    }

    private static void SetElementBorderColor(VisualElement element, Color color)
    {
        if (element == null)
            return;

        element.style.borderLeftColor = color;
        element.style.borderRightColor = color;
        element.style.borderTopColor = color;
        element.style.borderBottomColor = color;
    }

    private void ApplyShortCircuitTutorialSpriteRotation()
    {
        if (tutorialShortCircuitTileImage == null)
            return;

        float rotationZ = GetShortCircuitSpriteRotationZ(ShortCircuitTutorialDemoDirection);
        // 점토 아이콘 화살표는 오른쪽을 가리키고, 네온 타일 그림은 왼쪽을 가리킨다.
        if (VisualTheme.IsSoftClay)
            rotationZ += 180f;
        tutorialShortCircuitTileImage.style.rotate = new StyleRotate(new Rotate(rotationZ));
    }

    private static float GetShortCircuitSpriteRotationZ(string direction)
    {
        string normalized = string.IsNullOrEmpty(direction) ? "LEFT" : direction.ToUpperInvariant();
        switch (normalized)
        {
            case "RIGHT":
                return 180f;
            case "UP":
                return -90f;
            case "DOWN":
                return 90f;
            case "LEFT":
            default:
                return 0f;
        }
    }

    private void ApplyShortCircuitTileState(VisualElement tile, Label countLabel, int count, bool pulseTile, bool pulseArrow)
    {
        ApplyTutorialTileState(tile, countLabel, count, pulseTile);

        if (tile != null && !VisualTheme.IsSoftClay)
        {
            bool active = count > 0;
            tile.style.backgroundColor = active
                ? new StyleColor(new Color(0.99f, 0.68f, 0.24f, 0.28f))
                : new StyleColor(new Color(0.18f, 0.14f, 0.08f, 0.52f));

            Color borderColor = active
                ? new Color(1f, 0.89f, 0.63f, 0.96f)
                : new Color(0.69f, 0.58f, 0.42f, 0.62f);
            SetElementBorderColor(tile, borderColor);
        }

        bool showArrow = count > 0;
        ApplyShortCircuitTileImageState(showArrow, pulseArrow);

        if (tutorialShortTileBottomLeftArrow == null)
            return;

        tutorialShortTileBottomLeftArrow.style.opacity = showArrow ? 1f : 0.42f;
        tutorialShortTileBottomLeftArrow.style.scale = new StyleScale(
            new Scale(pulseArrow && showArrow ? new Vector3(1.18f, 1.18f, 1f) : Vector3.one));
        tutorialShortTileBottomLeftArrow.style.color = new StyleColor(
            showArrow ? new Color(1f, 0.96f, 0.84f, 0.99f) : new Color(0.77f, 0.67f, 0.55f, 0.62f));

        if (pulseArrow && showArrow)
        {
            tutorialShortTileBottomLeftArrow.schedule.Execute(() =>
            {
                tutorialShortTileBottomLeftArrow.style.scale = new StyleScale(new Scale(Vector3.one));
            }).StartingIn(140);
        }
    }

    private void ApplyShortCircuitTileImageState(bool active, bool pulse)
    {
        if (tutorialShortCircuitTileImage == null)
            return;

        tutorialShortCircuitTileImage.style.opacity = active ? 0.98f : 0.34f;
        tutorialShortCircuitTileImage.style.scale = new StyleScale(
            new Scale(pulse && active ? new Vector3(1.12f, 1.12f, 1f) : Vector3.one));

        if (pulse && active)
        {
            tutorialShortCircuitTileImage.schedule.Execute(() =>
            {
                tutorialShortCircuitTileImage.style.scale = new StyleScale(new Scale(Vector3.one));
            }).StartingIn(140);
        }
    }

    private void SetTutorialHandPosition(int laneIndex, bool instant)
    {
        if (tutorialHandImage == null)
            return;

        UpdateBasicTutorialTrailGeometry();
        if (TrySetTutorialHandPositionFromTile(laneIndex, instant))
            return;

        float leftPercent;
        switch (laneIndex)
        {
            case 0:
                leftPercent = 19f;
                break;
            case 1:
                leftPercent = 44f;
                break;
            case 2:
                leftPercent = 69f;
                break;
            default:
                leftPercent = 44f;
                break;
        }

        tutorialHandImage.style.left = Length.Percent(leftPercent);
        tutorialHandImage.style.top = 226f;
        tutorialHandImage.style.opacity = 1f;
        tutorialHandImage.style.scale = new StyleScale(new Scale(instant ? Vector3.one : new Vector3(1.04f, 1.04f, 1f)));

        if (tutorialBasicDemoBoard != null)
        {
            tutorialBasicDemoBoard.schedule.Execute(() =>
            {
                UpdateBasicTutorialTrailGeometry();
                TrySetTutorialHandPositionFromTile(laneIndex, instant);
            }).StartingIn(32);
        }
    }

    private bool TrySetTutorialHandPositionFromTile(int laneIndex, bool instant)
    {
        VisualElement targetTile = GetBasicTutorialTileByLane(laneIndex);
        if (targetTile == null || tutorialBasicDemoBoard == null || tutorialHandImage == null)
            return false;
        if (targetTile.panel == null || tutorialBasicDemoBoard.panel == null)
            return false;

        Rect boardBounds = tutorialBasicDemoBoard.worldBound;
        Rect tileBounds = targetTile.worldBound;
        if (boardBounds.width <= 0f || boardBounds.height <= 0f || tileBounds.width <= 0f || tileBounds.height <= 0f)
            return false;

        float handWidth = GetResolvedDimension(tutorialHandImage, useWidth: true, TutorialHandFallbackSize);
        float handHeight = GetResolvedDimension(tutorialHandImage, useWidth: false, TutorialHandFallbackSize);
        float left = tileBounds.center.x - boardBounds.x - handWidth * 0.5f;
        float top = tileBounds.yMax - boardBounds.y - handHeight * 0.36f;

        tutorialHandImage.style.left = Mathf.Clamp(left, 0f, Mathf.Max(0f, boardBounds.width - handWidth));
        tutorialHandImage.style.top = Mathf.Clamp(top, 0f, Mathf.Max(0f, boardBounds.height - handHeight));
        tutorialHandImage.style.opacity = 1f;
        tutorialHandImage.style.scale = new StyleScale(new Scale(instant ? Vector3.one : new Vector3(1.04f, 1.04f, 1f)));
        return true;
    }

    private VisualElement GetBasicTutorialTileByLane(int laneIndex)
    {
        switch (laneIndex)
        {
            case 0:
                return tutorialTileLeft;
            case 1:
                return tutorialTileCenter;
            case 2:
                return tutorialTileRight;
            default:
                return tutorialTileCenter;
        }
    }

    private void UpdateBasicTutorialTrailGeometry()
    {
        PositionBasicTutorialTrail(tutorialBasicTrailLeftCenter, tutorialTileLeft, tutorialTileCenter);
        PositionBasicTutorialTrail(tutorialBasicTrailCenterRight, tutorialTileCenter, tutorialTileRight);
    }

    private void PositionBasicTutorialTrail(VisualElement trail, VisualElement fromTile, VisualElement toTile)
    {
        if (trail == null || fromTile == null || toTile == null || tutorialBasicDemoBoard == null)
            return;
        if (trail.panel == null || fromTile.panel == null || toTile.panel == null || tutorialBasicDemoBoard.panel == null)
            return;

        Rect boardBounds = tutorialBasicDemoBoard.worldBound;
        Rect fromBounds = fromTile.worldBound;
        Rect toBounds = toTile.worldBound;
        if (boardBounds.width <= 0f || fromBounds.width <= 0f || toBounds.width <= 0f)
            return;

        float startX = fromBounds.center.x;
        float endX = toBounds.center.x;
        float left = Mathf.Min(startX, endX) - boardBounds.x;
        float width = Mathf.Abs(endX - startX);
        float top = ((fromBounds.center.y + toBounds.center.y) * 0.5f) - boardBounds.y - TutorialTrailHeight * 0.5f;

        trail.style.left = Mathf.Clamp(left, 0f, Mathf.Max(0f, boardBounds.width));
        trail.style.top = Mathf.Clamp(top, 0f, Mathf.Max(0f, boardBounds.height - TutorialTrailHeight));
        trail.style.width = Mathf.Max(0f, width);
        trail.style.height = TutorialTrailHeight;
    }

    private static float GetResolvedDimension(VisualElement element, bool useWidth, float fallback)
    {
        if (element == null)
            return fallback;

        float value = useWidth ? element.resolvedStyle.width : element.resolvedStyle.height;
        return float.IsNaN(value) || value <= 0f ? fallback : value;
    }

    private void SetShortCircuitTutorialHandPosition(int pointIndex, bool instant)
    {
        if (tutorialShortCircuitHandImage == null)
            return;

        UpdateShortCircuitTutorialGeometry();
        if (TrySetShortCircuitTutorialHandPositionFromTile(pointIndex, instant))
            return;

        float leftPercent;
        float top;
        switch (pointIndex)
        {
            case 0:
                leftPercent = 26f;
                top = 206f;
                break;
            case 1:
                leftPercent = 56f;
                top = 206f;
                break;
            case 2:
                leftPercent = 56f;
                top = 48f;
                break;
            case 3:
                leftPercent = 56f;
                top = 206f;
                break;
            default:
                leftPercent = 26f;
                top = 206f;
                break;
        }

        tutorialShortCircuitHandImage.style.left = Length.Percent(leftPercent);
        tutorialShortCircuitHandImage.style.top = top;
        tutorialShortCircuitHandImage.style.opacity = 1f;
        tutorialShortCircuitHandImage.style.scale = new StyleScale(new Scale(instant ? Vector3.one : new Vector3(1.04f, 1.04f, 1f)));

        if (tutorialShortCircuitDemoBoard != null)
        {
            tutorialShortCircuitDemoBoard.schedule.Execute(() =>
            {
                UpdateShortCircuitTutorialGeometry();
                TrySetShortCircuitTutorialHandPositionFromTile(pointIndex, instant);
            }).StartingIn(32);
        }
    }

    private bool TrySetShortCircuitTutorialHandPositionFromTile(int pointIndex, bool instant)
    {
        VisualElement targetTile = GetShortCircuitTutorialTileByPoint(pointIndex);
        if (targetTile == null || tutorialShortCircuitDemoBoard == null || tutorialShortCircuitHandImage == null)
            return false;
        if (targetTile.panel == null || tutorialShortCircuitDemoBoard.panel == null)
            return false;

        Rect boardBounds = tutorialShortCircuitDemoBoard.worldBound;
        Rect tileBounds = targetTile.worldBound;
        if (boardBounds.width <= 0f || boardBounds.height <= 0f || tileBounds.width <= 0f || tileBounds.height <= 0f)
            return false;

        float handWidth = GetResolvedDimension(tutorialShortCircuitHandImage, useWidth: true, TutorialHandFallbackSize);
        float handHeight = GetResolvedDimension(tutorialShortCircuitHandImage, useWidth: false, TutorialHandFallbackSize);
        float left = tileBounds.center.x - boardBounds.x - handWidth * 0.5f;
        float top = tileBounds.yMax - boardBounds.y - handHeight * 0.36f;

        tutorialShortCircuitHandImage.style.left = Mathf.Clamp(left, 0f, Mathf.Max(0f, boardBounds.width - handWidth));
        tutorialShortCircuitHandImage.style.top = Mathf.Clamp(top, 0f, Mathf.Max(0f, boardBounds.height - handHeight));
        tutorialShortCircuitHandImage.style.opacity = 1f;
        tutorialShortCircuitHandImage.style.scale = new StyleScale(new Scale(instant ? Vector3.one : new Vector3(1.04f, 1.04f, 1f)));
        return true;
    }

    private VisualElement GetShortCircuitTutorialTileByPoint(int pointIndex)
    {
        switch (pointIndex)
        {
            case 0:
                return tutorialShortTileBottomLeft;
            case 1:
            case 3:
                return tutorialShortTileBottomRight;
            case 2:
                return tutorialShortTileTopRight;
            default:
                return tutorialShortTileBottomLeft;
        }
    }

    private void UpdateShortCircuitTutorialGeometry()
    {
        PositionShortCircuitExitTrail();
        PositionShortCircuitBlockedEntry();
    }

    private void PositionShortCircuitExitTrail()
    {
        if (tutorialShortCircuitExitTrail == null || tutorialShortTileBottomLeft == null || tutorialShortTileBottomRight == null || tutorialShortCircuitDemoBoard == null)
            return;
        if (tutorialShortCircuitExitTrail.panel == null || tutorialShortTileBottomLeft.panel == null || tutorialShortTileBottomRight.panel == null || tutorialShortCircuitDemoBoard.panel == null)
            return;

        Rect boardBounds = tutorialShortCircuitDemoBoard.worldBound;
        Rect fromBounds = tutorialShortTileBottomLeft.worldBound;
        Rect toBounds = tutorialShortTileBottomRight.worldBound;
        if (boardBounds.width <= 0f || fromBounds.width <= 0f || toBounds.width <= 0f)
            return;

        float left = fromBounds.center.x - boardBounds.x;
        float width = toBounds.center.x - fromBounds.center.x;
        float top = ((fromBounds.center.y + toBounds.center.y) * 0.5f) - boardBounds.y - TutorialTrailHeight * 0.5f;

        tutorialShortCircuitExitTrail.style.left = Mathf.Clamp(left, 0f, Mathf.Max(0f, boardBounds.width));
        tutorialShortCircuitExitTrail.style.top = Mathf.Clamp(top, 0f, Mathf.Max(0f, boardBounds.height - TutorialTrailHeight));
        tutorialShortCircuitExitTrail.style.width = Mathf.Max(0f, width);
        tutorialShortCircuitExitTrail.style.height = TutorialTrailHeight;
    }

    private void PositionShortCircuitBlockedEntry()
    {
        if (tutorialShortCircuitBlockedEntry == null || tutorialShortTileBottomLeft == null || tutorialShortTileBottomRight == null || tutorialShortCircuitDemoBoard == null)
            return;
        if (tutorialShortCircuitBlockedEntry.panel == null || tutorialShortTileBottomLeft.panel == null || tutorialShortTileBottomRight.panel == null || tutorialShortCircuitDemoBoard.panel == null)
            return;

        Rect boardBounds = tutorialShortCircuitDemoBoard.worldBound;
        Rect fromBounds = tutorialShortTileBottomRight.worldBound;
        Rect toBounds = tutorialShortTileBottomLeft.worldBound;
        if (boardBounds.width <= 0f || fromBounds.width <= 0f || toBounds.width <= 0f)
            return;

        float centerX = (fromBounds.center.x + toBounds.center.x) * 0.5f;
        float centerY = (fromBounds.center.y + toBounds.center.y) * 0.5f;
        float left = centerX - boardBounds.x - TutorialBlockedMarkerSize * 0.5f;
        float top = centerY - boardBounds.y - TutorialBlockedMarkerSize * 0.5f;

        tutorialShortCircuitBlockedEntry.style.left = Mathf.Clamp(left, 0f, Mathf.Max(0f, boardBounds.width - TutorialBlockedMarkerSize));
        tutorialShortCircuitBlockedEntry.style.top = Mathf.Clamp(top, 0f, Mathf.Max(0f, boardBounds.height - TutorialBlockedMarkerSize));
        tutorialShortCircuitBlockedEntry.style.width = TutorialBlockedMarkerSize;
        tutorialShortCircuitBlockedEntry.style.height = TutorialBlockedMarkerSize;
    }

    private void ConfigureTutorialDemo(HelpTutorialEntryData entry)
    {
        string tutorialType = NormalizeTutorialType(entry != null ? entry.tutorialType : TutorialTypeBasicPath);
        bool isShortCircuit = string.Equals(tutorialType, TutorialTypeShortCircuit, StringComparison.OrdinalIgnoreCase);
        bool isSpecial = IsSpecialTutorialType(tutorialType);
        bool isBasic = !isShortCircuit && !isSpecial;

        if (tutorialBasicDemoBoard != null)
            tutorialBasicDemoBoard.style.display = isBasic ? DisplayStyle.Flex : DisplayStyle.None;
        if (tutorialShortCircuitDemoBoard != null)
            tutorialShortCircuitDemoBoard.style.display = isShortCircuit ? DisplayStyle.Flex : DisplayStyle.None;
        if (tutorialSpecialDemoBoard != null)
            tutorialSpecialDemoBoard.style.display = isSpecial ? DisplayStyle.Flex : DisplayStyle.None;

        if (tutorialHandImage != null && isBasic)
        {
            ApplyBasicTutorialStepState(1, 2, 1, T("tutorial_hint_connect"));
            SetTutorialHandPosition(0, instant: true);
        }

        if (tutorialShortCircuitHandImage != null)
            tutorialShortCircuitHandImage.style.opacity = isShortCircuit ? 1f : 0f;
        if (tutorialSpecialHandImage != null)
            tutorialSpecialHandImage.style.opacity = isSpecial ? 1f : 0f;
        if (tutorialHandImage != null && !isBasic)
            tutorialHandImage.style.opacity = 0f;

        if (isSpecial)
        {
            ConfigureSpecialTutorialDemo(tutorialType);
            return;
        }

        if (!isShortCircuit)
        {
            ResetSpecialTutorialBoard();
            return;
        }

        ApplyShortCircuitTutorialStepState(
            1, 1, 1, 1,
            T("tutorial_short_circuit_hint_intro"),
            pulseBottomLeft: true,
            pulseArrow: true);
        SetShortCircuitTutorialHandPosition(0, instant: true);
    }

    private string T(string key)
    {
        return GameLocalization.Get(key, activeLanguageCode);
    }

    private string T(string key, params (string key, string value)[] replacements)
    {
        return GameLocalization.Get(key, activeLanguageCode, replacements);
    }

    private void ApplyLocalizationForCurrentLanguage()
    {
        if (stageTitleLabel != null)
        {
            // 무한 연구소 중에는 LAB 제목을 유지한다(피버 HUD는 매 틱 다시 쓴다).
            var labGm = FindFirstObjectByType<GameManager>();
            stageTitleLabel.text = labGm != null && labGm.IsLabActive ? T("lab_title") : T("stage_title");
        }

        if (settingTitleTextLabel != null)
            settingTitleTextLabel.text = T("settings_title");
        if (gameSettingSectionLabel != null)
            gameSettingSectionLabel.text = T("section_game_settings");
        if (helpLanguageSectionLabel != null)
            helpLanguageSectionLabel.text = T("section_help_language");
        if (recommendServiceSectionLabel != null)
            recommendServiceSectionLabel.text = T("section_recommend_service");
        if (dataPolicySectionLabel != null)
            dataPolicySectionLabel.text = T("section_data_policy");
        if (soundRowLabel != null)
            soundRowLabel.text = T("label_sound");
        if (vibrationRowLabel != null)
            vibrationRowLabel.text = T("label_vibration");
        if (helpMenuLabel != null)
            helpMenuLabel.text = T("menu_help");
        RefreshEffectLevelSettingsVisual();

        if (rateButton != null)
            rateButton.text = T("button_rate");
        if (removeAdsButton != null)
            removeAdsButton.text = T("button_remove_ads");
        if (emailButton != null)
            emailButton.text = T("button_email");
        if (resetDataButton != null)
            resetDataButton.text = T("button_reset_data");
        if (privacyPolicyButton != null)
            privacyPolicyButton.text = T("button_privacy_policy");
        if (termsButton != null)
            termsButton.text = T("button_terms");

        if (resetConfirmTitleLabel != null)
            resetConfirmTitleLabel.text = T("reset_confirm_title");
        if (resetConfirmMessageLabel != null)
            resetConfirmMessageLabel.text = T("reset_confirm_message");
        if (resetConfirmCancelButton != null)
            resetConfirmCancelButton.text = T("button_cancel");
        if (resetConfirmOkButton != null)
            resetConfirmOkButton.text = T("button_reset");
        if (languageSelectTitleLabel != null)
            languageSelectTitleLabel.text = T("language_select_title");
        if (finalCreditsSkipButton != null)
            finalCreditsSkipButton.text = T("final_credits_skip");
        if (finalCreditsMainButton != null)
            finalCreditsMainButton.text = T("final_credits_main");
        if (finalCreditsReplayButton != null)
            finalCreditsReplayButton.text = T("final_credits_replay");
        if (finalCreditsUpdateButton != null)
            finalCreditsUpdateButton.text = T("final_credits_update_button");
        if (finalCreditsUpdateCloseButton != null)
            finalCreditsUpdateCloseButton.text = T("button_cancel");
        if (finalCreditsTitleLabel != null && isEndingOverlayOpen)
            finalCreditsTitleLabel.text = T("final_credits_intro_title");
        if (finalCreditsFinaleTitleLabel != null && isEndingOverlayOpen)
            finalCreditsFinaleTitleLabel.text = T("final_credits_finale_title");
        if (finalCreditsFinaleSubtitleLabel != null && isEndingOverlayOpen)
            finalCreditsFinaleSubtitleLabel.text = T("final_credits_finale_subtitle");
        if (finalCreditsUpdateTitleLabel != null && isFinalCreditsUpdateOpen)
            finalCreditsUpdateTitleLabel.text = T("final_credits_update_title");
        if (finalCreditsUpdateMessageLabel != null && isFinalCreditsUpdateOpen)
            finalCreditsUpdateMessageLabel.text = T("final_credits_update_message");
        if (isEndingOverlayOpen && activeFinalEndingSnapshot != null)
            BuildFinalCreditsRows(activeFinalEndingSnapshot);

        // ON/OFF 스위치 글자도 언어를 따라간다.
        RefreshSoundSwitchVisual();
        RefreshVibrationSwitchVisual();
        UpdateLanguageMenuLabel();
        if (isLanguageSelectionPopupOpen)
            BuildLanguageSelectionListUI();
        UpdateActiveTutorialCopyIfOpen();

        if (currentHeartRefillMode == HeartRefillMode.SessionPlayReward)
            ConfigureHeartDepletedPopupForSessionReward(currentSessionPlayRewardMinutes);
        else
            ConfigureHeartDepletedPopupForRewardedAd();

        UpdateHeartRefillButtonState();
    }

    private void UpdateLanguageMenuLabel()
    {
        if (languageMenuLabel == null)
            return;

        string languageDisplayName = BuildLanguageOptionDisplayName(selectedLanguageCode);

        languageMenuLabel.text = T("menu_language", ("language", languageDisplayName));
    }

    private void OpenLanguageSelectionPopup()
    {
        NotifyGameplayActivity();
        if (languageSelectOverlay == null)
        {
            string nextSelection = GameLocalization.GetNextSelectionCode(selectedLanguageCode);
            ApplyLanguageSelection(nextSelection, persist: true);
            return;
        }

        if (languageSelectTitleLabel != null)
            languageSelectTitleLabel.text = T("language_select_title");

        BuildLanguageSelectionListUI();
        languageSelectOverlay.style.display = DisplayStyle.Flex;
        isLanguageSelectionPopupOpen = true;

        if (languageSelectDialog != null)
        {
            languageSelectDialog.style.opacity = 0f;
            languageSelectDialog.style.scale = new StyleScale(new Scale(new Vector3(0.95f, 0.95f, 1f)));
            languageSelectDialog.schedule.Execute(() =>
            {
                if (!isLanguageSelectionPopupOpen)
                    return;
                languageSelectDialog.style.opacity = 1f;
                languageSelectDialog.style.scale = new StyleScale(new Scale(Vector3.one));
            }).StartingIn(12);
        }

        FirebaseBootstrap.LogEvent("language_popup_open", new Dictionary<string, object>
        {
            { "selection", selectedLanguageCode },
            { "active", activeLanguageCode }
        });
    }

    private void HideLanguageSelectionPopup()
    {
        NotifyGameplayActivity();
        isLanguageSelectionPopupOpen = false;
        if (languageSelectOverlay != null)
            languageSelectOverlay.style.display = DisplayStyle.None;
        if (languageSelectDialog != null)
        {
            languageSelectDialog.style.opacity = 1f;
            languageSelectDialog.style.scale = new StyleScale(new Scale(Vector3.one));
        }
    }

    private void BuildLanguageSelectionListUI()
    {
        if (languageOptionList == null)
            return;

        languageOptionList.Clear();
        string[] languageSelections = GameLocalization.GetSelectionOrder();
        for (int i = 0; i < languageSelections.Length; i++)
        {
            string selectionCode = languageSelections[i];
            string optionLabel = BuildLanguageOptionDisplayName(selectionCode);
            bool isSelectedOption = string.Equals(selectedLanguageCode, selectionCode, StringComparison.OrdinalIgnoreCase);
            if (isSelectedOption)
                optionLabel = "✓ " + optionLabel;

            Button optionButton = new Button
            {
                text = optionLabel
            };
            optionButton.AddToClassList("language-option-button");
            if (isSelectedOption)
                optionButton.AddToClassList("language-option-selected");

            string capturedSelectionCode = selectionCode;
            optionButton.clicked += () => OnLanguageSelectionOptionClicked(capturedSelectionCode);
            RegisterButtonClickAnimation(optionButton);

            languageOptionList.Add(optionButton);
        }
    }

    private void OnLanguageSelectionOptionClicked(string selectionCode)
    {
        ApplyLanguageSelection(selectionCode, persist: true);
        HideLanguageSelectionPopup();

        FirebaseBootstrap.LogEvent("language_changed", new Dictionary<string, object>
        {
            { "selection", selectedLanguageCode },
            { "active", activeLanguageCode }
        });
    }

    private string BuildLanguageOptionDisplayName(string selectionCode)
    {
        string normalizedSelection = GameLocalization.NormalizeSelectionCode(selectionCode);
        if (string.Equals(normalizedSelection, GameLocalization.LanguageAuto, StringComparison.OrdinalIgnoreCase))
        {
            string resolvedLanguageCode = GameLocalization.ResolveSystemLanguageCode();
            string resolvedLanguageName = GameLocalization.GetLanguageDisplayName(resolvedLanguageCode);
            return $"{T("language_system")} ({resolvedLanguageName})";
        }

        return GameLocalization.GetLanguageDisplayName(normalizedSelection);
    }

    private void ApplyLanguageSelection(string selectionCode, bool persist)
    {
        selectedLanguageCode = GameLocalization.NormalizeSelectionCode(selectionCode);
        activeLanguageCode = GameLocalization.ResolveActiveLanguageCode(selectedLanguageCode);

        if (persist)
            SaveSettingString(SaveKeyLanguageSelection, selectedLanguageCode);

        StopStageSnackbarPlayback();
        ApplyLocalizationForCurrentLanguage();
        // 설정 카드가 열려 있으면 새 언어로 다시 만든다.
        if (isSettingPopupOpen && claySettingsSheet != null)
            BuildClaySettingsSheet();
    }

    private void UpdateActiveTutorialCopyIfOpen()
    {
        if (!isTutorialPopupOpen || activeTutorialEntry == null)
            return;

        if (VisualTheme.IsSoftClay && clayTutorialSheet != null)
        {
            clayTutorialSheet.SetData(BuildClayTutorialData(activeTutorialEntry), slideDirection: 0, animateOpen: false);
            return;
        }

        if (tutorialTitleLabel != null)
            tutorialTitleLabel.text = ResolveTutorialTitle(activeTutorialEntry);
        ApplyTutorialDescriptionText(activeTutorialEntry);
        if (tutorialConfirmButton != null)
            tutorialConfirmButton.text = ResolveTutorialCloseButtonText(activeTutorialEntry);
        ApplyTutorialInstructionText(activeTutorialEntry);
        RefreshTutorialNavigation();
    }

    private void ApplyTutorialDescriptionText(HelpTutorialEntryData entry)
    {
        string description = ResolveTutorialDescription(entry);
        if (tutorialDescriptionLabel == null)
            return;

        bool hasDescription = !string.IsNullOrWhiteSpace(description);
        tutorialDescriptionLabel.text = hasDescription ? description : string.Empty;
        tutorialDescriptionLabel.style.display = hasDescription ? DisplayStyle.Flex : DisplayStyle.None;
    }

    private void ApplyTutorialInstructionText(HelpTutorialEntryData entry)
    {
        string instructionText = ResolveTutorialInstructionText(entry);
        hasStaticTutorialInstructionText = !string.IsNullOrWhiteSpace(instructionText);

        if (tutorialStepHintLabel != null)
            tutorialStepHintLabel.text = hasStaticTutorialInstructionText ? instructionText : string.Empty;
    }

    private string ResolveTutorialTitle(HelpTutorialEntryData entry)
    {
        if (entry == null)
            return T("help_generic_title");
        if (!string.IsNullOrWhiteSpace(entry.titleKey))
            return T(entry.titleKey);
        if (!string.IsNullOrWhiteSpace(entry.title))
            return entry.title;
        return T("help_generic_title");
    }

    private string ResolveTutorialDescription(HelpTutorialEntryData entry)
    {
        if (entry == null)
            return T("help_generic_description");
        if (!string.IsNullOrWhiteSpace(entry.descriptionKey))
        {
            if (string.Equals(entry.descriptionKey, "tutorial_basic_description", StringComparison.Ordinal))
                return string.Empty;
            return T(entry.descriptionKey);
        }
        if (!string.IsNullOrWhiteSpace(entry.description))
            return entry.description;
        if (string.Equals(NormalizeTutorialType(entry.tutorialType), TutorialTypeBasicPath, StringComparison.OrdinalIgnoreCase))
            return string.Empty;
        return T("help_generic_description");
    }

    private string ResolveTutorialInstructionText(HelpTutorialEntryData entry)
    {
        if (entry == null)
            return string.Empty;
        if (!string.IsNullOrWhiteSpace(entry.instructionTextKey))
            return T(entry.instructionTextKey);
        if (!string.IsNullOrWhiteSpace(entry.instructionText))
            return entry.instructionText;
        return string.Empty;
    }

    private string ResolveTutorialCloseButtonText(HelpTutorialEntryData entry)
    {
        if (entry == null)
            return T("help_close_button");
        if (!string.IsNullOrWhiteSpace(entry.closeButtonTextKey))
            return T(entry.closeButtonTextKey);
        if (!string.IsNullOrWhiteSpace(entry.closeButtonText))
            return entry.closeButtonText;
        return T("help_close_button");
    }

    private string ResolveStageSnackbarTemplate(StageSnackbarEntryData entry)
    {
        if (entry == null)
            return string.Empty;
        if (!string.IsNullOrWhiteSpace(entry.messageKey))
            return T(entry.messageKey);
        if (!string.IsNullOrWhiteSpace(entry.message))
            return entry.message;
        return T("snackbar_default_new_tile_unlock");
    }

    private void ToggleSoundSwitch()
    {
        isSoundOn = !isSoundOn;
        RefreshSoundSwitchVisual();
        ApplySoundSwitchToAudioListener();
        SaveSettingBool(SaveKeySoundOn, isSoundOn);
        FirebaseBootstrap.LogEvent("sound_toggle", new Dictionary<string, object>
        {
            { "enabled", isSoundOn ? 1L : 0L }
        });
        DevLog.Log(isSoundOn ? "소리 ON" : "소리 OFF");
    }

    private void ToggleVibrationSwitch()
    {
        isVibrationOn = !isVibrationOn;
        IsVibrationEnabled = isVibrationOn;
        RefreshVibrationSwitchVisual();
        SaveSettingBool(SaveKeyVibrationOn, isVibrationOn);
        FirebaseBootstrap.LogEvent("vibration_toggle", new Dictionary<string, object>
        {
            { "enabled", isVibrationOn ? 1L : 0L }
        });
        DevLog.Log(isVibrationOn ? "진동 ON" : "진동 OFF");
    }

    private void RefreshSoundSwitchVisual()
    {
        if (soundSwitchButton == null)
            return;
        soundSwitchButton.EnableInClassList("settings-switch-on", isSoundOn);
        soundSwitchButton.EnableInClassList("settings-switch-off", !isSoundOn);
        if (soundSwitchLabel != null)
            soundSwitchLabel.text = T(isSoundOn ? "switch_on" : "switch_off");
    }

    private void RefreshVibrationSwitchVisual()
    {
        if (vibrationSwitchButton == null)
            return;
        vibrationSwitchButton.EnableInClassList("settings-switch-on", isVibrationOn);
        vibrationSwitchButton.EnableInClassList("settings-switch-off", !isVibrationOn);
        if (vibrationSwitchLabel != null)
            vibrationSwitchLabel.text = T(isVibrationOn ? "switch_on" : "switch_off");
    }

    private void ApplySoundSwitchToAudioListener()
    {
        AudioListener.volume = isSoundOn ? 1f : 0f;
    }

    // ===== 챕터 지도 =====
    private ClayStageMap activeStageMap;
    private bool isStageMapOpen;

    /// <summary>STAGE 글자 오른쪽 위에 작은 격자 아이콘을 달아 "누르면 지도가 열린다"는 걸 알린다(배치에는 영향 없음).</summary>
    private void AddStageMapHintIcon()
    {
        if (stageContainer == null || stageContainer.Q<VisualElement>("StageMapHintIcon") != null)
            return;
        var icon = new VisualElement { name = "StageMapHintIcon", pickingMode = PickingMode.Ignore };
        icon.style.position = Position.Absolute;
        icon.style.width = 26f;
        icon.style.height = 26f;
        icon.style.right = -38f;
        icon.style.top = 2f;
        icon.generateVisualContent += ctx =>
        {
            Rect r = ctx.visualElement.contentRect;
            if (r.width <= 1f)
                return;
            Painter2D painter = ctx.painter2D;
            painter.fillColor = VisualTheme.InkSoft;
            float cell = r.width * 0.42f;
            float step = r.width - cell;
            for (int k = 0; k < 4; k++)
            {
                float x = (k % 2) * step;
                float y = (k / 2) * step;
                painter.BeginPath();
                painter.MoveTo(new Vector2(x, y));
                painter.LineTo(new Vector2(x + cell, y));
                painter.LineTo(new Vector2(x + cell, y + cell));
                painter.LineTo(new Vector2(x, y + cell));
                painter.ClosePath();
                painter.Fill();
            }
        };
        stageContainer.Add(icon);
    }

    private void OnStageContainerClickedForMap(ClickEvent evt)
    {
        evt?.StopPropagation();
        OpenStageMap();
    }

    public bool OpenStageMap()
    {
        if (!VisualTheme.IsSoftClay || uiDocument == null || IsModalOverlayOpen)
            return false;
        GameManager gm = FindFirstObjectByType<GameManager>();
        if (gm == null || !gm.CanOpenStageMap)
            return false;
        VisualElement root = uiDocument.rootVisualElement;
        if (root?.panel == null)
            return false;

        PlayUIButtonSfx();
        NotifyGameplayActivity();
        HideStageChallengeChip();
        Rect panel = root.layout;
        float topInset = 0f;
        float bottomInset = 0f;
        if (topBar != null && topBar.panel != null)
        {
            Rect bar = root.WorldToLocal(topBar.worldBound);
            if (!float.IsNaN(bar.y))
                topInset = Mathf.Max(0f, bar.y);
        }
        if (bottomBar != null && bottomBar.panel != null)
        {
            Rect bar = root.WorldToLocal(bottomBar.worldBound);
            if (!float.IsNaN(bar.yMax) && bar.height > 1f)
                bottomInset = Mathf.Max(0f, panel.height - bar.yMax);
        }

        var texts = new ClayStageMap.Texts
        {
            chapter = T("map_chapter"),
            complete = T("map_complete"),
            continuePlay = T("map_continue"),
            latest = T("map_latest"),
            lab = T("map_lab"),
            labLocked = T("map_lab_locked_fmt", ("n", GameManager.EarlyLabUnlockStage.ToString())),
            backToStage = T("map_back_to_stage"),
            lockedHint = T("map_locked_hint")
        };
        Action onDebug = null;
        if (isDebugBuildCached)
        {
            onDebug = () =>
            {
                CloseStageMap();
                ShowDebugStageJumpPopup();
            };
        }
        bool inSideMode = gm.IsLabActive || gm.IsDailyActive;
        activeStageMap = new ClayStageMap(
            texts, panel, topInset, bottomInset,
            gm.CurrentStageIndex, gm.StageFrontier, FinalEndingProgressStore.FinalStageIndex,
            gm.IsStageUnlocked,
            stage =>
            {
                PlayUIButtonSfx();
                CloseStageMap();
                GameManager manager = FindFirstObjectByType<GameManager>();
                if (manager != null)
                    manager.LoadStageFromMap(stage);
            },
            () =>
            {
                PlayUIButtonSfx();
                CloseStageMap();
            },
            gm.IsLabActive || !GameManager.IsLabUnlocked ? (Action)null : () =>
            {
                PlayUIButtonSfx();
                CloseStageMap();
                GameManager manager = FindFirstObjectByType<GameManager>();
                if (manager != null)
                    manager.StartLab();
            },
            onDebug,
            inSideMode,
            () =>
            {
                PlayUIButtonSfx();
                CloseStageMap();
                OpenDailyChallengeSheet();
            },
            () =>
            {
                PlayUIButtonSfx();
                CloseStageMap();
                OpenCollectionSheet(0);
            });
        root.Add(activeStageMap);
        isStageMapOpen = true;
        FirebaseBootstrap.LogEvent("stage_map_open", new Dictionary<string, object>
        {
            { "stage_index", gm.CurrentStageIndex },
            { "frontier", gm.StageFrontier }
        });
        return true;
    }

    public void CloseStageMap()
    {
        activeStageMap?.RemoveFromHierarchy();
        activeStageMap = null;
        isStageMapOpen = false;
        // 지도를 보던 시간은 "멈춰 있던 시간"으로 치지 않는다(닫자마자 방치 힌트가 울리지 않게).
        NotifyGameplayActivity();
    }

    public bool IsStageMapOpen => isStageMapOpen;

    private void OnDebugStageContainerClicked(ClickEvent evt)
    {
        if (!isDebugBuildCached)
            return;

        PlayUIButtonSfx();
        ShowDebugStageJumpPopup();
        evt?.StopPropagation();
    }

    /// <summary>디버그 빌드: 스테이지 이동 창에 "피버 시작" 버튼을 붙인다(지금 판에서 바로 피버, 진행도는 그대로).</summary>
    private void AddDebugFeverButton()
    {
        if (debugStageJumpConfirmButton == null || debugStageJumpConfirmButton.parent == null)
            return;
        VisualElement row = debugStageJumpConfirmButton.parent;
        if (row.Q<Button>("DebugStartFeverButton") != null)
            return;
        var fever = new Button(() =>
        {
            HideDebugStageJumpPopup();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            GameManager manager = FindFirstObjectByType<GameManager>();
            if (manager == null || !manager.DebugStartFeverNow())
                ShowGameplaySnackbar("fever_skip_blocked");
#endif
        }) { name = "DebugStartFeverButton", text = "피버 시작" };
        fever.AddToClassList("debug-stage-jump-button");
        fever.AddToClassList("debug-stage-jump-button-confirm");
        row.Insert(0, fever);
    }

    private void ShowDebugStageJumpPopup()
    {
        if (!isDebugBuildCached || debugStageJumpOverlay == null)
            return;

        NotifyGameplayActivity();
        isDebugStageJumpPopupOpen = true;
        debugStageJumpOverlay.style.display = DisplayStyle.Flex;

        if (debugStageJumpStatusLabel != null)
            debugStageJumpStatusLabel.text = string.Empty;
        if (debugStageJumpInput != null)
        {
            debugStageJumpInput.value = Mathf.Max(1, currentStageIndexForUI).ToString();
            debugStageJumpInput.schedule.Execute(() => debugStageJumpInput.Focus()).StartingIn(40);
        }
    }

    private void HideDebugStageJumpPopup()
    {
        NotifyGameplayActivity();
        isDebugStageJumpPopupOpen = false;
        if (debugStageJumpOverlay != null)
            debugStageJumpOverlay.style.display = DisplayStyle.None;
    }

    private void OnDebugStageJumpInputKeyDown(KeyDownEvent evt)
    {
        if (evt == null)
            return;
        if (evt.keyCode != KeyCode.Return && evt.keyCode != KeyCode.KeypadEnter)
            return;

        ConfirmDebugStageJump();
        evt.StopPropagation();
    }

    private void OnDebugStageJumpOverlayClicked(ClickEvent evt)
    {
        if (evt == null || evt.target != debugStageJumpOverlay)
            return;

        HideDebugStageJumpPopup();
        evt.StopPropagation();
    }

    private void ConfirmDebugStageJump()
    {
        if (!isDebugBuildCached)
            return;

        string rawStage = debugStageJumpInput != null ? debugStageJumpInput.value : string.Empty;
        if (!int.TryParse(rawStage, out int targetStage) || targetStage <= 0)
        {
            SetDebugStageJumpStatus("1 이상의 스테이지 번호를 입력하세요.");
            return;
        }

        GameManager gm = FindFirstObjectByType<GameManager>();
        if (gm == null)
        {
            SetDebugStageJumpStatus("GameManager를 찾을 수 없습니다.");
            return;
        }

        if (gm.LoadStageImmediateForDebug(targetStage))
        {
            HideDebugStageJumpPopup();
            DevLog.Log($"[Debug Stage Jump] stage={targetStage}");
            return;
        }

        SetDebugStageJumpStatus($"{targetStage} 스테이지를 찾을 수 없습니다.");
    }

    private void SetDebugStageJumpStatus(string message)
    {
        if (debugStageJumpStatusLabel != null)
            debugStageJumpStatusLabel.text = message ?? string.Empty;
    }

    private void ShowResetDataConfirmPopup()
    {
        FirebaseBootstrap.LogEvent("reset_data_warning_popup_open");
        if (resetConfirmOverlay != null)
            resetConfirmOverlay.style.display = DisplayStyle.Flex;
    }

    private void HideResetDataConfirmPopup()
    {
        if (resetConfirmOverlay != null)
            resetConfirmOverlay.style.display = DisplayStyle.None;
    }

    private void ConfirmResetData()
    {
        FirebaseBootstrap.LogEvent("reset_data_confirmed");
        FirebaseBootstrap.LogBreadcrumb("reset_data_confirmed");

        try
        {
            if (ES3.KeyExists(SaveKeySoundOn)) ES3.DeleteKey(SaveKeySoundOn);
            if (ES3.KeyExists(SaveKeyVibrationOn)) ES3.DeleteKey(SaveKeyVibrationOn);
            if (ES3.KeyExists(SaveKeyLanguageSelection)) ES3.DeleteKey(SaveKeyLanguageSelection);
            if (ES3.KeyExists(SaveKeyCurrentHearts)) ES3.DeleteKey(SaveKeyCurrentHearts);
            if (ES3.KeyExists(SaveKeyCurrentHeartsMax)) ES3.DeleteKey(SaveKeyCurrentHeartsMax);
            // 힌트·스킵 충전, 하트 대기 타이머, 튜토리얼 확인 플래그도 함께 지운다.
            // 광고 제거 권한(RemoveAdsEntitled)은 결제 자산이라 의도적으로 남긴다.
            string[] extraKeys =
            {
                SaveKeyHintCharges, SaveKeyHintNextRechargeUnix,
                SaveKeySkipCharges, SaveKeySkipNextRechargeUnix,
                SaveKeyHeartWaitRefillUnix
            };
            for (int i = 0; i < extraKeys.Length; i++)
            {
                if (ES3.KeyExists(extraKeys[i])) ES3.DeleteKey(extraKeys[i]);
            }
            for (int i = 0; i < helpTutorialEntries.Count; i++)
            {
                string tutorialId = helpTutorialEntries[i] != null ? helpTutorialEntries[i].id : null;
                if (string.IsNullOrEmpty(tutorialId))
                    continue;
                string dismissedKey = GetTutorialDismissedKey(tutorialId);
                string seenKey = GetTutorialSeenInSettingsKey(tutorialId);
                if (ES3.KeyExists(dismissedKey)) ES3.DeleteKey(dismissedKey);
                if (ES3.KeyExists(seenKey)) ES3.DeleteKey(seenKey);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[GameMainUIController] 설정 초기화(ES3) 실패: {e.Message}");
            FirebaseBootstrap.LogNonFatalException(e, "ConfirmResetData ES3 delete failed");
        }

        PlayerPrefs.DeleteKey(SaveKeySoundOn);
        PlayerPrefs.DeleteKey(SaveKeyVibrationOn);
        PlayerPrefs.DeleteKey(SaveKeyLanguageSelection);
        PlayerPrefs.DeleteKey(SaveKeyCurrentHearts);
        PlayerPrefs.DeleteKey(SaveKeyCurrentHeartsMax);
        PlayerPrefs.DeleteKey(SaveKeyHintCharges);
        PlayerPrefs.DeleteKey(SaveKeyHintNextRechargeUnix);
        PlayerPrefs.DeleteKey(SaveKeySkipCharges);
        PlayerPrefs.DeleteKey(SaveKeySkipNextRechargeUnix);
        PlayerPrefs.DeleteKey(SaveKeyHeartWaitRefillUnix);
        for (int i = 0; i < helpTutorialEntries.Count; i++)
        {
            string tutorialId = helpTutorialEntries[i] != null ? helpTutorialEntries[i].id : null;
            if (string.IsNullOrEmpty(tutorialId))
                continue;
            PlayerPrefs.DeleteKey(GetTutorialDismissedKey(tutorialId));
            PlayerPrefs.DeleteKey(GetTutorialSeenInSettingsKey(tutorialId));
        }
        // 하트 안내 말풍선도 다시 보이게 한다. IntroSeen은 인트로 스킵 허용 플래그라 의도적으로 남긴다.
        PlayerPrefs.DeleteKey(HeartTipShownPreferenceKey);
        PlayerPrefs.Save();

        FinalEndingProgressStore.ClearEndingProgress();
        AchievementProgressStore.ClearProgress();
        StageStarsStore.Clear();
        ChapterBossStore.Clear();
        DailyChallengeStore.Clear();
        GameManager.ClearSavedStageProgress();
        GameManager.ClearSavedLabStage();

        // 메모리 값도 초기 상태로 되돌린다.
        hintCharges = MaxHintCharges;
        skipCharges = MaxSkipCharges;
        hintNextRechargeUnix = 0L;
        skipNextRechargeUnix = 0L;
        idleStageHintBonus = 0;
        stuckHintStage = 0;
        freeSkipStage = 0;
        StopSkipButtonBounce();
        heartWaitRefillUnix = 0L;

        isSoundOn = true;
        isVibrationOn = true;
        IsVibrationEnabled = true;
        GameplayFeedback.Level = GameplayFeedback.EffectLevel.Full;
        selectedLanguageCode = GameLocalization.LanguageAuto;
        activeLanguageCode = GameLocalization.ResolveSystemLanguageCode();
        RefreshSoundSwitchVisual();
        RefreshVibrationSwitchVisual();
        ApplySoundSwitchToAudioListener();
        ApplyLocalizationForCurrentLanguage();

        HideResetDataConfirmPopup();
        HideSettingPopup();

        GameManager gm = FindFirstObjectByType<GameManager>();
        if (gm != null)
            gm.ResetProgressAndRestartToFirstStage();
    }

    private void OpenPrivacyPolicy()
    {
        FirebaseBootstrap.LogEvent("open_external_link", new Dictionary<string, object>
        {
            { "link_type", "privacy_policy" }
        });
        Application.OpenURL(PrivacyUrl);
    }

    private void OpenTerms()
    {
        FirebaseBootstrap.LogEvent("open_external_link", new Dictionary<string, object>
        {
            { "link_type", "terms" }
        });
        Application.OpenURL(PrivacyUrl);
    }

    private void OpenSupportEmail()
    {
        FirebaseBootstrap.LogEvent("open_support_email", new Dictionary<string, object>
        {
            { "channel", "mailto" }
        });
        string subject = Uri.EscapeDataString("ZeroStep Support Request");
        string body = Uri.EscapeDataString(BuildSupportEmailBody());
        Application.OpenURL($"mailto:{SupportEmailAddress}?subject={subject}&body={body}");
    }

    private static string BuildSupportEmailBody()
    {
        return
            "Hello ZeroStep Team,\n\n" +
            "Current Device Information:\n" +
            $"- Device Model: {SystemInfo.deviceModel}\n" +
            $"- Device Name: {SystemInfo.deviceName}\n" +
            $"- Operating System: {SystemInfo.operatingSystem}\n" +
            $"- System Language: {Application.systemLanguage}\n\n" +
            "Game Version Information:\n" +
            $"- App Version: {Application.version}\n" +
            $"- Unity Version: {Application.unityVersion}\n\n" +
            "Message:\n" +
            "(Please write your message here.)\n";
    }

    private void LoadSavedSettings()
    {
        isSoundOn = LoadSettingBool(SaveKeySoundOn, true);
        isVibrationOn = LoadSettingBool(SaveKeyVibrationOn, true);
        selectedLanguageCode = GameLocalization.NormalizeSelectionCode(
            LoadSettingString(SaveKeyLanguageSelection, GameLocalization.LanguageAuto));
        activeLanguageCode = GameLocalization.ResolveActiveLanguageCode(selectedLanguageCode);
    }

    private static bool LoadSettingBool(string key, bool defaultValue)
    {
        try
        {
            if (ES3.KeyExists(key))
                return ES3.Load<bool>(key);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[GameMainUIController] 설정 로드 실패({key}): {e.Message}");
            FirebaseBootstrap.LogNonFatalException(e, $"LoadSettingBool failed: {key}");
        }

        if (PlayerPrefs.HasKey(key))
            return PlayerPrefs.GetInt(key, defaultValue ? 1 : 0) == 1;
        return defaultValue;
    }

    private static void SaveSettingBool(string key, bool value)
    {
        try
        {
            ES3.Save(key, value);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[GameMainUIController] 설정 저장 실패({key}): {e.Message}");
            FirebaseBootstrap.LogNonFatalException(e, $"SaveSettingBool failed: {key}");
        }

        PlayerPrefs.SetInt(key, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    private static int LoadSettingInt(string key, int defaultValue)
    {
        try
        {
            if (ES3.KeyExists(key))
                return ES3.Load<int>(key);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[GameMainUIController] 정수 설정 로드 실패({key}): {e.Message}");
            FirebaseBootstrap.LogNonFatalException(e, $"LoadSettingInt failed: {key}");
        }

        return PlayerPrefs.GetInt(key, defaultValue);
    }

    private static void SaveSettingInt(string key, int value)
    {
        try
        {
            ES3.Save(key, value);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[GameMainUIController] 정수 설정 저장 실패({key}): {e.Message}");
            FirebaseBootstrap.LogNonFatalException(e, $"SaveSettingInt failed: {key}");
        }

        PlayerPrefs.SetInt(key, value);
        PlayerPrefs.Save();
    }

    private static long LoadSettingLong(string key, long defaultValue)
    {
        try
        {
            if (ES3.KeyExists(key))
                return ES3.Load<long>(key);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[GameMainUIController] long 설정 로드 실패({key}): {e.Message}");
            FirebaseBootstrap.LogNonFatalException(e, $"LoadSettingLong failed: {key}");
        }

        string rawValue = PlayerPrefs.GetString(key, defaultValue.ToString());
        return long.TryParse(rawValue, out long parsed) ? parsed : defaultValue;
    }

    private static void SaveSettingLong(string key, long value)
    {
        try
        {
            ES3.Save(key, value);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[GameMainUIController] long 설정 저장 실패({key}): {e.Message}");
            FirebaseBootstrap.LogNonFatalException(e, $"SaveSettingLong failed: {key}");
        }

        PlayerPrefs.SetString(key, value.ToString());
        PlayerPrefs.Save();
    }

    private static string LoadSettingString(string key, string defaultValue)
    {
        try
        {
            if (ES3.KeyExists(key))
                return ES3.Load<string>(key);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[GameMainUIController] 문자열 설정 로드 실패({key}): {e.Message}");
            FirebaseBootstrap.LogNonFatalException(e, $"LoadSettingString failed: {key}");
        }

        return PlayerPrefs.GetString(key, defaultValue);
    }

    private static void SaveSettingString(string key, string value)
    {
        string safeValue = value ?? string.Empty;
        try
        {
            ES3.Save(key, safeValue);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[GameMainUIController] 문자열 설정 저장 실패({key}): {e.Message}");
            FirebaseBootstrap.LogNonFatalException(e, $"SaveSettingString failed: {key}");
        }

        PlayerPrefs.SetString(key, safeValue);
        PlayerPrefs.Save();
    }

    private void AssignSprite(Image targetImage, string resourcePath, string fileName)
    {
        if (targetImage == null)
            return;
        Sprite sprite = Resources.Load<Sprite>(resourcePath);
        if (sprite != null)
        {
            targetImage.sprite = null;
            targetImage.image = sprite.texture;
            targetImage.scaleMode = ScaleMode.ScaleToFit;
            targetImage.style.overflow = Overflow.Visible;
            targetImage.uv = new Rect(0f, 0f, 1f, 1f);
        }
        else
            Debug.LogWarning($"[GameMainUIController] Resources/{resourcePath} ({fileName}) 스프라이트를 찾을 수 없습니다.");
    }

    private void AssignTexture(Image targetImage, string resourcePath, string fileName)
    {
        if (targetImage == null)
            return;

        Texture2D texture = Resources.Load<Texture2D>(resourcePath);
        if (texture == null)
        {
            Sprite[] sprites = Resources.LoadAll<Sprite>(resourcePath);
            if (sprites != null && sprites.Length > 0 && sprites[0] != null)
                texture = sprites[0].texture;
        }

        if (texture != null)
        {
            targetImage.sprite = null;
            targetImage.image = texture;
            targetImage.tintColor = ResolveIconTint(targetImage);
            targetImage.scaleMode = ScaleMode.ScaleToFit;
            targetImage.style.overflow = Overflow.Visible;
            targetImage.uv = new Rect(0f, 0f, 1f, 1f);
        }
        else
            Debug.LogWarning($"[GameMainUIController] Resources/{resourcePath} ({fileName}) 텍스처를 찾을 수 없습니다.");
    }

    private void InitializeBannerAd()
    {
        if (ShouldDisableAdsForDevelopmentBuild())
        {
            MarkAdsReadyWithoutLoading("initialize");
            return;
        }

#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        SetBannerPlaceholderText(isDebugBuildCached ? T("banner_loading_test") : T("banner_loading"));
        MobileAds.RaiseAdEventsOnUnityMainThread = true;
        MobileAds.Initialize(_ =>
        {
            pendingBannerLoadFromInitialize = true;
            pendingRewardedAdLoadFromInitialize = true;
            pendingStageSkipRewardedAdLoadFromInitialize = true;
            pendingInterstitialLoadFromInitialize = true;
        });
#else
        splashBannerReady = true;
        splashHeartRewardedReady = true;
        splashStageSkipRewardedReady = true;
        splashInterstitialReady = true;
        SetBannerPlaceholderText(T("banner_default"));
#endif
    }

#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
    private string ResolveRewardedAdUnitId()
    {
        bool useTestAdUnit = isDebugBuildCached;
#if UNITY_ANDROID
        return useTestAdUnit ? AndroidTestRewardedAdUnitId : AndroidReleaseRewardedAdUnitId;
#elif UNITY_IOS
        return useTestAdUnit ? IOSTestRewardedAdUnitId : IOSReleaseRewardedAdUnitId;
#else
        return string.Empty;
#endif
    }

    private string ResolveStageSkipRewardedAdUnitId()
    {
        bool useTestAdUnit = isDebugBuildCached;
#if UNITY_ANDROID
        return useTestAdUnit ? AndroidTestStageSkipRewardedAdUnitId : AndroidReleaseStageSkipRewardedAdUnitId;
#elif UNITY_IOS
        return useTestAdUnit ? IOSTestStageSkipRewardedAdUnitId : IOSReleaseStageSkipRewardedAdUnitId;
#else
        return string.Empty;
#endif
    }

    private string ResolveStageTransitionInterstitialAdUnitId()
    {
        bool useTestAdUnit = isDebugBuildCached;
#if UNITY_ANDROID
        return useTestAdUnit ? AndroidTestInterstitialAdUnitId : AndroidReleaseInterstitialAdUnitId;
#elif UNITY_IOS
        return useTestAdUnit ? IOSTestInterstitialAdUnitId : IOSReleaseInterstitialAdUnitId;
#else
        return string.Empty;
#endif
    }

    private void LoadRewardedAd()
    {
        if (ShouldDisableAdsForDevelopmentBuild())
        {
            splashHeartRewardedReady = true;
            UpdateHeartRefillButtonState();
            return;
        }

        if (isRewardedAdLoading)
            return;

        if (rewardedAd != null && rewardedAd.CanShowAd())
        {
            splashHeartRewardedReady = true;
            UpdateHeartRefillButtonState();
            return;
        }

        string adUnitId = ResolveRewardedAdUnitId();
        if (string.IsNullOrEmpty(adUnitId))
        {
            splashHeartRewardedReady = true;
            return;
        }

        isRewardedAdLoading = true;
        RewardedAd.Load(adUnitId, new AdRequest(), (RewardedAd ad, LoadAdError loadError) =>
        {
            isRewardedAdLoading = false;
            if (loadError != null || ad == null)
            {
                splashHeartRewardedReady = true;
                string errorMessage = loadError != null ? loadError.GetMessage() : "unknown";
                Debug.LogWarning($"[GameMainUIController] Rewarded ad load failed: {errorMessage}");
                ScheduleRewardedAdRetry();
                UpdateHeartRefillButtonState();
                return;
            }

            splashHeartRewardedReady = true;
            rewardedAdLastLoadFailed = false;
            rewardedAdLoadRetryCount = 0;
            nextRewardedAdRetryTime = -1f;
            DestroyRewardedAd();
            rewardedAd = ad;
            rewardEarnedThisShow = false;

            rewardedAd.OnAdFullScreenContentClosed += HandleRewardedAdFullScreenClosed;
            rewardedAd.OnAdFullScreenContentFailed += HandleRewardedAdFullScreenFailed;

            DevLog.Log($"[GameMainUIController] Rewarded ad loaded. unitId={adUnitId}, testMode={(isDebugBuildCached ? 1 : 0)}");
            UpdateHeartRefillButtonState();
        });
    }

    private void LoadStageSkipRewardedAd()
    {
        if (ShouldDisableAdsForDevelopmentBuild())
        {
            splashStageSkipRewardedReady = true;
            return;
        }

        if (isStageSkipRewardedAdLoading)
            return;

        if (stageSkipRewardedAd != null && stageSkipRewardedAd.CanShowAd())
        {
            splashStageSkipRewardedReady = true;
            return;
        }

        string adUnitId = ResolveStageSkipRewardedAdUnitId();
        if (string.IsNullOrEmpty(adUnitId))
        {
            splashStageSkipRewardedReady = true;
            return;
        }

        isStageSkipRewardedAdLoading = true;
        RewardedAd.Load(adUnitId, new AdRequest(), (RewardedAd ad, LoadAdError loadError) =>
        {
            isStageSkipRewardedAdLoading = false;
            if (loadError != null || ad == null)
            {
                splashStageSkipRewardedReady = true;
                string errorMessage = loadError != null ? loadError.GetMessage() : "unknown";
                Debug.LogWarning($"[GameMainUIController] Stage skip rewarded ad load failed: {errorMessage}");
                return;
            }

            splashStageSkipRewardedReady = true;
            DestroyStageSkipRewardedAd();
            stageSkipRewardedAd = ad;
            stageSkipRewardEarnedThisShow = false;
            stageSkipRewardedAd.OnAdFullScreenContentClosed += HandleStageSkipRewardedAdFullScreenClosed;
            stageSkipRewardedAd.OnAdFullScreenContentFailed += HandleStageSkipRewardedAdFullScreenFailed;

            DevLog.Log($"[GameMainUIController] Stage skip rewarded ad loaded. unitId={adUnitId}, testMode={(isDebugBuildCached ? 1 : 0)}");
        });
    }

    private void LoadStageTransitionInterstitialAd()
    {
        if (!ShouldLoadStageTransitionInterstitials())
        {
            splashInterstitialReady = true;
            DestroyStageTransitionInterstitialAd();
            return;
        }

        if (isStageTransitionInterstitialAdLoading)
            return;

        if (stageTransitionInterstitialAd != null && stageTransitionInterstitialAd.CanShowAd())
        {
            splashInterstitialReady = true;
            return;
        }

        string adUnitId = ResolveStageTransitionInterstitialAdUnitId();
        if (string.IsNullOrEmpty(adUnitId))
        {
            splashInterstitialReady = true;
            return;
        }

        isStageTransitionInterstitialAdLoading = true;
        InterstitialAd.Load(adUnitId, new AdRequest(), (InterstitialAd ad, LoadAdError loadError) =>
        {
            isStageTransitionInterstitialAdLoading = false;
            if (!ShouldLoadStageTransitionInterstitials())
            {
                splashInterstitialReady = true;
                ad?.Destroy();
                return;
            }

            if (loadError != null || ad == null)
            {
                splashInterstitialReady = true;
                string errorMessage = loadError != null ? loadError.GetMessage() : "unknown";
                Debug.LogWarning($"[GameMainUIController] Stage transition interstitial load failed: {errorMessage}");
                return;
            }

            splashInterstitialReady = true;
            DestroyStageTransitionInterstitialAd();
            stageTransitionInterstitialAd = ad;
            stageTransitionInterstitialAd.OnAdFullScreenContentOpened += HandleStageTransitionInterstitialOpened;
            stageTransitionInterstitialAd.OnAdFullScreenContentClosed += HandleStageTransitionInterstitialClosed;
            stageTransitionInterstitialAd.OnAdFullScreenContentFailed += HandleStageTransitionInterstitialFailed;

            DevLog.Log($"[GameMainUIController] Stage transition interstitial loaded. unitId={adUnitId}, testMode={(isDebugBuildCached ? 1 : 0)}");
        });
    }

    private void ShowRewardedAdInternal()
    {
        if (ShouldDisableAdsForDevelopmentBuild())
        {
            CompleteHeartRefillAfterReward();
            return;
        }

        if (rewardedAd == null || !rewardedAd.CanShowAd())
        {
            SetHeartRefillStatus(T("heart_status_prepare_retry"));
            UpdateHeartRefillButtonState();
            LoadRewardedAd();
            return;
        }

        rewardEarnedThisShow = false;
        rewardedAd.Show(reward =>
        {
            rewardEarnedThisShow = true;
            CompleteHeartRefillAfterReward();
        });
    }

    private void TryShowAssistRewardedAd(string assistType, string rewardName, int rewardAmount, Action onRewardEarned)
    {
        if (ShouldDisableAdsForDevelopmentBuild())
        {
            FirebaseBootstrap.LogEvent($"{assistType}_reward_earned", new Dictionary<string, object>
            {
                { "reward_name", rewardName },
                { "reward_amount", rewardAmount },
                { "source", "development_build" }
            });
            onRewardEarned?.Invoke();
            return;
        }

        if (stageSkipRewardedAd == null || !stageSkipRewardedAd.CanShowAd())
        {
            FirebaseBootstrap.LogEvent($"{assistType}_reward_ad_not_ready");
            LoadStageSkipRewardedAd();
            ShowAssistAdUnavailableSnackbar(assistType);
            return;
        }

        pendingStageSkipRewardCompletionAction = onRewardEarned;
        pendingStageSkipRewardEventPrefix = assistType;
        stageSkipRewardEarnedThisShow = false;
        FirebaseBootstrap.LogEvent($"{assistType}_reward_ad_show");
        stageSkipRewardedAd.Show(_ =>
        {
            stageSkipRewardEarnedThisShow = true;
            FirebaseBootstrap.LogEvent($"{assistType}_reward_earned", new Dictionary<string, object>
            {
                { "reward_name", rewardName },
                { "reward_amount", rewardAmount }
            });
        });
    }

    private void ShowAssistAdUnavailableSnackbar(string assistType)
    {
        long nextRechargeUnix = assistType == "hint" ? hintNextRechargeUnix : skipNextRechargeUnix;
        string time = FormatAssistTimer(GetRemainingRechargeSeconds(nextRechargeUnix));
        string key = Application.internetReachability == NetworkReachability.NotReachable
            ? "snackbar_assist_ad_offline"
            : "snackbar_assist_ad_unavailable";
        ShowGameplaySnackbar(key, ("time", time));
    }

    private bool TryShowStageTransitionInterstitial(int completedStageIndex, Action onCompleted)
    {
        if (onCompleted == null)
            return false;

        if (!ShouldLoadStageTransitionInterstitials())
            return false;

        if (isStageTransitionInterstitialShowing)
            return true;

        if (stageTransitionInterstitialAd == null || !stageTransitionInterstitialAd.CanShowAd())
        {
            LoadStageTransitionInterstitialAd();
            return false;
        }

        pendingStageTransitionInterstitialCompletedStage = completedStageIndex;
        pendingStageTransitionInterstitialCompletionAction = onCompleted;
        isStageTransitionInterstitialShowing = true;
        FirebaseBootstrap.LogEvent(
            "stage_transition_interstitial_show",
            BuildStageTransitionInterstitialEventData(completedStageIndex));

        try
        {
            stageTransitionInterstitialAd.Show();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[GameMainUIController] Stage transition interstitial show threw: {ex.Message}");
            CompleteStageTransitionInterstitialFlow("exception");
        }

        return true;
    }

    private void HandleRewardedAdFullScreenClosed()
    {
        if (isWaitingForHeartRefill && !rewardEarnedThisShow)
            SetHeartRefillStatus(T("heart_status_no_reward"));

        DestroyRewardedAd();
        LoadRewardedAd();
        UpdateHeartRefillButtonState();
    }

    private void HandleRewardedAdFullScreenFailed(AdError adError)
    {
        string errorMessage = adError != null ? adError.GetMessage() : "unknown";
        Debug.LogWarning($"[GameMainUIController] Rewarded ad failed to show: {errorMessage}");
        SetHeartRefillStatus(T("heart_status_show_failed"));
        DestroyRewardedAd();
        LoadRewardedAd();
        UpdateHeartRefillButtonState();
    }

    private void HandleStageSkipRewardedAdFullScreenClosed()
    {
        bool shouldSkip = stageSkipRewardEarnedThisShow;
        Action completion = shouldSkip ? pendingStageSkipRewardCompletionAction : null;
        string eventPrefix = string.IsNullOrEmpty(pendingStageSkipRewardEventPrefix) ? "stage_skip" : pendingStageSkipRewardEventPrefix;
        pendingStageSkipRewardCompletionAction = null;

        if (!shouldSkip)
            FirebaseBootstrap.LogEvent($"{eventPrefix}_reward_not_earned");

        DestroyStageSkipRewardedAd();
        LoadStageSkipRewardedAd();

        if (shouldSkip)
            completion?.Invoke();
    }

    private void HandleStageSkipRewardedAdFullScreenFailed(AdError adError)
    {
        string errorMessage = adError != null ? adError.GetMessage() : "unknown";
        Debug.LogWarning($"[GameMainUIController] Stage skip rewarded ad failed to show: {errorMessage}");
        string eventPrefix = string.IsNullOrEmpty(pendingStageSkipRewardEventPrefix) ? "stage_skip" : pendingStageSkipRewardEventPrefix;
        FirebaseBootstrap.LogEvent($"{eventPrefix}_reward_show_failed");
        pendingStageSkipRewardCompletionAction = null;
        DestroyStageSkipRewardedAd();
        LoadStageSkipRewardedAd();
    }

    private void HandleStageTransitionInterstitialClosed()
    {
        CompleteStageTransitionInterstitialFlow("closed");
    }

    private void HandleStageTransitionInterstitialOpened()
    {
        int completedStageIndex = pendingStageTransitionInterstitialCompletedStage > 0
            ? pendingStageTransitionInterstitialCompletedStage
            : currentStageIndexForUI;
        var eventData = BuildStageTransitionInterstitialEventData(completedStageIndex);
        lastStageTransitionInterstitialShownRealtime = Time.realtimeSinceStartup;
        lastStageTransitionInterstitialShownStage = completedStageIndex;
        hasShownStageTransitionInterstitialThisSession = true;

        FirebaseBootstrap.LogEvent(
            "stage_transition_interstitial_opened",
            eventData);
    }

    private void HandleStageTransitionInterstitialFailed(AdError adError)
    {
        string errorMessage = adError != null ? adError.GetMessage() : "unknown";
        Debug.LogWarning($"[GameMainUIController] Stage transition interstitial failed to show: {errorMessage}");
        CompleteStageTransitionInterstitialFlow("failed");
    }

    private void CompleteStageTransitionInterstitialFlow(string resultType)
    {
        int completedStageIndex = pendingStageTransitionInterstitialCompletedStage > 0
            ? pendingStageTransitionInterstitialCompletedStage
            : currentStageIndexForUI;
        Action completion = pendingStageTransitionInterstitialCompletionAction;
        pendingStageTransitionInterstitialCompletionAction = null;
        pendingStageTransitionInterstitialCompletedStage = 0;
        isStageTransitionInterstitialShowing = false;

        DestroyStageTransitionInterstitialAd();
        if (ShouldLoadStageTransitionInterstitials())
            LoadStageTransitionInterstitialAd();

        var eventData = BuildStageTransitionInterstitialEventData(completedStageIndex);
        eventData["result"] = resultType;
        FirebaseBootstrap.LogEvent("stage_transition_interstitial_complete", eventData);
        completion?.Invoke();
    }

    private void LoadBannerAd()
    {
        DestroyBannerAd();

        if (ShouldDisableAdsForDevelopmentBuild())
        {
            MarkAdsReadyWithoutLoading("load_banner");
            return;
        }

        string adUnitId = ResolveBannerAdUnitId();
        if (string.IsNullOrEmpty(adUnitId))
        {
            splashBannerReady = true;
            Debug.LogWarning("[GameMainUIController] 현재 플랫폼에서 Banner Ad Unit ID를 찾을 수 없습니다.");
            return;
        }

        AdSize adSize = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth);
        reservedBannerHeightPx = Mathf.Max(reservedBannerHeightPx, ConvertDpToPixels(adSize.Height));
        RefreshBottomLayout(force: true);
        bannerView = new BannerView(adUnitId, adSize, AdPosition.Bottom);
        bannerView.OnBannerAdLoaded += HandleBannerAdLoaded;
        bannerView.OnBannerAdLoadFailed += HandleBannerAdLoadFailed;
        bannerView.LoadAd(new AdRequest());

        DevLog.Log($"[GameMainUIController] Banner ad load requested. unitId={adUnitId}, testMode={(isDebugBuildCached ? 1 : 0)}");
    }

    private string ResolveBannerAdUnitId()
    {
        bool useTestAdUnit = isDebugBuildCached;
#if UNITY_ANDROID
        return useTestAdUnit ? AndroidTestBannerAdUnitId : AndroidReleaseBannerAdUnitId;
#elif UNITY_IOS
        return useTestAdUnit ? IOSTestBannerAdUnitId : IOSReleaseBannerAdUnitId;
#else
        return string.Empty;
#endif
    }

    private void DestroyRewardedAd()
    {
        if (rewardedAd == null)
            return;

        rewardedAd.OnAdFullScreenContentClosed -= HandleRewardedAdFullScreenClosed;
        rewardedAd.OnAdFullScreenContentFailed -= HandleRewardedAdFullScreenFailed;
        rewardedAd.Destroy();
        rewardedAd = null;
    }

    private void DestroyStageSkipRewardedAd()
    {
        if (stageSkipRewardedAd == null)
            return;

        stageSkipRewardedAd.OnAdFullScreenContentClosed -= HandleStageSkipRewardedAdFullScreenClosed;
        stageSkipRewardedAd.OnAdFullScreenContentFailed -= HandleStageSkipRewardedAdFullScreenFailed;
        stageSkipRewardedAd.Destroy();
        stageSkipRewardedAd = null;
    }

    private void DestroyStageTransitionInterstitialAd()
    {
        if (stageTransitionInterstitialAd == null)
            return;

        stageTransitionInterstitialAd.OnAdFullScreenContentOpened -= HandleStageTransitionInterstitialOpened;
        stageTransitionInterstitialAd.OnAdFullScreenContentClosed -= HandleStageTransitionInterstitialClosed;
        stageTransitionInterstitialAd.OnAdFullScreenContentFailed -= HandleStageTransitionInterstitialFailed;
        stageTransitionInterstitialAd.Destroy();
        stageTransitionInterstitialAd = null;
        isStageTransitionInterstitialShowing = false;
    }

    private void HandleBannerAdLoaded()
    {
        splashBannerReady = true;
        bannerLoadRetryCount = 0;
        nextBannerRetryTime = -1f;
        if (bannerView != null)
        {
            // 앱 콘텐츠가 없는 스플래시 위에는 배너를 띄우지 않는다.
            if (isSplashActive)
            {
                bannerView.Hide();
                pendingBannerShowAfterSplash = true;
            }
            else
            {
                bannerView.Show();
            }
        }

        if (bannerView != null)
        {
            float loadedBannerHeight = bannerView.GetHeightInPixels();
            if (loadedBannerHeight > 0f)
            {
                reservedBannerHeightPx = loadedBannerHeight;
                nextBannerHeightPollTime = 0f;
                RefreshBottomLayout(force: true);
            }
        }

        if (bannerAdContainer != null)
            bannerAdContainer.style.backgroundColor = new StyleColor(new Color(0f, 0f, 0f, 0f));

        if (bannerAdPlaceholder != null)
            bannerAdPlaceholder.style.display = DisplayStyle.None;
    }

    private void HandleBannerAdLoadFailed(LoadAdError loadError)
    {
        splashBannerReady = true;
        string errorMessage = loadError != null ? loadError.GetMessage() : "unknown";
        Debug.LogWarning($"[GameMainUIController] Banner ad load failed: {errorMessage}");
        reservedBannerHeightPx = 0f;
        RefreshBottomLayout(force: true);
        SetBannerPlaceholderText(T("banner_load_failed"));
        nextBannerRetryTime = Time.unscaledTime + BannerRetryBaseDelaySeconds * Mathf.Min(4, 1 + bannerLoadRetryCount);
        bannerLoadRetryCount++;
    }
#endif

#if UNITY_EDITOR || (!UNITY_ANDROID && !UNITY_IOS)
    private void DestroyRewardedAd()
    {
    }

    private void DestroyStageSkipRewardedAd()
    {
    }

    private void DestroyStageTransitionInterstitialAd()
    {
    }
#endif

    private void SetBannerPlaceholderText(string text)
    {
        if (bannerAdPlaceholder == null)
            return;
        // 광고 로딩/실패 문구는 개발 빌드에서만 보여준다. 플레이어에게는 빈 영역으로 둔다.
        if (!isDebugBuildCached)
        {
            bannerAdPlaceholder.style.display = DisplayStyle.None;
            return;
        }
        bannerAdPlaceholder.style.display = DisplayStyle.Flex;
        bannerAdPlaceholder.text = text;
    }

    private void DestroyBannerAd()
    {
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        if (bannerView == null)
            return;
        bannerView.Destroy();
        bannerView = null;
        reservedBannerHeightPx = 0f;
        nextBannerHeightPollTime = 0f;
        RefreshBottomLayout(force: true);
#endif
    }

    private float EstimateInitialBannerHeightPx()
    {
        if (ShouldDisableAdsForDevelopmentBuild())
            return 0f;

#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        AdSize estimatedSize = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth);
        if (estimatedSize != null && estimatedSize.Height > 0)
            return ConvertDpToPixels(estimatedSize.Height);
#endif
        return 80f;
    }

    /// <summary>화면 픽셀 1px이 UI Toolkit 패널 단위로 몇인지 반환한다.</summary>
    private float GetScreenToPanelScale()
    {
        VisualElement root = uiDocument != null ? uiDocument.rootVisualElement : null;
        if (root != null && root.panel != null)
        {
            Vector2 origin = RuntimePanelUtils.ScreenToPanel(root.panel, Vector2.zero);
            Vector2 probe = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(100f, 0f));
            float scale = (probe.x - origin.x) / 100f;
            if (scale > 0.0001f && !float.IsNaN(scale) && !float.IsInfinity(scale))
                return scale;
        }

        PanelSettings panelSettings = uiDocument != null ? uiDocument.panelSettings : null;
        if (panelSettings != null && panelSettings.scaleMode == PanelScaleMode.ScaleWithScreenSize && Screen.width > 0 && Screen.height > 0)
        {
            Vector2Int reference = panelSettings.referenceResolution;
            float logWidth = Mathf.Log(Screen.width / Mathf.Max(1f, reference.x), 2f);
            float logHeight = Mathf.Log(Screen.height / Mathf.Max(1f, reference.y), 2f);
            float pixelsPerUnit = Mathf.Pow(2f, Mathf.Lerp(logWidth, logHeight, panelSettings.match));
            if (pixelsPerUnit > 0.0001f)
                return 1f / pixelsPerUnit;
        }

        return 1f;
    }

    private static float ConvertDpToPixels(float dp)
    {
        float dpi = Screen.dpi;
        if (dpi <= 0f)
            dpi = 160f;
        return Mathf.Ceil(dp * (dpi / 160f));
    }

    private void RefreshBottomLayout(bool force)
    {
        Rect currentSafeArea = Screen.safeArea;
        bool screenChanged = cachedScreenWidth != Screen.width || cachedScreenHeight != Screen.height;
        bool safeAreaChanged = !IsSameRect(cachedSafeArea, currentSafeArea);
        bool gameplayLayoutPending = !hasResolvedGameplayLayout;
        bool responsiveLayoutPending = activeResponsiveLayoutProfile == ResponsiveLayoutProfile.Unknown;

#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        if (bannerView != null)
        {
            if (force || Time.unscaledTime >= nextBannerHeightPollTime)
            {
                nextBannerHeightPollTime = Time.unscaledTime + Mathf.Max(0.1f, bannerHeightPollInterval);
                float liveBannerHeight = bannerView.GetHeightInPixels();
                if (liveBannerHeight > 0f && Mathf.Abs(liveBannerHeight - reservedBannerHeightPx) > 0.5f)
                {
                    reservedBannerHeightPx = liveBannerHeight;
                    force = true;
                }
            }
        }
#endif

        if (!force && !screenChanged && !safeAreaChanged && !gameplayLayoutPending && !responsiveLayoutPending)
            return;

        cachedScreenWidth = Screen.width;
        cachedScreenHeight = Screen.height;
        cachedSafeArea = currentSafeArea;

        // safe area와 배너 높이는 화면 픽셀 단위이고, style 값은 UI Toolkit 패널 단위다.
        // 패널은 가로 1080 기준으로 스케일되므로 반드시 변환해서 넣어야 기기 해상도와 무관하게 간격이 유지된다.
        float screenToPanel = GetScreenToPanelScale();
        float safeBottomScreenPx = Mathf.Max(0f, currentSafeArea.yMin);
        float bannerScreenPx = Mathf.Max(0f, reservedBannerHeightPx);
        float safeBottomPx = safeBottomScreenPx * screenToPanel;
        float safeTopPx = Mathf.Max(0f, Screen.height - currentSafeArea.yMax) * screenToPanel;
        float safeLeftPx = Mathf.Max(0f, currentSafeArea.xMin) * screenToPanel;
        float safeRightPx = Mathf.Max(0f, Screen.width - currentSafeArea.xMax) * screenToPanel;
        float bannerReservedBottomPx = bannerScreenPx * screenToPanel;
        float previousNoBannerReservePx = responsiveBottomBarNoBannerReservePx >= 0f
            ? responsiveBottomBarNoBannerReservePx
            : bottomBarNoBannerReservePx;
        // 프로필 판정은 화면 픽셀 기준 임계값을 쓰므로 화면 픽셀로 전달한다.
        float initialContentReservedBottomScreenPx = bannerScreenPx > 0.5f
            ? bannerScreenPx
            : Mathf.Max(0f, previousNoBannerReservePx) / Mathf.Max(0.0001f, screenToPanel);
        ApplyResponsiveLayoutMode(currentSafeArea, initialContentReservedBottomScreenPx);

        float noBannerReservedBottomPx = bannerReservedBottomPx > 0.5f ? 0f : Mathf.Max(0f, responsiveBottomBarNoBannerReservePx);
        float contentReservedBottomPx = Mathf.Max(bannerReservedBottomPx, noBannerReservedBottomPx);
        float totalReservedBottomPx = safeBottomPx + contentReservedBottomPx;
        float bottomBarSpacingPx = Mathf.Max(0f, responsiveBottomBarExtraSpacingPx);
        if (bannerReservedBottomPx > 0.5f)
        {
            // 배너 오클릭을 막기 위해 배너와 하단 버튼 사이 최소 간격을 dp 기준으로 보장한다.
            float minimumGapPx = ConvertDpToPixels(BannerToButtonsMinimumGapDp) * screenToPanel;
            bottomBarSpacingPx = Mathf.Max(bottomBarSpacingPx, minimumGapPx);
        }

        if (topBar != null)
            topBar.style.paddingTop = responsiveTopHudBasePaddingPx + safeTopPx;
        if (topHudBackdrop != null)
            topHudBackdrop.style.top = responsiveTopHudBackdropBaseTopPx + safeTopPx;

        if (bannerAdContainer != null)
        {
            bannerAdContainer.style.height = totalReservedBottomPx;
            bannerAdContainer.style.paddingBottom = safeBottomPx;
        }

        if (bottomBar != null)
        {
            bottomBar.style.marginBottom = 0f;
            bottomBar.style.bottom = totalReservedBottomPx + bottomBarSpacingPx;
        }

        if (stageSnackbar != null)
            stageSnackbar.style.bottom = totalReservedBottomPx + Mathf.Max(0f, stageSnackbarExtraSpacing);

        RefreshFinalCreditsLayout(totalReservedBottomPx, safeLeftPx, safeRightPx);
        hasResolvedGameplayLayout = false;
        ScheduleGameplayLayoutMetricsRefresh();
    }

    private void RefreshFinalCreditsLayout(float totalReservedBottomPx, float safeLeftPx, float safeRightPx)
    {
        float reservedBottom = Mathf.Max(0f, totalReservedBottomPx);
        float reservedLeft = Mathf.Max(0f, safeLeftPx);
        float reservedRight = Mathf.Max(0f, safeRightPx);

        if (finalCreditsSkipButton != null)
        {
            finalCreditsSkipButton.style.bottom = reservedBottom + FinalCreditsSkipBaseBottomPx;
            finalCreditsSkipButton.style.right = reservedRight + FinalCreditsSkipBaseRightPx;
        }

        if (finalCreditsButtonPanel != null)
            finalCreditsButtonPanel.style.bottom = reservedBottom + FinalCreditsButtonPanelBaseBottomPx;

        if (finalCreditsUpdatePanel != null)
        {
            finalCreditsUpdatePanel.style.bottom = reservedBottom + FinalCreditsUpdatePanelBaseBottomPx;
            finalCreditsUpdatePanel.style.left = reservedLeft + 24f;
            finalCreditsUpdatePanel.style.right = reservedRight + 24f;
        }

        if (finalCreditsScrollView != null)
            finalCreditsScrollView.style.paddingBottom = reservedBottom + 224f;
    }

    private void ApplyResponsiveLayoutMode(Rect safeArea, float contentReservedBottomPx)
    {
        VisualElement root = uiDocument != null ? uiDocument.rootVisualElement : null;

        float screenWidth = Mathf.Max(1f, Screen.width);
        float screenHeight = Mathf.Max(1f, Screen.height);
        float safeWidth = safeArea.width > 1f ? safeArea.width : screenWidth;
        float safeHeight = safeArea.height > 1f ? safeArea.height : screenHeight;
        float safeAspect = safeWidth / Mathf.Max(1f, safeHeight);
        bool portrait = safeHeight >= safeWidth;
        float usableHeight = Mathf.Max(1f, safeHeight - Mathf.Max(0f, contentReservedBottomPx));
        bool tablet4By3Portrait = portrait &&
                                  safeWidth >= TabletPortraitMinSafeWidthPx &&
                                  safeAspect >= TabletPortraitMinAspect &&
                                  safeAspect <= TabletPortraitMaxAspect;
        bool compactHeight = (!tablet4By3Portrait && portrait && usableHeight < CompactPortraitUsableHeightPx) ||
                             (!portrait && usableHeight < CompactLandscapeUsableHeightPx);
        bool largeScreen = safeWidth >= LargeScreenMinSafeWidthPx && safeHeight >= LargeScreenMinSafeHeightPx;

        ResponsiveLayoutProfile nextProfile;
        if (compactHeight)
            nextProfile = ResponsiveLayoutProfile.CompactHeight;
        else if (tablet4By3Portrait)
            nextProfile = ResponsiveLayoutProfile.Tablet4By3;
        else if (largeScreen)
            nextProfile = ResponsiveLayoutProfile.LargeScreen;
        else
            nextProfile = ResponsiveLayoutProfile.TallPhone;

        ConfigureResponsiveGameplayBudget(nextProfile);

        activeResponsiveLayoutProfile = nextProfile;

        float width = Screen.width > 0 ? Screen.width : (bottomBar != null ? bottomBar.resolvedStyle.width : safeWidth);
        bool ultraCompact = width > 0f && width < 620f;
        bool compact = width > 0f && width < 820f;
        SetClassEnabled(bottomBar, "bottom-bar-ultra-compact", ultraCompact);
        SetClassEnabled(bottomBar, "bottom-bar-compact", compact && !ultraCompact);

        bool isTallPhone = nextProfile == ResponsiveLayoutProfile.TallPhone;
        bool isTablet4By3 = nextProfile == ResponsiveLayoutProfile.Tablet4By3;
        bool isCompactHeight = nextProfile == ResponsiveLayoutProfile.CompactHeight;
        bool isLargeScreen = nextProfile == ResponsiveLayoutProfile.LargeScreen;

        SetResponsiveLayoutClasses(root, isTallPhone, isTablet4By3, isCompactHeight, isLargeScreen);
        SetResponsiveLayoutClasses(topBar, isTallPhone, isTablet4By3, isCompactHeight, isLargeScreen);
        SetResponsiveLayoutClasses(bottomBar, isTallPhone, isTablet4By3, isCompactHeight, isLargeScreen);
    }

    private void ConfigureResponsiveGameplayBudget(ResponsiveLayoutProfile profile)
    {
        responsiveTopHudBasePaddingPx = TopHudBasePaddingPx;
        responsiveTopHudBackdropBaseTopPx = TopHudBackdropBaseTopPx;
        topGameplayFloorNormalized = TallPhoneTopGameplayFloorNormalized;
        bottomGameplayFloorNormalized = TallPhoneBottomGameplayFloorNormalized;
        topGameplayGapNormalized = TallPhoneTopGameplayGapNormalized;
        bottomGameplayGapNormalized = TallPhoneBottomGameplayGapNormalized;
        minimumCenterBandNormalized = DefaultMinimumCenterBandNormalized;
        responsiveBottomBarExtraSpacingPx = bottomBarExtraSpacing;
        responsiveBottomBarNoBannerReservePx = bottomBarNoBannerReservePx;

        switch (profile)
        {
            case ResponsiveLayoutProfile.Tablet4By3:
                responsiveTopHudBasePaddingPx = TabletTopHudBasePaddingPx;
                responsiveTopHudBackdropBaseTopPx = TabletTopHudBackdropBaseTopPx;
                responsiveBottomBarExtraSpacingPx = TabletBottomBarExtraSpacingPx;
                topGameplayFloorNormalized = TabletTopGameplayFloorNormalized;
                bottomGameplayFloorNormalized = TabletBottomGameplayFloorNormalized;
                topGameplayGapNormalized = TabletTopGameplayGapNormalized;
                bottomGameplayGapNormalized = TabletBottomGameplayGapNormalized;
                break;
            case ResponsiveLayoutProfile.CompactHeight:
                responsiveTopHudBasePaddingPx = CompactTopHudBasePaddingPx;
                responsiveTopHudBackdropBaseTopPx = CompactTopHudBackdropBaseTopPx;
                responsiveBottomBarExtraSpacingPx = CompactBottomBarExtraSpacingPx;
                responsiveBottomBarNoBannerReservePx = Mathf.Min(bottomBarNoBannerReservePx, CompactBottomBarNoBannerReservePx);
                topGameplayFloorNormalized = CompactTopGameplayFloorNormalized;
                bottomGameplayFloorNormalized = CompactBottomGameplayFloorNormalized;
                topGameplayGapNormalized = CompactTopGameplayGapNormalized;
                bottomGameplayGapNormalized = CompactBottomGameplayGapNormalized;
                minimumCenterBandNormalized = CompactMinimumCenterBandNormalized;
                break;
            case ResponsiveLayoutProfile.LargeScreen:
                topGameplayFloorNormalized = LargeScreenTopGameplayFloorNormalized;
                bottomGameplayFloorNormalized = LargeScreenBottomGameplayFloorNormalized;
                topGameplayGapNormalized = LargeScreenTopGameplayGapNormalized;
                bottomGameplayGapNormalized = LargeScreenBottomGameplayGapNormalized;
                break;
        }

        if (VisualTheme.IsSoftClay)
        {
            // 점토 테마 HUD는 네온보다 훨씬 작다. 고정 하한(화면의 22~30%)을 낮춰 실제 UI 높이 + 작은 간격만 비우고
            // 나머지는 보드에 준다(칸이 커져 터치하기 쉬움).
            topGameplayFloorNormalized = ClayGameplayFloorNormalized;
            bottomGameplayFloorNormalized = ClayGameplayFloorNormalized;
            topGameplayGapNormalized = ClayTopGameplayGapNormalized;
            bottomGameplayGapNormalized = ClayBottomGameplayGapNormalized;
        }
    }

    private static void SetResponsiveLayoutClasses(VisualElement element, bool tallPhone, bool tablet4By3, bool compactHeight, bool largeScreen)
    {
        SetClassEnabled(element, LayoutTallPhoneClass, tallPhone);
        SetClassEnabled(element, LayoutTablet4By3Class, tablet4By3);
        SetClassEnabled(element, LayoutCompactHeightClass, compactHeight);
        SetClassEnabled(element, LayoutLargeScreenClass, largeScreen);
    }

    private static void SetClassEnabled(VisualElement element, string className, bool enabled)
    {
        if (element == null)
            return;

        element.EnableInClassList(className, enabled);
    }

    private void ScheduleGameplayLayoutMetricsRefresh()
    {
        VisualElement root = uiDocument != null ? uiDocument.rootVisualElement : null;
        if (root == null || gameplayLayoutMeasurementScheduled)
            return;

        gameplayLayoutMeasurementScheduled = true;
        root.schedule.Execute(() =>
        {
            gameplayLayoutMeasurementScheduled = false;
            UpdateGameplayLayoutMetrics();
        }).StartingIn(0);
    }

    private void UpdateGameplayLayoutMetrics()
    {
        if (uiDocument == null)
            return;

        VisualElement root = uiDocument.rootVisualElement;
        if (root == null)
            return;

        float rootHeight = root.resolvedStyle.height;
        if (float.IsNaN(rootHeight) || float.IsInfinity(rootHeight) || rootHeight <= 1f)
            return;

        bool topLayoutResolved = topBar == null || (topBar.worldBound.height > 1f && !float.IsNaN(topBar.worldBound.yMax));
        bool bottomLayoutResolved = bottomBar == null || (bottomBar.worldBound.height > 1f && !float.IsNaN(bottomBar.worldBound.yMin));
        if (!topLayoutResolved || !bottomLayoutResolved)
            return;

        float topReservedPx = 0f;
        if (topBar != null)
            topReservedPx = Mathf.Clamp(topBar.worldBound.yMax, 0f, rootHeight);

        float bottomReservedPx = 0f;
        if (bottomBar != null)
            bottomReservedPx = Mathf.Clamp(rootHeight - bottomBar.worldBound.yMin, 0f, rootHeight);

        topReservedPx += rootHeight * Mathf.Max(0f, topGameplayGapNormalized);
        bottomReservedPx += rootHeight * Mathf.Max(0f, bottomGameplayGapNormalized);

        float measuredTop = Mathf.Clamp01(topReservedPx / rootHeight);
        float measuredBottom = Mathf.Clamp01(bottomReservedPx / rootHeight);
        float nextTop = Mathf.Max(measuredTop, Mathf.Clamp01(topGameplayFloorNormalized));
        float nextBottom = Mathf.Max(measuredBottom, Mathf.Clamp01(bottomGameplayFloorNormalized));
        ClampGameplayMarginsForCenterBand(ref nextTop, ref nextBottom, minimumCenterBandNormalized, measuredTop, measuredBottom);
        float centerBand = Mathf.Clamp01(1f - nextTop - nextBottom);
        bool changed = !hasResolvedGameplayLayout ||
                       Mathf.Abs(nextTop - topGameplayMarginNormalized) > 0.002f ||
                       Mathf.Abs(nextBottom - bottomGameplayMarginNormalized) > 0.002f;

        topGameplayMarginNormalized = nextTop;
        bottomGameplayMarginNormalized = nextBottom;
        hasResolvedGameplayLayout = true;

        LogResponsiveLayoutDiagnosticsIfNeeded(centerBand);

        if (changed)
            GameplayLayoutChanged?.Invoke();
    }

    private static void ClampGameplayMarginsForCenterBand(ref float top, ref float bottom, float minimumCenterBand, float hardTop, float hardBottom)
    {
        float maxReserved = Mathf.Clamp01(1f - Mathf.Clamp01(minimumCenterBand));
        float reserved = top + bottom;
        if (reserved <= maxReserved || reserved <= 0.0001f)
            return;

        hardTop = Mathf.Clamp01(hardTop);
        hardBottom = Mathf.Clamp01(hardBottom);
        float hardReserved = hardTop + hardBottom;
        if (hardReserved >= maxReserved)
        {
            top = hardTop;
            bottom = hardBottom;
            return;
        }

        float topExtra = Mathf.Max(0f, top - hardTop);
        float bottomExtra = Mathf.Max(0f, bottom - hardBottom);
        float removable = topExtra + bottomExtra;
        if (removable <= 0.0001f)
            return;

        float excess = Mathf.Min(reserved - maxReserved, removable);
        top = Mathf.Clamp01(top - excess * (topExtra / removable));
        bottom = Mathf.Clamp01(bottom - excess * (bottomExtra / removable));
    }

    private void LogResponsiveLayoutDiagnosticsIfNeeded(float centerBand)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        bool shouldLog = activeResponsiveLayoutProfile != lastLoggedResponsiveLayoutProfile ||
                         Mathf.Abs(topGameplayMarginNormalized - lastLoggedTopGameplayMarginNormalized) > 0.01f ||
                         Mathf.Abs(bottomGameplayMarginNormalized - lastLoggedBottomGameplayMarginNormalized) > 0.01f ||
                         Mathf.Abs(centerBand - lastLoggedCenterBandNormalized) > 0.01f;
        if (!shouldLog)
            return;

        Rect safe = Screen.safeArea;
        float aspect = safe.height > 1f ? safe.width / safe.height : 0f;
        DevLog.Log($"[GameMainUIController] ResponsiveLayout profile={activeResponsiveLayoutProfile} viewport={Screen.width}x{Screen.height} safe=({safe.x:F0},{safe.y:F0},{safe.width:F0},{safe.height:F0}) aspect={aspect:F3} top={topGameplayMarginNormalized:F3} bottom={bottomGameplayMarginNormalized:F3} center={centerBand:F3}");
        lastLoggedResponsiveLayoutProfile = activeResponsiveLayoutProfile;
        lastLoggedTopGameplayMarginNormalized = topGameplayMarginNormalized;
        lastLoggedBottomGameplayMarginNormalized = bottomGameplayMarginNormalized;
        lastLoggedCenterBandNormalized = centerBand;
#endif
    }

    private static bool IsSameRect(Rect a, Rect b)
    {
        return Mathf.Abs(a.x - b.x) < 0.5f &&
               Mathf.Abs(a.y - b.y) < 0.5f &&
               Mathf.Abs(a.width - b.width) < 0.5f &&
               Mathf.Abs(a.height - b.height) < 0.5f;
    }

#if UNITY_EDITOR
    private void Reset()
    {
        AutoAssignUISoundClipsInEditor();
    }

    private void OnValidate()
    {
        AutoAssignUISoundClipsInEditor();
    }

    private void AutoAssignUISoundClipsInEditor()
    {
        AssignClipIfMissing(ref clickSfxClip, "Assets/Resources/Sounds/click.wav");
        AssignClipIfMissing(ref cancelSfxClip, "Assets/Resources/Sounds/cancel.wav");
        AssignClipIfMissing(ref confirmSfxClip, "Assets/Resources/Sounds/confirm.wav");
        AssignClipIfMissing(ref snackbarSfxClip, "Assets/Resources/Sounds/snackbar.wav");
        AssignClipIfMissing(ref hintSfxClip, "Assets/Resources/Sounds/hint.wav");
        AssignClipIfMissing(ref skipSfxClip, "Assets/Resources/Sounds/skip.wav");
    }

    private static void AssignClipIfMissing(ref AudioClip target, string assetPath)
    {
        if (target != null)
            return;
        target = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
    }
#endif

    public void PlayStageClearGlow()
    {
        stageClearAnimationVersion++;
        int version = stageClearAnimationVersion;
        float intensity = GameplayFeedback.Intensity;
        PlayStageClearGlowForElement(stageContainer, version, 1f + 0.05f * intensity, 0.92f);
        PlayStageClearGlowForElement(gameProgressBar, version, 1f + 0.08f * intensity, 1f);
    }

    public void ResetTransientStageClearVisuals()
    {
        stageClearAnimationVersion++;
        ResetGameplayFeedbackPulseVisuals();
        ResetStageClearElement(stageContainer);
        ResetStageClearElement(gameProgressBar);
    }

    private void PlayStageClearGlowForElement(VisualElement element, int version, float peakScale, float lowOpacity)
    {
        if (element == null)
            return;

        float intensity = GameplayFeedback.Intensity;
        element.style.opacity = 1f;
        element.style.scale = new StyleScale(new Scale(Vector3.one));
        element.schedule.Execute(() =>
        {
            if (version != stageClearAnimationVersion)
                return;
            element.style.opacity = lowOpacity;
            if (intensity > 0f)
                element.style.scale = new StyleScale(new Scale(new Vector3(peakScale, peakScale, 1f)));
        }).StartingIn(20);
        element.schedule.Execute(() =>
        {
            if (version != stageClearAnimationVersion)
                return;
            element.style.opacity = 1f;
            if (intensity > 0f)
                element.style.scale = new StyleScale(new Scale(new Vector3(0.98f, 0.98f, 1f)));
        }).StartingIn(160);
        element.schedule.Execute(() =>
        {
            if (version != stageClearAnimationVersion)
                return;
            element.style.scale = new StyleScale(new Scale(Vector3.one));
        }).StartingIn(320);
    }

    public void PlayGameplayFeedbackPulse(float strength, bool nearCompletion = false)
    {
        float intensity = GameplayFeedback.Intensity;
        if (intensity <= 0f)
            return;

        gameplayFeedbackAnimationVersion++;
        int version = gameplayFeedbackAnimationVersion;
        float normalizedStrength = Mathf.Clamp01(strength) * intensity;
        float peakScale = 1f + Mathf.Lerp(0.018f, 0.05f, normalizedStrength);
        float glowOpacity = nearCompletion ? 0.82f : 0.58f;
        Color glowColor = nearCompletion
            ? new Color32(0xFF, 0xF0, 0x77, 0x66)
            : new Color32(0x5B, 0xF6, 0xFF, 0x58);
        Color fillColor = nearCompletion
            ? new Color32(0xFF, 0xE6, 0x5D, 0xFF)
            : new Color32(0x54, 0xF5, 0xFF, 0xFF);
        if (VisualTheme.IsSoftClay)
        {
            // 점토 테마: 진행 바는 테라코타에서 한 번 밝아졌다 돌아온다(네온 시안 금지).
            glowColor = new Color(0f, 0f, 0f, 0f);
            fillColor = Color.Lerp(VisualTheme.Accent, Color.white, nearCompletion ? 0.35f : 0.2f);
        }

        VisualElement stageGlow = stageContainer != null ? stageContainer.Q<VisualElement>(className: "top-stage-panel-glow") : null;
        VisualElement progressGlow = topBar != null ? topBar.Q<VisualElement>(className: "top-progress-glow") : null;
        VisualElement progressFill = gameProgressBar != null ? gameProgressBar.Q(className: ProgressBar.progressUssClassName) : null;

        PlayGameplayFeedbackPulseForElement(stageGlow, version, peakScale, glowOpacity, glowColor, allowScale: true, restoreProgressFillColor: false);
        PlayGameplayFeedbackPulseForElement(progressGlow, version, peakScale + 0.015f, glowOpacity, glowColor, allowScale: true, restoreProgressFillColor: false);
        PlayGameplayFeedbackPulseForElement(progressFill, version, 1f, 1f, fillColor, allowScale: false, restoreProgressFillColor: true);
    }

    private static Color ProgressFillRestColor => VisualTheme.IsSoftClay ? VisualTheme.Accent : (Color)new Color32(0x00, 0xEF, 0xE6, 0xFF);

    private void PlayGameplayFeedbackPulseForElement(
        VisualElement element,
        int version,
        float peakScale,
        float peakOpacity,
        Color peakColor,
        bool allowScale,
        bool restoreProgressFillColor)
    {
        if (element == null)
            return;

        element.style.opacity = 1f;
        if (allowScale)
            element.style.scale = new StyleScale(new Scale(Vector3.one));

        element.schedule.Execute(() =>
        {
            if (version != gameplayFeedbackAnimationVersion)
                return;
            element.style.opacity = peakOpacity;
            element.style.backgroundColor = new StyleColor(peakColor);
            if (allowScale)
                element.style.scale = new StyleScale(new Scale(new Vector3(peakScale, peakScale, 1f)));
        }).StartingIn(16);

        element.schedule.Execute(() =>
        {
            if (version != gameplayFeedbackAnimationVersion)
                return;
            element.style.opacity = 1f;
            if (allowScale)
                element.style.scale = new StyleScale(new Scale(Vector3.one));
            element.style.backgroundColor = restoreProgressFillColor
                ? new StyleColor(ProgressFillRestColor)
                : new StyleColor(StyleKeyword.Null);
        }).StartingIn(190);
    }

    private void ResetGameplayFeedbackPulseVisuals()
    {
        gameplayFeedbackAnimationVersion++;
        ResetGameplayFeedbackPulseElement(stageContainer != null ? stageContainer.Q<VisualElement>(className: "top-stage-panel-glow") : null, resetScale: true);
        ResetGameplayFeedbackPulseElement(topBar != null ? topBar.Q<VisualElement>(className: "top-progress-glow") : null, resetScale: true);
        ResetGameplayFeedbackPulseElement(gameProgressBar != null ? gameProgressBar.Q(className: ProgressBar.progressUssClassName) : null, resetScale: false, restoreProgressFillColor: true);
    }

    private static void ResetGameplayFeedbackPulseElement(VisualElement element, bool resetScale, bool restoreProgressFillColor = false)
    {
        if (element == null)
            return;

        element.style.opacity = 1f;
        element.style.backgroundColor = restoreProgressFillColor
            ? new StyleColor(ProgressFillRestColor)
            : new StyleColor(StyleKeyword.Null);
        if (resetScale)
            element.style.scale = new StyleScale(new Scale(Vector3.one));
    }

    private static void ResetStageClearElement(VisualElement element)
    {
        if (element == null)
            return;

        element.style.opacity = 1f;
        element.style.scale = new StyleScale(new Scale(Vector3.one));
    }

    /// <summary>스테이지 번호 및 전체 카운트로 상단 UI 초기화.</summary>
    public void SetupStage(int stageIndex, int totalCount, int remainingCount)
    {
        StopStageSnackbarPlayback();
        ResetTransientStageClearVisuals();
        currentStageIndexForUI = Mathf.Max(1, stageIndex);
        if (freeSkipStage != currentStageIndexForUI)
            StopSkipButtonBounce();
        ResetIdleHintBonusForCurrentStage();

        // STAGE / 스테이지 번호 텍스트 갱신 (매 20번째 챕터 보스는 전용 보스 배지·강조색)
        bool isBossStage = VisualTheme.IsSoftClay && ChapterBossStore.IsBossStage(currentStageIndexForUI);
        if (stageTitleLabel != null)
        {
            stageTitleLabel.text = isBossStage
                ? T("boss_stage_title_fmt", ("n", ChapterBossStore.ChapterOneBased(currentStageIndexForUI).ToString()))
                : T("stage_title");
            if (VisualTheme.IsSoftClay)
                stageTitleLabel.style.color = isBossStage ? (Color)new Color32(0xB5, 0x6B, 0x16, 0xFF) : VisualTheme.InkSoft;
        }
        ApplyActiveChapterAccentToHud();

        if (stageNumberLabel != null)
        {
            string nextText = stageIndex.ToString("D2");
            bool advanced = stageNumberLabel.text != nextText && stageIndex > lastShownStageNumber && lastShownStageNumber > 0;
            stageNumberLabel.text = nextText;
            if (advanced)
                PlayStageNumberRoll();
            lastShownStageNumber = stageIndex;
        }

        initialTileCount = Mathf.Max(1, totalCount);
        UpdateProgress(remainingCount);
        TryShowScheduledTutorialForStage(currentStageIndexForUI);
        TryShowScheduledSnackbarForStage(currentStageIndexForUI);
    }

    private void ApplyActiveChapterAccentToHud()
    {
        if (!VisualTheme.IsSoftClay || gameProgressBar == null)
            return;
        VisualElement fill = gameProgressBar.Q(className: "unity-progress-bar__progress");
        if (fill != null)
            fill.style.backgroundColor = VisualTheme.ActiveAccent;
    }

    private int lastShownStageNumber;
    private int stageNumberRollVersion;

    /// <summary>다음 스테이지로 넘어갈 때 번호가 아래에서 올라오며 바뀌는 짧은 연출(0.25초).</summary>
    private void PlayStageNumberRoll()
    {
        DismissClearCard();
        if (stageNumberLabel == null)
            return;

        int version = ++stageNumberRollVersion;
        float intensity = GameplayFeedback.Intensity;
        if (intensity <= 0f)
            return;

        float startTime = Time.unscaledTime;
        const float duration = 0.25f;
        stageNumberLabel.style.opacity = 0f;
        stageNumberLabel.style.translate = new Translate(0f, 22f * intensity);
        stageNumberLabel.schedule.Execute(() =>
        {
            if (version != stageNumberRollVersion || stageNumberLabel == null)
                return;
            float t = Mathf.Clamp01((Time.unscaledTime - startTime) / duration);
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            stageNumberLabel.style.opacity = eased;
            stageNumberLabel.style.translate = new Translate(0f, Mathf.Lerp(22f * intensity, 0f, eased));
        }).Every(16).Until(() => version != stageNumberRollVersion || Time.unscaledTime - startTime >= duration + 0.05f);
        stageNumberLabel.schedule.Execute(() =>
        {
            if (version != stageNumberRollVersion || stageNumberLabel == null)
                return;
            stageNumberLabel.style.opacity = 1f;
            stageNumberLabel.style.translate = new Translate(0f, 0f);
        }).StartingIn(Mathf.RoundToInt((duration + 0.06f) * 1000f));
    }

    /// <summary>남은 타일 카운트 기준으로 ProgressBar 갱신.</summary>
    public void UpdateProgress(int remainingCount)
    {
        if (gameProgressBar == null || initialTileCount <= 0)
            return;

        float used = Mathf.Clamp(initialTileCount - remainingCount, 0, initialTileCount);
        gameProgressBar.lowValue = 0f;
        gameProgressBar.highValue = initialTileCount;
        gameProgressBar.title = string.Empty;

        if (progressAnimRoutine != null)
            StopCoroutine(progressAnimRoutine);
        progressAnimRoutine = StartCoroutine(AnimateProgressTo(used));
    }

    private System.Collections.IEnumerator AnimateProgressTo(float targetValue)
    {
        float startValue = displayedProgressValue;
        float duration = Mathf.Max(0.01f, progressAnimDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);
            displayedProgressValue = Mathf.Lerp(startValue, targetValue, t);
            gameProgressBar.value = displayedProgressValue;
            yield return null;
        }

        displayedProgressValue = targetValue;
        gameProgressBar.value = displayedProgressValue;
        progressAnimRoutine = null;
    }
}
