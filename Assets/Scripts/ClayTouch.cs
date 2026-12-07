using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 작은 버튼의 터치 영역만 넓히는 도우미(U3). 보이는 크기는 그대로 두고, 버튼 안에 투명한 "히트 영역" 자식을 겹쳐
/// 부모 경계 밖까지 터치를 받게 한다. 눌림은 부모 버튼으로 올라가므로 버튼의 눌림 연출·클릭 처리를 그대로 쓴다.
/// 패널 기준 해상도가 1080px(약 360dp)라서 48dp는 약 144px이다.
/// </summary>
public static class ClayTouch
{
    public const string HitAreaName = "ClayTouchHit";
    public const float MinTargetPx = 144f;

    /// <summary>
    /// target의 보이는 크기가 minSize보다 작으면 모자란 만큼을 양쪽으로 넓혀 준다(레이아웃이 바뀌면 다시 계산).
    /// maxExtendX/Y는 이웃 버튼과 겹치지 않도록 한쪽으로 넓히는 최대치다.
    /// </summary>
    public static void Extend(VisualElement target, float minSize = MinTargetPx, float maxExtendX = 40f, float maxExtendY = 40f)
    {
        if (target == null)
            return;
        var hit = new VisualElement { name = HitAreaName, pickingMode = PickingMode.Position };
        hit.AddToClassList("clay-keep");
        hit.style.position = Position.Absolute;
        hit.style.backgroundColor = new Color(0f, 0f, 0f, 0f);
        target.Add(hit);
        target.RegisterCallback<GeometryChangedEvent>(_ => Layout(target, hit, minSize, maxExtendX, maxExtendY));
        Layout(target, hit, minSize, maxExtendX, maxExtendY);
    }

    private static void Layout(VisualElement target, VisualElement hit, float minSize, float maxExtendX, float maxExtendY)
    {
        Rect r = target.layout;
        if (float.IsNaN(r.width) || r.width < 1f)
            return;
        // 부모 테두리 안쪽 기준 좌표라 테두리 두께만큼 더 밀어 준다.
        float borderLeft = target.resolvedStyle.borderLeftWidth;
        float borderTop = target.resolvedStyle.borderTopWidth;
        float ex = Mathf.Clamp((minSize - r.width) * 0.5f, 0f, maxExtendX);
        float ey = Mathf.Clamp((minSize - r.height) * 0.5f, 0f, maxExtendY);
        hit.style.left = -ex - borderLeft;
        hit.style.top = -ey - borderTop;
        hit.style.width = r.width + ex * 2f;
        hit.style.height = r.height + ey * 2f;
    }
}
