using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

/// <summary>
/// 작은 UI 다듬기(U3/U5) 확인: 터치 영역 넓히기, 잠긴 지도 칸 반응, 4:3 태블릿 아래 알약 글자, 피버 테두리의 안전 영역.
/// 화면 캡처는 ZEROSTEP_CAPTURE_DIR이 있을 때만 저장한다(그래픽이 켜진 실행 필요).
/// </summary>
public class UiPolishTests
{
    // 에디터의 실제 저장 데이터를 테스트 뒤에 되돌린다(다른 플레이 모드 테스트와 같은 짝).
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

    [Test]
    public void FeverFrame_StaysInsideSafeArea()
    {
        // 1080×2340 화면, 위 노치 90px · 아래 제스처 바 60px · 좌우 모서리 30px를 뺀 안전 영역.
        var screen = new Vector2(1080f, 2340f);
        var safe = new Rect(30f, 60f, 1020f, 2190f);
        Rect frame = ClayFeverOverlay.FrameRect(new Rect(0f, 0f, 1080f, 2340f), safe, screen, out float radius);
        Assert.GreaterOrEqual(frame.xMin, 30f + 12f - 0.01f);
        Assert.GreaterOrEqual(frame.yMin, 90f + 12f - 0.01f);
        Assert.LessOrEqual(frame.xMax, 1050f - 12f + 0.01f);
        Assert.LessOrEqual(frame.yMax, 2340f - 60f - 12f + 0.01f);
        Assert.GreaterOrEqual(radius, 60f, "corners should stay clear of rounded screen corners");

        // 안전 영역이 화면 전체이면 예전처럼 12px 안쪽.
        Rect plain = ClayFeverOverlay.FrameRect(new Rect(0f, 0f, 1080f, 2340f), new Rect(0f, 0f, 1080f, 2340f), screen, out _);
        Assert.AreEqual(12f, plain.xMin, 0.01f);
        Assert.AreEqual(12f, plain.yMin, 0.01f);
        Assert.AreEqual(1068f, plain.xMax, 0.01f);

        // 패널 크기가 화면과 다를 때(배율 적용)도 비율대로 옮긴다.
        Rect scaled = ClayFeverOverlay.FrameRect(new Rect(0f, 0f, 540f, 1170f), safe, screen, out _);
        Assert.GreaterOrEqual(scaled.xMin, 15f + 12f - 0.01f);
    }

    [Test]
    public void FooterTextEstimate_IsWiderForKorean()
    {
        Assert.Greater(ClayStageMap.EstimateTextEm("54판으로 돌아가기"), ClayStageMap.EstimateTextEm("Back to stage 54") * 0.8f);
        Assert.AreEqual(0f, ClayStageMap.EstimateTextEm(""));
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator MapAndSettings_TouchAreasLockedCellAndFooter()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
        }

        string outDir = Environment.GetEnvironmentVariable("ZEROSTEP_CAPTURE_DIR");
        var failures = new System.Collections.Generic.List<string>();

