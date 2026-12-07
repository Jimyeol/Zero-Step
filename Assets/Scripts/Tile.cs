using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using TMPro;

public interface IGameOverBlackoutVisual
{
    void SetGameOverBlackoutVisual(bool active);
}

/// <summary>
/// 네온 퍼즐 타일. 그리드 좌표(x,y), 숫자별 색상 팔레트, HDR 발광, 0 시 꺼짐.
/// 숫자 감소 시 코루틴으로 0.9x → 1.0x 텐션 애니메이션.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(BoxCollider2D))]
public class Tile : MonoBehaviour
{
    [Header("참조")]
    [SerializeField] private TMP_Text numberText;
    [SerializeField] private SpriteRenderer tileImage;
    [Tooltip("시작점일 때 표시할 텍스트(선택). 없으면 테두리 색으로만 표시")]
    [SerializeField] private TMP_Text startLabel;

    [Header("발광")]
    [Tooltip("색상에 곱해 HDR 발광(Emission) 강도 (기본 1.4 = 기존 대비 30% 감소)")]
    [SerializeField] private float hdrIntensity = 1.4f;

    [Header("텐션 애니메이션")]
    [SerializeField] private float shrinkScale = 0.9f;
    [SerializeField] private float shrinkDuration = 0.05f;
    [SerializeField] private float restoreDuration = 0.08f;

    [Header("이펙트")]
    [Tooltip("숫자 감소 시 재생할 네온 스파크 파티클 (타일 색상과 동기화)")]
    public ParticleSystem hitEffect;

    [Header("카운트 0 소멸 연출")]
    [SerializeField] [Range(0.15f, 0.5f)] private float countZeroDisappearDuration = 0.28f;
    [SerializeField] [Range(1f, 2.5f)] private float countZeroFlashIntensity = 1.55f;
    [SerializeField] [Range(0.55f, 1f)] private float countZeroEndScale = 0.72f;

    [Header("시작점/현재시작점 하트비트")]
    [Tooltip("펄스 시 최대 스케일 배율 (기본 1.2에서 이 값까지 커졌다 줄었다)")]
    [SerializeField] private float pulsePeakScale = 1.26f;
    [SerializeField] private float pulseExpandDuration = 0.1f;
    [SerializeField] private float pulseContractDuration = 0.15f;
    [SerializeField] private float pulseInterval = 0.65f;

    // 그리드 좌표 (GameManager가 설정)
    private int gridX;
    private int gridY;
    private int currentNumber;
    /// <summary>게임오버 리셋 시 복원할 초기 숫자 (그리드 생성 시 GameManager가 설정).</summary>
    private int initialNumber;
    private SpriteRenderer spriteRenderer;
    private BoxCollider2D boxCollider2D;
    private Vector3 baseScale;
    private Coroutine scaleRoutine;
    private Coroutine countZeroDisappearRoutine;
    private Coroutine failureFocusRoutine;
    /// <summary>시작점 하트비트(펄스) 애니메이션 코루틴.</summary>
    private Coroutine startPointPulseRoutine;
    private Renderer numberTextRenderer;
    private Renderer startLabelRenderer;
    private int baseSpriteSortingOrder;
    private int baseTileImageSortingOrder;
    private int baseNumberTextSortingOrder;
    private int baseStartLabelSortingOrder;
    private readonly List<SpriteRenderer> linkedTileRenderers = new List<SpriteRenderer>();
    private readonly List<MonoBehaviour> gameOverBlackoutBehaviours = new List<MonoBehaviour>();
    private MaterialPropertyBlock linkedRendererPropertyBlock;
    private bool isGameOverBlackoutActive;

    private static readonly Color[] NumberPalette =
    {
        new Color32(0x70, 0xDF, 0xF8, 0xFF), // 1
        new Color32(0x54, 0xF5, 0xA4, 0xFF), // 2
        new Color32(0xFA, 0xA1, 0x66, 0xFF), // 3
        new Color32(0xF5, 0x5F, 0xD5, 0xFF), // 4
        new Color32(0xA7, 0x7C, 0xFF, 0xFF), // 5
        new Color32(0xF7, 0xE7, 0x5C, 0xFF), // 6
        new Color32(0xFF, 0x5D, 0x73, 0xFF), // 7
        new Color32(0xB6, 0xF8, 0x5C, 0xFF), // 8
        new Color32(0x5B, 0x8C, 0xFF, 0xFF), // 9
        new Color32(0xF4, 0xF0, 0xFF, 0xFF), // 10+
    };
    private static readonly Color DarkGrayOff = new Color(0.2f, 0.2f, 0.2f, 1f);
    private static readonly Color FailureFocusFallbackColor = new Color(1.35f, 0.45f, 0.55f, 1f);

    public int X => gridX;
    public int Y => gridY;
    public int CurrentNumber => currentNumber;
    public bool IsActive => currentNumber > 0;
    public bool IsGameOverBlackoutActive => isGameOverBlackoutActive;

    private bool isStartPoint;
    private static readonly Color StartPointTint = new Color(0.9f, 1f, 0.9f, 1f);

    /// <summary>
    /// 스케일 배율:
    /// 1=기본, 1.2=초기 시작점(Initial Start Point), 1.1=현재 시작점(Current Start Point).
    /// </summary>
    private float scaleOverride = 1f;
    private const float InitialStartScale = 1.2f;
    private const float CurrentPositionScale = 1.1f;
    private const int StartMarkerSortingOrderOffset = 100;
    /// <summary>Blackout 발동 후: 모든 타일 숫자를 ?로만 표시. 리셋 시 false로 복원.</summary>
    private bool displayAsQuestion;
    /// <summary>TwinLink 타일용. 설정 시 숫자 색상/발광을 이 색으로 고정.</summary>
    private Color? numberColorOverride;

    /// <summary>타일 -1 시 파티클 개수 배율 (1.3 = 30% 증가).</summary>
    private const float HitEffectParticleCountScale = 1.3f;
    private const float NumberFaceAlpha = 0.1f;
    private const float NumberOutlineAlpha = 1f;
    private const float NumberOutlineWidth = 0.42f;
    private const float NumberGlowAlpha = 0.5f;
    private const float NumberGlowOffset = 0f;
    private const float NumberGlowPower = 0.45f;
    private const float NumberGlowOuter = 0.3f;
    private const float NumberGlowInner = 0.05f;
    private static readonly int MaterialColorPropertyId = Shader.PropertyToID("_Color");

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        if (tileImage == null)
            tileImage = spriteRenderer;
        boxCollider2D = GetComponent<BoxCollider2D>();
        baseScale = transform.localScale;

