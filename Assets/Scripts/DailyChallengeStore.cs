using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 데일리 챌린지(오늘의 퍼즐) 저장소 및 시드 보드 생성기.
/// - 날짜(YYYY-MM-DD)별 3단계(0=가벼운 판, 1=보통 판, 2=도전 판) 클리어 비트마스크를 저장한다.
/// - 하루에 1판 이상 깨면 달력에 도장이 찍히고, 3판 모두 깨면 황금 왕관 도장이 찍힌다.
/// - 연속 참여(Streak) 마일스톤(3/7/14/30일) 달성 시 무료 힌트를 지급한다.
/// </summary>
public static class DailyChallengeStore
{
    public const string PreferenceKey = "ZeroStep.DailyChallenge";
    public const int TierCount = 3;

    public static readonly (int days, int hints)[] StreakMilestones =
    {
        (3, 1),
        (7, 2),
        (14, 3),
        (30, 5),
    };

    [Serializable]
    private class DayEntry
    {
        public string date;
        public int mask;
    }

    [Serializable]
    private class StoreData
    {
        public List<DayEntry> days = new List<DayEntry>();
        public List<int> claimedMilestones = new List<int>();
        public int bestStreak;
    }

    private static bool loaded;
    private static StoreData data;
    private static readonly Dictionary<string, int> dayMasks = new Dictionary<string, int>();
    private static readonly HashSet<int> claimedMilestones = new HashSet<int>();

    public static DateTime Today => DateTime.Now.Date;

    public static string FormatDateKey(DateTime date) => date.Date.ToString("yyyy-MM-dd");

    public static int SeedFor(DateTime date, int tier)
    {
        DateTime d = date.Date;
        int t = Mathf.Clamp(tier, 0, TierCount - 1);
        return unchecked(d.Year * 100000 + d.Month * 1000 + d.Day * 10 + t + 1);
    }

    public static BoardGenerator.Result BuildBoard(DateTime date, int tier)
    {
        int t = Mathf.Clamp(tier, 0, TierCount - 1);
        BoardGenerator.Settings settings = t switch
        {
            0 => BoardGenerator.Settings.Small,
            1 => BoardGenerator.Settings.Medium,
            _ => BoardGenerator.Settings.Large,
        };
        BoardGenerator.SpecialOptions specials = t switch
        {
            0 => BoardGenerator.SpecialOptions.DailyEasy,
            1 => BoardGenerator.SpecialOptions.DailyMedium,
            _ => BoardGenerator.SpecialOptions.DailyHard,
        };
        return BoardGenerator.Generate(settings, SeedFor(date, t), specials);
    }

    public static int GetDayMask(DateTime date)
    {
        EnsureLoaded();
        return dayMasks.TryGetValue(FormatDateKey(date), out int mask) ? (mask & 7) : 0;
    }

    public static bool IsTierCleared(DateTime date, int tier)
    {
        if (tier < 0 || tier >= TierCount)
            return false;
        return (GetDayMask(date) & (1 << tier)) != 0;
    }

    public static bool IsDayStamped(DateTime date) => GetDayMask(date) != 0;
    public static bool IsDayPerfect(DateTime date) => GetDayMask(date) == 7;

    public static int ClearedTierCount(DateTime date)
    {
        int m = GetDayMask(date);
        return (m & 1) + ((m >> 1) & 1) + ((m >> 2) & 1);
    }

    public static int TotalStampedDays
    {
        get
        {
            EnsureLoaded();
            int n = 0;
            foreach (var kv in dayMasks)
                if ((kv.Value & 7) != 0) n++;
            return n;
        }
    }

    public static int TotalPerfectDays
    {
        get
        {
            EnsureLoaded();
            int n = 0;
            foreach (var kv in dayMasks)
                if ((kv.Value & 7) == 7) n++;
            return n;
        }
    }

    public static int BestStreak
    {
        get
        {
            EnsureLoaded();
            return Mathf.Max(data.bestStreak, GetCurrentStreak(Today));
        }
    }

    public static int CountMonthStamps(int year, int month)
    {
        EnsureLoaded();
        string prefix = $"{year:D4}-{month:D2}-";
        int count = 0;
        foreach (var kv in dayMasks)
        {
            if (kv.Key.StartsWith(prefix, StringComparison.Ordinal) && (kv.Value & 7) != 0)
                count++;
        }
        return count;
    }