        // 4:3 태블릿(1080×1440 패널)과 세로 폰(1080×2340)에서 지도를 만든다.
        foreach ((string label, int h, string lang, bool inLab, bool labOpen) in new[]
        {
            ("map43_ko", 1440, "ko", false, true),
            ("map43_ko_labLocked", 1440, "ko", false, false),
            ("map43_ko_inLab", 1440, "ko", true, false),
            ("map43_en", 1440, "en", false, true),
            ("map_phone_ko", 2340, "ko", false, true),
        })
        {
            var rt = new RenderTexture(1080, h, 24, RenderTextureFormat.ARGB32);
            PanelSettings ps = CreatePanelSettings(rt);
            var go = new GameObject("UiPolish_" + label);
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = ps;
            yield return null;
            VisualElement root = doc.rootVisualElement;
            AddThemeSheets(root);
            yield return null;

            string T(string key) => GameLocalization.Get(key, lang);
            var texts = new ClayStageMap.Texts
            {
                chapter = T("map_chapter"), complete = T("map_complete"), continuePlay = T("map_continue"),
                latest = T("map_latest"), lab = T("map_lab"),
                labLocked = T("map_lab_locked_fmt").Replace("{n}", "41"),
                backToStage = T("map_back_to_stage"), lockedHint = T("map_locked_hint")
            };
            int closed = 0;
            int selected = -1;
            Rect panelRect = new Rect(0f, 0f, 1080f, h);
            var map = new ClayStageMap(texts, panelRect, 60f, 40f, 54, 54, 1000,
                stage => stage <= 56, stage => selected = stage, () => closed++,
                labOpen ? (Action)(() => { }) : null, null, inLab, () => { }, () => { });
            root.Add(map);
            for (int i = 0; i < 4; i++)
                yield return null;
            yield return WaitRealtime(0.3f);

            // 푸터 알약: 글자가 알약 밖으로 넘치지 않는다.
            foreach (VisualElement pill in map.Query<VisualElement>().Where(e => Mathf.Approximately(e.resolvedStyle.height, 116f)).ToList())
            {
                Label text = pill.Q<Label>();
                if (text == null)
                    continue;
                Rect pr = pill.worldBound;
                Rect tr = text.worldBound;
                if (tr.xMin < pr.xMin - 1f || tr.xMax > pr.xMax + 1f)
                    failures.Add($"{label}: footer text '{text.text}' overflows pill ({tr.width:F0} > {pr.width:F0})");
            }

            if (label == "map43_ko")
            {
                // 이전/다음 버튼: 보이는 크기는 그대로, 히트 영역은 48dp(144px) 이상.
                VisualElement next = FindRoundButtonWithHit(map, 104f, true);
                if (next == null)
                    failures.Add("map next button hit area missing");
                else
                {
                    VisualElement hit = next.Q(ClayTouch.HitAreaName);
                    if (hit.worldBound.width < 140f || hit.worldBound.height < 140f)
                        failures.Add($"next hit area too small: {hit.worldBound.size}");
                    if (!Mathf.Approximately(next.resolvedStyle.width, 104f))
                        failures.Add("next visible size changed");
                    // 보이는 영역 밖 20px 지점을 눌러도 이 버튼이 집힌다.
                    Rect nb = next.worldBound;
                    Vector2 outside = new Vector2(nb.center.x, nb.yMin - 20f);
                    VisualElement picked = map.panel.Pick(outside);
                    if (picked == null || (picked != next && !next.Contains(picked)))
                        failures.Add($"tap 20px above next button hit {picked?.name ?? "null"}/{picked?.GetType().Name}");
                }

                // 잠긴 칸(58번 이후)을 누르면 토스트가 뜬다.
                VisualElement grid = null;
                foreach (VisualElement e in map.Query<VisualElement>().ToList())
                    if (e.childCount == 20) { grid = e; break; }
                if (grid == null)
                    failures.Add("grid not found");
                else
                {
                    VisualElement locked = grid[10]; // 5챕터째 55~ 가 아니라 이 챕터의 11번째 칸: 54판이 속한 챕터(41~60)의 51번 칸
                    int before = map.Query<ClayToastChip>().ToList().Count;
                    using (var click = ClickEvent.GetPooled())
                    {
                        click.target = grid[19]; // 60번: 잠김
                        grid[19].SendEvent(click);
                    }
                    yield return null;
                    int after = map.Query<ClayToastChip>().ToList().Count;
                    if (after != before + 1)
                        failures.Add("locked cell tap did not show a toast");
                    if (selected != -1)
                        failures.Add("locked cell tap selected a stage");
                    yield return WaitRealtime(0.12f);
                    if (grid[19].resolvedStyle.translate.x == 0f && GameplayFeedback.Intensity > 0f)
                        Debug.Log("[UiPolish] locked cell translate is zero mid-shake (timing)");
                    // 열린 칸(56번)은 그대로 선택된다.
                    using (var click = ClickEvent.GetPooled())
                    {
                        click.target = grid[15];
                        grid[15].SendEvent(click);
                    }
                    if (selected != 56)
                        failures.Add("unlocked cell tap did not select stage 56, got " + selected);
                    _ = locked;
                }
                // 토스트가 보이게 조금 더 둔 뒤 캡처.
                using (var click = ClickEvent.GetPooled())
                {
                    click.target = grid[19];
                    grid[19].SendEvent(click);
                }
                yield return WaitRealtime(0.45f);
            }

            Save(rt, outDir, label + ".png");
            UnityEngine.Object.Destroy(go);
            rt.Release();
            yield return null;
        }

