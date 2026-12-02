using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// 저장소 세 개(별 기록, 엔딩·여정 통계, 업적)의 단위 테스트. 플레이 모드 없이 저장소 함수만 부른다.
/// 다루는 것: 저장했다가 다시 읽기, 범위 밖 입력, 망가진 저장 값, 앱이 내려가 있던 시간 빼기.
/// 에디터의 실제 저장 데이터는 SaveSandbox가 테스트마다 적어 두었다가 되돌린다.
/// </summary>
public class SaveStoreTests
{
    private const string StarsKey = "ZeroStep.StageStars";
    private const string EndingStateKey = "FinalEndingState";
    private const string EndingSnapshotKey = "FinalEndingSnapshotJson";
    private const string JourneyKey = "FinalEndingJourneyStatsJson";
    private const string AchievementKey = "AchievementProgressJson";

    [SetUp]
    public void SetUp()
    {
        SaveSandbox.Begin();
        StageStarsStore.Clear();
        FinalEndingProgressStore.ClearEndingProgress();
        AchievementProgressStore.ClearProgress();
    }

    [TearDown]
    public void TearDown()
    {
        SaveSandbox.End();
    }

    // ----------------------------------------------------------------------------------------------- 보존 도구

    [Test]
    public void SandboxPutsTheSaveDataBack()
    {
        // SetUp이 이미 적어 두기를 시작했다. 한 번 되돌린 뒤(원래 상태) 다시 시작해, 그 사이의 변경이 사라지는지 본다.
        SaveSandbox.End();
        bool hadFile = ES3.FileExists();
        string fileBefore = hadFile ? Convert.ToBase64String(ES3.LoadRawBytes()) : null;
        bool hadStars = PlayerPrefs.HasKey(StarsKey);
        string starsBefore = PlayerPrefs.GetString(StarsKey, string.Empty);
        bool hadLab = PlayerPrefs.HasKey("ZeroStep.LabStage");
        int labBefore = PlayerPrefs.GetInt("ZeroStep.LabStage", 0);

        SaveSandbox.Begin();
        StageStarsStore.Clear();
        StageStarsStore.Record(3, 3, true);
        PlayerPrefs.SetInt("ZeroStep.LabStage", labBefore + 5);
        ES3.Save("StageProgress", 777);
        AchievementProgressStore.RecordStageCleared(5);
        FinalEndingProgressStore.MarkEndingCompletedReplayable();
        Assert.IsTrue(SaveSandbox.IsActive);
        SaveSandbox.End();

        Assert.IsFalse(SaveSandbox.IsActive);
        Assert.AreEqual(hadFile, ES3.FileExists(), "save file presence");
        if (hadFile)
            Assert.AreEqual(fileBefore, Convert.ToBase64String(ES3.LoadRawBytes()), "save file contents");
        Assert.AreEqual(hadStars, PlayerPrefs.HasKey(StarsKey), "stars key presence");
        Assert.AreEqual(starsBefore, PlayerPrefs.GetString(StarsKey, string.Empty), "stars value");
        Assert.AreEqual(hadLab, PlayerPrefs.HasKey("ZeroStep.LabStage"), "lab stage key presence");
        Assert.AreEqual(labBefore, PlayerPrefs.GetInt("ZeroStep.LabStage", 0), "lab stage value");
        // 메모리에 남아 있던 별 기록(3판 별 3개)도 버려져, 되돌린 값이 읽힌다.
        char slot = starsBefore.Length >= 3 ? starsBefore[2] : '0';
        int expectedStars = slot >= '0' && slot <= '7' ? (slot - '0') & 3 : 0;
        Assert.AreEqual(expectedStars, StageStarsStore.GetStars(3), "stars read after the restore");
    }

    // ----------------------------------------------------------------------------------------------- 별 기록

