using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 테스트가 에디터의 실제 저장 데이터를 바꿔 놓지 않도록, 시작할 때 저장 내용을 적어 두었다가 끝나면 그대로 되돌린다.
/// 대상: Easy Save 파일 전체(진행도·진행 위치·하트·힌트/스킵 충전·설정·엔딩·업적)와 게임이 쓰는 PlayerPrefs 키
/// (별 기록, 저장 파일의 PlayerPrefs 사본, 튜토리얼 표시 여부 등).
/// 적어 둔 값은 SessionState에 두므로 플레이 모드를 드나들며 도메인이 다시 올라와도 남는다.
/// 게임이 새 PlayerPrefs 키를 쓰기 시작하면 아래 목록에 더한다. Unity가 스스로 쓰는 키(unity.*, PT_Run)는 다루지 않는다.
/// </summary>
internal static class SaveSandbox
{
    private const string Prefix = "ZeroStep.Tests.SaveSandbox.";
    private const string NoString = "\u0001<none>";

    private static readonly string[] FixedPrefsKeys =
    {
        // 저장소
        "ZeroStep.StageStars",
        "ZeroStep.ChapterBossClaimed",
        "ZeroStep.DailyChallenge",
        "FinalEndingState",
        "FinalEndingSnapshotJson",
        "FinalEndingJourneyStatsJson",
        "AchievementProgressJson",
        // 저장 번호(SaveRecovery): 위 네 키의 ES3·PlayerPrefs 사본 중 어느 쪽이 새것인지 가린다
        "FinalEndingStateSeq",
        "FinalEndingSnapshotJsonSeq",
        "FinalEndingJourneyStatsJsonSeq",
        "AchievementProgressJsonSeq",
        // GameManager
        "StageProgress",
        "StageFrontier",
        "ZeroStep.LabStage",
        // GameMainUIController
        "SettingSoundOn",
        "SettingVibrationOn",
        "SettingLanguageSelection",
        "RemoveAdsEntitled",
        "AssistHintCharges",
        "AssistHintNextRechargeUnix",
        "AssistSkipCharges",
        "AssistSkipNextRechargeUnix",
        "CurrentHearts",
        "CurrentHeartsMax",
        "HeartWaitRefillUnix",
        "ZeroStep.IntroSeen",
        "ZeroStep.HeartTipShown",
        // 그 밖
        "ZeroStep.EffectLevel",
        "FirebaseAnalyticsCollectionEnabled",
        "FirebaseCrashlyticsCollectionEnabled",
    };

    public static bool IsActive => SessionState.GetBool(Prefix + "active", false);

    /// <summary>지금의 저장 내용을 적어 둔다. 이미 적어 둔 것이 있으면(앞선 테스트가 되돌리지 못하고 끝남) 그 원본을 그대로 지킨다.</summary>
    public static void Begin()
    {
        if (IsActive)
            return;

        bool hasFile = ES3.FileExists();
        SessionState.SetBool(Prefix + "file", hasFile);
        SessionState.SetString(Prefix + "bytes", hasFile ? Convert.ToBase64String(ES3.LoadRawBytes()) : string.Empty);

        List<string> keys = CollectPrefsKeys();
        SessionState.SetString(Prefix + "keys", string.Join("\n", keys));
        foreach (string key in keys)
        {
            string kind = "none";
            string value = string.Empty;
            if (PlayerPrefs.HasKey(key))
            {
                // PlayerPrefs는 값의 종류를 알려 주지 않는다. 종류가 다르면 기본값이 돌아오는 것을 이용해 가려낸다.
                string asString = PlayerPrefs.GetString(key, NoString);
                if (asString != NoString)
                {
                    kind = "string";
                    value = asString;
                }
                else if (PlayerPrefs.GetInt(key, int.MinValue) == PlayerPrefs.GetInt(key, int.MaxValue))
                {
                    kind = "int";
                    value = PlayerPrefs.GetInt(key, 0).ToString(CultureInfo.InvariantCulture);
                }
                else
                {
                    kind = "float";
                    value = PlayerPrefs.GetFloat(key, 0f).ToString("R", CultureInfo.InvariantCulture);
                }
            }
            SessionState.SetString(Prefix + "kind." + key, kind);
            SessionState.SetString(Prefix + "value." + key, value);
        }

        SessionState.SetBool(Prefix + "active", true);
    }

