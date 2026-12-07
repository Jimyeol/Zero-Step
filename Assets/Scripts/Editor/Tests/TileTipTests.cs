using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// 특수 타일 길게 누르기 설명 말풍선(GameManager.TileTip.cs) 테스트.
/// - 판정 로직(LongPressDetector), 종류 판별, 문구(ko/en)는 바로 확인한다.
/// - 실제 GameManager 입력 처리에 포인터를 넣어(Automation pointer) 스테이지 70에서 확인한다:
///   일반 타일은 말풍선 없음, 특수 타일은 0.45초 뒤 말풍선, 손을 떼면 닫히고 이동·소비 없음, 짧은 드래그는 예전처럼 한 칸 이동.
/// </summary>
public class TileTipTests
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    // 6x4 판: 시작 (5,3) 한방향(아래, 숫자 2), (3,0) 십자폭발(숫자 2), 나머지는 일반 타일.
    private const int Stage = 70;
    private static readonly Vector2Int StartCell = new Vector2Int(5, 3);
    private static readonly Vector2Int BelowStartCell = new Vector2Int(5, 2);
    private static readonly Vector2Int CrossBlastCell = new Vector2Int(3, 0);
    private static readonly Vector2Int NormalCell = new Vector2Int(0, 0);

    [SetUp]
    public void KeepSaveData()
    {
        SaveSandbox.Begin();
        SaveSandbox.DismissScheduledTutorials();
    }

    [TearDown]
    public void RestoreSaveData()
    {
        if (!EditorApplication.isPlaying)
            SaveSandbox.End();
    }

    [Test]
    public void LongPressFiresOnceAfterHoldingStill()
    {
        var detector = new LongPressDetector();
        detector.Begin(new Vector2(100f, 100f), 10f, 20f);
        Assert.IsFalse(detector.Tick(new Vector2(100f, 100f), 10.2f), "0.2초에는 아직 아니다");
        Assert.IsFalse(detector.Tick(new Vector2(108f, 95f), 10.4f), "허용 거리 안의 흔들림은 괜찮다");
        Assert.IsTrue(detector.Tick(new Vector2(106f, 97f), 10.46f), "0.45초가 지나면 발동");
        Assert.IsTrue(detector.HasFired);
        Assert.IsFalse(detector.Tick(new Vector2(106f, 97f), 11f), "한 번 누르기에 한 번만 발동");
    }

    [Test]
    public void MovingBeforeTheHoldIsADragNotALongPress()
    {
        var detector = new LongPressDetector();
        detector.Begin(new Vector2(100f, 100f), 0f, 20f);
        Assert.IsFalse(detector.Tick(new Vector2(130f, 100f), 0.1f), "허용 거리를 넘게 움직임");
        Assert.IsFalse(detector.IsTracking);
        Assert.IsFalse(detector.Tick(new Vector2(100f, 100f), 1f), "제자리로 돌아와 오래 있어도 이번 누르기는 길게 누르기가 아니다");
        Assert.IsFalse(detector.HasFired);

        detector.Begin(new Vector2(0f, 0f), 2f, 20f);
        detector.Cancel();
        Assert.IsFalse(detector.Tick(Vector2.zero, 3f), "손을 떼면(취소) 발동하지 않는다");
    }

    [Test]
    public void SpecialTileComponentsMapToTipKinds()
    {
        var made = new List<GameObject>();
        try
        {
            GameObject plain = Make<Tile>(made);
            Assert.AreEqual(TileTipKind.None, TileTips.KindOf(plain), "일반 숫자 타일에는 말풍선이 없다");
            Assert.AreEqual(TileTipKind.None, TileTips.KindOf(null));
            Assert.AreEqual(TileTipKind.ShortCircuit, TileTips.KindOf(Make<ShortCircuitTile>(made)));
            Assert.AreEqual(TileTipKind.CrossBlast, TileTips.KindOf(Make<CrossBlastTile>(made)));
            Assert.AreEqual(TileTipKind.FixedKnot, TileTips.KindOf(Make<FixedKnotTile>(made)));
            Assert.AreEqual(TileTipKind.TwinLink, TileTips.KindOf(Make<TwinLinkTile>(made)));
            Assert.AreEqual(TileTipKind.Igniter, TileTips.KindOf(Make<IgniterTile>(made)));
            Assert.AreEqual(TileTipKind.Hidden, TileTips.KindOf(Make<HiddenTile>(made)));
            Assert.AreEqual(TileTipKind.BlindCurtain, TileTips.KindOf(Make<BlindCurtainTile>(made)));
            Assert.AreEqual(TileTipKind.Blackout, TileTips.KindOf(Make<BlackoutTile>(made)));
            Assert.AreEqual(TileTipKind.Charge, TileTips.KindOf(Make<ChargeTile>(made)));
            Assert.AreEqual(TileTipKind.Portal, TileTips.KindOf(Make<PortalTile>(made)));
        }
        finally
        {
            foreach (GameObject go in made)
                Object.DestroyImmediate(go);
        }
    }

    [Test]
    public void EverySpecialTileHasTipTextInKoreanAndEnglish()
    {
        var missing = new List<string>();
        foreach (TileTipKind kind in TileTips.AllKinds)
        {
            foreach (string key in new[] { TileTips.NameKey(kind), TileTips.BodyKey(kind) })
            {
                if (string.IsNullOrEmpty(key))
                {
                    missing.Add($"{kind}: no key");
                    continue;
                }
                string en = GameLocalization.Get(key, "en");
                string ko = GameLocalization.Get(key, "ko");
                if (string.IsNullOrEmpty(en) || en == key)
                    missing.Add($"{kind}: en {key}");
                // 한국어 표에 없으면 영어로 대신 나오므로 영어와 같으면 빠진 것으로 본다.
                if (string.IsNullOrEmpty(ko) || ko == key || ko == en)
                    missing.Add($"{kind}: ko {key}");
            }
        }
        Assert.IsEmpty(missing, string.Join("\n", missing));
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator LongPressShowsTipWithoutChangingTheBoard()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorSceneManager.OpenScene(ScenePath);
            yield return new EnterPlayMode();
        }
        Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);

        GameManager gm = null;
        float waitStart = Time.realtimeSinceStartup;
        while (gm == null && Time.realtimeSinceStartup - waitStart < 30f)
        {
            gm = Object.FindFirstObjectByType<GameManager>();
            yield return null;
        }
        Assert.IsNotNull(gm);
        var ui = Object.FindFirstObjectByType<GameMainUIController>();
        float splashWait = Time.realtimeSinceStartup;
        while (ui != null && ui.IsSplashActive && Time.realtimeSinceStartup - splashWait < 15f)
            yield return null;

        var failures = new List<string>();
        try
        {
            yield return LoadStage(gm, ui, Stage);
            Assert.AreEqual(StartCell, gm.AutomationCurrentCell, "stage 70 start");
            Dictionary<Vector2Int, int> initial = ReadCounts(gm);

            // 1) 일반 타일: 오래 눌러도 말풍선 없음.
            gm.AutomationSetPointer(gm.AutomationTileScreenPoint(NormalCell.x, NormalCell.y), true);
            yield return WaitRealtime(0.8f);
            if (gm.VisibleTileTipKind != TileTipKind.None)
                failures.Add($"normal tile showed {gm.VisibleTileTipKind}");
            yield return Release(gm);

            // 2) 시작 칸이 아닌 특수 타일: 0.45초 전에는 없고, 지나면 뜬다. 손을 떼면 닫히고 판은 그대로.
            gm.AutomationSetPointer(gm.AutomationTileScreenPoint(CrossBlastCell.x, CrossBlastCell.y), true);
            yield return WaitRealtime(0.2f);
            if (gm.VisibleTileTipKind != TileTipKind.None)
                failures.Add("cross blast tip showed before the hold time");
            yield return WaitRealtime(0.6f);
            if (gm.VisibleTileTipKind != TileTipKind.CrossBlast)
                failures.Add($"cross blast long press showed {gm.VisibleTileTipKind}");
            CheckBubbleInsideScreen(gm, "cross blast", failures);
            yield return Release(gm);
            if (gm.VisibleTileTipKind != TileTipKind.None)
                failures.Add("cross blast tip still open after release");
            CheckBoardUnchanged(gm, initial, StartCell, "after cross blast long press", failures);

            // 3) 지금 서 있는 특수 타일(한방향): 드래그는 눌렀을 때 시작되고, 가만히 있으면 말풍선. 떼면 이동·소비 없음.
            gm.AutomationSetPointer(gm.AutomationTileScreenPoint(StartCell.x, StartCell.y), true);
            yield return WaitRealtime(0.8f);
            if (gm.VisibleTileTipKind != TileTipKind.ShortCircuit)
                failures.Add($"start tile long press showed {gm.VisibleTileTipKind}");
            if (!gm.AutomationIsDragging)
                failures.Add("pressing the start tile did not start a drag");
            CheckBubbleInsideScreen(gm, "start tile", failures);
            yield return Release(gm);
            if (gm.VisibleTileTipKind != TileTipKind.None)
                failures.Add("start tile tip still open after release");
            CheckBoardUnchanged(gm, initial, StartCell, "after start tile long press", failures);

            // 4) 짧은 드래그: 예전처럼 한 칸 옮겨 가고 말풍선은 뜨지 않는다.
            //    테스트 코루틴의 한 번 쉬기가 게임 한 프레임과 같지 않을 수 있어(그래픽 모드), 게임이 누름을 본 뒤에 손가락을 옮긴다.
            float pressedAt = Time.realtimeSinceStartup;
            gm.AutomationSetPointer(gm.AutomationTileScreenPoint(StartCell.x, StartCell.y), true);
            while (!gm.AutomationIsDragging && Time.realtimeSinceStartup - pressedAt < 1f)
                yield return null;
            yield return WaitFrames(2);
            gm.AutomationSetPointer(gm.AutomationTileScreenPoint(BelowStartCell.x, BelowStartCell.y), true);
            if (Time.realtimeSinceStartup - pressedAt >= LongPressDetector.DefaultHoldSeconds)
                failures.Add($"short drag setup was too slow ({Time.realtimeSinceStartup - pressedAt:F2}s), not a short drag");
            yield return WaitFrames(3);
            yield return WaitRealtime(0.6f);
            if (gm.VisibleTileTipKind != TileTipKind.None)
                failures.Add($"short drag showed {gm.VisibleTileTipKind}");
            yield return Release(gm);
            if (gm.AutomationCurrentCell != BelowStartCell)
                failures.Add($"short drag ended on {gm.AutomationCurrentCell}, expected {BelowStartCell}");
            int startCount = gm.AutomationGetCount(StartCell.x, StartCell.y);
            if (startCount != initial[StartCell] - 1)
                failures.Add($"short drag left start count {startCount}, expected {initial[StartCell] - 1}");
        }
        finally
        {
            gm.AutomationClearPointer();
        }

        Assert.IsEmpty(failures, string.Join("\n", failures));
        yield return new ExitPlayMode();
    }

    private static GameObject Make<T>(List<GameObject> made) where T : Component
    {
        var go = new GameObject(typeof(T).Name);
        made.Add(go);
        go.AddComponent<T>();
        return go;
    }

    private static void CheckBubbleInsideScreen(GameManager gm, string label, List<string> failures)
    {
        if (!gm.AutomationTryGetTileTipRect(out Rect card, out Rect root, out bool below))
        {
            // -nographics 실행에서는 UI 레이아웃이 없을 수 있다. 그때는 위치 확인을 건너뛴다.
            Debug.Log($"[TileTip] {label}: bubble not laid out (no UI layout in this run)");
            return;
        }
        Debug.Log($"[TileTip] {label}: card={card} root={root} below={below}");
        if (card.width <= 1f || card.height <= 1f)
            failures.Add($"{label}: empty bubble {card}");
        if (card.xMin < -0.5f || card.yMin < -0.5f || card.xMax > root.width + 0.5f || card.yMax > root.height + 0.5f)
            failures.Add($"{label}: bubble {card} goes outside the screen {root}");
    }

    private static void CheckBoardUnchanged(GameManager gm, Dictionary<Vector2Int, int> initial, Vector2Int head, string label, List<string> failures)
    {
        foreach (KeyValuePair<Vector2Int, int> kv in initial)
        {
            int now = gm.AutomationGetCount(kv.Key.x, kv.Key.y);
            if (now != kv.Value)
                failures.Add($"{label}: cell {kv.Key} {kv.Value} -> {now}");
        }
        if (gm.AutomationCurrentCell != head)
            failures.Add($"{label}: head {gm.AutomationCurrentCell}, expected {head}");
        if (gm.AutomationIsDragging)
            failures.Add($"{label}: still dragging");
        if (gm.AutomationStageCleared || gm.AutomationGameOverPlaying)
            failures.Add($"{label}: cleared={gm.AutomationStageCleared} gameOver={gm.AutomationGameOverPlaying}");
    }

    private static IEnumerator Release(GameManager gm)
    {
        gm.AutomationSetPointer(Vector2.zero, false);
        yield return WaitFrames(3);
        yield return WaitRealtime(0.15f);
    }

    /// <summary>게임(플레이어 루프) 프레임이 count번 지나갈 때까지 기다린다.</summary>
    private static IEnumerator WaitFrames(int count)
    {
        int target = Time.frameCount + count;
        float start = Time.realtimeSinceStartup;
        while (Time.frameCount < target && Time.realtimeSinceStartup - start < 2f)
            yield return null;
    }

    private static Dictionary<Vector2Int, int> ReadCounts(GameManager gm)
    {
        var result = new Dictionary<Vector2Int, int>();
        StageData data = StageManager.LoadStage(Stage);
        foreach (CellData c in data.cells)
        {
            if (c != null && c.count > 0)
                result[new Vector2Int(c.x, c.y)] = gm.AutomationGetCount(c.x, c.y);
        }
        return result;
    }

    private static IEnumerator LoadStage(GameManager gm, GameMainUIController ui, int stage)
    {
        float wait = Time.realtimeSinceStartup;
        while (gm.AutomationGameOverPlaying && Time.realtimeSinceStartup - wait < 10f)
            yield return null;
        gm.LoadStageImmediateForDebug(stage);
        yield return WaitRealtime(0.4f);
        float start = Time.realtimeSinceStartup;
        MethodInfo close = typeof(GameMainUIController).GetMethod("CloseTutorialPopup", BindingFlags.Instance | BindingFlags.NonPublic);
        while (Time.realtimeSinceStartup - start < 0.6f || (ui != null && ui.IsModalOverlayOpen))
        {
            if (ui != null && ui.IsTutorialPopupOpen)
                close?.Invoke(ui, null);
            if (Time.realtimeSinceStartup - start > 8f)
                break;
            yield return null;
        }
        yield return WaitRealtime(0.3f);
    }

    private static IEnumerator WaitRealtime(float seconds)
    {
        float start = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - start < seconds)
            yield return null;
    }
}