    [Test]
    public void Stars_KeepTheBestRecordAcrossARestart()
    {
        Assert.IsTrue(StageStarsStore.Record(5, 2, false), "first record");
        Assert.IsFalse(StageStarsStore.Record(5, 1, false), "a worse result must not change the record");
        Assert.AreEqual(2, StageStarsStore.GetStars(5));
        Assert.IsFalse(StageStarsStore.GetOneStroke(5));

        Assert.IsTrue(StageStarsStore.Record(5, 1, true), "a one-stroke clear improves the record even with fewer stars");
        Assert.AreEqual(2, StageStarsStore.GetStars(5), "stars stay at the best value");
        Assert.IsTrue(StageStarsStore.GetOneStroke(5));
        Assert.IsTrue(StageStarsStore.Record(5, 3, false));
        Assert.IsTrue(StageStarsStore.GetOneStroke(5), "one-stroke is kept");
        Assert.IsTrue(StageStarsStore.Record(1000, 1, false), "last stage");
        Assert.AreEqual(4, StageStarsStore.TotalStars());

        SaveSandbox.ForgetStarsCache();   // 앱을 껐다 켠 것처럼 저장된 값을 다시 읽는다
        Assert.AreEqual(3, StageStarsStore.GetStars(5));
        Assert.IsTrue(StageStarsStore.GetOneStroke(5));
        Assert.AreEqual(1, StageStarsStore.GetStars(1000));
        Assert.AreEqual(0, StageStarsStore.GetStars(6));
        Assert.AreEqual(4, StageStarsStore.TotalStars());

        StageStarsStore.Clear();
        Assert.AreEqual(0, StageStarsStore.GetStars(5));
        Assert.AreEqual(0, StageStarsStore.TotalStars());
        Assert.IsFalse(PlayerPrefs.HasKey(StarsKey));
    }

    [Test]
    public void Stars_IgnoreInvalidInput()
    {
        Assert.IsFalse(StageStarsStore.Record(0, 3, true));
        Assert.IsFalse(StageStarsStore.Record(-4, 3, true));
        Assert.AreEqual(0, StageStarsStore.GetStars(0));
        Assert.AreEqual(0, StageStarsStore.GetStars(-4));
        Assert.IsFalse(StageStarsStore.GetOneStroke(0));
        Assert.IsFalse(PlayerPrefs.HasKey(StarsKey), "invalid stage numbers must not write anything");

        Assert.IsTrue(StageStarsStore.Record(7, 9, false), "too many stars are clamped");
        Assert.AreEqual(3, StageStarsStore.GetStars(7));
        Assert.IsFalse(StageStarsStore.Record(8, -2, false), "negative stars are clamped to none");
        Assert.AreEqual(0, StageStarsStore.GetStars(8));
        Assert.AreEqual(3, StageStarsStore.TotalStars());
    }

    [Test]
    public void Stars_DamagedSaveReadsAsNoRecord()
    {
        // 1번 칸 '3' = 별 3, 3번 칸 '7' = 별 3 + 한붓. 나머지는 알 수 없는 문자다.
        PlayerPrefs.SetString(StarsKey, "3x7 9:");
        SaveSandbox.ForgetStarsCache();

        Assert.AreEqual(3, StageStarsStore.GetStars(1));
        Assert.AreEqual(0, StageStarsStore.GetStars(2));
        Assert.AreEqual(3, StageStarsStore.GetStars(3));
        Assert.IsTrue(StageStarsStore.GetOneStroke(3));
        Assert.AreEqual(0, StageStarsStore.GetStars(4));
        Assert.AreEqual(0, StageStarsStore.GetStars(5));
        Assert.AreEqual(0, StageStarsStore.GetStars(6));
        Assert.IsFalse(StageStarsStore.GetOneStroke(5));
        Assert.AreEqual(0, StageStarsStore.GetStars(700), "beyond the saved length");

        int sum = 0;
        for (int stage = 1; stage <= FinalEndingProgressStore.FinalStageIndex; stage++)
            sum += StageStarsStore.GetStars(stage);
        Assert.AreEqual(6, sum);
        Assert.AreEqual(sum, StageStarsStore.TotalStars(), "the total must match the per-stage values");

        Assert.IsTrue(StageStarsStore.Record(2, 1, false), "a damaged slot can be written again");
        Assert.AreEqual(1, StageStarsStore.GetStars(2));
        Assert.AreEqual(7, StageStarsStore.TotalStars());
    }

    // ----------------------------------------------------------------------------------------------- 엔딩 상태

