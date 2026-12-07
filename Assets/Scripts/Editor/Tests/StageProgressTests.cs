using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// 진행 위치(frontier)·갈래 길·지도 이동·도전 목표 별을 실제 GameManager로 검증한다.
/// 배치 모드: Unity -batchmode -nographics -runTests -testPlatform EditMode -testFilter StageProgressTests
/// 별 기록·진행도를 바꾸지만, 테스트 뒤에 SaveSandbox가 저장 파일과 게임의 PlayerPrefs 키를 되돌린다.
/// </summary>
public class StageProgressTests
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

    [UnityTest, Timeout(600000)]
    public IEnumerator FrontierWindowMapAndChallengeStars()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorSceneManager.OpenScene(ScenePath);
            yield return new EnterPlayMode();
        }
        var gm = Object.FindFirstObjectByType<GameManager>();
        var ui = Object.FindFirstObjectByType<GameMainUIController>();
        Assert.IsNotNull(gm);
        yield return Wait(2f);
        StageStarsStore.Clear();
        var failures = new List<string>();

        // 디버그 이동은 진행 위치를 앞으로만 옮긴다. 그 뒤 세 판(21·22·23)만 열린다.
        gm.AutomationSetFrontier(1);
        gm.LoadStageImmediateForDebug(21);
        yield return Settle(gm, ui);
        Check(failures, gm.StageFrontier == 21, $"frontier after jump = {gm.StageFrontier}");
        Check(failures, gm.IsStageUnlocked(1) && gm.IsStageUnlocked(21) && gm.IsStageUnlocked(23), "window should open 21..23");
        Check(failures, !gm.IsStageUnlocked(24), "24 must stay locked");
        Check(failures, !gm.IsStageUnlocked(FinalEndingProgressStore.FinalStageIndex), "final stage must stay locked");

        // 앞질러 23을 깨면: 24는 아직 잠겨 있으므로 맨 앞(21)으로 돌아온다. 진행 위치는 그대로.
        Check(failures, gm.LoadStageFromMap(23), "map select 23 refused");
        yield return Settle(gm, ui);
        yield return PlaySolution(gm, 23, failures);
        yield return WaitForStage(gm, 21);
        Check(failures, gm.CurrentStageIndex == 21 && gm.StageFrontier == 21, $"after clearing 23: current {gm.CurrentStageIndex} frontier {gm.StageFrontier}");
        // 23 = 한 획 도전(23 % 3 == 2). 정답은 한 획이므로 별 3개.
        Check(failures, StageStarsStore.GetStars(23) == 3, $"stage 23 stars {StageStarsStore.GetStars(23)} (expected 3: one-stroke challenge)");

        // 21을 깨면 22로, 22를 깨면 이미 깬 23을 건너뛰어 24로.
        yield return Settle(gm, ui);
        yield return PlaySolution(gm, 21, failures);
        yield return WaitForStage(gm, 22);
        Check(failures, gm.CurrentStageIndex == 22 && gm.StageFrontier == 22, $"after clearing 21: current {gm.CurrentStageIndex} frontier {gm.StageFrontier}");
        // 21 = 별 칸에서 끝내기(21 % 3 == 0). 정답의 마지막 칸이 별 칸이다.
        Check(failures, StageChallenge.KindFor(21) == StageChallengeKind.EndOnMarked && StageStarsStore.GetStars(21) == 3, $"stage 21 stars {StageStarsStore.GetStars(21)}");
        yield return Settle(gm, ui);
        yield return PlaySolution(gm, 22, failures);
        yield return WaitForStage(gm, 24);
        Check(failures, gm.CurrentStageIndex == 24 && gm.StageFrontier == 24, $"after clearing 22: current {gm.CurrentStageIndex} frontier {gm.StageFrontier}");

        // 지나온 판을 다시 하면 바로 다음 판으로 이어지고, 진행 위치는 줄지 않는다.
        yield return Settle(gm, ui);
        Check(failures, gm.LoadStageFromMap(3), "map select 3 refused");
        yield return Settle(gm, ui);
        yield return PlaySolution(gm, 3, failures);
        yield return WaitForStage(gm, 4);
        Check(failures, gm.CurrentStageIndex == 4 && gm.StageFrontier == 24, $"after replaying 3: current {gm.CurrentStageIndex} frontier {gm.StageFrontier}");

        // 스킵도 진행 위치를 민다(맨 앞 판에서만).
        yield return Settle(gm, ui);
        Check(failures, gm.LoadStageFromMap(24), "map select 24 refused");
        yield return Settle(gm, ui);
        Check(failures, gm.LoadNextStageImmediate(), "skip refused");
        yield return Settle(gm, ui);
        Check(failures, gm.CurrentStageIndex == 25 && gm.StageFrontier == 25, $"after skip: current {gm.CurrentStageIndex} frontier {gm.StageFrontier}");

        // 잠긴 판은 지도에서도 못 연다.
        Check(failures, !gm.LoadStageFromMap(40), "locked stage 40 was loaded from the map");

        // 지도 열기/닫기: 열려 있는 동안은 모달.
        if (ui != null)
        {
            Check(failures, ui.OpenStageMap() && ui.IsModalOverlayOpen, "map did not open");
            ui.CloseStageMap();
            Check(failures, !ui.IsStageMapOpen, "map did not close");
        }

        yield return new ExitPlayMode();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator EndlessLabUnlockNumberingHeartsAndVariants()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorSceneManager.OpenScene(ScenePath);
            yield return new EnterPlayMode();
        }
        var gm = Object.FindFirstObjectByType<GameManager>();
        var ui = Object.FindFirstObjectByType<GameMainUIController>();
        Assert.IsNotNull(gm);
        Assert.IsNotNull(ui);
        yield return Wait(2f);
        var failures = new List<string>();
        PlayerPrefs.DeleteKey("ZeroStep.LabStage");
        yield return Settle(gm, ui);
        ui.ResetHeartsForNewStage();
        int stageBefore = gm.CurrentStageIndex;
        int frontierBefore = gm.StageFrontier;

        // 판 종류는 번호로 정해진다: 같은 번호면 같은 결과, 변주는 5판에 한 번쯤, 크기는 세 가지가 섞여 나온다.
        int variants = 0, small = 0, medium = 0, large = 0;
        int oneStrokeStage = 0, memoryStage = 0;
        for (int n = 1; n <= 1000; n++)
        {
            GameManager.ResolveLabBoardKind(n, out GameManager.LabVariant variant, out BoardGenerator.Settings settings);
            GameManager.ResolveLabBoardKind(n, out GameManager.LabVariant again, out BoardGenerator.Settings settingsAgain);
            if (variant != again || settings.totalCount != settingsAgain.totalCount)
                failures.Add($"lab stage {n}: board kind is not deterministic");
            if (variant != GameManager.LabVariant.Normal)
                variants++;
            if (variant == GameManager.LabVariant.OneStroke && oneStrokeStage == 0)
                oneStrokeStage = n;
            if (variant == GameManager.LabVariant.Memory)
            {
                if (memoryStage == 0)
                    memoryStage = n;
                if (settings.totalCount != BoardGenerator.Settings.Small.totalCount)
                    failures.Add($"lab stage {n}: memory variant on a board that is not small");
            }
            if (variant == GameManager.LabVariant.Normal)
            {
                if (settings.totalCount == BoardGenerator.Settings.Small.totalCount) small++;
                else if (settings.totalCount == BoardGenerator.Settings.Medium.totalCount) medium++;
                else large++;
            }
            if (settings.totalCount > BoardGenerator.Settings.Large.totalCount)
                failures.Add($"lab stage {n}: board bigger than the large cap");
        }
        GameManager.ResolveLabBoardKind(1, out GameManager.LabVariant firstVariant, out _);
        Check(failures, firstVariant == GameManager.LabVariant.Normal, "lab stage 1 must be a classic board");
        Check(failures, variants >= 130 && variants <= 270, $"variants in 1000 boards = {variants} (expected about 200)");
        Check(failures, small > 150 && medium > 250 && large > 80, $"size mix small {small} medium {medium} large {large}");
        Check(failures, oneStrokeStage > 0 && memoryStage > 0, "no one-stroke / memory board found");

        // 엔딩 전에는 잠겨 있다.
        GameManager.AutomationSetLabUnlocked(false);
        Check(failures, !GameManager.IsLabUnlocked && !gm.StartLab() && !gm.IsLabActive, "lab opened while locked");
        GameManager.AutomationSetLabUnlocked(true);
        Check(failures, gm.StartLab() && gm.IsLabActive, "lab did not start when unlocked");
        yield return Settle(gm, ui);

        // 1번 판을 깨면 2번 판이 바로 만들어지고, 번호가 저장된다.
        Check(failures, gm.AutomationLabStage == 1 && gm.AutomationLabVariant == GameManager.LabVariant.Normal, $"first board: stage {gm.AutomationLabStage} variant {gm.AutomationLabVariant}");
        yield return PlayLabBoard(gm, failures);
        yield return WaitForLabStage(gm, 2);
        Check(failures, gm.AutomationLabStage == 2 && GameManager.SavedLabStage == 2, $"after board 1: stage {gm.AutomationLabStage} saved {GameManager.SavedLabStage}");

        // 스킵은 다음 판으로(충전·광고는 UI가 처리).
        Check(failures, gm.LoadNextStageImmediate() && gm.AutomationLabStage == 3, $"skip: stage {gm.AutomationLabStage}");
        yield return Settle(gm, ui);

        // 한붓 변주 판: 두 칸 가다 손을 떼면 실패 → 하트 1개가 줄고 같은 판을 다시 한다. 한 획으로 깨면 하트가 다시 찬다.
        yield return EnterLabAt(gm, ui, stageBefore, oneStrokeStage, failures);
        Check(failures, gm.AutomationLabVariant == GameManager.LabVariant.OneStroke, $"stage {oneStrokeStage} variant {gm.AutomationLabVariant}");
        int heartsBefore = GetHearts(ui);
        List<Vector2Int> moves = gm.AutomationLabSolution;
        gm.AutomationBeginDrag();
        gm.AutomationStep(moves[0].x, moves[0].y);
        gm.AutomationStep(moves[1].x, moves[1].y);
        gm.AutomationEndDrag();
        Check(failures, gm.AutomationGameOverPlaying, "lifting in the one-stroke variant did not fail");
        float failWait = Time.realtimeSinceStartup;
        while (gm.AutomationGameOverPlaying && Time.realtimeSinceStartup - failWait < 8f)
            yield return null;
        Check(failures, !gm.AutomationGameOverPlaying, "fail sequence did not finish");
        Check(failures, GetHearts(ui) == heartsBefore - 1, $"hearts {heartsBefore} -> {GetHearts(ui)} after a lab fail (expected -1)");
        Check(failures, gm.IsLabActive && gm.AutomationLabStage == oneStrokeStage, $"after fail: lab {gm.IsLabActive} stage {gm.AutomationLabStage}");
        yield return Settle(gm, ui);
        yield return PlayLabBoard(gm, failures);
        yield return WaitForLabStage(gm, oneStrokeStage + 1);
        Check(failures, gm.AutomationLabStage == oneStrokeStage + 1, $"one-stroke board not cleared: stage {gm.AutomationLabStage}");
        Check(failures, GetHearts(ui) == 5, $"hearts after a lab clear = {GetHearts(ui)} (expected full)");

        // 기억 변주 판: 잠시 뒤 숫자가 가려지고, 가려진 채로 정답을 따라가면 클리어.
        yield return EnterLabAt(gm, ui, stageBefore, memoryStage, failures);
        Check(failures, gm.AutomationLabVariant == GameManager.LabVariant.Memory && !gm.AutomationLabMemoryHidden, $"stage {memoryStage} variant {gm.AutomationLabVariant}");
        yield return Wait(3.4f);
        Check(failures, gm.AutomationLabMemoryHidden, "memory numbers were not hidden");
        yield return PlayLabBoard(gm, failures);
        yield return WaitForLabStage(gm, memoryStage + 1);
        Check(failures, gm.AutomationLabStage == memoryStage + 1, $"memory board not cleared: stage {gm.AutomationLabStage}");

        // 지도에서 하던 판을 고르면 연구소를 나온다. 스테이지 진행도는 그대로이고 연구소 번호는 남는다.
        yield return Settle(gm, ui);
        Check(failures, gm.LoadStageFromMap(stageBefore), "leaving the lab through the map failed");
        yield return Settle(gm, ui);
        Check(failures, !gm.IsLabActive && gm.CurrentStageIndex == stageBefore && gm.StageFrontier == frontierBefore,
            $"after lab: lab={gm.IsLabActive} current {gm.CurrentStageIndex} frontier {gm.StageFrontier}");
        Check(failures, GameManager.SavedLabStage == memoryStage + 1, $"saved lab stage {GameManager.SavedLabStage}");

        // 홈 화면: 열리면 모달, 닫으면 풀린다.
        Check(failures, ui.ShowHomeScreen(false) && ui.IsModalOverlayOpen, "home screen did not open");
        ui.CloseHomeScreen();
        Check(failures, !ui.IsHomeScreenOpen, "home screen did not close");

        GameManager.AutomationSetLabUnlocked(null);
        yield return new ExitPlayMode();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator StuckHelpGivesFreeHintThenFreeSkip()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorSceneManager.OpenScene(ScenePath);
            yield return new EnterPlayMode();
        }
        var gm = Object.FindFirstObjectByType<GameManager>();
        var ui = Object.FindFirstObjectByType<GameMainUIController>();
        Assert.IsNotNull(gm);
        Assert.IsNotNull(ui);
        yield return Wait(2f);
        var failures = new List<string>();
        gm.AutomationSetFrontier(1);
        gm.LoadStageImmediateForDebug(330);
        yield return Settle(gm, ui);
        ui.ResetHeartsForNewStage();
        const int stage = 330;

        for (int fail = 1; fail <= 4; fail++)
        {
            Check(failures, gm.AutomationForceGameOver(), $"fail {fail}: game over did not start");
            float wait = Time.realtimeSinceStartup;
            while (gm.AutomationGameOverPlaying && Time.realtimeSinceStartup - wait < 8f)
                yield return null;
            yield return Wait(0.2f);
            Check(failures, gm.StageFailStreak == fail, $"fail streak {gm.StageFailStreak} (expected {fail})");
            bool hint = ui.HasStuckHintForStage(stage);
            bool skip = ui.HasFreeSkipForStage(stage);
            if (fail == 1)
                Check(failures, !hint && !skip, "help given after a single fail");
            if (fail >= 2)
                Check(failures, hint, $"free hint missing after fail {fail}");
            if (fail == 3)
                Check(failures, !skip, "free skip given before the 4th fail");
            if (fail == 4)
                Check(failures, skip, "free skip missing after the 4th fail");
        }

        // 무료 스킵: 확인을 위해 두 번 누르면 충전을 쓰지 않고 다음 판으로.
        var skipCharges = typeof(GameMainUIController).GetField("skipCharges", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        int chargesBefore = (int)skipCharges.GetValue(ui);
        var onSkip = typeof(GameMainUIController).GetMethod("OnSkipClicked", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        onSkip.Invoke(ui, null);
        onSkip.Invoke(ui, null);
        yield return Settle(gm, ui);
        Check(failures, gm.CurrentStageIndex == stage + 1, $"free skip did not advance (stage {gm.CurrentStageIndex})");
        Check(failures, (int)skipCharges.GetValue(ui) == chargesBefore, "free skip used a skip charge");
        Check(failures, gm.StageFailStreak == 0 && !ui.HasFreeSkipForStage(stage + 1) && !ui.HasStuckHintForStage(stage + 1), "help carried over to the next stage");

        yield return new ExitPlayMode();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    /// <summary>
    /// 포탈 판(451): 일찍 들어가면 막힘 / 마지막에 들어가면 2페이즈 등장(클리어 아님) / 되돌리기가 페이즈를 못 넘음 /
    /// 2페이즈 힌트 / 2페이즈 실패 시 1페이즈로 / 두 페이즈를 다 풀면 클리어.
    /// </summary>
    [UnityTest, Timeout(600000)]
    public IEnumerator PortalStagePhases()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorSceneManager.OpenScene(ScenePath);
            yield return new EnterPlayMode();
        }
        var gm = Object.FindFirstObjectByType<GameManager>();
        var ui = Object.FindFirstObjectByType<GameMainUIController>();
        Assert.IsNotNull(gm);
        Assert.IsNotNull(ui);
        yield return Wait(2f);
        var failures = new List<string>();
        const int stage = 451;
        StageStarsStore.Clear();
        gm.AutomationSetFrontier(1);
        StageData data = StageManager.LoadStage(stage);
        Assert.IsTrue(data != null && data.HasPhase2, "stage 451 is not a portal stage");
        Check(failures, StageChallenge.KindFor(stage) == StageChallengeKind.Flawless, "portal stage challenge is not Flawless");
        List<Vector2Int> phase1 = StageManager.LoadSolutionMoves(stage, 1);
        List<Vector2Int> phase2 = StageManager.LoadSolutionMoves(stage, 2);
        Assert.IsNotNull(phase1);
        Assert.IsNotNull(phase2);
        Vector2Int portal = phase1[phase1.Count - 1];
        var start1 = new Vector2Int(data.startPoint.x, data.startPoint.y);
        var start2 = new Vector2Int(data.phase2.startPoint.x, data.phase2.startPoint.y);

        // 1) 다른 칸이 남아 있으면 포탈에 못 들어간다.
        gm.LoadStageImmediateForDebug(stage);
        yield return Settle(gm, ui);
        Check(failures, gm.AutomationPortalPhase == 1, $"phase {gm.AutomationPortalPhase} at start");
        bool early = false;
        gm.AutomationBeginDrag();
        Vector2Int at = start1;
        // 포탈 옆 칸으로 먼저 간다.
        var firstSteps = new List<Vector2Int>();
        foreach (Vector2Int n in NeighborsOf(at))
        {
            if (Mathf.Abs(n.x - portal.x) + Mathf.Abs(n.y - portal.y) == 1)
                firstSteps.Insert(0, n);
            else
                firstSteps.Add(n);
        }
        foreach (Vector2Int next in firstSteps)
        {
            if (gm.AutomationGetCount(next.x, next.y) <= 0 || next == portal)
                continue;
            if (!gm.AutomationStep(next.x, next.y))
                continue;
            at = next;
            break;
        }
        if (Mathf.Abs(at.x - portal.x) + Mathf.Abs(at.y - portal.y) == 1)
        {
            early = gm.AutomationStep(portal.x, portal.y);
            Check(failures, !early && gm.AutomationPortalPhase == 1 && !gm.AutomationPortalTransitioning, "entered the portal before clearing the other tiles");
        }
        else
        {
            failures.Add($"test setup: could not reach a tile next to the portal (at {at})");
        }
        gm.AutomationEndDrag();

        // 2) 정답대로 마지막에 들어가면 클리어가 아니라 2페이즈가 나온다. 2페이즈 시작 칸은 포탈이 있던 화면 자리에 나타난다.
        gm.LoadStageImmediateForDebug(stage);
        yield return Settle(gm, ui);
        Camera cam = Camera.main;
        Vector3? portalWorld = gm.AutomationTileWorldPosition(portal.x, portal.y);
        Vector3 portalScreen = cam != null && portalWorld.HasValue ? cam.WorldToScreenPoint(portalWorld.Value) : Vector3.zero;
        yield return PlayMoves(gm, phase1, "phase 1", failures);
        Check(failures, !gm.AutomationStageCleared, "portal entry cleared the stage");
        float wait = Time.realtimeSinceStartup;
        while (gm.AutomationPortalPhase != 2 && Time.realtimeSinceStartup - wait < 4f)
            yield return null;
        Vector3? startWorld = gm.AutomationTileWorldPosition(start2.x, start2.y);
        if (cam != null && startWorld.HasValue)
        {
            Vector3 startScreen = cam.WorldToScreenPoint(startWorld.Value);
            float gap = Vector2.Distance(startScreen, portalScreen);
            Check(failures, gap < 3f, $"phase 2 start appeared {gap:F1}px away from the portal");
        }
        while (gm.AutomationPortalTransitioning && Time.realtimeSinceStartup - wait < 6f)
            yield return null;
        Check(failures, !gm.AutomationPortalTransitioning, "portal transition did not finish");
        // 칸이 쏟아져 나오고 화면이 옮겨 가는 연출(약 0.5초)이 끝날 때까지 기다린다.
        yield return Wait(0.9f);
        if (cam != null)
        {
            foreach (Vector3 p in gm.AutomationAllTileWorldPositions())
            {
                Vector3 v = cam.WorldToViewportPoint(p);
                if (v.x < 0f || v.x > 1f || v.y < 0f || v.y > 1f)
                {
                    failures.Add($"phase 2 tile at {p} is off screen after the camera glide (viewport {v})");
                    break;
                }
            }
        }
        Check(failures, gm.AutomationPortalPhase == 2, $"phase 2 did not appear (phase {gm.AutomationPortalPhase})");
        Check(failures, gm.CurrentStageIndex == stage, $"stage changed to {gm.CurrentStageIndex}");
        Check(failures, gm.AutomationCurrentCell == start2, $"phase 2 start {gm.AutomationCurrentCell} (expected {start2})");
        Check(failures, gm.AutomationHintAvailableNow(), "no hint in phase 2");

        // 3) 되돌리기는 1페이즈로 넘어가지 못한다.
        bool undone = gm.TryUndoLastMove();
        Check(failures, !undone && gm.AutomationPortalPhase == 2, "undo went back across the portal");

        // 4) 2페이즈에서 실패하면 1페이즈부터 다시 한다.
        Check(failures, gm.AutomationForceGameOver(), "phase 2 game over did not start");
        wait = Time.realtimeSinceStartup;
        while (gm.AutomationGameOverPlaying && Time.realtimeSinceStartup - wait < 8f)
            yield return null;
        yield return Wait(0.3f);
        Check(failures, gm.AutomationPortalPhase == 1, $"after a phase-2 fail the phase is {gm.AutomationPortalPhase}");
        Check(failures, gm.AutomationCurrentCell == start1, $"after a phase-2 fail the start is {gm.AutomationCurrentCell} (expected {start1})");
        Check(failures, gm.AutomationGetCount(portal.x, portal.y) == 1, "portal tile missing after the restart");

        // 5) 두 페이즈를 다 풀면 스테이지 클리어.
        yield return PlayMoves(gm, phase1, "phase 1 (again)", failures);
        wait = Time.realtimeSinceStartup;
        while ((gm.AutomationPortalTransitioning || gm.AutomationPortalPhase != 2) && Time.realtimeSinceStartup - wait < 4f)
            yield return null;
        yield return Wait(0.3f);
        yield return PlayMoves(gm, phase2, "phase 2", failures);
        wait = Time.realtimeSinceStartup;
        while (!gm.AutomationStageCleared && Time.realtimeSinceStartup - wait < 3f)
            yield return null;
        Check(failures, gm.AutomationStageCleared, "stage not cleared after phase 2");
        Check(failures, StageStarsStore.GetStars(stage) >= 1, $"stars {StageStarsStore.GetStars(stage)} after clearing the portal stage");
        yield return WaitForStage(gm, stage + 1);

        yield return new ExitPlayMode();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    /// <summary>
    /// 포탈 판에서 앱을 껐다 켠다(Start가 저장된 판을 바로 올리는 경로). 다시 켠 뒤에도 포탈 판으로 인식돼야 한다:
    /// 마지막에 포탈로 들어가면 클리어가 아니라 2페이즈가 나오고, 2페이즈까지 풀어야 클리어.
    /// </summary>
    [UnityTest, Timeout(600000)]
    public IEnumerator PortalStageSurvivesAppRestart()
    {
        const int stage = 451;

        // 1) 포탈 판을 하던 채로 앱을 끈다. 플레이 모드에 다시 들어가면 도메인이 새로 올라오므로 지역 변수는 구간마다 새로 잡는다.
        if (EditorApplication.isPlaying)
            yield return new ExitPlayMode();
        // 엔딩을 본 저장이 남아 있으면 Start가 크레딧이나 1판으로 가서 저장된 판을 올리지 않는다.
        FinalEndingProgressStore.ClearEndingProgress();
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        {
            var gm = Object.FindFirstObjectByType<GameManager>();
            var ui = Object.FindFirstObjectByType<GameMainUIController>();
            Assert.IsNotNull(gm);
            yield return Wait(2f);
            gm.AutomationSetFrontier(1);
            Assert.IsTrue(gm.LoadStageImmediateForDebug(stage), "could not load the portal stage");
            yield return Settle(gm, ui);
            Assert.AreEqual(stage, gm.CurrentStageIndex);
            Assert.AreEqual(1, gm.AutomationPortalPhase, "portal phase before the restart");
        }
        yield return new ExitPlayMode();

        // 2) 다시 켠다: 저장된 진행도대로 포탈 판이 바로 올라온다.
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        {
            var gm = Object.FindFirstObjectByType<GameManager>();
            var ui = Object.FindFirstObjectByType<GameMainUIController>();
            Assert.IsNotNull(gm);
            yield return Wait(2f);
            float splashWait = Time.realtimeSinceStartup;
            while (ui != null && ui.IsSplashActive && Time.realtimeSinceStartup - splashWait < 15f)
                yield return null;
            yield return Settle(gm, ui);
            var failures = new List<string>();
            Check(failures, gm.CurrentStageIndex == stage, $"restart opened stage {gm.CurrentStageIndex} (expected {stage})");
            Check(failures, gm.AutomationPortalPhase == 1, $"portal phase after the restart = {gm.AutomationPortalPhase} (expected 1)");

            List<Vector2Int> phase1 = StageManager.LoadSolutionMoves(stage, 1);
            List<Vector2Int> phase2 = StageManager.LoadSolutionMoves(stage, 2);
            Assert.IsNotNull(phase1);
            Assert.IsNotNull(phase2);
            yield return PlayMoves(gm, phase1, "phase 1 after the restart", failures);
            Check(failures, !gm.AutomationStageCleared, "portal entry cleared the stage after a restart (phase 2 skipped)");
            float wait = Time.realtimeSinceStartup;
            while ((gm.AutomationPortalTransitioning || gm.AutomationPortalPhase != 2) && !gm.AutomationStageCleared && Time.realtimeSinceStartup - wait < 4f)
                yield return null;
            Check(failures, gm.AutomationPortalPhase == 2, $"phase 2 did not appear after a restart (phase {gm.AutomationPortalPhase})");

            if (gm.AutomationPortalPhase == 2)
            {
                yield return Wait(0.3f);
                yield return PlayMoves(gm, phase2, "phase 2 after the restart", failures);
                wait = Time.realtimeSinceStartup;
                while (!gm.AutomationStageCleared && Time.realtimeSinceStartup - wait < 3f)
                    yield return null;
                Check(failures, gm.AutomationStageCleared, "stage not cleared after phase 2");
                yield return WaitForStage(gm, stage + 1);
            }

            yield return new ExitPlayMode();
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }
    }

    /// <summary>
    /// 판을 깬 순간 다음에 할 판이 바로 저장되고(연출·전면 광고 중 앱이 꺼져도 깬 판을 다시 하지 않게),
    /// 다음 판으로 넘어가는 동안의 스킵·리셋은 무시된다(한 판을 건너뛰지 않게).
    /// </summary>
    [UnityTest, Timeout(600000)]
    public IEnumerator ClearSavesNextStageAndIgnoresSkipAndReset()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorSceneManager.OpenScene(ScenePath);
            yield return new EnterPlayMode();
        }
        var gm = Object.FindFirstObjectByType<GameManager>();
        var ui = Object.FindFirstObjectByType<GameMainUIController>();
        Assert.IsNotNull(gm);
        yield return Wait(2f);
        var failures = new List<string>();
        const int stage = 33;
        StageStarsStore.Clear();
        gm.AutomationSetFrontier(1);
        gm.LoadStageImmediateForDebug(stage);
        yield return Settle(gm, ui);

        yield return PlaySolution(gm, stage, failures);
        Check(failures, gm.AutomationStageCleared && gm.CurrentStageIndex == stage, $"expected to be in the clear sequence of stage {stage}");
        int savedStage = ES3.KeyExists("StageProgress") ? ES3.Load<int>("StageProgress") : -1;
        int savedFrontier = ES3.KeyExists("StageFrontier") ? ES3.Load<int>("StageFrontier") : -1;
        Check(failures, savedStage == stage + 1, $"saved stage right after the clear = {savedStage} (expected {stage + 1})");
        Check(failures, savedFrontier == stage + 1, $"saved frontier right after the clear = {savedFrontier} (expected {stage + 1})");

        Check(failures, !gm.LoadNextStageImmediate(), "skip accepted during the clear sequence");
        gm.ResetCurrentStage();
        Check(failures, !gm.AutomationGameOverPlaying, "reset started during the clear sequence");

        yield return WaitForStage(gm, stage + 1);
        yield return Settle(gm, ui);
        Check(failures, gm.CurrentStageIndex == stage + 1 && gm.StageFrontier == stage + 1,
            $"after the clear: current {gm.CurrentStageIndex} frontier {gm.StageFrontier} (expected {stage + 1})");

        yield return new ExitPlayMode();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    /// <summary>
    /// 드래그 도중 창(지도)이 열리면 손을 뗀 것으로 처리돼야 한다: 지나온 칸이 확정되고, 창을 닫은 뒤 그 자리에서 이어서 풀 수 있다.
    /// </summary>
    [UnityTest, Timeout(600000)]
    public IEnumerator OverlayOpenedMidDragCommitsTheMove()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorSceneManager.OpenScene(ScenePath);
            yield return new EnterPlayMode();
        }
        var gm = Object.FindFirstObjectByType<GameManager>();
        var ui = Object.FindFirstObjectByType<GameMainUIController>();
        Assert.IsNotNull(gm);
        Assert.IsNotNull(ui);
        yield return Wait(2f);
        var failures = new List<string>();
        const int stage = 33;
        const int firstMoves = 3;
        gm.AutomationSetFrontier(1);
        gm.LoadStageImmediateForDebug(stage);
        yield return Settle(gm, ui);
        List<Vector2Int> moves = StageManager.LoadSolutionMoves(stage);
        Assert.IsTrue(moves != null && moves.Count > firstMoves + 1, "test setup: solution too short");

        Check(failures, gm.AutomationBeginDrag(), "drag refused");
        for (int i = 0; i < firstMoves; i++)
        {
            Check(failures, gm.AutomationStep(moves[i].x, moves[i].y), $"step {i} refused");
            float quiet = Time.realtimeSinceStartup;
            while (gm.AutomationHasPendingMutations && Time.realtimeSinceStartup - quiet < 1f)
                yield return null;
        }

        Check(failures, ui.OpenStageMap(), "map did not open mid-drag");
        yield return Wait(0.2f);
        Check(failures, !gm.AutomationIsDragging, "still dragging behind the open map");
        Check(failures, gm.AutomationCurrentCell == moves[firstMoves - 1],
            $"position after the map opened = {gm.AutomationCurrentCell} (expected {moves[firstMoves - 1]}: the moves already made must be kept)");
        ui.CloseStageMap();
        yield return Wait(0.2f);

        // 그 자리에서 나머지 정답을 이어서 두면 클리어.
        if (failures.Count == 0)
        {
            Check(failures, gm.AutomationBeginDrag(), "drag refused after closing the map");
            for (int i = firstMoves; i < moves.Count && !gm.AutomationStageCleared; i++)
            {
                if (!gm.AutomationStep(moves[i].x, moves[i].y) && !gm.AutomationStageCleared)
                {
                    failures.Add($"step {i} refused after closing the map");
                    break;
                }
                float quiet = Time.realtimeSinceStartup;
                while (gm.AutomationHasPendingMutations && Time.realtimeSinceStartup - quiet < 1f)
                    yield return null;
            }
            float wait = Time.realtimeSinceStartup;
            while (!gm.AutomationStageCleared && Time.realtimeSinceStartup - wait < 3f)
                yield return null;
            Check(failures, gm.AutomationStageCleared, "stage not cleared after continuing from the committed position");
            yield return WaitForStage(gm, stage + 1);
        }

        yield return new ExitPlayMode();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    /// <summary>엔딩을 본 뒤 1000판을 다시 깨도 첫 엔딩의 기록(스냅샷)과 상태는 그대로여야 한다.</summary>
    [UnityTest, Timeout(600000)]
    public IEnumerator ReplayingTheFinalStageKeepsTheFirstEndingRecord()
    {
        const long firstClearUnix = 1234567890L;

        // 엔딩을 이미 본 저장을 만든다(첫 클리어 시각을 알아볼 수 있는 값으로).
        if (EditorApplication.isPlaying)
            yield return new ExitPlayMode();
        FinalEndingSnapshot first = FinalEndingProgressStore.CreateFinalSnapshot();
        first.stage1000ClearUnix = firstClearUnix;
        FinalEndingProgressStore.SavePendingEndingResume(first);
        FinalEndingProgressStore.MarkEndingCompletedReplayable();
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        {
            var gm = Object.FindFirstObjectByType<GameManager>();
            var ui = Object.FindFirstObjectByType<GameMainUIController>();
            Assert.IsNotNull(gm);
            yield return Wait(2f);
            // 엔딩을 본 저장이면 인트로 뒤에 홈 화면이 뜬다. 열려 있으면 드래그가 끊기므로 닫고 시작한다.
            float homeWait = Time.realtimeSinceStartup;
            while (ui != null && (ui.IsSplashActive || !ui.IsHomeScreenOpen) && Time.realtimeSinceStartup - homeWait < 6f)
                yield return null;
            if (ui != null && ui.IsHomeScreenOpen)
                ui.CloseHomeScreen();
            yield return Settle(gm, ui);

            var failures = new List<string>();
            int finalStage = FinalEndingProgressStore.FinalStageIndex;
            Check(failures, gm.LoadStageImmediateForDebug(finalStage), "could not load the final stage");
            yield return Settle(gm, ui);
            yield return PlaySolution(gm, finalStage, failures);

            FinalEndingState state = FinalEndingProgressStore.LoadEndingState();
            Check(failures, state == FinalEndingState.CompletedReplayable, $"ending state after replaying the final stage = {state} (expected CompletedReplayable)");
            FinalEndingProgressStore.TryLoadEndingProgress(out _, out FinalEndingSnapshot saved);
            Check(failures, saved != null && saved.stage1000ClearUnix == firstClearUnix,
                $"the first ending record was overwritten (clear time {(saved != null ? saved.stage1000ClearUnix : -1)}, expected {firstClearUnix})");

            yield return new ExitPlayMode();
            FinalEndingProgressStore.ClearEndingProgress();
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }
    }

    /// <summary>
    /// 데이터 초기화는 스테이지 진행도뿐 아니라 연구소 판 번호, 힌트·스킵 충전, 하트 안내 기록도 처음 상태로 돌린다.
    /// </summary>
    [UnityTest, Timeout(600000)]
    public IEnumerator ResetDataAlsoClearsLabAssistAndTips()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorSceneManager.OpenScene(ScenePath);
            yield return new EnterPlayMode();
        }
        var gm = Object.FindFirstObjectByType<GameManager>();
        var ui = Object.FindFirstObjectByType<GameMainUIController>();
        Assert.IsNotNull(gm);
        Assert.IsNotNull(ui);
        yield return Wait(2f);
        var failures = new List<string>();
        const System.Reflection.BindingFlags privateInstance = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        gm.AutomationSetFrontier(1);
        gm.LoadStageImmediateForDebug(40);
        yield return Settle(gm, ui);

        PlayerPrefs.SetInt("ZeroStep.LabStage", 7);
        PlayerPrefs.SetInt("ZeroStep.HeartTipShown", 1);
        var skipCharges = typeof(GameMainUIController).GetField("skipCharges", privateInstance);
        var hintCharges = typeof(GameMainUIController).GetField("hintCharges", privateInstance);
        skipCharges.SetValue(ui, 0);
        hintCharges.SetValue(ui, 0);

        var confirmReset = typeof(GameMainUIController).GetMethod("ConfirmResetData", privateInstance);
        Assert.IsNotNull(confirmReset, "ConfirmResetData not found");
        confirmReset.Invoke(ui, null);
        yield return Settle(gm, ui);

        Check(failures, gm.CurrentStageIndex == 1 && gm.StageFrontier == 1, $"after the reset: current {gm.CurrentStageIndex} frontier {gm.StageFrontier}");
        Check(failures, GameManager.SavedLabStage == 1, $"lab stage after the reset = {GameManager.SavedLabStage} (expected 1)");
        Check(failures, !PlayerPrefs.HasKey("ZeroStep.HeartTipShown"), "heart tip flag survived the reset");
        Check(failures, (int)skipCharges.GetValue(ui) == 1, $"skip charges after the reset = {skipCharges.GetValue(ui)} (expected 1)");
        Check(failures, (int)hintCharges.GetValue(ui) == 3, $"hint charges after the reset = {hintCharges.GetValue(ui)} (expected 3)");

        yield return new ExitPlayMode();
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    /// <summary>
    /// 저장된 진행도가 범위를 벗어나 있어도(예전 버전이 남긴 값, 망가진 값) 앱을 켜면 올바른 판으로 시작해야 한다.
    /// 판 번호가 틀리면 업적 기록에 남은 "하던 판"으로 되살리고, 그것도 없으면 처음 판이다.
    /// 진행 위치(frontier)가 틀리거나 지금 하는 판보다 한참 뒤처져 있으면 지금 하는 판에 맞춘다.
    /// </summary>
    [UnityTest, Timeout(600000)]
    public IEnumerator OutOfRangeSavedProgressStartsOnAValidStage()
    {
        // 플레이 모드에 들어갈 때마다 도메인이 새로 올라오므로 구간마다 값을 직접 적는다.

        // 1) 판 번호와 진행 위치가 모두 범위 밖이고 되살릴 기록도 없다 → 처음 판.
        if (EditorApplication.isPlaying)
            yield return new ExitPlayMode();
        WriteSavedProgress(5000, 9999, 0);
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        yield return Wait(2f);
        AssertStartedOn("saved stage 5000, frontier 9999", 0, 0);
        yield return new ExitPlayMode();

        // 2) 판 번호가 0인데 업적 기록에 42판을 하던 흔적이 있다 → 42판으로 되살린다.
        WriteSavedProgress(0, -7, 42);
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        yield return Wait(2f);
        AssertStartedOn("saved stage 0, frontier -7, achievement record on stage 42", 42, 42);
        yield return new ExitPlayMode();

        // 3) 판 번호는 맞고 진행 위치만 범위 밖 → 지금 하는 판이 진행 위치가 된다.
        WriteSavedProgress(37, 2000, 0);
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        yield return Wait(2f);
        AssertStartedOn("saved stage 37, frontier 2000", 37, 37);
        yield return new ExitPlayMode();

        // 4) 진행 위치가 지금 하는 판보다 한참 뒤 → 지금 하는 판이 잠겨 있지 않도록 맞춘다.
        WriteSavedProgress(900, 3, 0);
        EditorSceneManager.OpenScene(ScenePath);
        yield return new EnterPlayMode();
        yield return Wait(2f);
        AssertStartedOn("saved stage 900, frontier 3", 900, 900);
        yield return new ExitPlayMode();
    }

    /// <summary>
    /// 저장 파일(SaveFile.es3)이 쓰레기 바이트로 망가진 채 앱을 켜도 죽지 않고, PlayerPrefs에 남은 기록에서 진행을 되살린다:
    /// 업적 기록의 "하던 판"이 있으면 그 판, 없으면 별 기록의 가장 앞 판 다음 판. 처음 판으로 돌아가면 안 된다.
    /// </summary>
    [UnityTest, Timeout(600000)]
    public IEnumerator CorruptedSaveFileRecoversTheStageFromOtherRecords()
    {
        string corruptCopy = new ES3Settings().FullPath + ".corrupt";
        try
        {
            // 1) 별 기록 1~30판 + 업적 기록이 31판을 하던 중 → 31판, 진행 위치 31.
            if (EditorApplication.isPlaying)
                yield return new ExitPlayMode();
            WriteRecordsThenCorruptTheSaveFile(clearedThrough: 30, playingStage: 31);
            EditorSceneManager.OpenScene(ScenePath);
            yield return new EnterPlayMode();
            yield return WaitForBoard();
            AssertStartedOn("corrupt file, stars through 30, achievement record on 31", 31, 31);
            Assert.IsFalse(SaveRecovery.RepairEs3IfCorrupt(), "startup must already have repaired the save file");
            yield return new ExitPlayMode();

            // 2) 별 기록만 1~57판 → 58판. 업적 기록은 없다.
            WriteRecordsThenCorruptTheSaveFile(clearedThrough: 57, playingStage: 0);
            EditorSceneManager.OpenScene(ScenePath);
            yield return new EnterPlayMode();
            yield return WaitForBoard();
            AssertStartedOn("corrupt file, stars through 57 only", 58, 58);
            yield return new ExitPlayMode();
        }
        finally
        {
            if (System.IO.File.Exists(corruptCopy))
                System.IO.File.Delete(corruptCopy);
        }
    }

    /// <summary>별 기록(PlayerPrefs)과 업적 기록(양쪽)을 만든 뒤 저장 파일을 쓰레기로 덮는다. playingStage가 0이면 업적 기록은 두지 않는다.</summary>
    private static void WriteRecordsThenCorruptTheSaveFile(int clearedThrough, int playingStage)
    {
        FinalEndingProgressStore.ClearEndingProgress();
        AchievementProgressStore.ClearProgress();
        StageStarsStore.Clear();
        for (int stage = 1; stage <= clearedThrough; stage++)
            StageStarsStore.Record(stage, 1, false);
        if (playingStage > 0)
        {
            for (int stage = 1; stage <= clearedThrough; stage++)
            {
                AchievementProgressStore.RecordStageStarted(stage);
                AchievementProgressStore.RecordStageCleared(stage);
            }
            AchievementProgressStore.RecordStageStarted(playingStage);
        }
        PlayerPrefs.Save();

        var random = new System.Random(777);
        var garbage = new byte[4096];
        random.NextBytes(garbage);
        garbage[0] = 0xFF;
        ES3.SaveRaw(garbage);
    }

    /// <summary>앱을 켠 뒤 판이 화면에 올라올 때까지 기다린다(프레임 단위로 보고, 오래 걸리면 포기해 실패로 이어진다).</summary>
    private static IEnumerator WaitForBoard()
    {
        float start = Time.realtimeSinceStartup;
        int startFrame = Time.frameCount;
        while (Time.realtimeSinceStartup - start < 90f)
        {
            var gm = Object.FindFirstObjectByType<GameManager>();
            if (gm != null && Time.frameCount > startFrame + 2 && gm.AutomationTotalRemaining > 0)
                yield break;
            yield return null;
        }
    }

    /// <summary>앱을 켜기 전의 저장 상태를 만든다. stageInAchievementRecord가 0보다 크면 업적 기록에 "그 판을 하던 중"을 남긴다.</summary>
    private static void WriteSavedProgress(int stage, int frontier, int stageInAchievementRecord)
    {
        // 엔딩을 본 저장이 남아 있으면 Start가 크레딧이나 1판으로 가서 저장된 판을 올리지 않는다.
        FinalEndingProgressStore.ClearEndingProgress();
        AchievementProgressStore.ClearProgress();
        // 별 기록이 남아 있으면 범위 밖 값에서 되살리는 쪽이 별 기록을 따라가므로 비워 둔다.
        StageStarsStore.Clear();
        if (stageInAchievementRecord > 0)
            AchievementProgressStore.RecordStageStarted(stageInAchievementRecord);
        ES3.Save("StageProgress", stage);
        ES3.Save("StageFrontier", frontier);
    }

    /// <summary>앱이 켜진 직후의 판과 진행 위치를 확인한다. expectedStage가 0이면 씬에 정해 둔 시작 판, expectedFrontier가 0이면 그 판과 같아야 한다.</summary>
    private static void AssertStartedOn(string label, int expectedStage, int expectedFrontier)
    {
        var gm = Object.FindFirstObjectByType<GameManager>();
        Assert.IsNotNull(gm, label + ": GameManager not found");
        if (expectedStage <= 0)
        {
            System.Reflection.FieldInfo startStage = typeof(GameManager).GetField("startStageIndex", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(startStage, "GameManager.startStageIndex not found");
            expectedStage = (int)startStage.GetValue(gm);
        }
        if (expectedFrontier <= 0)
            expectedFrontier = expectedStage;
        Assert.AreEqual(expectedStage, gm.CurrentStageIndex, label + ": stage");
        Assert.AreEqual(expectedFrontier, gm.StageFrontier, label + ": frontier");
        Assert.IsTrue(gm.IsStageUnlocked(gm.CurrentStageIndex), label + ": the stage that opened is locked");
        Assert.Greater(gm.AutomationTotalRemaining, 0, label + ": no board on screen");
    }

    private static IEnumerable<Vector2Int> NeighborsOf(Vector2Int c)
    {
        yield return c + Vector2Int.up;
        yield return c + Vector2Int.down;
        yield return c + Vector2Int.left;
        yield return c + Vector2Int.right;
    }

    /// <summary>한 번의 드래그로 moves를 따라간다(포탈 진입·클리어가 일어나면 거기서 멈춘다).</summary>
    private static IEnumerator PlayMoves(GameManager gm, List<Vector2Int> moves, string label, List<string> failures)
    {
        if (!gm.AutomationBeginDrag())
        {
            failures.Add($"{label}: drag refused at {gm.AutomationCurrentCell}");
            yield break;
        }
        for (int i = 0; i < moves.Count; i++)
        {
            // 포탈 진입·클리어 순간에는 드래그가 끝나므로 이동이 거부된 것처럼 보일 수 있다: 상태로 먼저 판단한다.
            bool stepped = gm.AutomationStep(moves[i].x, moves[i].y);
            if (!stepped && !gm.AutomationStageCleared && !gm.AutomationPortalTransitioning)
            {
                failures.Add($"{label}: step {i} to {moves[i]} refused");
                yield break;
            }
            if (gm.AutomationStageCleared || gm.AutomationPortalTransitioning)
            {
                if (i != moves.Count - 1)
                    failures.Add($"{label}: ended early at step {i}");
                yield break;
            }
            float quiet = Time.realtimeSinceStartup;
            while (gm.AutomationHasPendingMutations && Time.realtimeSinceStartup - quiet < 1f)
                yield return null;
        }
        gm.AutomationEndDrag();
    }

    /// <summary>연구소를 나갔다가 저장된 판 번호를 labStage로 바꿔 다시 들어간다.</summary>
    private static IEnumerator EnterLabAt(GameManager gm, GameMainUIController ui, int stageToReturnTo, int labStage, List<string> failures)
    {
        yield return Settle(gm, ui);
        if (gm.IsLabActive && !gm.LoadStageFromMap(stageToReturnTo))
            failures.Add("could not leave the lab");
        yield return Settle(gm, ui);
        PlayerPrefs.SetInt("ZeroStep.LabStage", labStage);
        if (!gm.StartLab() || gm.AutomationLabStage != labStage)
            failures.Add($"could not enter the lab at stage {labStage} (got {gm.AutomationLabStage})");
        yield return Settle(gm, ui);
    }

    private static int GetHearts(GameMainUIController ui)
    {
        var field = typeof(GameMainUIController).GetField("currentHearts", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        return field != null ? (int)field.GetValue(ui) : -1;
    }

    private static IEnumerator PlayLabBoard(GameManager gm, List<string> failures)
    {
        List<Vector2Int> moves = gm.AutomationLabSolution;
        if (moves == null)
        {
            failures.Add("lab board has no solution");
            yield break;
        }
        int stage = gm.AutomationLabStage;
        gm.AutomationBeginDrag();
        for (int i = 0; i < moves.Count && !gm.AutomationStageCleared; i++)
        {
            if (!gm.AutomationStep(moves[i].x, moves[i].y) && !gm.AutomationStageCleared)
            {
                failures.Add($"lab stage {stage}: step {i} refused");
                yield break;
            }
            float quiet = Time.realtimeSinceStartup;
            while (gm.AutomationHasPendingMutations && Time.realtimeSinceStartup - quiet < 1f)
                yield return null;
        }
        if (!gm.AutomationStageCleared)
            failures.Add($"lab stage {stage}: not cleared");
    }

    private static IEnumerator WaitForLabStage(GameManager gm, int labStage)
    {
        float start = Time.realtimeSinceStartup;
        while ((gm.AutomationLabStage != labStage || gm.AutomationStageCleared || gm.AutomationGameOverPlaying) && Time.realtimeSinceStartup - start < 6f)
            yield return null;
    }

    private static void Check(List<string> failures, bool condition, string message)
    {
        if (!condition)
            failures.Add(message);
    }

    private static IEnumerator PlaySolution(GameManager gm, int stage, List<string> failures)
    {
        if (gm.CurrentStageIndex != stage)
        {
            failures.Add($"expected to be on stage {stage} but on {gm.CurrentStageIndex}");
            yield break;
        }
        List<Vector2Int> moves = StageManager.LoadSolutionMoves(stage);
        gm.AutomationBeginDrag();
        for (int i = 0; i < moves.Count && !gm.AutomationStageCleared; i++)
        {
            if (!gm.AutomationStep(moves[i].x, moves[i].y) && !gm.AutomationStageCleared)
            {
                failures.Add($"stage {stage}: step {i} refused");
                yield break;
            }
            float quiet = Time.realtimeSinceStartup;
            while (gm.AutomationHasPendingMutations && Time.realtimeSinceStartup - quiet < 1f)
                yield return null;
        }
        float wait = Time.realtimeSinceStartup;
        while (!gm.AutomationStageCleared && Time.realtimeSinceStartup - wait < 3f)
            yield return null;
        if (!gm.AutomationStageCleared)
            failures.Add($"stage {stage}: not cleared");
    }

    private static IEnumerator WaitForStage(GameManager gm, int stage)
    {
        float start = Time.realtimeSinceStartup;
        while ((gm.CurrentStageIndex != stage || gm.AutomationStageCleared || gm.AutomationFeverActive) && Time.realtimeSinceStartup - start < 6f)
            yield return null;
    }

    private static IEnumerator Settle(GameManager gm, GameMainUIController ui)
    {
        yield return Wait(0.4f);
        float start = Time.realtimeSinceStartup;
        while (gm.AutomationGameOverPlaying && Time.realtimeSinceStartup - start < 3f)
            yield return null;
        if (ui != null && ui.IsTutorialPopupOpen)
        {
            var close = typeof(GameMainUIController).GetMethod("CloseTutorialPopup", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            close?.Invoke(ui, null);
        }
        yield return Wait(0.2f);
    }

    private static IEnumerator Wait(float seconds)
    {
        float start = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - start < seconds)
            yield return null;
    }
}
