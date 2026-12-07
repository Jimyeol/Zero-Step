using UnityEngine;

/// <summary>길게 눌렀을 때 설명 말풍선을 띄우는 특수 타일 종류. 일반 숫자 타일은 None.</summary>
public enum TileTipKind
{
    None,
    ShortCircuit,
    CrossBlast,
    FixedKnot,
    TwinLink,
    Igniter,
    Hidden,
    BlindCurtain,
    Blackout,
    Charge,
    Portal
}

/// <summary>
/// 특수 타일 설명 말풍선의 종류 판별과 문구 키. 설명은 GameLocalization의 tile_tip_* 키에 있고,
/// 타일 이름은 튜토리얼 제목(tutorial_*_title)을 그대로 쓴다(숨은 타일만 튜토리얼이 없어 전용 키).
/// 설명은 Assets/rules/TILE_RULES.md의 규칙과 맞춘다.
/// </summary>
public static class TileTips
{
    /// <summary>말풍선이 있는 특수 타일 전부(테스트에서 문구 누락 확인에 쓴다).</summary>
    public static readonly TileTipKind[] AllKinds =
    {
        TileTipKind.ShortCircuit,
        TileTipKind.CrossBlast,
        TileTipKind.FixedKnot,
        TileTipKind.TwinLink,
        TileTipKind.Igniter,
        TileTipKind.Hidden,
        TileTipKind.BlindCurtain,
        TileTipKind.Blackout,
        TileTipKind.Charge,
        TileTipKind.Portal
    };

    /// <summary>타일에 붙은 특수 타일 컴포넌트로 종류를 고른다. 한 칸에는 특수 타입이 하나만 붙는다(GameManager 보드 생성).</summary>
    public static TileTipKind KindOf(GameObject tileObject)
    {
        if (tileObject == null)
            return TileTipKind.None;
        if (tileObject.GetComponent<ShortCircuitTile>() != null) return TileTipKind.ShortCircuit;
        if (tileObject.GetComponent<CrossBlastTile>() != null) return TileTipKind.CrossBlast;
        if (tileObject.GetComponent<FixedKnotTile>() != null) return TileTipKind.FixedKnot;
        if (tileObject.GetComponent<TwinLinkTile>() != null) return TileTipKind.TwinLink;
        if (tileObject.GetComponent<IgniterTile>() != null) return TileTipKind.Igniter;
        if (tileObject.GetComponent<HiddenTile>() != null) return TileTipKind.Hidden;
        if (tileObject.GetComponent<BlindCurtainTile>() != null) return TileTipKind.BlindCurtain;
        if (tileObject.GetComponent<BlackoutTile>() != null) return TileTipKind.Blackout;
        if (tileObject.GetComponent<ChargeTile>() != null) return TileTipKind.Charge;
        if (tileObject.GetComponent<PortalTile>() != null) return TileTipKind.Portal;
        return TileTipKind.None;
    }

    public static string NameKey(TileTipKind kind)
    {
        switch (kind)
        {
            case TileTipKind.ShortCircuit: return "tutorial_short_circuit_title";
            case TileTipKind.CrossBlast: return "tutorial_cross_blast_title";
            case TileTipKind.FixedKnot: return "tutorial_fixed_knot_title";
            case TileTipKind.TwinLink: return "tutorial_twin_link_title";
            case TileTipKind.Igniter: return "tutorial_igniter_title";
            case TileTipKind.Hidden: return "tile_tip_hidden_name";
            case TileTipKind.BlindCurtain: return "tutorial_blind_curtain_title";
            case TileTipKind.Blackout: return "tutorial_blackout_title";
            case TileTipKind.Charge: return "tutorial_charge_title";
            case TileTipKind.Portal: return "tutorial_portal_title";
            default: return null;
        }
    }

    public static string BodyKey(TileTipKind kind)
    {
        switch (kind)
        {
            case TileTipKind.ShortCircuit: return "tile_tip_short_circuit";
            case TileTipKind.CrossBlast: return "tile_tip_cross_blast";
            case TileTipKind.FixedKnot: return "tile_tip_fixed_knot";
            case TileTipKind.TwinLink: return "tile_tip_twin_link";
            case TileTipKind.Igniter: return "tile_tip_igniter";
            case TileTipKind.Hidden: return "tile_tip_hidden";
            case TileTipKind.BlindCurtain: return "tile_tip_blind_curtain";
            case TileTipKind.Blackout: return "tile_tip_blackout";
            case TileTipKind.Charge: return "tile_tip_charge";
            case TileTipKind.Portal: return "tile_tip_portal";
            default: return null;
        }
    }
}

/// <summary>
/// 길게 누르기 판정. 누른 자리에서 손가락이 허용 거리 안에 머문 채 holdSeconds가 지나면 한 번 발동한다.
/// 그 전에 허용 거리를 벗어나면 이번 누르기는 길게 누르기가 아니다(평소 드래그로 처리된다).
/// 입력 장치와 무관한 순수 로직이라 테스트에서 시간을 직접 넣어 확인한다.
/// </summary>
public sealed class LongPressDetector
{
    public const float DefaultHoldSeconds = 0.45f;

    private Vector2 origin;
    private float startTime;
    private float toleranceSq;

    public LongPressDetector(float holdSeconds = DefaultHoldSeconds)
    {
        HoldSeconds = Mathf.Max(0.05f, holdSeconds);
    }

    public float HoldSeconds { get; }
    /// <summary>아직 판정 중(누른 채 거의 움직이지 않음, 발동 전).</summary>
    public bool IsTracking { get; private set; }
    /// <summary>이번 누르기에서 이미 발동했다.</summary>
    public bool HasFired { get; private set; }

    public void Begin(Vector2 screenPoint, float time, float tolerancePixels)
    {
        origin = screenPoint;
        startTime = time;
        float tolerance = Mathf.Max(1f, tolerancePixels);
        toleranceSq = tolerance * tolerance;
        IsTracking = true;
        HasFired = false;
    }

    /// <summary>누르고 있는 동안 매 프레임 부른다. 길게 누르기가 완성된 그 프레임에만 true.</summary>
    public bool Tick(Vector2 screenPoint, float time)
    {
        if (!IsTracking)
            return false;
        if ((screenPoint - origin).sqrMagnitude > toleranceSq)
        {
            IsTracking = false;
            return false;
        }
        if (time - startTime < HoldSeconds)
            return false;
        IsTracking = false;
        HasFired = true;
        return true;
    }

    public void Cancel()
    {
        IsTracking = false;
        HasFired = false;
    }
}