    [Test]
    public void Ending_StateAndSnapshotRoundTrip()
    {
        Assert.AreEqual(FinalEndingState.None, FinalEndingProgressStore.LoadEndingState());
        Assert.IsTrue(FinalEndingProgressStore.TryLoadEndingProgress(out FinalEndingState state, out FinalEndingSnapshot loaded));
        Assert.AreEqual(FinalEndingState.None, state);
        Assert.IsNull(loaded);
        Assert.IsNull(FinalEndingProgressStore.TryGetReplaySnapshot());

        var snapshot = new FinalEndingSnapshot
        {
            firstPlayedUnix = 1700000000L,
            stage1000ClearUnix = 1700864000L,
            totalPlaySeconds = 123456L,
            uniquePlayDays = 11,
            daysToStage1000 = 10L,
            fastestStageNumber = 3,
            fastestStageSeconds = 4,
            longestStageNumber = 777,
            longestStageSeconds = 1800,
            firstTryClearCount = 600,
            noHintClearCount = 500,
            bestClearStreak = 42,
            bestNoResetStreak = 17,
            mostRetriedStageNumber = 913,
            mostRetriedStageCount = 25,
            totalRetries = 310,
            totalGameOvers = 120,
            heartDepletedCount = 9,
            titleKey = FinalEndingProgressStore.TitleCalmSolverKey,
            firstPlayedKnown = true,
            stage1000ClearKnown = true
        };
        FinalEndingProgressStore.SavePendingEndingResume(snapshot);
        Assert.AreEqual(FinalEndingState.PendingResume, FinalEndingProgressStore.LoadEndingState());
        Assert.IsTrue(FinalEndingProgressStore.TryLoadEndingProgress(out state, out loaded));
        Assert.AreEqual(FinalEndingState.PendingResume, state);
        Assert.AreEqual(JsonUtility.ToJson(snapshot), JsonUtility.ToJson(loaded), "snapshot after pending resume");

        FinalEndingProgressStore.MarkEndingCompletedReplayable();
        Assert.AreEqual(FinalEndingState.CompletedReplayable, FinalEndingProgressStore.LoadEndingState());
        Assert.AreEqual(JsonUtility.ToJson(snapshot), JsonUtility.ToJson(FinalEndingProgressStore.TryGetReplaySnapshot()), "snapshot kept for replays");

        FinalEndingProgressStore.ClearEndingProgress();
        Assert.AreEqual(FinalEndingState.None, FinalEndingProgressStore.LoadEndingState());
        Assert.IsNull(FinalEndingProgressStore.TryGetReplaySnapshot());
        Assert.IsFalse(ES3.KeyExists(EndingStateKey) || PlayerPrefs.HasKey(EndingStateKey), "state key removed from both stores");
    }

    [Test]
    public void Ending_DamagedSaveFallsBackInsteadOfBreaking()
    {
        WriteSaved(EndingStateKey, "garbage");
        Assert.AreEqual(FinalEndingState.None, FinalEndingProgressStore.LoadEndingState(), "unknown state text");

        // 크레딧을 보던 중이라는 표시는 있는데 기록이 망가졌다: 크레딧은 이어서 보여 주되 기록은 "알 수 없음"으로 채운다.
        WriteSaved(EndingStateKey, "pending_resume");
        WriteSaved(EndingSnapshotKey, "{not json");
        Assert.IsTrue(FinalEndingProgressStore.TryLoadEndingProgress(out FinalEndingState state, out FinalEndingSnapshot snapshot));
        Assert.AreEqual(FinalEndingState.PendingResume, state);
        Assert.IsNotNull(snapshot, "a fallback snapshot is needed to show the credits");
        Assert.IsFalse(snapshot.firstPlayedKnown);
        Assert.IsFalse(snapshot.stage1000ClearKnown);
        Assert.AreEqual(FinalEndingProgressStore.TitleNeonMasterKey, snapshot.titleKey);
        Assert.AreEqual(FinalEndingProgressStore.FinalStageIndex, snapshot.finalStageIndex);
        Assert.IsNull(FinalEndingProgressStore.TryGetReplaySnapshot(), "the damaged record itself is not usable");

        // 기록 없이 크레딧 대기를 저장해도 같은 대체 기록이 들어간다.
        FinalEndingProgressStore.ClearEndingProgress();
        FinalEndingProgressStore.SavePendingEndingResume(null);
        Assert.AreEqual(FinalEndingState.PendingResume, FinalEndingProgressStore.LoadEndingState());
        Assert.IsNotNull(FinalEndingProgressStore.TryGetReplaySnapshot());
    }