    /// <summary>적어 둔 내용으로 되돌린다. 적어 둔 것이 없으면 아무 일도 하지 않는다.</summary>
    public static void End()
    {
        if (!IsActive)
            return;

        if (SessionState.GetBool(Prefix + "file", false))
            ES3.SaveRaw(Convert.FromBase64String(SessionState.GetString(Prefix + "bytes", string.Empty)));
        else if (ES3.FileExists())
            ES3.DeleteFile();

        string savedKeys = SessionState.GetString(Prefix + "keys", string.Empty);
        foreach (string key in savedKeys.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string value = SessionState.GetString(Prefix + "value." + key, string.Empty);
            switch (SessionState.GetString(Prefix + "kind." + key, "none"))
            {
                case "string":
                    PlayerPrefs.SetString(key, value);
                    break;
                case "int":
                    PlayerPrefs.SetInt(key, int.Parse(value, CultureInfo.InvariantCulture));
                    break;
                case "float":
                    PlayerPrefs.SetFloat(key, float.Parse(value, CultureInfo.InvariantCulture));
                    break;
                default:
                    PlayerPrefs.DeleteKey(key);
                    break;
            }
            SessionState.EraseString(Prefix + "kind." + key);
            SessionState.EraseString(Prefix + "value." + key);
        }
        PlayerPrefs.Save();
        ForgetStarsCache();
        ChapterBossStore.ResetCacheForTests();
        DailyChallengeStore.ResetCacheForTests();

        SessionState.EraseString(Prefix + "keys");
        SessionState.EraseString(Prefix + "bytes");
        SessionState.EraseBool(Prefix + "file");
        SessionState.EraseBool(Prefix + "active");
    }

    /// <summary>게임이 쓰는 PlayerPrefs 키만 지운다(처음 켠 것처럼 시작하는 캡처용). 다른 키는 건드리지 않고, 끝나면 End()가 되돌린다.</summary>
    public static void ClearGamePrefs()
    {
        foreach (string key in CollectPrefsKeys())
            PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
        ForgetStarsCache();
        ChapterBossStore.ResetCacheForTests();
        DailyChallengeStore.ResetCacheForTests();
    }

    /// <summary>
    /// 별 기록 저장소가 메모리에 들고 있는 값을 버리게 한다. 다음에 읽을 때 저장된 값을 다시 읽으므로,
    /// 테스트에서는 "앱을 껐다 켠 것"과 같다.
    /// </summary>
    public static void ForgetStarsCache()
    {
        FieldInfo cache = typeof(StageStarsStore).GetField("cache", BindingFlags.Static | BindingFlags.NonPublic);
        if (cache != null)
            cache.SetValue(null, null);
    }

    /// <summary>이름이 고정된 키에, 튜토리얼마다 하나씩 생기는 키(튜토리얼 일정 파일의 id로 만든다)를 더한다.</summary>
    private static List<string> CollectPrefsKeys()
    {
        var keys = new List<string>(FixedPrefsKeys);
        TextAsset schedule = Resources.Load<TextAsset>("Tutorials/help_tutorial_schedule");
        if (schedule != null)
        {
            foreach (Match match in Regex.Matches(schedule.text, "\"id\"\\s*:\\s*\"([^\"\\n]+)\""))
            {
                keys.Add("TutorialDismissed_" + match.Groups[1].Value);
                keys.Add("TutorialSeenInSettings_" + match.Groups[1].Value);
            }
        }
        return keys;
    }
}
