using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// 하트 대기 타이머(3분)와 힌트(15분)·스킵(30분) 충전 타이머 테스트(FIX_LIST D3, S6).
/// 시계는 GameMainUIController.UnixNowOverrideForTests로 넣어 실제로 기다리지 않는다. 광고 흐름은 다루지 않는다.
/// 기기 시계를 되돌렸을 때(되돌림 보호)도 확인한다.
/// </summary>
public class AssistTimerTests
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const long T0 = 1_800_000_000L;
    private const long HintSeconds = 15L * 60L;
    private const long SkipSeconds = 30L * 60L;
    private const long HeartWaitSeconds = 3L * 60L;
    private const int MaxHint = 3;
    private const int MaxSkip = 1;

    private static long fakeNow;

    private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.NonPublic;

    [SetUp]
    public void KeepSaveData()
    {
        SaveSandbox.Begin();
        SaveSandbox.DismissScheduledTutorials();
    }

    [TearDown]
    public void RestoreSaveData()
    {
        GameMainUIController.UnixNowOverrideForTests = null;
        if (!EditorApplication.isPlaying)
            SaveSandbox.End();
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator HeartWaitHintAndSkipTimersFollowTheInjectedClockAndSurviveClockRollback()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorSceneManager.OpenScene(ScenePath);
            yield return new EnterPlayMode();
        }
        Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);

        GameMainUIController ui = null;
        float waitStart = Time.realtimeSinceStartup;
        while (ui == null && Time.realtimeSinceStartup - waitStart < 30f)
        {
            ui = UnityEngine.Object.FindFirstObjectByType<GameMainUIController>();
            yield return null;
        }
        Assert.IsNotNull(ui);
        float splashWait = Time.realtimeSinceStartup;
        while (ui != null && ui.IsSplashActive && Time.realtimeSinceStartup - splashWait < 15f)
            yield return null;

        var failures = new List<string>();
        fakeNow = T0;
        GameMainUIController.UnixNowOverrideForTests = () => fakeNow;
        try
        {
            // ---- 힌트 충전 (15분마다 1개, 최대 3개) ----
            CheckAssist(ui, failures, "hint", "hintCharges", "hintNextRechargeUnix", "AssistHintCharges", "AssistHintNextRechargeUnix",
                HintSeconds, MaxHint, v => fakeNow = v);
            // ---- 스킵 충전 (30분마다 1개, 최대 1개) ----
            CheckAssist(ui, failures, "skip", "skipCharges", "skipNextRechargeUnix", "AssistSkipCharges", "AssistSkipNextRechargeUnix",
                SkipSeconds, MaxSkip, v => fakeNow = v);

            // ---- 하트 대기 타이머 (3분) ----
            fakeNow = T0;
            Invoke(ui, "ClearHeartWaitRefillTimer");
            Expect(failures, "heart: not started => full wait", HeartWaitSeconds, (long)Invoke(ui, "GetHeartWaitRefillRemainingSeconds"));
            Invoke(ui, "EnsureHeartWaitRefillTimerStarted");
            Expect(failures, "heart: start sets deadline", T0 + HeartWaitSeconds, GetLong(ui, "heartWaitRefillUnix"));
            Expect(failures, "heart: deadline saved", T0 + HeartWaitSeconds, Saved("HeartWaitRefillUnix"));
            fakeNow = T0 + 60;
            Expect(failures, "heart: 60s later", 120L, (long)Invoke(ui, "GetHeartWaitRefillRemainingSeconds"));
            fakeNow = T0 + HeartWaitSeconds - 1;
            Expect(failures, "heart: 1s before ready", 1L, (long)Invoke(ui, "GetHeartWaitRefillRemainingSeconds"));
            fakeNow = T0 + HeartWaitSeconds;
            Expect(failures, "heart: ready", 0L, (long)Invoke(ui, "GetHeartWaitRefillRemainingSeconds"));
            fakeNow = T0 + 100000;
            Expect(failures, "heart: long after", 0L, (long)Invoke(ui, "GetHeartWaitRefillRemainingSeconds"));
            // 시계를 한참 뒤로 돌려도 대기가 3분을 넘지 않고, 고친 시각이 저장된다.
            Invoke(ui, "ClearHeartWaitRefillTimer");
            fakeNow = T0;
            Invoke(ui, "EnsureHeartWaitRefillTimerStarted");
            fakeNow = T0 - 86400;
            Expect(failures, "heart: clock rolled back a day => capped", HeartWaitSeconds, (long)Invoke(ui, "GetHeartWaitRefillRemainingSeconds"));
            Expect(failures, "heart: corrected deadline", fakeNow + HeartWaitSeconds, GetLong(ui, "heartWaitRefillUnix"));
            Expect(failures, "heart: corrected deadline saved", fakeNow + HeartWaitSeconds, Saved("HeartWaitRefillUnix"));
            fakeNow += HeartWaitSeconds;
            Expect(failures, "heart: ready after corrected wait", 0L, (long)Invoke(ui, "GetHeartWaitRefillRemainingSeconds"));
            Invoke(ui, "ClearHeartWaitRefillTimer");
            Expect(failures, "heart: cleared saved", 0L, Saved("HeartWaitRefillUnix"));
        }
        catch (Exception e)
        {
            failures.Add("exception: " + e);
        }
        finally
        {
            GameMainUIController.UnixNowOverrideForTests = null;
        }

        Assert.IsEmpty(failures, string.Join("\n", failures));
        yield return new ExitPlayMode();
    }

    private static void CheckAssist(GameMainUIController ui, List<string> failures, string label,
        string chargesField, string nextField, string chargesKey, string nextKey,
        long seconds, int max, Action<long> setNow)
    {
        // 처음부터: 충전이 0개이고 타이머가 없으면 지금부터 한 주기를 센다.
        setNow(T0);
        SetInt(ui, chargesField, 0);
        SetLong(ui, nextField, 0L);
        Invoke(ui, "RefillAssistChargesFromElapsedTime");
        Expect(failures, $"{label}: timer starts", T0 + seconds, GetLong(ui, nextField));
        Expect(failures, $"{label}: no charge yet", 0L, GetInt(ui, chargesField));

        setNow(T0 + seconds - 1);
        Invoke(ui, "RefillAssistChargesFromElapsedTime");
        Expect(failures, $"{label}: 1s before first charge", 0L, GetInt(ui, chargesField));

        setNow(T0 + seconds);
        Invoke(ui, "RefillAssistChargesFromElapsedTime");
        Expect(failures, $"{label}: first charge", 1L, GetInt(ui, chargesField));
        Expect(failures, $"{label}: first charge saved", 1L, Saved(chargesKey));
        if (max > 1)
        {
            Expect(failures, $"{label}: next deadline after first charge", T0 + 2 * seconds, GetLong(ui, nextField));
            Expect(failures, $"{label}: next deadline saved", T0 + 2 * seconds, Saved(nextKey));
        }
        else
        {
            Expect(failures, $"{label}: full => no deadline", 0L, GetLong(ui, nextField));
        }

        // 앱을 오래 꺼 뒀다 켜면 지난 주기만큼 한꺼번에 채우되 최대치를 넘지 않고, 가득 차면 타이머를 끈다.
        SetInt(ui, chargesField, 0);
        SetLong(ui, nextField, T0 + seconds);
        setNow(T0 + seconds * (max + 5));
        Invoke(ui, "RefillAssistChargesFromElapsedTime");
        Expect(failures, $"{label}: long absence fills to max", max, GetInt(ui, chargesField));
        Expect(failures, $"{label}: full => no deadline after absence", 0L, GetLong(ui, nextField));

        // 두 주기가 지난 시점이면 정확히 2개만 채운다(max가 2 이상일 때).
        if (max >= 3)
        {
            SetInt(ui, chargesField, 0);
            SetLong(ui, nextField, T0 + seconds);
            setNow(T0 + seconds * 2 + 5);
            Invoke(ui, "RefillAssistChargesFromElapsedTime");
            Expect(failures, $"{label}: two periods => 2 charges", 2L, GetInt(ui, chargesField));
            Expect(failures, $"{label}: deadline after two", T0 + seconds * 3, GetLong(ui, nextField));
        }

        // 시계 되돌림 보호: 마감이 한 주기보다 멀면 지금 + 한 주기로 줄이고, 그 값을 저장하며, 충전을 주지 않는다.
        setNow(T0);
        SetInt(ui, chargesField, 0);
        SetLong(ui, nextField, T0 + seconds);
        long rolledBack = T0 - 86400;
        setNow(rolledBack);
        Invoke(ui, "RefillAssistChargesFromElapsedTime");
        Expect(failures, $"{label}: rollback keeps charges", 0L, GetInt(ui, chargesField));
        Expect(failures, $"{label}: rollback caps deadline", rolledBack + seconds, GetLong(ui, nextField));
        Expect(failures, $"{label}: rollback deadline saved", rolledBack + seconds, Saved(nextKey));
        setNow(rolledBack + seconds - 1);
        Invoke(ui, "RefillAssistChargesFromElapsedTime");
        Expect(failures, $"{label}: still waiting after rollback", 0L, GetInt(ui, chargesField));
        setNow(rolledBack + seconds);
        Invoke(ui, "RefillAssistChargesFromElapsedTime");
        Expect(failures, $"{label}: charge after the capped wait", 1L, GetInt(ui, chargesField));

        // 마감이 한 주기 안에 있으면(시계를 조금 되돌려도 마감까지 한 주기 이내) 마감을 그대로 둔다.
        setNow(T0);
        SetInt(ui, chargesField, 0);
        SetLong(ui, nextField, T0 + seconds / 2);
        setNow(T0 - 60);
        Invoke(ui, "RefillAssistChargesFromElapsedTime");
        Expect(failures, $"{label}: deadline within one period is kept", T0 + seconds / 2, GetLong(ui, nextField));
    }

    private static void Expect(List<string> failures, string what, long expected, long actual)
    {
        if (expected != actual)
            failures.Add($"{what}: expected {expected}, got {actual}");
    }

    private static object Invoke(GameMainUIController ui, string method)
    {
        MethodInfo m = typeof(GameMainUIController).GetMethod(method, Inst);
        Assert.IsNotNull(m, "missing method " + method);
        try
        {
            return m.Invoke(ui, null);
        }
        catch (TargetInvocationException e) when (e.InnerException != null)
        {
            throw new InvalidOperationException($"{method} threw {e.InnerException.GetType().Name}: {e.InnerException.Message}\n{e.InnerException.StackTrace}");
        }
    }

    private static FieldInfo Field(string name)
    {
        FieldInfo f = typeof(GameMainUIController).GetField(name, Inst);
        Assert.IsNotNull(f, "missing field " + name);
        return f;
    }

    private static long GetLong(GameMainUIController ui, string name) => (long)Field(name).GetValue(ui);
    private static int GetInt(GameMainUIController ui, string name) => (int)Field(name).GetValue(ui);
    private static void SetLong(GameMainUIController ui, string name, long value) => Field(name).SetValue(ui, value);
    private static void SetInt(GameMainUIController ui, string name, int value) => Field(name).SetValue(ui, value);

    /// <summary>게임이 저장한 값(PlayerPrefs 사본: 시각은 문자열, 충전 수는 정수). 없으면 -1.</summary>
    private static long Saved(string key)
    {
        string text = PlayerPrefs.GetString(key, string.Empty);
        if (long.TryParse(text, out long value))
            return value;
        return PlayerPrefs.GetInt(key, -1);
    }
}