    [Test]
    public void Ending_ReadsThePlayerPrefsCopyWhenTheSaveFileHasNoValue()
    {
        // 저장은 Easy Save 파일과 PlayerPrefs 양쪽에 쓰고, 읽을 때는 파일이 먼저다.
        FinalEndingProgressStore.MarkEndingCompletedReplayable();
        ES3.DeleteKey(EndingStateKey);
        Assert.AreEqual(FinalEndingState.CompletedReplayable, FinalEndingProgressStore.LoadEndingState(), "PlayerPrefs copy");

        ES3.Save(EndingStateKey, "pending_resume");
        Assert.AreEqual(FinalEndingState.PendingResume, FinalEndingProgressStore.LoadEndingState(), "the save file wins when both exist");
    }

    // ----------------------------------------------------------------------------------------------- 여정 통계

    [Test]
    public void Journey_CountsFirstTriesHintsStreaksAndRetries()
    {
        FinalEndingProgressStore.RecordStageStarted(5);
        FinalEndingProgressStore.RecordStageCleared(5);

        FinalEndingProgressStore.RecordStageStarted(6);
        FinalEndingProgressStore.RecordHintShown(6);
        FinalEndingProgressStore.RecordStageReset(6);
        FinalEndingProgressStore.RecordStageFailed(6);
        FinalEndingProgressStore.RecordStageCleared(6);

        FinalEndingProgressStore.RecordStageStarted(7);
        FinalEndingProgressStore.RecordStageCleared(7);
        FinalEndingProgressStore.RecordHeartDepleted();

        FinalEndingSnapshot snapshot = FinalEndingProgressStore.CreateFinalSnapshot();
        Assert.AreEqual(2, snapshot.firstTryClearCount, "stage 6 took three attempts");
        Assert.AreEqual(2, snapshot.noHintClearCount, "stage 6 used a hint");
        Assert.AreEqual(2, snapshot.bestClearStreak, "the failure on stage 6 broke the streak");
        Assert.AreEqual(1, snapshot.bestNoResetStreak, "stage 6 was reset");
        Assert.AreEqual(1, snapshot.totalRetries);
        Assert.AreEqual(1, snapshot.totalGameOvers);
        Assert.AreEqual(6, snapshot.mostRetriedStageNumber);
        Assert.AreEqual(2, snapshot.mostRetriedStageCount);
        Assert.AreEqual(1, snapshot.heartDepletedCount);
        Assert.AreEqual(FinalEndingProgressStore.FinalStageIndex, snapshot.finalStageIndex);
        Assert.IsTrue(snapshot.firstPlayedKnown);
        Assert.IsTrue(snapshot.stage1000ClearKnown);
        Assert.GreaterOrEqual(snapshot.uniquePlayDays, 1);
        Assert.GreaterOrEqual(snapshot.stage1000ClearUnix, snapshot.firstPlayedUnix);
    }

    [Test]
    public void Journey_AwayTimeIsNotCountedAsPlayTime()
    {
        FinalEndingProgressStore.RecordStageStarted(9);
        ShiftSavedStageStart(JourneyKey, -500L);          // 500초 전에 시작한 것으로 만든다
        FinalEndingProgressStore.ExcludeAwaySeconds(0L);  // 0 이하는 아무 일도 하지 않는다
        FinalEndingProgressStore.ExcludeAwaySeconds(-50L);
        FinalEndingProgressStore.ExcludeAwaySeconds(300L); // 그중 300초는 앱이 내려가 있었다
        FinalEndingProgressStore.RecordStageCleared(9);

        FinalEndingSnapshot snapshot = FinalEndingProgressStore.CreateFinalSnapshot();
        Assert.That(snapshot.totalPlaySeconds, Is.InRange(199L, 205L), "play time");
        Assert.AreEqual(9, snapshot.longestStageNumber);
        Assert.That(snapshot.longestStageSeconds, Is.InRange(199, 205), "longest stage");
        Assert.AreEqual(9, snapshot.fastestStageNumber);

        // 하는 판이 없을 때(시작 시각 0)는 뺄 것이 없다.
        FinalEndingProgressStore.ExcludeAwaySeconds(1000L);
        Assert.That(FinalEndingProgressStore.CreateFinalSnapshot().totalPlaySeconds, Is.InRange(199L, 205L));
    }