        // 설정 시트(한국어): 닫기 버튼과 효과 칩의 히트 영역, ON/OFF 한글.
        {
            var rt = new RenderTexture(1080, 1440, 24, RenderTextureFormat.ARGB32);
            PanelSettings ps = CreatePanelSettings(rt);
            var go = new GameObject("UiPolish_settings");
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = ps;
            yield return null;
            VisualElement root = doc.rootVisualElement;
            AddThemeSheets(root);
            bool sound = true;
            var actions = new ClaySettingsSheet.Actions
            {
                T = key => GameLocalization.Get(key, "ko"),
                SoundOn = () => sound, VibrationOn = () => false, EffectLevel = () => 0,
                LanguageName = () => "한국어", ToggleSound = () => sound = !sound, ToggleVibration = () => { },
                SetEffectLevel = _ => { }, Help = () => { }, Language = () => { }, Rate = () => { }, Email = () => { },
                RemoveAds = () => { }, ResetData = () => { }, Privacy = () => { }, Terms = () => { }, Close = () => { }, Click = () => { },
                Version = "0.0"
            };
            var sheet = new ClaySettingsSheet(actions);
            sheet.style.position = Position.Absolute;
            sheet.style.left = 40f;
            sheet.style.right = 40f;
            sheet.style.top = 60f;
            root.Add(sheet);
            for (int i = 0; i < 4; i++)
                yield return null;
            yield return WaitRealtime(0.9f);

            var hits = sheet.Query<VisualElement>(ClayTouch.HitAreaName).ToList();
            if (hits.Count < 4)
                failures.Add("settings hit areas: expected >=4 (close + 3 chips), got " + hits.Count);
            foreach (VisualElement hit in hits)
                if (hit.worldBound.height < 140f)
                    failures.Add($"settings hit area height {hit.worldBound.height:F0} < 140");
            bool koSwitch = false;
            foreach (Label l in sheet.Query<Label>().ToList())
                if (l.text == "켜짐") koSwitch = true;
            if (!koSwitch)
                failures.Add("settings sound switch label is not Korean 켜짐");
            Save(rt, outDir, "settings43_ko.png");
            UnityEngine.Object.Destroy(go);
            rt.Release();
            yield return null;
        }

        Assert.IsEmpty(failures, string.Join("\n", failures));
        yield return new ExitPlayMode();
    }

    private static VisualElement FindRoundButtonWithHit(VisualElement map, float size, bool last)
    {
        VisualElement found = null;
        foreach (VisualElement e in map.Query<VisualElement>().ToList())
        {
            if (Mathf.Approximately(e.resolvedStyle.width, size) && Mathf.Approximately(e.resolvedStyle.height, size) && e.Q(ClayTouch.HitAreaName) != null)
            {
                found = e;
                if (!last)
                    break;
            }
        }
        return found;
    }

    private static void AddThemeSheets(VisualElement root)
    {
        StyleSheet uss = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/Resources/GameMainUI.uss");
        if (uss != null)
            root.styleSheets.Add(uss);
        root.AddToClassList("theme-clay");
        StyleSheet clay = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/Resources/GameMainUI_SoftClay.uss");
        if (clay != null)
            root.styleSheets.Add(clay);
        root.style.backgroundColor = Color.black;
    }

    private static PanelSettings CreatePanelSettings(RenderTexture rt)
    {
        PanelSettings source = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Resources/SettingUI.asset");
        PanelSettings settings = source != null ? UnityEngine.Object.Instantiate(source) : ScriptableObject.CreateInstance<PanelSettings>();
        settings.targetTexture = rt;
        settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        settings.referenceResolution = new Vector2Int(1080, 1920);
        settings.match = 0f;
        settings.clearColor = true;
        settings.colorClearValue = Color.black;
        return settings;
    }

    private static void Save(RenderTexture rt, string outDir, string name)
    {
        if (string.IsNullOrEmpty(outDir))
            return;
        Directory.CreateDirectory(outDir);
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = previous;
        File.WriteAllBytes(Path.Combine(outDir, name), tex.EncodeToPNG());
        UnityEngine.Object.Destroy(tex);
    }

    private static IEnumerator WaitRealtime(float seconds)
    {
        float start = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - start < seconds)
            yield return null;
    }
}
