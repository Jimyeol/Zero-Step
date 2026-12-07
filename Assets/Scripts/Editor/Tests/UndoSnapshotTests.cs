using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// 되돌리기 스냅샷 경합(FIX_LIST A9): 십자 폭발(0.07초 뒤 감소)이나 Igniter 점등이 끝나기 전에 다음 칸으로 빨리 넘어가도,
/// 되돌리기 한 번은 정확히 이동 한 칸만 되돌려야 한다. 실제 포인터(Automation pointer)로 칸마다 한 프레임 안에 이어서 움직인다.
/// </summary>
public class UndoSnapshotTests
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";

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

    // 70: 십자 폭발을 떠나 곧바로 다시 들어갔다 나온다. 204: Igniter 점등 중에 다음 칸. 208: Igniter + 짝꿍 연결.
    private static readonly int[] Stages = { 70, 204, 208 };

    [UnityTest, Timeout(1200000)]
    public IEnumerator OneUndoReturnsExactlyOneMoveEvenWhenMovesComeDuringBlastOrReveal()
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
            foreach (int stage in Stages)
            {
                yield return LoadStage(gm, ui, stage);
                List<Vector2Int> moves = StageManager.LoadSolutionMoves(stage);
                if (moves == null || moves.Count < 4)
                {
                    failures.Add($"stage {stage}: no solution");
                    continue;
                }

                Dictionary<Vector2Int, int> initial = ReadCounts(gm, stage);
                Vector2Int startCell = gm.AutomationCurrentCell;

                // 시작 칸을 누른다.
                gm.AutomationSetPointer(gm.AutomationTileScreenPoint(startCell.x, startCell.y), true);
                float pressed = Time.realtimeSinceStartup;
                while (!gm.AutomationIsDragging && Time.realtimeSinceStartup - pressed < 2f)
                    yield return null;
                if (!gm.AutomationIsDragging)
                {
                    failures.Add($"stage {stage}: pointer press did not start a drag");
                    gm.AutomationSetPointer(Vector2.zero, false);
                    continue;
                }

                // 해답(시작 칸 제외)의 마지막 한 수는 남겨 둬 클리어로 끝나지 않게 한다. 칸마다 이동이 잡히는 즉시 다음 칸으로 넘어간다(기다리는 건 이동이 한 번 반영되는 것뿐).
                int last = moves.Count - 2;
                int fastSteps = 0;
                for (int i = 0; i <= last; i++)
                {
                    int before = gm.AutomationTotalPathCount;
                    gm.AutomationSetPointer(gm.AutomationTileScreenPoint(moves[i].x, moves[i].y), true);
                    float t = Time.realtimeSinceStartup;
                    while (gm.AutomationTotalPathCount == before && Time.realtimeSinceStartup - t < 0.4f)
                        yield return null;
                    if (gm.AutomationTotalPathCount == before)
                    {
                        // 잠긴 Hidden 칸 등 아직 못 들어가는 경우: 점등이 끝나길 기다렸다가 같은 칸을 다시 시도한다.
                        yield return WaitQuiet(gm);
                        float t2 = Time.realtimeSinceStartup;
                        while (gm.AutomationTotalPathCount == before && Time.realtimeSinceStartup - t2 < 0.5f)
                            yield return null;
                        if (gm.AutomationTotalPathCount == before)
                        {
                            failures.Add($"stage {stage}: step {i} to {moves[i]} refused");
                            break;
                        }
                    }
                    else if (gm.AutomationHasPendingMutations)
                    {
                        fastSteps++; // 폭발·점등이 진행 중인데 이동이 들어갔다 = 경합이 실제로 일어난 칸
                    }
                }
                gm.AutomationSetPointer(Vector2.zero, false);
                yield return WaitFrames(3);
                yield return WaitQuiet(gm);
                Debug.Log($"[UndoSnapshot] stage {stage}: steps={gm.AutomationCommittedSteps}, moves made while a change was pending={fastSteps}");

                int total = gm.AutomationCommittedSteps;
                int expected = total;
                int undone = 0;
                while (gm.CanUndo && undone < 200)
                {
                    int from = gm.AutomationCommittedSteps;
                    Assert.IsTrue(gm.TryUndoLastMove());
                    undone++;
                    yield return WaitQuiet(gm);
                    int to = gm.AutomationCommittedSteps;
                    if (from - to != 1)
                        failures.Add($"stage {stage}: undo #{undone} went {from} -> {to} (should go back exactly one move)");
                }
                if (gm.AutomationCommittedSteps != 0)
                    failures.Add($"stage {stage}: after undoing everything steps={gm.AutomationCommittedSteps}");
                if (undone != expected)
                    failures.Add($"stage {stage}: undone {undone} times for {expected} moves");

                Dictionary<Vector2Int, int> after = ReadCounts(gm, stage);
                foreach (KeyValuePair<Vector2Int, int> kv in initial)
                {
                    if (!after.TryGetValue(kv.Key, out int now) || now != kv.Value)
                        failures.Add($"stage {stage}: cell {kv.Key} expected {kv.Value} got {now}");
                }
                if (gm.AutomationCurrentCell != startCell)
                    failures.Add($"stage {stage}: head {gm.AutomationCurrentCell} expected {startCell}");
            }
        }
        finally
        {
            gm.AutomationClearPointer();
        }

        Assert.IsEmpty(failures, string.Join("\n", failures));
        yield return new ExitPlayMode();
    }

    private static IEnumerator WaitQuiet(GameManager gm)
    {
        float start = Time.realtimeSinceStartup;
        while ((gm.AutomationHasPendingMutations || gm.AutomationIsDragging) && Time.realtimeSinceStartup - start < 4f)
            yield return null;
        yield return WaitFrames(3);
    }

    /// <summary>게임(플레이어 루프) 프레임이 count번 지나갈 때까지 기다린다.</summary>
    private static IEnumerator WaitFrames(int count)
    {
        int target = Time.frameCount + count;
        float start = Time.realtimeSinceStartup;
        while (Time.frameCount < target && Time.realtimeSinceStartup - start < 2f)
            yield return null;
    }

    private static Dictionary<Vector2Int, int> ReadCounts(GameManager gm, int stage)
    {
        var result = new Dictionary<Vector2Int, int>();
        StageData data = StageManager.LoadStage(stage);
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
        float t0 = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - t0 < 0.4f)
            yield return null;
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
        float t1 = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - t1 < 0.3f)
            yield return null;
    }
}