    [Test]
    public void Journey_DamagedStatsStartOver()
    {
        WriteSaved(JourneyKey, "{{{");
        Assert.DoesNotThrow(() => FinalEndingProgressStore.RecordStageStarted(3));
        FinalEndingProgressStore.RecordStageCleared(3);
        FinalEndingSnapshot snapshot = FinalEndingProgressStore.CreateFinalSnapshot();
        Assert.AreEqual(1, snapshot.firstTryClearCount);
        Assert.AreEqual(0, snapshot.totalGameOvers);
    }

    [Test]
    public void Journey_TitleFollowsTheStats()
    {
        Assert.AreEqual(FinalEndingProgressStore.TitleNeonMasterKey, TitleFor("{}"));
        Assert.AreEqual(FinalEndingProgressStore.TitleIntuitionKey, TitleFor("{\"noHintClearCount\":700}"));
        Assert.AreEqual(FinalEndingProgressStore.TitleNeonMasterKey, TitleFor("{\"noHintClearCount\":699}"));
        Assert.AreEqual(FinalEndingProgressStore.TitleSprinterKey, TitleFor("{\"fastestStageNumber\":4,\"fastestStageSeconds\":8}"));
        Assert.AreEqual(FinalEndingProgressStore.TitleNeonMasterKey, TitleFor("{\"fastestStageNumber\":4,\"fastestStageSeconds\":9}"));
        Assert.AreEqual(FinalEndingProgressStore.TitleIndomitableKey, TitleFor("{\"totalRetries\":200,\"totalGameOvers\":50}"));
        Assert.AreEqual(FinalEndingProgressStore.TitleCalmSolverKey, TitleFor("{\"longestStageSeconds\":900,\"totalGameOvers\":49}"));
        Assert.AreEqual(FinalEndingProgressStore.TitleNeonMasterKey, TitleFor("{\"longestStageSeconds\":900,\"totalGameOvers\":50}"));
        // 여러 조건에 맞으면 앞의 것이 이긴다.
        Assert.AreEqual(FinalEndingProgressStore.TitleIntuitionKey, TitleFor("{\"noHintClearCount\":700,\"fastestStageNumber\":4,\"fastestStageSeconds\":5}"));
    }

    // ----------------------------------------------------------------------------------------------- 업적