    /// <summary>오늘(또는 어제까지 이어진) 연속 도장 일수.</summary>
    public static int GetCurrentStreak(DateTime referenceDate)
    {
        EnsureLoaded();
        DateTime cursor = referenceDate.Date;
        if (!IsDayStamped(cursor))
            cursor = cursor.AddDays(-1);
        int streak = 0;
        while (IsDayStamped(cursor))
        {
            streak++;
            cursor = cursor.AddDays(-1);
        }
        return streak;
    }

    public static bool HasNextMilestone(int currentStreak, out int targetDays, out int rewardHints)
    {
        EnsureLoaded();
        for (int i = 0; i < StreakMilestones.Length; i++)
        {
            var m = StreakMilestones[i];
            if (!claimedMilestones.Contains(m.days))
            {
                targetDays = m.days;
                rewardHints = m.hints;
                return true;
            }
        }
        targetDays = 0;
        rewardHints = 0;
        return false;
    }

    /// <summary>
    /// 데일리 퍼즐 클리어 기록.
    /// 반환값: 이번에 새로 도장(또는 해당 티어)을 기록했으면 true.
    /// newlyAwardedHints > 0 이면 연속 스트릭 보상이 새로 달성된 것.
    /// </summary>
    public static bool RecordClear(DateTime date, int tier, out int newlyAwardedHints, out int reachedMilestoneDays, out bool newlyStampedDay)
    {
        newlyAwardedHints = 0;
        reachedMilestoneDays = 0;
        newlyStampedDay = false;

        if (tier < 0 || tier >= TierCount)
            return false;

        EnsureLoaded();
        string key = FormatDateKey(date);
        int prevMask = dayMasks.TryGetValue(key, out int existing) ? (existing & 7) : 0;
        int bit = 1 << tier;
        int nextMask = prevMask | bit;
        bool newlyClearedTier = nextMask != prevMask;
        newlyStampedDay = prevMask == 0 && nextMask != 0;

        if (!newlyClearedTier)
            return false;

        dayMasks[key] = nextMask;
        int streak = GetCurrentStreak(Today);
        if (streak > data.bestStreak)
            data.bestStreak = streak;

        for (int i = 0; i < StreakMilestones.Length; i++)
        {
            var m = StreakMilestones[i];
            if (streak >= m.days && claimedMilestones.Add(m.days))
            {
                newlyAwardedHints += m.hints;
                reachedMilestoneDays = m.days;
            }
        }

        Save();
        return true;
    }

    public static int NextUnfinishedTier(DateTime date)
    {
        for (int t = 0; t < TierCount; t++)
        {
            if (!IsTierCleared(date, t))
                return t;
        }
        return -1;
    }

    public static void Clear()
    {
        loaded = false;
        data = null;
        dayMasks.Clear();
        claimedMilestones.Clear();
        PlayerPrefs.DeleteKey(PreferenceKey);
        PlayerPrefs.Save();
    }

    public static void ResetCacheForTests()
    {
        loaded = false;
        data = null;
        dayMasks.Clear();
        claimedMilestones.Clear();
    }

    private static void EnsureLoaded()
    {
        if (loaded)
            return;
        loaded = true;
        dayMasks.Clear();
        claimedMilestones.Clear();
        string json = PlayerPrefs.GetString(PreferenceKey, string.Empty);
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                data = JsonUtility.FromJson<StoreData>(json);
            }
            catch
            {
                data = null;
            }
        }
        if (data == null)
            data = new StoreData();
        if (data.days == null)
            data.days = new List<DayEntry>();
        if (data.claimedMilestones == null)
            data.claimedMilestones = new List<int>();

        for (int i = 0; i < data.days.Count; i++)
        {
            DayEntry e = data.days[i];
            if (e != null && !string.IsNullOrEmpty(e.date))
                dayMasks[e.date] = e.mask & 7;
        }
        for (int i = 0; i < data.claimedMilestones.Count; i++)
            claimedMilestones.Add(data.claimedMilestones[i]);
    }

    private static void Save()
    {
        if (data == null)
            data = new StoreData();
        data.days.Clear();
        foreach (var kv in dayMasks)
            data.days.Add(new DayEntry { date = kv.Key, mask = kv.Value & 7 });
        data.claimedMilestones.Clear();
        foreach (int m in claimedMilestones)
            data.claimedMilestones.Add(m);
        PlayerPrefs.SetString(PreferenceKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }
}