        if (numberText == null)
            numberText = GetComponentInChildren<TMP_Text>(true);
        numberTextRenderer = numberText != null ? numberText.GetComponent<Renderer>() : null;
        startLabelRenderer = startLabel != null ? startLabel.GetComponent<Renderer>() : null;
        CacheBaseSortingOrders();
        ApplyClayThemeSetup();

        // hitEffect 파티클 개수를 1.3배로 적용 (burst 한 번만 스케일)
        ScaleHitEffectEmission(HitEffectParticleCountScale);
    }

    private static TMP_FontAsset clayNumberFont;

    /// <summary>A2 소프트 클레이 테마: 점토 타일 스프라이트와 굵은 산세리프 숫자로 바꾼다.</summary>
    private void ApplyClayThemeSetup()
    {
        if (!VisualTheme.IsSoftClay)
            return;
        Sprite clay = VisualTheme.TileSprite;
        if (clay != null)
        {
            if (spriteRenderer != null)
                spriteRenderer.sprite = clay;
            if (tileImage != null && tileImage != spriteRenderer)
                tileImage.sprite = clay;
        }
        if (numberText != null)
        {
            if (clayNumberFont == null)
                clayNumberFont = VisualTheme.ClayNumberTmpFont;
            if (clayNumberFont != null)
                numberText.font = clayNumberFont;
            numberText.fontStyle = FontStyles.Bold;
        }
    }

    private void CacheBaseSortingOrders()
    {
        baseSpriteSortingOrder = spriteRenderer != null ? spriteRenderer.sortingOrder : 0;
        baseTileImageSortingOrder = tileImage != null ? tileImage.sortingOrder : 0;
        baseNumberTextSortingOrder = numberTextRenderer != null ? numberTextRenderer.sortingOrder : 0;
        baseStartLabelSortingOrder = startLabelRenderer != null ? startLabelRenderer.sortingOrder : 0;
    }

    /// <summary>hitEffect의 emission burst 개수를 지정 배율로 한 번 스케일.</summary>
    private void ScaleHitEffectEmission(float scale)
    {
        if (hitEffect == null || scale <= 0f) return;
        var emission = hitEffect.emission;
        if (!emission.enabled) return;
        int burstCount = emission.burstCount;
        if (burstCount == 0) return;
        var bursts = new ParticleSystem.Burst[burstCount];
        emission.GetBursts(bursts);
        for (int i = 0; i < burstCount; i++)
        {
            ParticleSystem.Burst b = bursts[i];
            var countCurve = b.count;
            float minC = countCurve.constantMin;
            float maxC = countCurve.constantMax;
            b.count = new ParticleSystem.MinMaxCurve(Mathf.Max(1f, minC * scale), Mathf.Max(1f, maxC * scale));
            bursts[i] = b;
        }
        emission.SetBursts(bursts);
    }

    /// <summary>
    /// 그리드 좌표 설정 (GameManager가 생성 시 호출).
    /// </summary>
    public void SetGridPosition(int x, int y)
    {
        gridX = x;
        gridY = y;
    }

    /// <summary>
    /// 시작점 표시: 'Start' 텍스트 표시 또는 테두리(스프라이트 틴트) 적용.
    /// </summary>
    public void SetAsStartPoint(bool isStart)
    {
        isStartPoint = isStart;
        if (startLabel != null)
            startLabel.gameObject.SetActive(isStart);
    }

    /// <summary>
    /// 초기 시작점(Initial Start Point, 스테이지 JSON의 startPoint):
    /// Scale 1.2배 + 하트비트 펄스로 '스테이지 시작 위치'를 강조.
    /// </summary>
    public void SetInitialStartTile(bool isInitial)
    {
        if (startPointPulseRoutine != null)
        {
            StopCoroutine(startPointPulseRoutine);
            startPointPulseRoutine = null;
        }
        scaleOverride = isInitial ? InitialStartScale : 1f;
        ApplyScaleOverride();
        ApplyStartMarkerSorting(isInitial);
        if (isInitial)
            startPointPulseRoutine = StartCoroutine(HeartbeatPulseRoutine(InitialStartScale, pulsePeakScale));
    }

    /// <summary>
    /// 현재 시작점(Current Start Point, 현재 위치 마커):
    /// 손을 뗀 마지막 타일을 다음 드래그 시작점으로 표시. 1.1x + 하트비트.
    /// </summary>
    public void SetCurrentPositionMarker(bool isCurrent)
    {
        if (startPointPulseRoutine != null)
        {
            StopCoroutine(startPointPulseRoutine);
            startPointPulseRoutine = null;
        }
        scaleOverride = isCurrent ? CurrentPositionScale : 1f;
        ApplyScaleOverride();
        ApplyStartMarkerSorting(isCurrent);
        if (isCurrent)
        {
            float peakMult = CurrentPositionScale * (pulsePeakScale / InitialStartScale);
            startPointPulseRoutine = StartCoroutine(HeartbeatPulseRoutine(CurrentPositionScale, peakMult));
        }
    }

    /// <summary>
    /// 드래그 시작 시 호출: 스케일 오버라이드 해제(1.0으로 복귀). 시작점 펄스도 중단.
    /// </summary>
    public void ClearScaleOverride()
    {
        if (startPointPulseRoutine != null)
        {
            StopCoroutine(startPointPulseRoutine);
            startPointPulseRoutine = null;
        }
        scaleOverride = 1f;
        ApplyScaleOverride();
        ApplyStartMarkerSorting(false);
    }

    private void ApplyScaleOverride()
    {
        transform.localScale = baseScale * scaleOverride;
    }

    // 힌트 선(정렬 순서 400 근처)보다 숫자를 위에 그릴 때 더하는 값.
    private const int NumberAboveHintSortingLift = 420;
    private int currentSortingOffset;
    private bool numberAboveHint;

    /// <summary>힌트 선이 이 칸을 지나갈 때 숫자가 선에 가려지지 않게 숫자만 선 위로 올린다(끝나면 false).</summary>
    public void SetNumberAboveHint(bool above)
    {
        if (numberAboveHint == above)
            return;
        numberAboveHint = above;
        if (numberTextRenderer != null)
            numberTextRenderer.sortingOrder = baseNumberTextSortingOrder + currentSortingOffset + (above ? NumberAboveHintSortingLift : 0);
    }

    private void ApplyStartMarkerSorting(bool bringToFront)
    {
        int offset = bringToFront ? StartMarkerSortingOrderOffset : 0;
        currentSortingOffset = offset;
        if (spriteRenderer != null)
            spriteRenderer.sortingOrder = baseSpriteSortingOrder + offset;
        if (tileImage != null && tileImage != spriteRenderer)
            tileImage.sortingOrder = baseTileImageSortingOrder + offset;
        ApplyLinkedRendererSorting(offset);
        if (numberTextRenderer != null)
            numberTextRenderer.sortingOrder = baseNumberTextSortingOrder + offset + (numberAboveHint ? NumberAboveHintSortingLift : 0);
        if (startLabelRenderer != null)
            startLabelRenderer.sortingOrder = baseStartLabelSortingOrder + offset;
    }

    public void RegisterLinkedTileRenderer(SpriteRenderer renderer)
    {
        if (renderer == null || renderer == spriteRenderer || renderer == tileImage)
            return;

        PruneLinkedRenderers();
        if (!linkedTileRenderers.Contains(renderer))
            linkedTileRenderers.Add(renderer);

        SetLinkedRendererColor(renderer, spriteRenderer != null ? spriteRenderer.color : renderer.color);
        renderer.enabled = IsActive;
        renderer.sortingOrder = spriteRenderer != null ? spriteRenderer.sortingOrder : renderer.sortingOrder;
    }

    public void UnregisterLinkedTileRenderer(SpriteRenderer renderer)
    {
        if (renderer == null)
            return;

        linkedTileRenderers.Remove(renderer);
    }

    /// <summary>
    /// 게임오버 암전: 색상을 검정으로, 숫자 텍스트 비활성화.
    /// </summary>
    public void SetBlackout(bool blackout)
    {
        isGameOverBlackoutActive = blackout;
        DispatchGameOverBlackoutVisual(blackout);

        if (blackout)
        {
            ApplyGameOverBlackoutBaseVisual();
        }
        else
        {
            ApplyNumberColor();
            if (numberText != null && initialNumber > 0) numberText.gameObject.SetActive(true);
            if (startLabel != null && isStartPoint) startLabel.gameObject.SetActive(true);
        }
    }

    private void DispatchGameOverBlackoutVisual(bool active)
    {
        gameOverBlackoutBehaviours.Clear();
        GetComponents(gameOverBlackoutBehaviours);
        for (int i = 0; i < gameOverBlackoutBehaviours.Count; i++)
        {
            if (gameOverBlackoutBehaviours[i] is IGameOverBlackoutVisual handler)
                handler.SetGameOverBlackoutVisual(active);
        }
        gameOverBlackoutBehaviours.Clear();
    }

    private void ApplyGameOverBlackoutBaseVisual()
    {
        if (spriteRenderer != null) spriteRenderer.color = Color.black;
        if (tileImage != null && tileImage != spriteRenderer) tileImage.color = Color.black;
        ApplyLinkedRendererColor(Color.black);
        if (numberText != null) numberText.gameObject.SetActive(false);
        if (startLabel != null) startLabel.gameObject.SetActive(false);
    }

    /// <summary>
    /// 게임오버 연출 후 네온 색 복구 (깜빡임 사이).
    /// </summary>
    public void RestoreNeonColor()
    {
        ApplyNumberColor();
    }

    /// <summary>
    /// 게임오버 연출: 지정 색으로 변경 (깜빡임·암전용).
    /// </summary>
    public void SetGlitchColor(Color c)
    {
        if (spriteRenderer != null) spriteRenderer.color = c;
        if (tileImage != null && tileImage != spriteRenderer) tileImage.color = c;
        ApplyLinkedRendererColor(c);
        ApplyTMPOutlineNumberStyle(numberText, c);
    }

    /// <summary>
    /// 리셋 연출: 스케일을 0으로 (순차 등장 전).
    /// </summary>
    public void SetScaleZero()
    {
        if (startPointPulseRoutine != null) { StopCoroutine(startPointPulseRoutine); startPointPulseRoutine = null; }
        if (scaleRoutine != null) { StopCoroutine(scaleRoutine); scaleRoutine = null; }
        if (countZeroDisappearRoutine != null) { StopCoroutine(countZeroDisappearRoutine); countZeroDisappearRoutine = null; }
        transform.localScale = Vector3.zero;
    }

    /// <summary>
    /// 리셋 연출: 나타나는 순간 네온 컬러·텍스트 복구 후 0 → 1.2 → 1.0 Bounce 코루틴.
    /// </summary>
    public void PlayBounceAppearance()
    {
        if (scaleRoutine != null) StopCoroutine(scaleRoutine);
        if (startPointPulseRoutine != null) { StopCoroutine(startPointPulseRoutine); startPointPulseRoutine = null; }
        scaleOverride = 1f;
        ApplyNumberColor();
        if (initialNumber > 0) SetActiveState(true);
        if (numberText != null) numberText.gameObject.SetActive(true);
        if (startLabel != null && isStartPoint) startLabel.gameObject.SetActive(true);
        scaleRoutine = StartCoroutine(BounceAppearanceRoutine());
    }

    private IEnumerator BounceAppearanceRoutine()
    {
        Vector3 zero = Vector3.zero;
        Vector3 peak = baseScale * 1.2f;
        float expandDur = 0.18f;
        float contractDur = 0.12f;
        float elapsed = 0f;
        while (elapsed < expandDur)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / expandDur;
            t = 1f - (1f - t) * (1f - t);
            transform.localScale = Vector3.Lerp(zero, peak, t);
            yield return null;
        }
        transform.localScale = peak;
        elapsed = 0f;
        while (elapsed < contractDur)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / contractDur;
            t = t * t;
            transform.localScale = Vector3.Lerp(peak, baseScale, t);
            yield return null;
        }
        transform.localScale = baseScale;
        scaleRoutine = null;
    }

    /// <summary>
    /// 하트비트(heartbeat pulse):
    /// restMult ~ peakMult 구간을 반복하며 '커졌다/작아졌다' 효과를 준다.
    /// 초기 시작점/현재 시작점 표시가 이 코루틴을 공용 사용한다.
    /// </summary>
    private IEnumerator HeartbeatPulseRoutine(float restMult, float peakMult)
    {
        Vector3 restScale = baseScale * restMult;
        // 효과 강도에 비례해 심장박동 폭을 줄이고, Minimal에서는 정지시킨다.
        float pulseAmount = Mathf.Max(0f, peakMult - restMult) * GameplayFeedback.Intensity;
        Vector3 peakScale = baseScale * (restMult + pulseAmount);
        WaitForSeconds pulseWait = new WaitForSeconds(pulseInterval);

        while (true)
        {
            float elapsed = 0f;
            while (elapsed < pulseExpandDuration)
            {
                elapsed += Time.deltaTime;
                transform.localScale = Vector3.Lerp(restScale, peakScale, elapsed / pulseExpandDuration);
                yield return null;
            }
            transform.localScale = peakScale;
            elapsed = 0f;
            while (elapsed < pulseContractDuration)
            {
                elapsed += Time.deltaTime;
                transform.localScale = Vector3.Lerp(peakScale, restScale, elapsed / pulseContractDuration);
                yield return null;
            }
            transform.localScale = restScale;
            elapsed = 0f;
            while (elapsed < pulseExpandDuration)
            {
                elapsed += Time.deltaTime;
                transform.localScale = Vector3.Lerp(restScale, peakScale, elapsed / pulseExpandDuration);
                yield return null;
            }
            transform.localScale = peakScale;
            elapsed = 0f;
            while (elapsed < pulseContractDuration)
            {
                elapsed += Time.deltaTime;
                transform.localScale = Vector3.Lerp(peakScale, restScale, elapsed / pulseContractDuration);
                yield return null;
            }
            transform.localScale = restScale;
            yield return pulseWait;
        }
    }

    /// <summary>
    /// 리셋 시 복원할 초기 숫자 설정 (그리드 생성 시 GameManager가 호출).
    /// </summary>
    public void SetInitialNumber(int value)
    {
        initialNumber = Mathf.Max(0, value);
    }

    /// <summary>
    /// 게임오버 리셋: 초기 숫자로 복원하고 표시/컬라이더 재활성화.
    /// 리셋 시 색상이 쌓이지 않도록 렌더러를 먼저 초기화한 뒤 적용.
    /// 시작점은 첫 플레이와 동일한 발광만 적용(리셋 후 1.3x 중복 적용 방지).
    /// </summary>
    public void ResetToInitial()
    {
        ResetTransientVisualState();
        displayAsQuestion = false;
        if (spriteRenderer != null)
            spriteRenderer.color = Color.white;
        if (tileImage != null && tileImage != spriteRenderer)
            tileImage.color = Color.white;
        ApplyLinkedRendererColor(Color.white);
        if (numberText != null)
            numberText.color = Color.white;

        SetNumber(initialNumber);
        if (initialNumber > 0)
            SetActiveState(true);

        if (isStartPoint && initialNumber > 0)
            ApplyNumberColorWithoutStartBoost();

        if (isGameOverBlackoutActive)
            ApplyGameOverBlackoutBaseVisual();
    }

    /// <summary>
    /// 숫자 설정. 0이면 어두운 회색으로 꺼짐. 색상은 숫자별 + HDR 발광.
    /// </summary>
    public void SetNumber(int value)
    {
        currentNumber = Mathf.Max(0, value);
        UpdateNumberDisplay();
        ApplyNumberColor();

        if (currentNumber > 0)
            ApplyLinkedRendererEnabled(true);
        else
            SetActiveState(false);
    }

    /// <summary>
    /// 타일을 밟았을 때(숫자 감소) 호출. 숫자 감소 + 텐션 애니메이션 + 네온 스파크 이펙트.
    /// </summary>
    public void OnStep()
    {
        if (currentNumber <= 0)
            return;

        // 1→0일 때도 파티클이 2→1처럼 선명하게: SetNumber(0) 후에는 타일 색이 어두워지므로,
        // 감소 전 밝은 색을 미리 저장해 두고 파티클에 적용.
        Color particleColor = spriteRenderer != null ? spriteRenderer.color : Color.white;
        int before = currentNumber;
        bool willDisappear = before == 1;
        bool numberWasVisible = numberText != null && numberText.gameObject.activeSelf;
        bool spriteWasVisible = spriteRenderer != null && spriteRenderer.enabled;
        bool tileImageWasVisible = tileImage != null && tileImage != spriteRenderer && tileImage.enabled;
        bool linkedWasVisible = AnyLinkedRendererEnabled();
        var fixedKnot = GetComponent<FixedKnotTile>();
        bool fixedKnotOwnsDisappearVisual = fixedKnot != null && !fixedKnot.IsUnlockedToNormalTile;

        SetNumber(before - 1);
        if (willDisappear && !fixedKnotOwnsDisappearVisual)
            PlayCountZeroDisappear(particleColor, numberWasVisible, spriteWasVisible, tileImageWasVisible, linkedWasVisible);
        else
        {
            PlayTensionAnimation();
            PlayNumberPop();
        }

        // 점토 테마는 네온 불꽃 대신 GameplayFeedback/ClayJuice의 점토 조각을 쓴다.
        if (hitEffect != null && GameplayFeedback.Intensity > 0f && !VisualTheme.IsSoftClay)
        {
            var main = hitEffect.main;
            main.startColor = new ParticleSystem.MinMaxGradient(particleColor);
            hitEffect.Play();
        }
    }

    /// <summary>
    /// 숫자 1 감소 (GameManager가 호출). OnStep()으로 처리.
    /// </summary>
    public void DecreaseNumber()
    {
        OnStep();
    }

    private void UpdateNumberDisplay()
    {
        if (numberText == null) return;
        // Blackout/BlindCurtain 타일 자체 또는 Blackout 발동 후 전역 ? 모드: 숫자 노출 금지
        if (displayAsQuestion || GetComponent<BlackoutTile>() != null || GetComponent<BlindCurtainTile>() != null)
        {
            numberText.text = "?";
        }
        else
        {
            numberText.text = currentNumber.ToString();
        }
        numberText.ForceMeshUpdate(true, true);
    }

    /// <summary>Blackout 발동 시: 모든 타일 숫자를 ?로 표시. 리셋 시 GameManager가 false로 복원.</summary>
    public void SetDisplayAsQuestion(bool showAsQuestion)
    {
        if (displayAsQuestion == showAsQuestion) return;
        displayAsQuestion = showAsQuestion;
        UpdateNumberDisplay();
        if (VisualTheme.IsSoftClay && currentNumber > 0)
            ApplyClayColors();
    }

    /// <summary>BlackoutTile 등에서 물음표 텍스트 참조용.</summary>
    public TMP_Text GetNumberText() => numberText;

    /// <summary>TwinLink 타일용. 숫자/발광 색상을 지정 색으로 고정. null이면 숫자별 기본 색상 사용.</summary>
    public void SetNumberColorOverride(Color? color)
    {
        numberColorOverride = color;
    }

    /// <summary>
    /// 숫자별 색상 적용. 0이면 어두운 회색 후 꺼짐.
    /// </summary>
    private void ApplyNumberColor()
    {
        if (VisualTheme.IsSoftClay)
        {
            ApplyClayColors();
            return;
        }
        Color hdrColor;
        Color numberDisplayColor;
        if (numberColorOverride.HasValue && currentNumber > 0)
        {
            // TwinLink 등 링크 색은 타일 테두리에만 쓰고, 숫자는 숫자 팔레트 색을 유지해 "색 = 남은 횟수" 의미가 깨지지 않게 한다.
            numberDisplayColor = GetBaseColorForNumber(currentNumber);
            hdrColor = numberColorOverride.Value * hdrIntensity;
            if (isStartPoint) hdrColor *= 1.3f * StartPointTint;
        }
        else
        {
            Color baseColor = GetBaseColorForNumber(currentNumber);
            numberDisplayColor = baseColor;
            float emissionMult = hdrIntensity;
            if (isStartPoint && currentNumber > 0)
                emissionMult *= 1.3f; // 시작 타일 Emission 강화
            hdrColor = currentNumber > 0 ? baseColor * emissionMult : baseColor;
            if (isStartPoint && currentNumber > 0)
                hdrColor *= StartPointTint;
        }
        if (isStartPoint && currentNumber > 0)
            numberDisplayColor *= StartPointTint;

        if (spriteRenderer != null)
            spriteRenderer.color = hdrColor;
        if (tileImage != null && tileImage != spriteRenderer)
            tileImage.color = hdrColor;
        ApplyLinkedRendererColor(hdrColor);

        if (numberText != null)
        {
            ApplyTMPOutlineNumberStyle(numberText, numberDisplayColor);
        }
    }

    /// <summary>
    /// 시작점 부스트(1.3x) 없이 색상만 적용. 리셋 시 첫 플레이와 동일한 발광으로 맞출 때 사용.
    /// </summary>
    private void ApplyNumberColorWithoutStartBoost()
    {
        if (VisualTheme.IsSoftClay)
        {
            ApplyClayColors();
            return;
        }
        Color hdrColor;
        Color numberDisplayColor;
        if (numberColorOverride.HasValue && currentNumber > 0)
        {
            numberDisplayColor = GetBaseColorForNumber(currentNumber);
            hdrColor = numberColorOverride.Value * hdrIntensity;
            if (spriteRenderer != null) spriteRenderer.color = hdrColor;
            if (tileImage != null && tileImage != spriteRenderer) tileImage.color = hdrColor;
            ApplyLinkedRendererColor(hdrColor);
            ApplyTMPOutlineNumberStyle(numberText, numberDisplayColor);
            return;
        }
        Color baseColor = GetBaseColorForNumber(currentNumber);
        numberDisplayColor = baseColor;
        hdrColor = baseColor * hdrIntensity;

        if (spriteRenderer != null)
            spriteRenderer.color = hdrColor;
        if (tileImage != null && tileImage != spriteRenderer)
            tileImage.color = hdrColor;
        ApplyLinkedRendererColor(hdrColor);

        if (numberText != null)
        {
            ApplyTMPOutlineNumberStyle(numberText, numberDisplayColor);
        }
    }

    /// <summary>점토 테마: 타일은 남은 횟수 색(발광 없음), 숫자는 진한 잉크색.</summary>
    /// <summary>숫자가 "?"로 가려진 상태인지(깜깜·가림 타일, 깜깜 발동 뒤 전체 가림, 연구소 기억 변주).</summary>
    public bool IsNumberHidden => displayAsQuestion || GetComponent<BlackoutTile>() != null || GetComponent<BlindCurtainTile>() != null;

    private void ApplyClayColors()
    {
        // 점토 색은 숫자마다 다르므로, 숫자를 가릴 때는 색도 중립색으로 바꿔야 숫자가 새지 않는다.
        Color clay = IsNumberHidden && currentNumber > 0 ? VisualTheme.ClayHiddenColor : VisualTheme.ClayColorForCount(currentNumber);
        if (spriteRenderer != null)
            spriteRenderer.color = clay;
        if (tileImage != null && tileImage != spriteRenderer)
            tileImage.color = clay;
        ApplyLinkedRendererColor(clay);
        if (numberText != null)
            ApplyTMPOutlineNumberStyle(numberText, VisualTheme.Ink);
    }

    private static Color GetBaseColorForNumber(int n)
    {
        if (VisualTheme.IsSoftClay)
            return VisualTheme.ClayColorForCount(n);
        if (n <= 0)
            return DarkGrayOff;

        int paletteIndex = Mathf.Clamp(n, 1, NumberPalette.Length) - 1;
        return NumberPalette[paletteIndex];
    }

    /// <summary>
    /// 타일 숫자를 TMP 머티리얼 인스턴스 기반 outline-only 네온 스타일로 동기화.
    /// </summary>
    private static void ApplyTMPOutlineNumberStyle(TMP_Text tmp, Color displayColor)
    {
        if (tmp == null) return;
        if (VisualTheme.IsSoftClay)
        {
            ApplyClayNumberStyle(tmp);
            return;
        }

        Color vertexColor = displayColor;
        vertexColor.a = Mathf.Clamp01(vertexColor.a);
        tmp.color = vertexColor;

        Material instanceMat = tmp.fontMaterial;
        if (instanceMat == null)
            return;

        Color faceColor = displayColor;
        faceColor.a = NumberFaceAlpha;
        Color outlineColor = displayColor;
        outlineColor.a = NumberOutlineAlpha;
        Color glowColor = displayColor;
        glowColor.a = NumberGlowAlpha;

        if (instanceMat.HasProperty(ShaderUtilities.ID_FaceColor))
            instanceMat.SetColor(ShaderUtilities.ID_FaceColor, faceColor);
        if (instanceMat.HasProperty(ShaderUtilities.ID_OutlineColor))
            instanceMat.SetColor(ShaderUtilities.ID_OutlineColor, outlineColor);
        if (instanceMat.HasProperty(ShaderUtilities.ID_OutlineWidth))
            instanceMat.SetFloat(ShaderUtilities.ID_OutlineWidth, NumberOutlineWidth);

        if (instanceMat.HasProperty(ShaderUtilities.ID_GlowColor))
        {
            instanceMat.EnableKeyword(ShaderUtilities.Keyword_Glow);
            instanceMat.SetColor(ShaderUtilities.ID_GlowColor, glowColor);
            if (instanceMat.HasProperty(ShaderUtilities.ID_GlowOffset))
                instanceMat.SetFloat(ShaderUtilities.ID_GlowOffset, NumberGlowOffset);
            if (instanceMat.HasProperty(ShaderUtilities.ID_GlowPower))
                instanceMat.SetFloat(ShaderUtilities.ID_GlowPower, NumberGlowPower);
            if (instanceMat.HasProperty(ShaderUtilities.ID_GlowOuter))
                instanceMat.SetFloat(ShaderUtilities.ID_GlowOuter, NumberGlowOuter);
            if (instanceMat.HasProperty(ShaderUtilities.ID_GlowInner))
                instanceMat.SetFloat(ShaderUtilities.ID_GlowInner, NumberGlowInner);
        }

        tmp.UpdateMeshPadding();
        tmp.SetMaterialDirty();
    }

    /// <summary>점토 테마 숫자: 단색 잉크, 외곽선·발광 없음.</summary>
    private static void ApplyClayNumberStyle(TMP_Text tmp)
    {
        tmp.color = VisualTheme.Ink;
        Material instanceMat = tmp.fontMaterial;
        if (instanceMat == null)
            return;
        if (instanceMat.HasProperty(ShaderUtilities.ID_FaceColor))
            instanceMat.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
        if (instanceMat.HasProperty(ShaderUtilities.ID_OutlineWidth))
            instanceMat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0f);
        instanceMat.DisableKeyword(ShaderUtilities.Keyword_Glow);
        tmp.UpdateMeshPadding();
        tmp.SetMaterialDirty();
    }

    private void SetActiveState(bool active)
    {
        if (spriteRenderer != null)
            spriteRenderer.enabled = active;
        if (tileImage != null && tileImage != spriteRenderer)
            tileImage.enabled = active;
        ApplyLinkedRendererEnabled(active);
        if (boxCollider2D != null)
            boxCollider2D.enabled = active;
        if (numberText != null)
            numberText.gameObject.SetActive(active);
    }

    public void ResetTransientVisualState()
    {
        if (countZeroDisappearRoutine != null)
        {
            StopCoroutine(countZeroDisappearRoutine);
            countZeroDisappearRoutine = null;
        }
        // 점토 0 소멸 연출이 도중에 끊기면 회전이 남지 않게 한다.
        if (VisualTheme.IsSoftClay)
            transform.localRotation = Quaternion.identity;

        if (failureFocusRoutine != null)
        {
            StopCoroutine(failureFocusRoutine);
            failureFocusRoutine = null;
        }

        if (scaleRoutine != null)
        {
            StopCoroutine(scaleRoutine);
            scaleRoutine = null;
        }

        transform.localScale = baseScale * scaleOverride;
        if (numberText != null)
        {
            Color textColor = numberText.color;
            textColor.a = 1f;
            numberText.color = textColor;
        }

        if (isGameOverBlackoutActive)
        {
            ApplyGameOverBlackoutBaseVisual();
            return;
        }

        RestoreNeonColor();
        if (currentNumber > 0)
            SetActiveState(true);
        else
            SetActiveState(false);
    }

    /// <summary>Charge 타일 효과: 남아 있는 타일의 숫자를 1 늘린다(0인 타일은 되살리지 않는다).</summary>
    public void IncreaseNumber()
    {
        if (currentNumber <= 0)
            return;
        SetNumber(currentNumber + 1);
        PlayNumberPop();
    }

    /// <summary>되돌리기: 연출 없이 숫자·표시 상태를 지정한 값으로 즉시 되돌린다(0에서 다시 살아나는 경우 포함).</summary>
    public void RestoreCountForUndo(int count)
    {
        ResetTransientVisualState();
        if (numberText != null)
            numberText.transform.DOKill(true);

        currentNumber = Mathf.Max(0, count);
        UpdateNumberDisplay();
        ApplyNumberColor();
        SetActiveState(currentNumber > 0);
        transform.localScale = baseScale * scaleOverride;
    }

    /// <summary>실패 설명 단계: 원인이 아닌 타일을 어둡게 눌러 원인 타일이 눈에 띄게 한다.</summary>
    public void SetFailureDim(float factor)
    {
        if (currentNumber <= 0)
            return;

        ApplyNumberColor();
        Color c = spriteRenderer != null ? spriteRenderer.color : Color.white;
        float f = Mathf.Clamp01(factor);
        SetGlitchColor(new Color(c.r * f, c.g * f, c.b * f, c.a));
        if (numberText != null)
        {
            Color textColor = numberText.color;
            numberText.color = new Color(textColor.r, textColor.g, textColor.b, Mathf.Lerp(0.25f, 1f, f));
        }
    }

    /// <summary>현재 타일 스프라이트에 적용된 색(HDR 포함).</summary>
    public Color CurrentDisplayColor => spriteRenderer != null ? spriteRenderer.color : Color.white;

    /// <summary>실패 강조 맥동을 즉시 멈추고 원래 색·크기로 되돌린다.</summary>
    public void StopFailureFocusPulse()
    {
        if (failureFocusRoutine == null)
            return;

        StopCoroutine(failureFocusRoutine);
        failureFocusRoutine = null;
        transform.localScale = baseScale * scaleOverride;
        RestoreNeonColor();
    }

    public void PlayFailureFocusPulse(Color color, int pulseCount = 2)
    {
        if (currentNumber <= 0)
            return;

        if (failureFocusRoutine != null)
            StopCoroutine(failureFocusRoutine);
        failureFocusRoutine = StartCoroutine(FailureFocusPulseRoutine(color, pulseCount));
    }

    private void ApplyLinkedRendererColor(Color color)
    {
        PruneLinkedRenderers();
        for (int i = 0; i < linkedTileRenderers.Count; i++)
            SetLinkedRendererColor(linkedTileRenderers[i], color);
    }

    private void SetLinkedRendererColor(SpriteRenderer renderer, Color color)
    {
        if (renderer == null)
            return;

        if (linkedRendererPropertyBlock == null)
            linkedRendererPropertyBlock = new MaterialPropertyBlock();

        renderer.color = Color.white;
        linkedRendererPropertyBlock.Clear();
        linkedRendererPropertyBlock.SetColor(MaterialColorPropertyId, color);
        renderer.SetPropertyBlock(linkedRendererPropertyBlock);
    }

    private void ApplyLinkedRendererEnabled(bool active)
    {
        PruneLinkedRenderers();
        for (int i = 0; i < linkedTileRenderers.Count; i++)
            linkedTileRenderers[i].enabled = active;
    }

    private bool AnyLinkedRendererEnabled()
    {
        PruneLinkedRenderers();
        for (int i = 0; i < linkedTileRenderers.Count; i++)
        {
            if (linkedTileRenderers[i] != null && linkedTileRenderers[i].enabled)
                return true;
        }

        return false;
    }

    private void ApplyLinkedRendererSorting(int offset)
    {
        PruneLinkedRenderers();
        int sortingOrder = baseSpriteSortingOrder + offset;
        for (int i = 0; i < linkedTileRenderers.Count; i++)
            linkedTileRenderers[i].sortingOrder = sortingOrder;
    }

    private void PruneLinkedRenderers()
    {
        for (int i = linkedTileRenderers.Count - 1; i >= 0; i--)
        {
            if (linkedTileRenderers[i] == null)
                linkedTileRenderers.RemoveAt(i);
        }
    }

    /// <summary>
    /// 코루틴: 0.9x 수축 후 1.0x로 빠르게 복구 (텐션 애니메이션). 외부 라이브러리 없음.
    /// </summary>
    /// <summary>숫자가 바뀌는 순간 숫자만 짧게 튀어 "줄었다"는 변화가 눈에 띄게 한다.</summary>
    private void PlayNumberPop()
    {
        if (numberText == null || !numberText.gameObject.activeInHierarchy)
            return;

        Transform numberTransform = numberText.transform;
        numberTransform.DOKill(true);
        float strength = Mathf.Lerp(0.06f, 0.2f, GameplayFeedback.Intensity);
        numberTransform.DOPunchScale(numberTransform.localScale * strength, 0.12f, 1, 0f);
    }

    private void PlayTensionAnimation()
    {
        if (scaleRoutine != null)
            StopCoroutine(scaleRoutine);
        scaleRoutine = StartCoroutine(ScaleTensionRoutine());
    }

    private IEnumerator ScaleTensionRoutine()
    {
        Vector3 targetScale = baseScale * scaleOverride;
        // Minimal에서도 0.95배 눌림은 남겨 이동 피드백이 완전히 사라지지 않게 한다.
        Vector3 small = targetScale * Mathf.Lerp(Mathf.Max(shrinkScale, 0.95f), shrinkScale, GameplayFeedback.Intensity);
        float elapsed = 0f;

        while (elapsed < shrinkDuration)
        {
            elapsed += Time.deltaTime;
            transform.localScale = Vector3.Lerp(targetScale, small, elapsed / shrinkDuration);
            yield return null;
        }
        transform.localScale = small;

        elapsed = 0f;
        while (elapsed < restoreDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / restoreDuration;
            t = 1f - (1f - t) * (1f - t);
            transform.localScale = Vector3.Lerp(small, targetScale, t);
            yield return null;
        }
        transform.localScale = baseScale * scaleOverride;
        scaleRoutine = null;
    }

    /// <summary>소프트 클레이 손맛: 타일을 밟고 들어가는 순간 말랑하게 눌렸다 튀어 오르는 스쿼시.</summary>
    public void PlayPressSquash()
    {
        if (!VisualTheme.IsSoftClay || currentNumber <= 0 || !gameObject.activeInHierarchy)
            return;
        if (countZeroDisappearRoutine != null)
            return;
        if (scaleRoutine != null)
            StopCoroutine(scaleRoutine);
        scaleRoutine = StartCoroutine(PressSquashRoutine());
    }

    private IEnumerator PressSquashRoutine()
    {
        float intensity = Mathf.Max(0.35f, GameplayFeedback.Intensity);
        Vector3 rest = baseScale * scaleOverride;
        Vector3 pressed = new Vector3(rest.x * (1f + 0.08f * intensity), rest.y * (1f - 0.11f * intensity), rest.z);
        Vector3 rebound = new Vector3(rest.x * (1f - 0.03f * intensity), rest.y * (1f + 0.045f * intensity), rest.z);

        const float downDur = 0.048f;
        const float upDur = 0.055f;
        const float settleDur = 0.045f;
        float t = 0f;
        while (t < downDur)
        {
            t += Time.deltaTime;
            transform.localScale = Vector3.Lerp(rest, pressed, Mathf.Clamp01(t / downDur));
            yield return null;
        }
        t = 0f;
        while (t < upDur)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / upDur);
            transform.localScale = Vector3.Lerp(pressed, rebound, 1f - (1f - u) * (1f - u));
            yield return null;
        }
        t = 0f;
        while (t < settleDur)
        {
            t += Time.deltaTime;
            transform.localScale = Vector3.Lerp(rebound, baseScale * scaleOverride, Mathf.Clamp01(t / settleDur));
            yield return null;
        }
        transform.localScale = baseScale * scaleOverride;
        scaleRoutine = null;
    }

    /// <summary>새 보드 시작 시 시작 칸에서 바깥으로 물결치듯 톡톡 튀어 오르는 등장 연출.</summary>
    public void PlayWaveEntrance(float delaySeconds)
    {
        if (!VisualTheme.IsSoftClay || currentNumber <= 0 || !gameObject.activeInHierarchy)
            return;
        if (GameplayFeedback.Intensity <= 0f)
            return;
        if (scaleRoutine != null)
            StopCoroutine(scaleRoutine);
        scaleRoutine = StartCoroutine(WaveEntranceRoutine(Mathf.Clamp(delaySeconds, 0f, 0.24f)));
    }

    private IEnumerator WaveEntranceRoutine(float delay)
    {
        Vector3 rest = baseScale * scaleOverride;
        transform.localScale = rest * 0.04f;
        float waited = 0f;
        while (waited < delay)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }
        const float popDur = 0.14f;
        const float settleDur = 0.08f;
        Vector3 peak = new Vector3(rest.x * 1.09f, rest.y * 1.13f, rest.z);
        float t = 0f;
        while (t < popDur)
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / popDur);
            float ease = 1f - (1f - u) * (1f - u) * (1f - u);
            transform.localScale = Vector3.Lerp(rest * 0.04f, peak, ease);
            yield return null;
        }
        t = 0f;
        while (t < settleDur)
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / settleDur);
            transform.localScale = Vector3.Lerp(peak, baseScale * scaleOverride, u * u * (3f - 2f * u));
            yield return null;
        }
        transform.localScale = baseScale * scaleOverride;
        scaleRoutine = null;
    }

    private void PlayCountZeroDisappear(Color sourceColor, bool numberWasVisible, bool spriteWasVisible, bool tileImageWasVisible, bool linkedWasVisible)
    {
        if (countZeroDisappearRoutine != null)
            StopCoroutine(countZeroDisappearRoutine);
        if (scaleRoutine != null)
        {
            StopCoroutine(scaleRoutine);
            scaleRoutine = null;
        }

        countZeroDisappearRoutine = StartCoroutine(CountZeroDisappearRoutine(sourceColor, numberWasVisible, spriteWasVisible, tileImageWasVisible, linkedWasVisible));
    }

    /// <summary>
    /// 점토 테마 0 소멸: 눌림(찌그러짐) → 펑 하고 부풀었다가 → 살짝 돌며 빠르게 줄어 사라진다(점토 조각은 GameplayFeedback이 튀긴다).
    /// </summary>
    private IEnumerator ClayZeroPopRoutine(Color sourceColor, bool numberWasVisible, bool spriteWasVisible, bool tileImageWasVisible, bool linkedWasVisible)
    {
        if (spriteRenderer != null)
            spriteRenderer.enabled = spriteWasVisible;
        if (tileImage != null && tileImage != spriteRenderer)
            tileImage.enabled = tileImageWasVisible;
        ApplyLinkedRendererEnabled(linkedWasVisible);
        // 숫자는 이미 0이므로 터지는 동안에는 감춘다(0이 잠깐 보이지 않게).
        if (numberText != null)
            numberText.gameObject.SetActive(false);
        numberWasVisible = false;

        Vector3 startScale = transform.localScale == Vector3.zero ? baseScale * scaleOverride : transform.localScale;
        Quaternion startRotation = transform.localRotation;
        float intensity = Mathf.Max(0.35f, GameplayFeedback.Intensity);
        float spinDirection = (gridX + gridY) % 2 == 0 ? 1f : -1f;
        const float squashTime = 0.05f;
        const float popTime = 0.07f;
        const float shrinkTime = 0.13f;
        float total = squashTime + popTime + shrinkTime;
        Color bright = Color.Lerp(sourceColor, Color.white, 0.35f);
        bright.a = 1f;

        if (ClayJuice.Instance != null && spriteRenderer != null && spriteRenderer.sprite != null)
        {
            float tileWorld = spriteRenderer.sprite.bounds.size.x * Mathf.Abs(transform.lossyScale.x);
            ClayJuice.Instance.SlotRipple(transform.position, sourceColor, tileWorld);
        }

        float elapsed = 0f;
        while (elapsed < total)
        {
            elapsed += Time.deltaTime;
            float t = elapsed;
            Vector3 scale;
            float alpha = 1f;
            Color color = sourceColor;
            if (t < squashTime)
            {
                float k = Mathf.Sin(t / squashTime * Mathf.PI * 0.5f) * 0.16f * intensity;
                scale = new Vector3(startScale.x * (1f + k), startScale.y * (1f - k), startScale.z);
            }
            else if (t < squashTime + popTime)
            {
                float k = (t - squashTime) / popTime;
                float s = Mathf.Lerp(1f, 1f + 0.26f * intensity, 1f - (1f - k) * (1f - k));
                scale = startScale * s;
                color = Color.Lerp(sourceColor, bright, k);
            }
            else
            {
                float k = Mathf.Clamp01((t - squashTime - popTime) / shrinkTime);
                float eased = k * k;
                scale = startScale * Mathf.Lerp(1f + 0.26f * intensity, 0.05f, eased);
                transform.localRotation = startRotation * Quaternion.Euler(0f, 0f, spinDirection * 28f * intensity * eased);
                alpha = 1f - eased;
                color = bright;
            }
            transform.localScale = scale;
            color.a = alpha;
            if (spriteRenderer != null && spriteWasVisible)
                spriteRenderer.color = color;
            if (tileImage != null && tileImage != spriteRenderer && tileImageWasVisible)
                tileImage.color = color;
            if (linkedWasVisible)
                ApplyLinkedRendererColor(color);
            if (numberText != null && numberWasVisible)
            {
                Color textColor = numberText.color;
                textColor.a = alpha;
                numberText.color = textColor;
            }
            yield return null;
        }

        SetActiveState(false);
        transform.localScale = baseScale * scaleOverride;
        transform.localRotation = startRotation;
        countZeroDisappearRoutine = null;
    }

    private IEnumerator CountZeroDisappearRoutine(Color sourceColor, bool numberWasVisible, bool spriteWasVisible, bool tileImageWasVisible, bool linkedWasVisible)
    {
        if (VisualTheme.IsSoftClay)
        {
            yield return ClayZeroPopRoutine(sourceColor, numberWasVisible, spriteWasVisible, tileImageWasVisible, linkedWasVisible);
            yield break;
        }
        if (spriteRenderer != null)
            spriteRenderer.enabled = spriteWasVisible;
        if (tileImage != null && tileImage != spriteRenderer)
            tileImage.enabled = tileImageWasVisible;
        ApplyLinkedRendererEnabled(linkedWasVisible);
        if (numberText != null)
            numberText.gameObject.SetActive(numberWasVisible);

        Vector3 startScale = transform.localScale == Vector3.zero ? baseScale * scaleOverride : transform.localScale;
        float feedbackIntensity = GameplayFeedback.Intensity;
        Vector3 flashScale = startScale * Mathf.Lerp(1f, 1.08f, feedbackIntensity);
        Vector3 endScale = startScale * Mathf.Lerp(1f, Mathf.Clamp(countZeroEndScale, 0.1f, 1f), feedbackIntensity);
        float duration = Mathf.Max(0.05f, countZeroDisappearDuration);
        Color flashColor = sourceColor * Mathf.Lerp(1f, Mathf.Max(1f, countZeroFlashIntensity), feedbackIntensity);
        flashColor.a = 1f;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float pulseT = Mathf.Clamp01(t / 0.25f);
            float fadeT = Mathf.Clamp01((t - 0.18f) / 0.82f);
            float easedFade = fadeT * fadeT * (3f - 2f * fadeT);
            float alpha = 1f - easedFade;
            transform.localScale = t < 0.25f
                ? Vector3.Lerp(startScale, flashScale, pulseT)
                : Vector3.Lerp(flashScale, endScale, easedFade);

            Color visualColor = Color.Lerp(flashColor, DarkGrayOff, easedFade);
            visualColor.a = alpha;
            if (spriteRenderer != null && spriteWasVisible)
                spriteRenderer.color = visualColor;
            if (tileImage != null && tileImage != spriteRenderer && tileImageWasVisible)
                tileImage.color = visualColor;
            if (linkedWasVisible)
                ApplyLinkedRendererColor(visualColor);
            if (numberText != null && numberWasVisible)
            {
                Color textColor = numberText.color;
                textColor.a = alpha;
                numberText.color = textColor;
            }

            yield return null;
        }

        SetActiveState(false);
        transform.localScale = baseScale * scaleOverride;
        countZeroDisappearRoutine = null;
    }

    private IEnumerator FailureFocusPulseRoutine(Color color, int pulseCount)
    {
        if (scaleRoutine != null)
        {
            StopCoroutine(scaleRoutine);
            scaleRoutine = null;
        }

        Color pulseColor = color.a > 0f ? color : FailureFocusFallbackColor;
        int safePulseCount = Mathf.Clamp(pulseCount, 1, 4);
        Vector3 restScale = baseScale * scaleOverride;
        Vector3 peakScale = restScale * 1.14f;
        float halfDuration = 0.07f;

        for (int pulse = 0; pulse < safePulseCount; pulse++)
        {
            float elapsed = 0f;
            while (elapsed < halfDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / halfDuration);
                Color flash = Color.Lerp(GetBaseColorForNumber(currentNumber), pulseColor, t);
                SetGlitchColor(flash);
                transform.localScale = Vector3.Lerp(restScale, peakScale, t);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < halfDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / halfDuration);
                Color flash = Color.Lerp(pulseColor, GetBaseColorForNumber(currentNumber), t);
                SetGlitchColor(flash);
                transform.localScale = Vector3.Lerp(peakScale, restScale, t);
                yield return null;
            }
        }

        RestoreNeonColor();
        transform.localScale = restScale;
        failureFocusRoutine = null;
    }
}