    [Test]
    public void Achievements_UnlockAtTheirTargetsAndSyncOnce()
    {
        AchievementProgressRecord[] fresh = AchievementProgressStore.GetAchievementRecords();
        Assert.AreEqual(17, fresh.Length);
        foreach (AchievementProgressRecord record in fresh)
        {
            Assert.IsFalse(record.achieved, record.id);
            Assert.Greater(record.target, 0, record.id);
        }

        for (int stage = 1; stage <= 10; stage++)
        {
            AchievementProgressStore.RecordStageStarted(stage);
            AchievementProgressStore.RecordStageCleared(stage);
        }

        var expected = new HashSet<string>
        {
            AchievementProgressStore.ClearStage10,
            AchievementProgressStore.NoHintClear10,
            AchievementProgressStore.FirstTryClear10,
            AchievementProgressStore.ClearStreak10,
            AchievementProgressStore.NoResetClearStreak10
        };
        AchievementProgressRecord[] records = AchievementProgressStore.GetAchievementRecords();
        foreach (AchievementProgressRecord record in records)
        {
            Assert.AreEqual(expected.Contains(record.id), record.achieved, record.id);
            Assert.AreEqual(record.achieved, record.pendingSync, record.id + " pendingSync");
        }
        Assert.AreEqual(10, Find(records, AchievementProgressStore.ClearStage100).progress, "progress toward a later target");
        Assert.AreEqual(100, Find(records, AchievementProgressStore.ClearStage100).target);
        Assert.AreEqual(10, Find(records, AchievementProgressStore.ClearStage10).progress, "progress stops at the target");
        CollectionAssert.AreEquivalent(expected, AchievementProgressStore.GetPendingSyncAchievementIds());

        AchievementProgressStore.MarkAchievementSynced(AchievementProgressStore.ClearStage10);
        AchievementProgressStore.MarkAchievementSynced(AchievementProgressStore.ClearStage1000);   // 아직 못 딴 업적: 아무 일도 없다
        AchievementProgressStore.MarkAchievementSynced("no_such_achievement");
        AchievementProgressStore.MarkAchievementSynced(null);
        Assert.AreEqual(4, AchievementProgressStore.GetPendingSyncAchievementIds().Length);
        Assert.Greater(Find(AchievementProgressStore.GetAchievementRecords(), AchievementProgressStore.ClearStage10).syncedUnix, 0L);

        AchievementProgressStore.MarkAllPendingAchievementsSynced();
        Assert.AreEqual(0, AchievementProgressStore.GetPendingSyncAchievementIds().Length);

        // 이미 딴 업적은 다시 "보낼 것"이 되지 않는다.
        AchievementProgressStore.RecordStageStarted(11);
        AchievementProgressStore.RecordStageCleared(11);
        Assert.AreEqual(0, AchievementProgressStore.GetPendingSyncAchievementIds().Length);
        Assert.IsTrue(Find(AchievementProgressStore.GetAchievementRecords(), AchievementProgressStore.ClearStage10).achieved);

        AchievementProgressStore.ClearProgress();
        foreach (AchievementProgressRecord record in AchievementProgressStore.GetAchievementRecords())
            Assert.IsFalse(record.achieved, record.id + " after clear");
    }

    [Test]
    public void Achievements_ReplayingAStageDoesNotCountItTwice()
    {
        AchievementProgressStore.RecordStageStarted(3);
        AchievementProgressStore.RecordStageCleared(3);
        AchievementProgressStore.RecordStageStarted(3);
        AchievementProgressStore.RecordStageCleared(3);

        AchievementProgressRecord[] records = AchievementProgressStore.GetAchievementRecords();
        Assert.AreEqual(1, Find(records, AchievementProgressStore.NoHintClear10).progress, "no-hint clears count each stage once");
        Assert.AreEqual(1, Find(records, AchievementProgressStore.FirstTryClear10).progress, "first-try clears count each stage once");
        Assert.AreEqual(2, Find(records, AchievementProgressStore.ClearStreak10).progress, "the streak counts every clear");
        Assert.AreEqual(3, Find(records, AchievementProgressStore.ClearStage10).progress, "highest cleared stage");
    }

    [Test]
    public void Achievements_TrackHintsResetsFailuresAndHearts()
    {
        AchievementProgressStore.RecordStageStarted(4);
        AchievementProgressStore.RecordHintShown(4);
        AchievementProgressStore.RecordStageReset(4);
        AchievementProgressStore.RecordStageFailed(4);
        AchievementProgressStore.RecordStageCleared(4);

        AchievementProgressRecord[] records = AchievementProgressStore.GetAchievementRecords();
        Assert.AreEqual(0, Find(records, AchievementProgressStore.NoHintClear10).progress, "a hint was used");
        Assert.AreEqual(0, Find(records, AchievementProgressStore.FirstTryClear10).progress, "it took three attempts");
        Assert.AreEqual(1, Find(records, AchievementProgressStore.ClearStreak10).progress);
        Assert.AreEqual(0, Find(records, AchievementProgressStore.NoResetClearStreak10).progress, "the stage was reset");
        Assert.AreEqual(1, Find(records, AchievementProgressStore.TotalRetries50).progress);
        Assert.AreEqual(1, Find(records, AchievementProgressStore.TotalGameOvers50).progress);
        Assert.AreEqual(4, Find(records, AchievementProgressStore.ClearStage10).progress);
        Assert.IsFalse(Find(records, AchievementProgressStore.HeartDepleted1).achieved);

        AchievementProgressStore.RecordHeartDepleted();
        AchievementProgressRecord heart = Find(AchievementProgressStore.GetAchievementRecords(), AchievementProgressStore.HeartDepleted1);
        Assert.IsTrue(heart.achieved);
        Assert.IsTrue(heart.pendingSync);
        Assert.Greater(heart.achievedUnix, 0L);
    }

