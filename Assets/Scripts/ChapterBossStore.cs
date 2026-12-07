using System;
using UnityEngine;

/// <summary>
/// 챕터 보스(매 20번째 스테이지: 20, 40, 60...) 첫 클리어 보상을 중복 지급하지 않도록 기록한다.
/// 1~50챕터(1000판)의 완료 여부를 콤마 구분 숫자로 PlayerPrefs에 저장한다.
/// </summary>
public static class ChapterBossStore
{
    public const string PreferenceKey = "ZeroStep.ChapterBossClaimed";
    private static bool loaded;
    private static readonly System.Collections.Generic.HashSet<int> claimed = new System.Collections.Generic.HashSet<int>();

    public static bool IsBossStage(int stageIndex) => stageIndex > 0 && stageIndex % ClayStageMap.StagesPerChapter == 0;

    public static int ChapterOneBased(int stageIndex) => ClayStageMap.ChapterOf(Mathf.Max(1, stageIndex)) + 1;

    public static bool HasClaimed(int chapterOneBased)
    {
        EnsureLoaded();
        return claimed.Contains(chapterOneBased);
    }

    public static int ClaimedCount
    {
        get
        {
            EnsureLoaded();
            return claimed.Count;
        }
    }

    /// <summary>처음 클리어한 챕터 보스면 true를 반환하고 기록한다.</summary>
    public static bool TryClaim(int chapterOneBased)
    {
        if (chapterOneBased < 1)
            return false;
        EnsureLoaded();
        if (!claimed.Add(chapterOneBased))
            return false;
        Save();
        return true;
    }

    public static void Clear()
    {
        claimed.Clear();
        loaded = false;
        PlayerPrefs.DeleteKey(PreferenceKey);
        PlayerPrefs.Save();
    }

    public static void ResetCacheForTests()
    {
        loaded = false;
        claimed.Clear();
    }

    private static void EnsureLoaded()
    {
        if (loaded)
            return;
        loaded = true;
        claimed.Clear();
        string raw = PlayerPrefs.GetString(PreferenceKey, string.Empty);
        if (string.IsNullOrEmpty(raw))
            return;
        string[] parts = raw.Split(',');
        for (int i = 0; i < parts.Length; i++)
        {
            if (int.TryParse(parts[i], out int ch) && ch >= 1)
                claimed.Add(ch);
        }
    }

    private static void Save()
    {
        var list = new System.Collections.Generic.List<int>(claimed);
        list.Sort();
        PlayerPrefs.SetString(PreferenceKey, string.Join(",", list));
        PlayerPrefs.Save();
    }
}
