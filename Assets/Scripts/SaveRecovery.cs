using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// 저장이 ES3 파일과 PlayerPrefs 두 곳에 나뉘어 있는 구조는 그대로 두고, 한쪽이 깨지거나 뒤처졌을 때 되살리는 도구.
/// - 저장 번호(Seq): 값을 쓸 때마다 키마다 1씩 올려 두 곳에 같이 적는다. 읽을 때는 번호가 큰 쪽이 먼저다.
///   번호가 없으면 0으로 읽으므로, 이 도구가 생기기 전의 저장은 예전처럼(ES3 먼저) 읽힌다.
/// - ES3 파일이 통째로 망가졌을 때: 파일을 옆(.corrupt)으로 치우고, 읽을 수 있는 숫자·참거짓 값만 건져 새 파일에 다시 적는다.
///   Easy Save는 저장할 때 기존 파일을 읽어 합치므로, 망가진 파일을 두면 이후 모든 ES3 저장이 실패한다.
/// </summary>
public static class SaveRecovery
{
    internal const string SeqSuffix = "Seq";
    private const string CorruptFileSuffix = ".corrupt";

    internal static string SeqKey(string key) => key + SeqSuffix;

    // ------------------------------------------------------------------------------------------ 두 곳에 쓰고 읽기

    /// <summary>
    /// key의 저장된 문자열 후보를 좋은 순서로 돌려준다(번호가 큰 쪽, 같으면 ES3 먼저). 비어 있는 값과 같은 값의 중복은 뺀다.
    /// 호출한 쪽이 앞에서부터 해석해 보고, 해석에 실패하면 다음 후보로 넘어간다.
    /// </summary>
    internal static List<string> LoadCandidates(string key, string logTag)
    {
        string es3Value = ReadEs3<string>(key, logTag);
        string prefsValue = PlayerPrefs.GetString(key, string.Empty);
        int es3Seq = ReadEs3<int>(SeqKey(key), logTag);
        int prefsSeq = PlayerPrefs.GetInt(SeqKey(key), 0);

        var result = new List<string>(2);
        bool prefsFirst = prefsSeq > es3Seq;
        AddCandidate(result, prefsFirst ? prefsValue : es3Value);
        AddCandidate(result, prefsFirst ? es3Value : prefsValue);
        return result;
    }

    /// <summary>첫 후보. 없으면 defaultValue.</summary>
    internal static string LoadString(string key, string defaultValue, string logTag)
    {
        List<string> candidates = LoadCandidates(key, logTag);
        return candidates.Count > 0 ? candidates[0] : defaultValue;
    }

    /// <summary>두 곳에 같은 값을 쓰고 저장 번호를 올린다. ES3 쓰기가 실패해도 PlayerPrefs에는 남고, 번호가 더 커서 다음에 그쪽을 읽는다.</summary>
    internal static void SaveString(string key, string value, string logTag)
    {
        string safeValue = value ?? string.Empty;
        string seqKey = SeqKey(key);
        int es3Seq = ReadEs3<int>(seqKey, logTag);
        int seq = Math.Max(es3Seq, PlayerPrefs.GetInt(seqKey, 0)) + 1;

        if (!TryWriteEs3(key, safeValue, seq, seqKey, logTag))
        {
            // 망가진 파일이 원인이면 치우고 한 번 더 쓴다. 다른 이유(저장 공간 부족 등)면 파일은 건드리지 않는다.
            if (RepairEs3IfCorrupt())
                TryWriteEs3(key, safeValue, seq, seqKey, logTag);
        }

        PlayerPrefs.SetString(key, safeValue);
        PlayerPrefs.SetInt(seqKey, seq);
        PlayerPrefs.Save();
    }

    internal static void DeleteKey(string key, string logTag)
    {
        string seqKey = SeqKey(key);
        try
        {
            if (ES3.KeyExists(key))
                ES3.DeleteKey(key);
            if (ES3.KeyExists(seqKey))
                ES3.DeleteKey(seqKey);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[{logTag}] delete failed({key}): {e.Message}");
            FirebaseBootstrap.LogNonFatalException(e, $"{logTag} delete failed: {key}");
        }

        PlayerPrefs.DeleteKey(key);
        PlayerPrefs.DeleteKey(seqKey);
        PlayerPrefs.Save();
    }

    private static void AddCandidate(List<string> list, string value)
    {
        if (string.IsNullOrEmpty(value) || list.Contains(value))
            return;
        list.Add(value);
    }

    /// <summary>ES3에서 읽는다. 키가 없거나 읽을 수 없으면 default. 읽다가 예외가 나면 파일이 망가졌는지 보고 필요하면 고친다.</summary>
    private static T ReadEs3<T>(string key, string logTag)
    {
        try
        {
            if (ES3.KeyExists(key))
                return ES3.Load<T>(key);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[{logTag}] load failed({key}): {e.Message}");
            FirebaseBootstrap.LogNonFatalException(e, $"{logTag} load failed: {key}");
            RepairEs3IfCorrupt();
        }

        return default;
    }

    private static bool TryWriteEs3(string key, string value, int seq, string seqKey, string logTag)
    {
        try
        {
            ES3.Save(key, value);
            ES3.Save(seqKey, seq);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[{logTag}] save failed({key}): {e.Message}");
            FirebaseBootstrap.LogNonFatalException(e, $"{logTag} save failed: {key}");
            return false;
        }
    }

    // ------------------------------------------------------------------------------------------ 망가진 ES3 파일

    // 플레이 모드에 들어갈 때 게임 코드보다 먼저 한 번 훑는다(GameManager.Start에서도 한 번 더 부른다).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RepairAtStartup()
    {
        RepairEs3IfCorrupt();
    }