    [Test]
    public void Achievements_AwayTimeIsNotCountedAsPlayTime()
    {
        AchievementProgressStore.RecordStageStarted(9);
        ShiftSavedStageStart(AchievementKey, -500L);
        AchievementProgressStore.ExcludeAwaySeconds(0L);
        AchievementProgressStore.ExcludeAwaySeconds(300L);
        AchievementProgressStore.RecordStageCleared(9);

        AchievementProgressRecord playTime = Find(AchievementProgressStore.GetAchievementRecords(), AchievementProgressStore.TotalPlayTime1Hour);
        Assert.That(playTime.progress, Is.InRange(199, 205));
        Assert.AreEqual(3600, playTime.target);
    }

    [Test]
    public void Achievements_DamagedSaveStartsOverAndRepairsTheList()
    {
        WriteSaved(AchievementKey, "][");
        AchievementProgressRecord[] records = AchievementProgressStore.GetAchievementRecords();
        Assert.AreEqual(17, records.Length);
        foreach (AchievementProgressRecord record in records)
            Assert.IsFalse(record.achieved, record.id);
        Assert.DoesNotThrow(() => AchievementProgressStore.RecordStageStarted(2));

        // 목록에 같은 업적이 두 번 있거나 이름이 빈 항목이 있어도 한 번씩만 남고, 빠진 업적은 다시 채워진다.
        WriteSaved(AchievementKey, "{\"highestClearedStage\":10,\"achievements\":[" +
            "{\"id\":\"clear_stage_10\",\"progress\":10,\"achieved\":true,\"pendingSync\":true,\"achievedUnix\":1700000000}," +
            "{\"id\":\"clear_stage_10\"},{\"id\":\"\"}]}");
        records = AchievementProgressStore.GetAchievementRecords();
        Assert.AreEqual(17, records.Length);
        AchievementProgressRecord kept = Find(records, AchievementProgressStore.ClearStage10);
        Assert.IsTrue(kept.achieved, "the first entry is the one that is kept");
        Assert.AreEqual(10, kept.target, "targets are filled in again");
        CollectionAssert.AreEquivalent(new[] { AchievementProgressStore.ClearStage10 }, AchievementProgressStore.GetPendingSyncAchievementIds());
    }

