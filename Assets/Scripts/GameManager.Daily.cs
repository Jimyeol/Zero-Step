using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class GameManager
{
    // ===== 데일리 챌린지 (오늘의 퍼즐) =====
    private const float DailyNextActionDelay = 1.4f;
    private bool dailyActive;
    private DateTime dailyDate;
    private int dailyTier;
    private BoardGenerator.Result dailyBoard;
    private Coroutine dailyAfterClearRoutine;

    public bool IsDailyActive => dailyActive;
    public DateTime ActiveDailyDate => dailyDate;
    public int ActiveDailyTier => dailyTier;
    public List<Vector2Int> AutomationDailySolution => dailyBoard?.solution;

    /// <summary>지정한 날짜·난이도(0=가벼운 판, 1=보통 판, 2=도전 판)의 데일리 퍼즐을 시작한다.</summary>
    public bool StartDailyChallenge(DateTime date, int tier)
    {
        if (!CanOpenStageMap || !VisualTheme.IsSoftClay)
            return false;
        int clampedTier = Mathf.Clamp(tier, 0, DailyChallengeStore.TierCount - 1);
        BoardGenerator.Result built = DailyChallengeStore.BuildBoard(date.Date, clampedTier);
        if (built == null || built.stage == null)
            return false;

        PrepareForStageTransition();
        dailyActive = true;
        dailyDate = date.Date;
        dailyTier = clampedTier;
        dailyBoard = built;

        if (mainUI == null)
            mainUI = FindFirstObjectByType<GameMainUIController>();
        VisualTheme.SetActiveThemeForStage(currentStageIndex, isBoss: false, isLab: false, isDaily: true);
        LoadGeneratedBoard(dailyBoard.stage, "daily_board");
        mainUI?.SetupDailyBoard(initialTileCountForUI, dailyDate, dailyTier, announce: true);
        FirebaseBootstrap.LogEvent("daily_start", new Dictionary<string, object>
        {
            { "date", DailyChallengeStore.FormatDateKey(dailyDate) },
            { "tier", dailyTier }
        });
        return true;
    }

    private void CancelDaily()
    {
        if (!dailyActive)
            return;
        dailyActive = false;
        dailyBoard = null;
        if (dailyAfterClearRoutine != null)
        {
            StopCoroutine(dailyAfterClearRoutine);
            dailyAfterClearRoutine = null;
        }
        mainUI?.EndDailyHud();
    }

    public void ExitDailyToStage()
    {
        if (!dailyActive)
            return;
        PrepareForStageTransition();
        StageData data = StageManager.LoadStage(currentStageIndex) ?? StageManager.LoadStage(1);
        if (data == null)
            return;
        ApplyLoadedStageData(data, "daily_exit", resetHeartsForNewStage: false);
        HandleStageStarted("daily_exit");
    }

    private void OnDailyBoardCleared(Tile referenceTile)
    {
        DateTime clearedDate = dailyDate;
        int clearedTier = dailyTier;
        DailyChallengeStore.RecordClear(clearedDate, clearedTier, out int streakHints, out int reachedMilestone, out bool newlyStamped);
        if (streakHints > 0)
            mainUI?.GrantRewardHints(streakHints, "daily_streak");

        mainUI?.ShowDailyBoardResult(clearedDate, clearedTier, newlyStamped, streakHints, reachedMilestone);
        FirebaseBootstrap.LogEvent("daily_clear", new Dictionary<string, object>
        {
            { "date", DailyChallengeStore.FormatDateKey(clearedDate) },
            { "tier", clearedTier },
            { "streak_hints", streakHints }
        });
        dailyAfterClearRoutine = StartCoroutine(DailyAfterClearRoutine(clearedDate));
    }

    private IEnumerator DailyAfterClearRoutine(DateTime clearedDate)
    {
        float elapsed = 0f;
        while (elapsed < DailyNextActionDelay)
        {
            yield return null;
            elapsed += Time.unscaledDeltaTime;
            if (elapsed >= StageClearTapToAdvanceAfterSeconds && IsPointerDown())
                break;
        }
        dailyAfterClearRoutine = null;
        if (!dailyActive)
            yield break;

        // 데일리 판 완료 후 메인 스테이지로 복귀하고, 방금 도장이 찍힌 데일리 달력을 다시 열어 성취감을 보여준다.
        ExitDailyToStage();
        mainUI?.OpenDailyChallengeSheet(clearedDate);
    }
}
