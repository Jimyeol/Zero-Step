using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// 실제 GameManager로 되돌리기·실패 복귀·리셋 하트 규칙을 확인하는 회귀 테스트.
///   ZEROSTEP_UNDO_STAGES : 되돌리기 검증 스테이지(쉼표), 기본 "101,116,141,171,231,702"
///   ZEROSTEP_LOSING_PATHS : 지는 경로 파일(N|x,y;...)
/// </summary>
public class GameplayRegressionTests
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";

    // 에디터의 실제 저장 데이터(진행도·별·하트·엔딩 기록)를 테스트 뒤에 되돌린다.
    [SetUp]
    public void KeepSaveData()
    {
        SaveSandbox.Begin();
        SaveSandbox.DismissScheduledTutorials();
    }

    [TearDown]
    public void RestoreSaveData()
    {
        // 플레이 모드 도중에 끊긴 테스트는 여기서 되돌려도 게임이 종료하며 다시 덮어쓴다. 그때는 적어 둔 원본을 두었다가 다음 테스트가 끝날 때 되돌린다.
        if (!EditorApplication.isPlaying)
            SaveSandbox.End();
    }

    [UnityTest, Timeout(1800000)]
    public IEnumerator UndoFailureAndResetRules()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorSceneManager.OpenScene(ScenePath);
            yield return new EnterPlayMode();
        }

        // 개발 로그마다 스택 트레이스를 만드는 비용이 커서 테스트 동안에는 끈다.
        Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);

        GameManager gm = null;
        float waitStart = Time.realtimeSinceStartup;
        while (gm == null && Time.realtimeSinceStartup - waitStart < 30f)
        {
            gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            yield return null;
        }
        Assert.IsNotNull(gm);
        var ui = UnityEngine.Object.FindFirstObjectByType<GameMainUIController>();
        float splashWait = Time.realtimeSinceStartup;
        while (ui != null && ui.IsSplashActive && Time.realtimeSinceStartup - splashWait < 15f)
            yield return null;

        var failures = new List<string>();

        // 1) 되돌리기: 몇 수 둔 뒤 끝까지 되돌리면 처음 상태와 같아야 하고, 그 뒤 정답으로 클리어돼야 한다.
        string undoStages = Environment.GetEnvironmentVariable("ZEROSTEP_UNDO_STAGES");
        if (string.IsNullOrEmpty(undoStages))
            undoStages = "101,116,141,171,231,702";
        foreach (string token in undoStages.Split(','))
        {
            if (!int.TryParse(token.Trim(), out int stage))
                continue;
            yield return LoadStage(gm, ui, stage);
            List<Vector2Int> moves = StageManager.LoadSolutionMoves(stage);
            if (moves == null || moves.Count < 2)
            {
                failures.Add($"undo stage {stage}: no solution");
                continue;
            }

            Dictionary<Vector2Int, int> initial = ReadCounts(gm, stage);
            Vector2Int startCell = gm.AutomationCurrentCell;
            int prefix = Mathf.Min(6, moves.Count - 1);
            gm.AutomationBeginDrag();
            for (int i = 0; i < prefix; i++)
            {
                bool stepped = gm.AutomationStep(moves[i].x, moves[i].y);
                yield return WaitQuiet(gm);
                if (!stepped)
                {
                    failures.Add($"undo stage {stage}: prefix step {i} refused");
                    break;
                }
            }
            gm.AutomationEndDrag();
            yield return WaitQuiet(gm);

            int undone = 0;
            while (gm.CanUndo && undone < 64)
            {
                Assert.IsTrue(gm.TryUndoLastMove());
                undone++;
                yield return WaitQuiet(gm);
            }

            Dictionary<Vector2Int, int> after = ReadCounts(gm, stage);
            foreach (KeyValuePair<Vector2Int, int> kv in initial)
            {
                if (!after.TryGetValue(kv.Key, out int now) || now != kv.Value)
                    failures.Add($"undo stage {stage}: cell {kv.Key} expected {kv.Value} got {now}");
            }
            if (gm.AutomationCurrentCell != startCell)
                failures.Add($"undo stage {stage}: head {gm.AutomationCurrentCell} expected {startCell}");
            if (undone != prefix)
                failures.Add($"undo stage {stage}: undone {undone} steps, expected {prefix}");

            // 되돌린 뒤 정답 전체 재생 → 클리어. 최종 스테이지는 클리어하면 엔딩 화면이 열려 뒤 테스트를 막으므로 생략한다.
            if (FinalEndingProgressStore.IsFinalStageIndex(stage))
                continue;
            gm.AutomationBeginDrag();
            for (int i = 0; i < moves.Count && !gm.AutomationStageCleared; i++)
            {
                // 마지막 이동으로 클리어되면 경로가 바로 비워져 false가 나올 수 있으므로 클리어 여부로 구분한다.
                if (!gm.AutomationStep(moves[i].x, moves[i].y) && !gm.AutomationStageCleared)
                {
                    failures.Add($"undo stage {stage}: replay step {i} refused after undo");
                    break;
                }
                yield return WaitQuiet(gm);
            }
            float clearWait = Time.realtimeSinceStartup;
            while (!gm.AutomationStageCleared && Time.realtimeSinceStartup - clearWait < 3f)
                yield return null;
            if (!gm.AutomationStageCleared)
                failures.Add($"undo stage {stage}: not cleared after undo + replay");
            yield return WaitRealtime(1.2f);
        }

        // 2) 실패 후 다시 플레이 가능해질 때까지의 시간, 하트 차감
        string losingPath = Environment.GetEnvironmentVariable("ZEROSTEP_LOSING_PATHS");
        if (!string.IsNullOrEmpty(losingPath) && File.Exists(losingPath))
        {
            foreach (string line in File.ReadAllLines(losingPath))
            {
                string[] parts = line.Trim().Split('|');
                if (parts.Length != 2 || !int.TryParse(parts[0], out int stage))
                    continue;
                yield return LoadStage(gm, ui, stage);
                int heartsBefore = GetHearts(ui);
                string[] cells = parts[1].Split(';');
                gm.AutomationBeginDrag();
                for (int i = 1; i < cells.Length && !gm.AutomationGameOverPlaying; i++)
                {
                    string[] xy = cells[i].Split(',');
                    gm.AutomationStep(int.Parse(xy[0]), int.Parse(xy[1]));
                    yield return WaitQuiet(gm);
                }
                if (!gm.AutomationGameOverPlaying)
                    gm.AutomationEndDrag();

                float detect = Time.realtimeSinceStartup;
                while (!gm.AutomationGameOverPlaying && Time.realtimeSinceStartup - detect < 2f)
                    yield return null;
                if (!gm.AutomationGameOverPlaying)
                {
                    failures.Add($"failure stage {stage}: game over not triggered");
                    continue;
                }

                float start = Time.realtimeSinceStartup;
                while (gm.AutomationGameOverPlaying && Time.realtimeSinceStartup - start < 5f)
                    yield return null;
                float seconds = Time.realtimeSinceStartup - start;
                Debug.Log($"[Regression] failure stage {stage} recovery {seconds:F2}s");
                if (seconds > 1.3f)
                    failures.Add($"failure stage {stage}: recovery took {seconds:F2}s (> 1.3s)");
                int heartsAfter = GetHearts(ui);
                if (heartsAfter != heartsBefore - 1)
                    failures.Add($"failure stage {stage}: hearts {heartsBefore} -> {heartsAfter} (expected -1)");
            }
        }

        // 3) 수동 리셋은 하트를 쓰지 않는다
        yield return LoadStage(gm, ui, 30);
        int heartsBeforeReset = GetHearts(ui);
        List<Vector2Int> resetMoves = StageManager.LoadSolutionMoves(30);
        gm.AutomationBeginDrag();
        for (int i = 0; resetMoves != null && i < Mathf.Min(3, resetMoves.Count - 1); i++)
        {
            gm.AutomationStep(resetMoves[i].x, resetMoves[i].y);
            yield return WaitQuiet(gm);
        }
        gm.AutomationEndDrag();
        yield return WaitQuiet(gm);
        gm.ResetCurrentStage();
        float resetWait = Time.realtimeSinceStartup;
        while (gm.AutomationGameOverPlaying && Time.realtimeSinceStartup - resetWait < 3f)
            yield return null;
        if (GetHearts(ui) != heartsBeforeReset)
            failures.Add($"manual reset consumed a heart ({heartsBeforeReset} -> {GetHearts(ui)})");

        yield return new ExitPlayMode();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    /// <summary>
    /// 잠긴 Hidden은 Igniter 없이도 이웃 CrossBlast 폭발로 0이 될 수 있다. 그 길이 남아 있으면 Igniter가 사라져도 실패가 아니다.
    /// 스테이지 216: 앞 14수의 마지막 이동에서 CrossBlast (6,3)이 Igniter (5,3)을 0으로 만든다. 여기서 손을 떼도 게임오버가 나면 안 되고,
    /// 남은 10수로 CrossBlast (1,1)·(1,2)가 Hidden (2,1)·(2,2)를 지워 클리어된다.
    /// </summary>
    [UnityTest, Timeout(600000)]
    public IEnumerator LockedHiddenClearableByCrossBlastIsNotAFailure()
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
            gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            yield return null;
        }
        Assert.IsNotNull(gm);
        var ui = UnityEngine.Object.FindFirstObjectByType<GameMainUIController>();
        float splashWait = Time.realtimeSinceStartup;
        while (ui != null && ui.IsSplashActive && Time.realtimeSinceStartup - splashWait < 15f)
            yield return null;

        const int stage = 216;
        var failures = new List<string>();
        yield return LoadStage(gm, ui, stage);
        int heartsBefore = GetHearts(ui);

        gm.AutomationBeginDrag();
        foreach (Vector2Int cell in ParseCells("1,4;0,4;0,5;1,5;2,5;2,4;3,4;4,4;4,5;5,5;5,4;6,4;6,3;6,2"))
        {
            if (!gm.AutomationStep(cell.x, cell.y))
            {
                failures.Add($"stage {stage}: step to {cell} refused");
                break;
            }
            yield return WaitQuiet(gm);
        }
        // 이 테스트가 겨냥하는 상태인지 확인: Igniter는 사라졌고 Hidden 두 칸은 잠긴 채 남아 있다.
        if (gm.AutomationGetCount(5, 3) != 0 || gm.AutomationGetCount(2, 2) != 1 || gm.AutomationGetCount(2, 1) != 1)
            failures.Add($"stage {stage}: unexpected board (igniter {gm.AutomationGetCount(5, 3)}, hidden {gm.AutomationGetCount(2, 2)}/{gm.AutomationGetCount(2, 1)})");
        gm.AutomationEndDrag();

        // 실패 판정은 손을 뗀 직후(와 지연 검사)에 돈다.
        bool gameOver = false;
        float watch = Time.realtimeSinceStartup;
        while (!gameOver && Time.realtimeSinceStartup - watch < 1f)
        {
            gameOver = gm.AutomationGameOverPlaying;
            yield return null;
        }
        if (gameOver)
            failures.Add($"stage {stage}: game over although CrossBlast can still clear the locked Hidden tiles");
        float overWait = Time.realtimeSinceStartup;
        while (gm.AutomationGameOverPlaying && Time.realtimeSinceStartup - overWait < 5f)
            yield return null;
        if (GetHearts(ui) != heartsBefore)
            failures.Add($"stage {stage}: hearts {heartsBefore} -> {GetHearts(ui)} (expected no change)");

        if (failures.Count == 0)
        {
            gm.AutomationBeginDrag();
            foreach (Vector2Int cell in ParseCells("5,2;5,1;5,0;4,0;3,0;2,0;1,0;1,1;1,2;0,2"))
            {
                // 마지막 이동으로 클리어되면 경로가 바로 비워져 false가 나올 수 있으므로 클리어 여부로 구분한다.
                if (!gm.AutomationStep(cell.x, cell.y) && !gm.AutomationStageCleared)
                {
                    failures.Add($"stage {stage}: step to {cell} refused after the release");
                    break;
                }
                yield return WaitQuiet(gm);
            }
            // 마지막 수는 CrossBlast를 떠나는 수다. 폭발이 0.07초 뒤에 적용돼, 지금은 손을 떼야 클리어가 판정된다.
            if (!gm.AutomationStageCleared)
                gm.AutomationEndDrag();
            float clearWait = Time.realtimeSinceStartup;
            while (!gm.AutomationStageCleared && Time.realtimeSinceStartup - clearWait < 3f)
                yield return null;
            if (!gm.AutomationStageCleared)
                failures.Add($"stage {stage}: not cleared after CrossBlast removed the locked Hidden tiles");
            yield return WaitRealtime(1.2f);
        }

        yield return new ExitPlayMode();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    /// <summary>
    /// 마지막 수가 CrossBlast를 떠나는 수이고, 그 폭발이 남은 칸을 지워야 클리어되는 판(51·92·135).
    /// 폭발은 0.07초 뒤에 적용되지만 손을 떼지 않아도 클리어돼야 한다.
    /// </summary>
    [UnityTest, Timeout(600000)]
    public IEnumerator CrossBlastFinalMoveClearsWithoutRelease()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorSceneManager.OpenScene(ScenePath);
            yield return new EnterPlayMode();
        }
        var session = new Session();
        yield return FindGame(session);
        GameManager gm = session.gm;
        GameMainUIController ui = session.ui;
        Assert.IsNotNull(gm);

        var failures = new List<string>();
        foreach (int stage in new[] { 51, 92, 135 })
        {
            yield return LoadStage(gm, ui, stage);
            List<Vector2Int> moves = StageManager.LoadSolutionMoves(stage);
            if (moves == null || moves.Count == 0)
            {
                failures.Add($"stage {stage}: no solution");
                continue;
            }

            gm.AutomationBeginDrag();
            for (int i = 0; i < moves.Count && !gm.AutomationStageCleared; i++)
            {
                if (!gm.AutomationStep(moves[i].x, moves[i].y) && !gm.AutomationStageCleared)
                {
                    failures.Add($"stage {stage}: step {i} refused");
                    break;
                }
                yield return WaitQuiet(gm);
            }

            // 손은 떼지 않는다.
            float clearWait = Time.realtimeSinceStartup;
            while (!gm.AutomationStageCleared && Time.realtimeSinceStartup - clearWait < 1.5f)
                yield return null;
            if (!gm.AutomationStageCleared)
            {
                failures.Add($"stage {stage}: not cleared while the finger is still down");
                gm.AutomationEndDrag();
            }
            yield return WaitRealtime(1.2f);
        }

        yield return new ExitPlayMode();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    /// <summary>
    /// 잠긴 채로 CrossBlast에 맞아 0이 된 Hidden 칸은, 나중에 Igniter가 그 그룹을 열어도 화면에 나타나면 안 된다(숫자 0인 칸).
    /// 216판: CrossBlast (1,2)·(1,1)을 먼저 지나 Hidden (2,2)·(2,1)을 지운 뒤, 한참 뒤에 Igniter (5,3)에 들어간다.
    /// (지워진 직후에 그룹이 열리면 사라지는 연출이 끝나며 다시 꺼져서 드러나지 않는다. 그래서 사이가 충분히 먼 경로를 쓴다.)
    /// </summary>
    [UnityTest, Timeout(600000)]
    public IEnumerator ConsumedHiddenTileStaysInvisibleWhenItsGroupOpens()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorSceneManager.OpenScene(ScenePath);
            yield return new EnterPlayMode();
        }
        var session = new Session();
        yield return FindGame(session);
        GameManager gm = session.gm;
        GameMainUIController ui = session.ui;
        Assert.IsNotNull(gm);

        var failures = new List<string>();
        var cases = new (int stage, string path, string hidden)[]
        {
            (216, "1,2;1,1;1,0;2,0;3,0;4,0;5,0;5,1;5,2;5,3", "2,2;2,1"),
        };
        foreach ((int stage, string path, string hiddenCells) in cases)
        {
            yield return LoadStage(gm, ui, stage);
            gm.AutomationBeginDrag();
            bool stepsOk = true;
            foreach (Vector2Int cell in ParseCells(path))
            {
                if (!gm.AutomationStep(cell.x, cell.y))
                {
                    failures.Add($"stage {stage}: step to {cell} refused");
                    stepsOk = false;
                    break;
                }
                yield return WaitQuiet(gm);
            }
            // 등장 연출(릴레이 점등)이 끝날 시간을 준다. 손은 떼지 않는다(떼면 실패 판정이 돈다).
            yield return WaitRealtime(1f);

            foreach (Vector2Int cell in stepsOk ? ParseCells(hiddenCells) : new List<Vector2Int>())
            {
                if (gm.AutomationGetCount(cell.x, cell.y) != 0)
                {
                    failures.Add($"stage {stage}: test setup: Hidden {cell} was not removed by CrossBlast (count {gm.AutomationGetCount(cell.x, cell.y)})");
                    continue;
                }
                foreach (HiddenTile hidden in UnityEngine.Object.FindObjectsByType<HiddenTile>(FindObjectsSortMode.None))
                {
                    Tile tile = hidden.GetComponent<Tile>();
                    if (tile == null || tile.X != cell.x || tile.Y != cell.y)
                        continue;
                    SpriteRenderer sprite = hidden.GetComponent<SpriteRenderer>();
                    if (!hidden.IsActivated)
                        failures.Add($"stage {stage}: test setup: the group of Hidden {cell} was not opened");
                    if (sprite != null && sprite.enabled)
                        failures.Add($"stage {stage}: Hidden {cell} with number 0 is visible after its group opened");
                }
            }
            gm.AutomationEndDrag();
            yield return WaitRealtime(0.3f);
        }

        yield return new ExitPlayMode();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    [Serializable]
    private class HintCase
    {
        public string name;
        public int stage;
        public string board;
        public string strokes;
        public bool solvable;
        public bool releaseRequired;
        public bool mustFinish;
    }

    [Serializable]
    private class HintCaseFile
    {
        public HintCase[] cases;
    }

    /// <summary>
    /// 게임 안의 힌트 탐색을 기준 솔버(Tools/StagePipeline/zs.py)와 대조한다.
    /// 사례 파일(Tools/StagePipeline/hint_cases.py로 만든다)의 각 상태를 실제 엔진에서 재현한 뒤:
    ///  - 풀 수 있는 상태면 힌트가 나와야 하고, 힌트를 끝까지 따라가면(힌트 끝마다 손을 뗀다) 클리어돼야 한다.
    ///  - 풀 수 없는 상태면 "힌트 없음"이어야 한다(시간 초과가 아니라).
    ///  - 손을 떼야만 풀리는 상태(TwinLink)에서는 힌트가 손을 떼라고 알려야 한다.
    ///  ZEROSTEP_HINT_CASES : 사례 파일 경로. 없으면 Tools/StagePipeline/hint_cases.json을 찾고, 그것도 없으면 건너뛴다.
    /// </summary>
    [UnityTest, Timeout(3600000)]
    public IEnumerator HintSolverMatchesReferenceSolver()
    {
        string casesPath = Environment.GetEnvironmentVariable("ZEROSTEP_HINT_CASES");
        if (string.IsNullOrEmpty(casesPath))
            casesPath = Path.Combine(Application.dataPath, "..", "Tools", "StagePipeline", "hint_cases.json");
        if (!File.Exists(casesPath))
            Assert.Ignore($"hint cases file not found: {casesPath}");

        if (!EditorApplication.isPlaying)
        {
            EditorSceneManager.OpenScene(ScenePath);
            yield return new EnterPlayMode();
        }
        // 플레이 모드에 들어가며 도메인이 다시 올라오므로 경로는 다시 읽는다.
        casesPath = Environment.GetEnvironmentVariable("ZEROSTEP_HINT_CASES");
        if (string.IsNullOrEmpty(casesPath))
            casesPath = Path.Combine(Application.dataPath, "..", "Tools", "StagePipeline", "hint_cases.json");
        HintCaseFile file = JsonUtility.FromJson<HintCaseFile>(File.ReadAllText(casesPath));
        Assert.IsTrue(file != null && file.cases != null && file.cases.Length > 0, "no hint cases");

        var session = new Session();
        yield return FindGame(session);
        GameManager gm = session.gm;
        GameMainUIController ui = session.ui;
        Assert.IsNotNull(gm);

        var failures = new List<string>();
        int checkedCases = 0, skipped = 0, timeouts = 0, liftRequiredCases = 0, liftCueCases = 0;
        foreach (HintCase hintCase in file.cases)
        {
            // 1) 상태 재현
            if (!string.IsNullOrEmpty(hintCase.board))
            {
                float wait = Time.realtimeSinceStartup;
                while (gm.AutomationGameOverPlaying && Time.realtimeSinceStartup - wait < 10f)
                    yield return null;
                if (!gm.AutomationLoadBoard(JsonUtility.FromJson<StageData>(hintCase.board)))
                {
                    failures.Add($"{hintCase.name}: could not load the board");
                    continue;
                }
                // 스테이지를 새로 올릴 때와 달리 하트가 채워지지 않으므로 직접 채운다(실패가 이어지면 하트 대기에 걸린다).
                if (ui != null)
                    ui.ResetHeartsForNewStage();
                yield return WaitRealtime(0.8f);
                yield return WaitQuiet(gm);
            }
            else
            {
                yield return LoadStage(gm, ui, hintCase.stage);
            }

            bool reached = true;
            if (!string.IsNullOrEmpty(hintCase.strokes))
            {
                foreach (string stroke in hintCase.strokes.Split('|'))
                {
                    if (!gm.AutomationBeginDrag())
                    {
                        failures.Add($"{hintCase.name}: setup: drag refused at {gm.AutomationCurrentCell}");
                        reached = false;
                        break;
                    }
                    foreach (Vector2Int cell in ParseCells(stroke))
                    {
                        if (!gm.AutomationStep(cell.x, cell.y))
                        {
                            failures.Add($"{hintCase.name}: setup: step to {cell} refused (the reference solver allows it)");
                            reached = false;
                            break;
                        }
                        yield return WaitQuiet(gm);
                    }
                    if (!reached)
                        break;
                    gm.AutomationEndDrag();
                    yield return WaitQuiet(gm);
                    if (gm.AutomationStageCleared)
                    {
                        failures.Add($"{hintCase.name}: setup: cleared while replaying the position");
                        reached = false;
                        break;
                    }
                    // 실패 판정기가 먼저 실패로 판정하는 상태는 판이 리셋되므로 힌트를 볼 수 없다. 풀 수 있는 상태라면 그 자체가 오류다.
                    if (gm.AutomationGameOverPlaying)
                    {
                        if (hintCase.solvable)
                            failures.Add($"{hintCase.name}: game over on a position the reference solver can clear");
                        else
                            skipped++;
                        reached = false;
                        break;
                    }
                }
            }
            if (!reached)
            {
                if (gm.AutomationIsDragging)
                    gm.AutomationEndDrag();
                continue;
            }

            // 2) 힌트 탐색 결과 대조
            checkedCases++;
            bool found = gm.AutomationHintAvailableNow();
            string status = gm.AutomationHintSolverStatus ?? "";
            if (!found && (status == "time_limit" || status == "node_limit"))
            {
                timeouts++;
                if (hintCase.mustFinish)
                    failures.Add($"{hintCase.name}: hint search ran out of budget ({status}) on a position that is easy for the reference solver");
                continue;
            }
            if (found != hintCase.solvable)
            {
                failures.Add($"{hintCase.name}: hint found={found} but the reference solver says solvable={hintCase.solvable} (status {status})");
                continue;
            }
            if (!found)
                continue;

            // 3) 힌트를 끝까지 따라가면 클리어돼야 한다. 힌트 끝마다 손을 뗀다.
            bool sawLiftCue = false;
            bool finished = false;
            for (int round = 0; round < 80 && !finished; round++)
            {
                sawLiftCue |= gm.AutomationHintEndsWithRelease;
                List<Vector2Int> path = gm.AutomationHintPath();
                if (path.Count < 2 || !gm.AutomationBeginDrag())
                {
                    failures.Add($"{hintCase.name}: round {round}: could not start following the hint");
                    break;
                }
                bool stepsOk = true;
                bool enteredPortal = false;
                for (int i = 1; i < path.Count && !gm.AutomationStageCleared; i++)
                {
                    // 클리어나 포탈 진입 순간에는 드래그가 끝나 이동이 거부된 것처럼 보이므로 상태로 먼저 판단한다.
                    bool stepped = gm.AutomationStep(path[i].x, path[i].y);
                    if (gm.AutomationPortalTransitioning || gm.AutomationPortalPhase == 2)
                    {
                        enteredPortal = true;
                        break;
                    }
                    if (!stepped && !gm.AutomationStageCleared)
                    {
                        failures.Add($"{hintCase.name}: round {round}: hint step to {path[i]} refused by the game");
                        stepsOk = false;
                        break;
                    }
                    yield return WaitQuiet(gm);
                }
                if (!stepsOk)
                {
                    gm.AutomationEndDrag();
                    break;
                }
                // 포탈 판의 사례는 1페이즈(포탈에 들어가기)까지만 기준 솔버와 대조한다.
                if (enteredPortal)
                {
                    float portalWait = Time.realtimeSinceStartup;
                    while (gm.AutomationPortalTransitioning && Time.realtimeSinceStartup - portalWait < 4f)
                        yield return null;
                    finished = true;
                    break;
                }
                if (!gm.AutomationStageCleared)
                    gm.AutomationEndDrag();
                yield return WaitQuiet(gm);
                if (gm.AutomationStageCleared)
                {
                    finished = true;
                    break;
                }
                if (gm.AutomationGameOverPlaying)
                {
                    failures.Add($"{hintCase.name}: round {round}: following the hint ended in game over");
                    break;
                }
                if (!gm.AutomationHintAvailableNow())
                {
                    failures.Add($"{hintCase.name}: round {round}: no hint after following the previous one (status {gm.AutomationHintSolverStatus})");
                    break;
                }
            }
            // 손을 떼야만 풀리는 상태: 이 테스트는 힌트 끝마다 손을 떼므로, 필요한 손 떼기가 힌트 끝과 겹치면 따로 안내가 없어도 풀린다.
            // 그래서 사례마다 안내를 요구하지는 않고, 전체에서 안내가 한 번은 나왔는지만 본다.
            if (hintCase.releaseRequired)
            {
                liftRequiredCases++;
                if (sawLiftCue)
                    liftCueCases++;
            }
            yield return WaitRealtime(finished ? 1.2f : 0.2f);
        }

        if (liftRequiredCases > 0 && liftCueCases == 0)
            failures.Add($"no hint ever asked to lift the finger in {liftRequiredCases} positions that need a lift");
        Debug.Log($"[HintCases] cases={file.cases.Length} checked={checkedCases} skippedByFailureCheck={skipped} timeouts={timeouts} liftRequired={liftRequiredCases} liftCue={liftCueCases} failures={failures.Count}");
        yield return new ExitPlayMode();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    /// <summary>
    /// 힌트를 따라가다 중간에 손을 뗐을 때: 손을 떼도 결과가 같은 자리면 남은 힌트가 그대로 있고,
    /// 손을 떼면 못 풀게 되는 자리(TwinLink 칸, 직전 칸이 숫자가 남은 짝)면 틀린 힌트가 화면에 남지 않아야 한다.
    /// 아래 보드는 해답이 하나뿐이고, 그 해답은 (1,1)→(1,2)를 손을 떼지 않고 지나가야 한다.
    /// </summary>
    [UnityTest, Timeout(600000)]
    public IEnumerator HintPreviewIsDroppedWhenALiftBreaksIt()
    {
        const string board = "{\"stageID\":0,\"width\":3,\"height\":3,\"startPoint\":{\"x\":0,\"y\":1},\"cells\":[" +
            "{\"x\":1,\"y\":0,\"count\":2,\"type\":\"Normal\"},{\"x\":2,\"y\":0,\"count\":2,\"type\":\"Normal\"}," +
            "{\"x\":0,\"y\":1,\"count\":2,\"type\":\"Normal\"},{\"x\":1,\"y\":1,\"count\":3,\"type\":\"TwinLink\",\"linkID\":101}," +
            "{\"x\":1,\"y\":2,\"count\":2,\"type\":\"TwinLink\",\"linkID\":101},{\"x\":2,\"y\":2,\"count\":1,\"type\":\"Normal\"}]}";

        if (!EditorApplication.isPlaying)
        {
            EditorSceneManager.OpenScene(ScenePath);
            yield return new EnterPlayMode();
        }
        var session = new Session();
        yield return FindGame(session);
        GameManager gm = session.gm;
        GameMainUIController ui = session.ui;
        Assert.IsNotNull(gm);
        var failures = new List<string>();

        // 1) 손을 떼도 결과가 같은 자리: 남은 힌트는 그대로 있어야 한다.
        yield return LoadStage(gm, ui, 33);
        if (!gm.ShowHintPreview())
            failures.Add("stage 33: no hint");
        List<Vector2Int> path = gm.AutomationHintPath();
        if (path.Count >= 3)
        {
            gm.AutomationBeginDrag();
            gm.AutomationStep(path[1].x, path[1].y);
            yield return WaitQuiet(gm);
            gm.AutomationEndDrag();
            yield return WaitQuiet(gm);
            if (!gm.AutomationHintPreviewVisible)
                failures.Add("stage 33: the hint disappeared after a harmless lift");
        }
        else
        {
            failures.Add($"stage 33: test setup: hint has only {path.Count} tiles");
        }

        // 2) 손을 떼면 못 풀게 되는 자리: 틀린 힌트가 남으면 안 된다.
        float wait = Time.realtimeSinceStartup;
        while (gm.AutomationGameOverPlaying && Time.realtimeSinceStartup - wait < 10f)
            yield return null;
        Assert.IsTrue(gm.AutomationLoadBoard(JsonUtility.FromJson<StageData>(board)), "could not load the test board");
        if (ui != null)
            ui.ResetHeartsForNewStage();
        yield return WaitRealtime(0.8f);
        yield return WaitQuiet(gm);
        if (!gm.ShowHintPreview())
            failures.Add("test board: no hint at the start");
        path = gm.AutomationHintPath();
        bool passesThroughPair = path.Count >= 4 && path[1] == new Vector2Int(1, 1) && path[2] == new Vector2Int(1, 2);
        if (!passesThroughPair)
        {
            failures.Add($"test board: test setup: the hint does not walk (1,1)->(1,2) and beyond ({path.Count} tiles)");
        }
        else
        {
            gm.AutomationBeginDrag();
            gm.AutomationStep(1, 1);
            yield return WaitQuiet(gm);
            gm.AutomationStep(1, 2);
            yield return WaitQuiet(gm);
            if (!gm.AutomationHintPreviewVisible)
                failures.Add("test board: the hint disappeared while it was being followed");
            gm.AutomationEndDrag();
            yield return WaitQuiet(gm);
            if (gm.AutomationGameOverPlaying)
                failures.Add("test board: test setup: the lift ended in game over, so the hint check is inconclusive");
            else if (gm.AutomationHintPreviewVisible)
                failures.Add("test board: a hint is still shown after a lift that makes it wrong");
            if (!gm.AutomationGameOverPlaying && gm.AutomationHintAvailableNow())
                failures.Add("test board: test setup: the position should be unsolvable after the lift");
        }

        yield return new ExitPlayMode();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    /// <summary>
    /// Igniter의 targetID와 Hidden의 groupID는 글자 그대로 같아야 열린다. targetID가 비었거나 대소문자만 다르면 실게임은
    /// Hidden을 열지 않으므로, 힌트와 실패 판정도 "열 수 없다"로 봐야 한다(예전에는 빈 targetID를 default 그룹으로, 대소문자만 다른 이름을 같은 이름으로 봤다).
    /// 보드: (0,0)=1 시작, (1,0)=2, (2,0)=1 Igniter, (1,1)=1 Hidden. Hidden이 열리면 (1,0)→(2,0)→(1,0)→(1,1)로 풀린다.
    /// </summary>
    [UnityTest, Timeout(600000)]
    public IEnumerator IgniterTargetMustMatchHiddenGroupExactly()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorSceneManager.OpenScene(ScenePath);
            yield return new EnterPlayMode();
        }
        var session = new Session();
        yield return FindGame(session);
        GameManager gm = session.gm;
        GameMainUIController ui = session.ui;
        Assert.IsNotNull(gm);
        var failures = new List<string>();

        // 1) 이름이 같으면 열리고, 힌트가 나오며, 그대로 풀린다.
        yield return LoadGroupBoard(gm, ui, "G1", "G1");
        if (!gm.AutomationHintAvailableNow())
            failures.Add($"same id: no hint (status {gm.AutomationHintSolverStatus})");
        gm.AutomationBeginDrag();
        foreach (Vector2Int cell in ParseCells("1,0;2,0;1,0;1,1"))
        {
            // 마지막 이동으로 클리어되면 경로가 바로 비워져 false가 나올 수 있으므로 클리어 여부로 구분한다.
            if (!gm.AutomationStep(cell.x, cell.y) && !gm.AutomationStageCleared)
            {
                failures.Add($"same id: step to {cell} refused");
                break;
            }
            yield return WaitQuiet(gm);
        }
        if (!gm.AutomationStageCleared)
        {
            gm.AutomationEndDrag();
            failures.Add("same id: the board was not cleared");
        }
        yield return WaitRealtime(1.2f);

        foreach (string[] ids in new[] { new[] { "empty targetID", "", "" }, new[] { "case differs", "g1", "G1" } })
        {
            string name = ids[0];

            // 2) 실게임: Igniter를 밟아도 Hidden은 잠긴 채다. 힌트도 길을 찾으면 안 된다.
            yield return LoadGroupBoard(gm, ui, ids[1], ids[2]);
            if (gm.AutomationHintAvailableNow())
                failures.Add($"{name}: the hint solver found a path although the Hidden tile can never be opened");
            gm.AutomationBeginDrag();
            foreach (Vector2Int cell in ParseCells("1,0;2,0;1,0"))
            {
                if (!gm.AutomationStep(cell.x, cell.y))
                    failures.Add($"{name}: test setup: step to {cell} refused");
                yield return WaitQuiet(gm);
            }
            if (gm.AutomationStep(1, 1))
                failures.Add($"{name}: the game let the player enter the Hidden tile");
            if (gm.AutomationGetCount(1, 1) != 1)
                failures.Add($"{name}: the Hidden tile changed to {gm.AutomationGetCount(1, 1)}");
            if (gm.AutomationIsDragging)
                gm.AutomationEndDrag();

            // 3) 실패 판정: Igniter가 아직 남아 있어도 이 Hidden은 열 수 없으므로, 한 칸 움직이고 손을 떼면 바로 실패다.
            yield return LoadGroupBoard(gm, ui, ids[1], ids[2]);
            gm.AutomationBeginDrag();
            if (!gm.AutomationStep(1, 0))
                failures.Add($"{name}: test setup: first step refused");
            yield return WaitQuiet(gm);
            gm.AutomationEndDrag();
            bool gameOver = false;
            float watch = Time.realtimeSinceStartup;
            while (!gameOver && Time.realtimeSinceStartup - watch < 1.5f)
            {
                gameOver = gm.AutomationGameOverPlaying;
                yield return null;
            }
            if (!gameOver)
                failures.Add($"{name}: no game over after the first move although the Hidden tile can never be opened");
        }

        float overWait = Time.realtimeSinceStartup;
        while (gm.AutomationGameOverPlaying && Time.realtimeSinceStartup - overWait < 10f)
            yield return null;
        yield return new ExitPlayMode();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    /// <summary>스테이지 검증기도 같은 규칙으로 본다: 대소문자만 다른 그룹 이름은 "여는 Igniter 없음" 오류다.</summary>
    [Test]
    public void StageValidatorComparesGroupIdsExactly()
    {
        MethodInfo validate = typeof(StageDataValidator).GetMethod("ValidateStage", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.IsNotNull(validate, "StageDataValidator.ValidateStage not found");

        var same = new StageDataValidator.Result();
        validate.Invoke(null, new object[] { 0, GroupBoard("G1", "G1"), same, "" });
        Assert.IsEmpty(same.Errors, "matching ids must validate: " + string.Join(" / ", same.Errors));

        var differs = new StageDataValidator.Result();
        validate.Invoke(null, new object[] { 0, GroupBoard("g1", "G1"), differs, "" });
        Assert.IsTrue(differs.Errors.Exists(e => e.Contains("Hidden") && e.Contains("'G1'")),
            "a Hidden group whose Igniter differs only by case must be an error, got: " + string.Join(" / ", differs.Errors));
    }

    /// <summary>(0,0)=1 시작, (1,0)=2, (2,0)=1 Igniter(targetID), (1,1)=1 Hidden(groupID).</summary>
    private static StageData GroupBoard(string targetID, string groupID)
    {
        return JsonUtility.FromJson<StageData>(
            "{\"stageID\":0,\"width\":3,\"height\":2,\"startPoint\":{\"x\":0,\"y\":0},\"cells\":[" +
            "{\"x\":0,\"y\":0,\"count\":1,\"type\":\"Normal\"},{\"x\":1,\"y\":0,\"count\":2,\"type\":\"Normal\"}," +
            "{\"x\":2,\"y\":0,\"count\":1,\"type\":\"Igniter\",\"targetID\":\"" + targetID + "\"}," +
            "{\"x\":1,\"y\":1,\"count\":1,\"type\":\"Hidden\",\"groupID\":\"" + groupID + "\"}]}");
    }

    /// <summary>GroupBoard를 게임에 올린다. 앞선 실패 연출이 끝나기를 기다리고 하트를 채운다.</summary>
    private static IEnumerator LoadGroupBoard(GameManager gm, GameMainUIController ui, string targetID, string groupID)
    {
        float wait = Time.realtimeSinceStartup;
        while (gm.AutomationGameOverPlaying && Time.realtimeSinceStartup - wait < 10f)
            yield return null;
        Assert.IsTrue(gm.AutomationLoadBoard(GroupBoard(targetID, groupID)), "could not load the test board");
        if (ui != null)
            ui.ResetHeartsForNewStage();
        yield return WaitRealtime(0.8f);
        yield return WaitQuiet(gm);
    }

    private sealed class Session
    {
        public GameManager gm;
        public GameMainUIController ui;
    }

    /// <summary>플레이 모드에 들어간 뒤: GameManager와 UI를 찾고 인트로가 끝날 때까지 기다린다.</summary>
    private static IEnumerator FindGame(Session session)
    {
        // 개발 로그마다 스택 트레이스를 만드는 비용이 커서 테스트 동안에는 끈다.
        Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
        float waitStart = Time.realtimeSinceStartup;
        while (session.gm == null && Time.realtimeSinceStartup - waitStart < 30f)
        {
            session.gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            yield return null;
        }
        session.ui = UnityEngine.Object.FindFirstObjectByType<GameMainUIController>();
        float splashWait = Time.realtimeSinceStartup;
        while (session.ui != null && session.ui.IsSplashActive && Time.realtimeSinceStartup - splashWait < 15f)
            yield return null;
    }

    private static List<Vector2Int> ParseCells(string spec)
    {
        var cells = new List<Vector2Int>();
        foreach (string token in spec.Split(';'))
        {
            string[] xy = token.Split(',');
            cells.Add(new Vector2Int(int.Parse(xy[0]), int.Parse(xy[1])));
        }
        return cells;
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
        yield return WaitQuiet(gm);
    }

    private static Dictionary<Vector2Int, int> ReadCounts(GameManager gm, int stage)
    {
        var result = new Dictionary<Vector2Int, int>();
        StageData data = StageManager.LoadStage(stage);
        foreach (CellData c in data.cells)
        {
            if (c == null || c.count <= 0)
                continue;
            result[new Vector2Int(c.x, c.y)] = gm.AutomationGetCount(c.x, c.y);
        }
        return result;
    }

    private static int GetHearts(GameMainUIController ui)
    {
        FieldInfo field = typeof(GameMainUIController).GetField("currentHearts", BindingFlags.Instance | BindingFlags.NonPublic);
        return ui != null && field != null ? (int)field.GetValue(ui) : -1;
    }

    private static IEnumerator WaitQuiet(GameManager gm)
    {
        float start = Time.realtimeSinceStartup;
        int quiet = 0;
        while (Time.realtimeSinceStartup - start < 2f)
        {
            quiet = gm.AutomationHasPendingMutations ? 0 : quiet + 1;
            if (quiet >= 3)
                yield break;
            yield return null;
        }
    }

    private static IEnumerator WaitRealtime(float seconds)
    {
        float start = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - start < seconds)
            yield return null;
    }
}