    [Test]
    public void BothStores_AResetKeepsTheClearStreakAndAFailureBreaksIt()
    {
        // 1, 2판을 깬 뒤 3판은 리셋하고 깬다: 연속 클리어는 3으로 이어지고, "리셋 없이" 연속은 2에서 멈춘다.
        foreach (int stage in new[] { 1, 2 })
        {
            FinalEndingProgressStore.RecordStageStarted(stage);
            AchievementProgressStore.RecordStageStarted(stage);
            FinalEndingProgressStore.RecordStageCleared(stage);
            AchievementProgressStore.RecordStageCleared(stage);
        }
        FinalEndingProgressStore.RecordStageStarted(3);
        AchievementProgressStore.RecordStageStarted(3);
        FinalEndingProgressStore.RecordStageReset(3);
        AchievementProgressStore.RecordStageReset(3);
        FinalEndingProgressStore.RecordStageCleared(3);
        AchievementProgressStore.RecordStageCleared(3);

        AchievementProgressRecord[] records = AchievementProgressStore.GetAchievementRecords();
        Assert.AreEqual(3, Find(records, AchievementProgressStore.ClearStreak10).progress, "achievements: a reset must not break the clear streak");
        Assert.AreEqual(2, Find(records, AchievementProgressStore.NoResetClearStreak10).progress, "achievements: no-reset streak");
        FinalEndingSnapshot snapshot = FinalEndingProgressStore.CreateFinalSnapshot();
        Assert.AreEqual(3, snapshot.bestClearStreak, "ending statistics: clear streak");
        Assert.AreEqual(2, snapshot.bestNoResetStreak, "ending statistics: no-reset streak");

        // 4판은 한 번 실패하고 깬다: 연속 클리어가 끊겨 1부터 다시 세고, 최고 기록 3은 남는다.
        FinalEndingProgressStore.RecordStageStarted(4);
        AchievementProgressStore.RecordStageStarted(4);
        FinalEndingProgressStore.RecordStageFailed(4);
        AchievementProgressStore.RecordStageFailed(4);
        FinalEndingProgressStore.RecordStageCleared(4);
        AchievementProgressStore.RecordStageCleared(4);
        // 5판을 이어서 깨도 연속은 2라서 최고 기록 3을 넘지 못한다.
        FinalEndingProgressStore.RecordStageStarted(5);
        AchievementProgressStore.RecordStageStarted(5);
        FinalEndingProgressStore.RecordStageCleared(5);
        AchievementProgressStore.RecordStageCleared(5);

        Assert.AreEqual(3, Find(AchievementProgressStore.GetAchievementRecords(), AchievementProgressStore.ClearStreak10).progress, "achievements: a failure breaks the streak");
        Assert.AreEqual(3, FinalEndingProgressStore.CreateFinalSnapshot().bestClearStreak, "ending statistics: a failure breaks the streak");
    }

    [Test]
    public void Stores_IgnoreInvalidStageNumbers()
    {
        foreach (int stage in new[] { 0, -1, int.MinValue })
        {
            FinalEndingProgressStore.RecordStageStarted(stage);
            FinalEndingProgressStore.RecordStageCleared(stage);
            FinalEndingProgressStore.RecordStageFailed(stage);
            FinalEndingProgressStore.RecordStageReset(stage);
            FinalEndingProgressStore.RecordHintShown(stage);
            AchievementProgressStore.RecordStageStarted(stage);
            AchievementProgressStore.RecordStageCleared(stage);
            AchievementProgressStore.RecordStageFailed(stage);
            AchievementProgressStore.RecordStageReset(stage);
            AchievementProgressStore.RecordHintShown(stage);
        }
        Assert.IsFalse(ES3.KeyExists(JourneyKey) || PlayerPrefs.HasKey(JourneyKey), "journey stats must not be written");
        Assert.IsFalse(ES3.KeyExists(AchievementKey) || PlayerPrefs.HasKey(AchievementKey), "achievement progress must not be written");
    }

    // ----------------------------------------------------------------------------------------------- 보조

    /// <summary>저장소가 쓰는 것과 같이 Easy Save 파일과 PlayerPrefs 양쪽에 값을 넣는다.</summary>
    private static void WriteSaved(string key, string value)
    {
        ES3.Save(key, value);
        PlayerPrefs.SetString(key, value);
    }

    /// <summary>저장된 통계의 "지금 하는 판을 시작한 시각"을 옮긴다(음수면 더 일찍 시작한 것이 된다).</summary>
    private static void ShiftSavedStageStart(string key, long deltaSeconds)
    {
        string json = ES3.Load<string>(key);
        Match match = Regex.Match(json, "\"currentStageStartUnix\":(\\d+)");
        Assert.IsTrue(match.Success, "currentStageStartUnix not found in " + key);
        long shifted = long.Parse(match.Groups[1].Value) + deltaSeconds;
        Group number = match.Groups[1];
        WriteSaved(key, json.Substring(0, number.Index) + shifted + json.Substring(number.Index + number.Length));
    }

    private static string TitleFor(string journeyStatsJson)
    {
        WriteSaved(JourneyKey, journeyStatsJson);
        return FinalEndingProgressStore.CreateFinalSnapshot().titleKey;
    }

    private static AchievementProgressRecord Find(AchievementProgressRecord[] records, string id)
    {
        foreach (AchievementProgressRecord record in records)
        {
            if (record != null && record.id == id)
                return record;
        }
        Assert.Fail("achievement record not found: " + id);
        return null;
    }
}