    /// <summary>
    /// 저장 파일이 있는데 읽을 수 없으면(내용이 쓰레기, 잘림) 파일을 .corrupt로 치우고 건질 수 있는 값을 새 파일에 다시 적는다.
    /// 읽을 수 있는 파일이면 아무것도 하지 않는다. 고쳤으면 true.
    /// </summary>
    public static bool RepairEs3IfCorrupt()
    {
        string path = null;
        try
        {
            if (!ES3.FileExists())
                return false;

            byte[] raw = ES3.LoadRawBytes();
            if (IsReadable(raw))
                return false;

            path = new ES3Settings().FullPath;
            Debug.LogWarning($"[SaveRecovery] save file is unreadable ({raw.Length} bytes). Moving it aside and salvaging what can be read.");
            FirebaseBootstrap.LogNonFatalException(new InvalidDataException("SaveFile unreadable"), "SaveRecovery repaired a corrupt save file");

            try { File.WriteAllBytes(path + CorruptFileSuffix, raw); }
            catch (Exception e) { Debug.LogWarning($"[SaveRecovery] could not keep a copy of the corrupt file: {e.Message}"); }

            ES3.DeleteFile();
            foreach (SalvagedValue item in SalvageScalars(raw))
            {
                // Easy Save는 읽을 때 저장된 형식과 같은 형식을 요구한다(int로 저장한 것을 long으로 못 읽음).
                if (item.Type == "bool")
                    ES3.Save(item.Key, item.Text == "true");
                else if (item.Type == "int" && int.TryParse(item.Text, out int number))
                    ES3.Save(item.Key, number);
                else if (item.Type == "long" && long.TryParse(item.Text, out long big))
                    ES3.Save(item.Key, big);
            }
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveRecovery] repair failed: {e.Message}");
            return false;
        }
    }

    /// <summary>파일 내용이 Easy Save가 다시 합칠 수 있는 모양인지(암호화·압축을 안 쓰는 설정 한정). 쓰는 설정이면 키 목록을 읽을 수 있는지만 본다.</summary>
    internal static bool IsReadable(byte[] raw)
    {
        try
        {
            var settings = new ES3Settings();
            if (settings.encryptionType == ES3.EncryptionType.None && settings.compressionType == ES3.CompressionType.None)
            {
                if (raw == null || !LooksLikeEs3Json(Encoding.UTF8.GetString(raw)))
                    return false;
            }
            ES3.GetKeys();
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// { "키" : 값, ... } 모양이 닫혀 있는지 훑는다: 문자열 밖에는 구조 문자·숫자·true/false/null·공백만 있어야 하고 괄호가 맞아야 한다.
    /// 쓰레기 바이트나 중간에 잘린 파일을 가려내는 용도이며 값의 내용까지 해석하지는 않는다.
    /// </summary>
    internal static bool LooksLikeEs3Json(string text)
    {
        if (string.IsNullOrEmpty(text))
            return false;

        int start = text[0] == '﻿' ? 1 : 0;
        int depth = 0;
        bool inString = false, escaped = false, sawRoot = false, closedRoot = false;
        for (int i = start; i < text.Length; i++)
        {
            char c = text[i];
            if (inString)
            {
                if (escaped) escaped = false;
                else if (c == '\\') escaped = true;
                else if (c == '"') inString = false;
                continue;
            }

            if (closedRoot)
            {
                if (!char.IsWhiteSpace(c))
                    return false;
                continue;
            }

            switch (c)
            {
                case '"': inString = true; break;
                case '{':
                case '[':
                    depth++;
                    sawRoot = true;
                    break;
                case '}':
                case ']':
                    depth--;
                    if (depth < 0) return false;
                    if (depth == 0) closedRoot = true;
                    break;
                case ':': case ',': case '-': case '+': case '.':
                    break;
                default:
                    if (char.IsWhiteSpace(c) || (c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'))
                        break;
                    return false;
            }

            if (!sawRoot && !char.IsWhiteSpace(c))
                return false;
        }

        return sawRoot && closedRoot && !inString;
    }

    internal readonly struct SalvagedValue
    {
        public readonly string Key, Type, Text;
        public SalvagedValue(string key, string type, string text) { Key = key; Type = type; Text = text; }
    }

    /// <summary>
    /// 망가진 파일에서 int·long·bool 값만 건진다. Easy Save는 값을 { "__type" : "int", "value" : 5 } 꼴로 적는다.
    /// 문자열 안에 든 이스케이프된 따옴표는 걸리지 않는다. 문자열 값은 건지지 않는다(저장소들은 PlayerPrefs 사본이 있다).
    /// </summary>
    internal static List<SalvagedValue> SalvageScalars(byte[] raw)
    {
        var result = new List<SalvagedValue>();
        var seen = new HashSet<string>();
        string text = Encoding.UTF8.GetString(raw ?? new byte[0]);
        const string pattern = "(?<![\\\\\"])\"([A-Za-z0-9_.]{1,64})\"\\s*:\\s*\\{\\s*\"__type\"\\s*:\\s*\"(int|long|bool)\"\\s*,\\s*\"value\"\\s*:\\s*(-?[0-9]{1,18}|true|false)(?![0-9A-Za-z.])";
        foreach (Match match in Regex.Matches(text, pattern))
        {
            if (seen.Add(match.Groups[1].Value))
                result.Add(new SalvagedValue(match.Groups[1].Value, match.Groups[2].Value, match.Groups[3].Value));
        }
        return result;
    }
}
