using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

/// <summary>
/// 화면 확인용 캡처. 그래픽이 켜진 배치 모드에서 실행해야 한다(-nographics 사용 불가).
///   ZEROSTEP_CAPTURE_DIR : PNG 저장 폴더
///   ZEROSTEP_CAPTURE_STAGES : 보드 캡처할 스테이지 목록(쉼표 구분, 예 "1,52,203")
/// </summary>
public class VisualCaptureTests
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const int CaptureWidth = 1080;
    private const int CaptureHeight = 2340;

    // 캡처가 에디터의 실제 저장을 바꾸거나 지우지 않도록 다른 테스트처럼 저장 내용을 적어 두었다가 되돌린다.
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

    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureIntroFrames()
    {
        string outDir = Environment.GetEnvironmentVariable("ZEROSTEP_CAPTURE_DIR");
        if (string.IsNullOrEmpty(outDir))
            Assert.Ignore("ZEROSTEP_CAPTURE_DIR not set");

        if (!EditorApplication.isPlaying)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
        }

        outDir = Environment.GetEnvironmentVariable("ZEROSTEP_CAPTURE_DIR");
        Directory.CreateDirectory(outDir);
        var rt = new RenderTexture(CaptureWidth, CaptureHeight, 24, RenderTextureFormat.ARGB32);
        PanelSettings panelSettings = CreateCapturePanelSettings(rt);
        var go = new GameObject("IntroCapture");
        var document = go.AddComponent<UIDocument>();
        document.panelSettings = panelSettings;
        yield return null;

        VisualElement root = document.rootVisualElement;
        StyleSheet uss = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/Resources/GameMainUI.uss");
        if (uss != null)
            root.styleSheets.Add(uss);
        root.style.backgroundColor = Color.black;
        VisualElement intro;
        System.Action<float> setTime;
        if (VisualTheme.IsSoftClay)
        {
            root.AddToClassList("theme-clay");
            StyleSheet clayUss = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/Resources/GameMainUI_SoftClay.uss");
            if (clayUss != null)
                root.styleSheets.Add(clayUss);
            var clay = new ClayIntroElement();
            intro = clay;
            setTime = clay.SetTime;
        }
        else
        {
            var neon = new NeonIntroElement();
            intro = neon;
            setTime = neon.SetTime;
        }
        root.Add(intro);

        float[] times = { 0.1f, 0.3f, 0.5f, 0.7f, 0.9f, 1.0f, 1.08f, 1.16f, 1.25f, 1.35f, 1.5f, 1.7f, 1.9f, 2.05f, 2.2f, 2.5f };
        foreach (float t in times)
        {
            setTime(t);
            for (int i = 0; i < 3; i++)
                yield return null;
            SaveRenderTexture(rt, Path.Combine(outDir, $"intro_{Mathf.RoundToInt(t * 100):000}.png"));
        }

        UnityEngine.Object.Destroy(go);
        yield return new ExitPlayMode();
    }

    [UnityTest, Timeout(900000)]
    public IEnumerator CaptureBoards()
    {
        string outDir = Environment.GetEnvironmentVariable("ZEROSTEP_CAPTURE_DIR");
        string stageList = Environment.GetEnvironmentVariable("ZEROSTEP_CAPTURE_STAGES");
        if (string.IsNullOrEmpty(outDir) || string.IsNullOrEmpty(stageList))
            Assert.Ignore("ZEROSTEP_CAPTURE_DIR / ZEROSTEP_CAPTURE_STAGES not set");

        // ZEROSTEP_CAPTURE_FRESH=1: 처음 하는 사람처럼 튜토리얼이 다시 뜨게 게임의 저장 키만 비운다(SaveSandbox가 끝나면 복원).
        if (!EditorApplication.isPlaying && Environment.GetEnvironmentVariable("ZEROSTEP_CAPTURE_FRESH") == "1")
            SaveSandbox.ClearGamePrefs();

        if (!EditorApplication.isPlaying)
        {
            EditorSceneManager.OpenScene(ScenePath);
            yield return new EnterPlayMode();
        }

        outDir = Environment.GetEnvironmentVariable("ZEROSTEP_CAPTURE_DIR");
        stageList = Environment.GetEnvironmentVariable("ZEROSTEP_CAPTURE_STAGES");
        Directory.CreateDirectory(outDir);

        GameManager gm = null;
        float waitStart = Time.realtimeSinceStartup;
        while (gm == null && Time.realtimeSinceStartup - waitStart < 30f)
        {
            gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            yield return null;
        }
        Assert.IsNotNull(gm);
        var ui = UnityEngine.Object.FindFirstObjectByType<GameMainUIController>();
        var uiDocument = ui != null ? ui.GetComponent<UIDocument>() : null;
        Camera cam = Camera.main;

        var worldRt = new RenderTexture(CaptureWidth, CaptureHeight, 24, RenderTextureFormat.ARGB32);
        var uiRt = new RenderTexture(CaptureWidth, CaptureHeight, 24, RenderTextureFormat.ARGB32);
        if (cam != null)
            cam.targetTexture = worldRt;
        if (uiDocument != null && uiDocument.panelSettings != null)
        {
            PanelSettings clone = UnityEngine.Object.Instantiate(uiDocument.panelSettings);
            clone.targetTexture = uiRt;
            clone.clearColor = true;
            clone.colorClearValue = new Color(0f, 0f, 0f, 0f);
            uiDocument.panelSettings = clone;
        }

        // 스플래시가 끝날 때까지 대기
        float splashWait = Time.realtimeSinceStartup;
        while (ui != null && ui.IsSplashActive && Time.realtimeSinceStartup - splashWait < 15f)
            yield return null;

        foreach (string token in stageList.Split(','))
        {
            if (!int.TryParse(token.Trim(), out int stage))
                continue;
            while (gm.AutomationGameOverPlaying)
                yield return null;
            gm.LoadStageImmediateForDebug(stage);
            yield return WaitRealtime(1.2f);
            if (ui != null && ui.IsTutorialPopupOpen)
            {
                yield return WaitRealtime(1.0f);
                CaptureBoth(cam, worldRt, uiRt, outDir, $"stage{stage}_tutorial");
            }
            CloseTutorialIfOpen(ui);
            yield return WaitRealtime(0.6f);
            CaptureBoth(cam, worldRt, uiRt, outDir, $"stage{stage}_start");
            // ZEROSTEP_CAPTURE_MOTION=1: 특수 타일 아이콘 움직임 확인용으로 시간차를 두고 몇 장 더 찍는다.
            if (Environment.GetEnvironmentVariable("ZEROSTEP_CAPTURE_MOTION") == "1")
            {
                for (int k = 0; k < 4; k++)
                {
                    yield return WaitRealtime(0.17f);
                    CaptureBoth(cam, worldRt, uiRt, outDir, $"stage{stage}_motion{k}");
                }
                continue;
            }

            // 힌트 미리보기(경로 화살표)
            if (gm.AutomationHintAvailableNow())
            {
                gm.ShowHintPreview();
                yield return WaitRealtime(0.5f);
                CaptureBoth(cam, worldRt, uiRt, outDir, $"stage{stage}_hint");
                // 제로가 힌트 경로를 걸어가는 중간·끝 모습
                yield return WaitRealtime(0.75f);
                CaptureBoth(cam, worldRt, uiRt, outDir, $"stage{stage}_hint2");
                yield return WaitRealtime(0.7f);
                CaptureBoth(cam, worldRt, uiRt, outDir, $"stage{stage}_hint3");
                yield return WaitRealtime(0.2f);
            }

            // ZEROSTEP_CAPTURE_PORTAL=1: 포탈 판이면 일찍 들어가려다 막히는 모습, 빨려 들어가는 중간, 2페이즈 등장을 찍는다.
            StageData portalData = StageManager.LoadStage(stage);
            if (Environment.GetEnvironmentVariable("ZEROSTEP_CAPTURE_PORTAL") == "1" && portalData != null && portalData.HasPhase2)
            {
                typeof(GameManager).GetMethod("ClearHintPreview", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.Invoke(gm, new object[] { true });
                List<Vector2Int> p1 = StageManager.LoadSolutionMoves(stage, 1);
                Vector2Int portalCell = p1[p1.Count - 1];
                // 일찍 들어가기: 정답을 따라가다 포탈 옆에 처음 닿으면 포탈로 들어가 본다(남은 칸이 있으면 막힌다).
                gm.AutomationBeginDrag();
                for (int i = 0; i < p1.Count - 1; i++)
                {
                    gm.AutomationStep(p1[i].x, p1[i].y);
                    yield return WaitRealtime(0.12f);
                    if (Mathf.Abs(p1[i].x - portalCell.x) + Mathf.Abs(p1[i].y - portalCell.y) == 1 && i < p1.Count - 2)
                    {
                        gm.AutomationStep(portalCell.x, portalCell.y);
                        yield return WaitRealtime(0.25f);
                        CaptureBoth(cam, worldRt, uiRt, outDir, $"stage{stage}_portal_denied");
                        break;
                    }
                }
                gm.AutomationEndDrag();
                gm.LoadStageImmediateForDebug(stage);
                yield return WaitRealtime(1.2f);
                gm.AutomationBeginDrag();
                for (int i = 0; i < p1.Count; i++)
                {
                    gm.AutomationStep(p1[i].x, p1[i].y);
                    yield return WaitRealtime(0.12f);
                    if (i == p1.Count - 2)
                        CaptureBoth(cam, worldRt, uiRt, outDir, $"stage{stage}_portal_open");
                }
                yield return WaitRealtime(0.2f);
                CaptureBoth(cam, worldRt, uiRt, outDir, $"stage{stage}_portal_suck1");
                yield return WaitRealtime(0.25f);
                CaptureBoth(cam, worldRt, uiRt, outDir, $"stage{stage}_portal_suck2");
                // 판 교체(0.6초) 직후: 시작 칸이 포탈 자리에 있고 칸들이 쏟아져 나오는 중
                while (gm.AutomationPortalPhase != 2)
                    yield return null;
                yield return WaitRealtime(0.12f);
                CaptureBoth(cam, worldRt, uiRt, outDir, $"stage{stage}_portal_spill");
                yield return WaitRealtime(0.15f);
                CaptureBoth(cam, worldRt, uiRt, outDir, $"stage{stage}_portal_phase2a");
                yield return WaitRealtime(0.9f);
                CaptureBoth(cam, worldRt, uiRt, outDir, $"stage{stage}_portal_phase2");
                Debug.Log($"[CapturePortal] stage={stage} phase={gm.AutomationPortalPhase}");
                continue;
            }

            // ZEROSTEP_CAPTURE_PLAY=1: 정답을 실제로 그리면서 드래그 중·타일이 터지는 순간·클리어 화면을 찍는다.
            if (Environment.GetEnvironmentVariable("ZEROSTEP_CAPTURE_PLAY") == "1")
            {
                typeof(GameManager).GetMethod("ClearHintPreview", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.Invoke(gm, new object[] { true });
                List<Vector2Int> moves = StageManager.LoadSolutionMoves(stage);
                if (moves != null && moves.Count > 0)
                {
                    // 클리어 때 하트가 다시 채워지는 연출이 보이도록 하트 둘만 남긴 상태에서 시작한다(저장하지 않음).
                    typeof(GameMainUIController).GetMethod("SetHeartCount", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.Invoke(ui, new object[] { 2, false, false });
                    gm.AutomationBeginDrag();
                    // LoadSolutionMoves는 시작 칸을 빼고 이동할 칸만 돌려준다.
                    int mid = Mathf.Max(2, moves.Count / 2);
                    for (int i = 0; i < moves.Count; i++)
                    {
                        float quietStart = Time.realtimeSinceStartup;
                        int quiet = 0;
                        while (quiet < 3 && Time.realtimeSinceStartup - quietStart < 2f)
                        {
                            quiet = gm.AutomationHasPendingMutations ? 0 : quiet + 1;
                            yield return null;
                        }
                        bool stepped = gm.AutomationStep(moves[i].x, moves[i].y);
                        bool cleared = gm.AutomationStageCleared;
                        Debug.Log($"[CapturePlay] stage={stage} step={i + 1}/{moves.Count} to=({moves[i].x},{moves[i].y}) ok={stepped} cleared={cleared} remaining={gm.AutomationTotalRemaining}");
                        if (cleared)
                        {
                            yield return WaitRealtime(0.12f);
                            CaptureBoth(cam, worldRt, uiRt, outDir, $"stage{stage}_clear0");
                            yield return WaitRealtime(0.18f);
                            CaptureBoth(cam, worldRt, uiRt, outDir, $"stage{stage}_clear1");
                            yield return WaitRealtime(0.15f);
                            CaptureBoth(cam, worldRt, uiRt, outDir, $"stage{stage}_clear");
                            yield return WaitRealtime(0.5f);
                            CaptureBoth(cam, worldRt, uiRt, outDir, $"stage{stage}_clear2");
                            break;
                        }
                        if (i == 2)
                        {
                            yield return WaitRealtime(0.06f);
                            CaptureBoth(cam, worldRt, uiRt, outDir, $"stage{stage}_pop");
                        }
                        if (i == mid)
                        {
                            yield return WaitRealtime(0.05f);
                            CaptureBoth(cam, worldRt, uiRt, outDir, $"stage{stage}_drag");
                        }
                        yield return WaitRealtime(0.11f);
                    }
                    if (!gm.AutomationStageCleared)
                    {
                        // 마지막 이동 직후 클리어 판정이 한 프레임 늦을 수 있어 잠깐 기다렸다가 찍는다.
                        yield return WaitRealtime(0.45f);
                        CaptureBoth(cam, worldRt, uiRt, outDir, $"stage{stage}_after");
                        yield return WaitRealtime(0.5f);
                        CaptureBoth(cam, worldRt, uiRt, outDir, $"stage{stage}_after2");
                        if (!gm.AutomationStageCleared)
                            gm.AutomationEndDrag();
                    }
                    yield return WaitRealtime(2.5f);
                }
            }
        }

        // ZEROSTEP_CAPTURE_MAP=1: 챕터 지도(일부 판을 깬 상태로 꾸며서 찍는다. 별 기록은 테스트 뒤 러너가 되돌린다)
        if (Environment.GetEnvironmentVariable("ZEROSTEP_CAPTURE_MAP") == "1")
        {
            while (gm.AutomationGameOverPlaying)
                yield return null;
            gm.LoadStageImmediateForDebug(54);
            yield return WaitRealtime(1.0f);
            CloseTutorialIfOpen(ui);
            var random = new System.Random(7);
            for (int s2 = 1; s2 <= 53; s2++)
                StageStarsStore.Record(s2, 1 + random.Next(3), false);
            StageStarsStore.Record(55, 3, true);
            yield return WaitRealtime(0.3f);
            Debug.Log($"[CaptureMap] open={ui.OpenStageMap()} frontier={gm.StageFrontier} current={gm.CurrentStageIndex}");
            yield return WaitRealtime(0.4f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "map_current");
            ui.CloseStageMap();
            gm.LoadStageFromMap(40);
            yield return WaitRealtime(0.8f);
            ui.OpenStageMap();
            yield return WaitRealtime(0.4f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "map_complete");
            ui.CloseStageMap();
            yield return WaitRealtime(0.3f);
        }

        // ZEROSTEP_CAPTURE_LAB=1: 시작 홈 화면, 무한 연구소(기본 판·변주 칩·기억 변주에서 숫자가 가려진 모습), 연구소에서 연 지도
        if (Environment.GetEnvironmentVariable("ZEROSTEP_CAPTURE_LAB") == "1")
        {
            while (gm.AutomationGameOverPlaying)
                yield return null;
            GameManager.AutomationSetLabUnlocked(true);
            ui.ShowHomeScreen(true);
            yield return WaitRealtime(0.5f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "home");
            ui.CloseHomeScreen();

            PlayerPrefs.SetInt("ZeroStep.LabStage", 1);
            gm.StartLab();
            yield return WaitRealtime(0.9f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "lab_start");
            int memoryStage = 0;
            for (int n = 2; n < 400 && memoryStage == 0; n++)
            {
                GameManager.ResolveLabBoardKind(n, out GameManager.LabVariant variant, out _);
                if (variant == GameManager.LabVariant.Memory)
                    memoryStage = n;
            }
            gm.LoadStageFromMap(gm.CurrentStageIndex);
            yield return WaitRealtime(0.6f);
            PlayerPrefs.SetInt("ZeroStep.LabStage", memoryStage);
            gm.StartLab();
            yield return WaitRealtime(1.0f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "lab_memory_shown");
            yield return WaitRealtime(3.2f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "lab_memory_hidden");
            ui.OpenStageMap();
            yield return WaitRealtime(0.4f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "lab_map");
            ui.CloseStageMap();
            gm.ExitLabToStage();
            yield return WaitRealtime(0.8f);
            // 엔딩 전(잠김) 상태의 지도: 무한 연구소 버튼이 없어야 한다.
            GameManager.AutomationSetLabUnlocked(false);
            ui.OpenStageMap();
            yield return WaitRealtime(0.4f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "map_locked_lab");
            ui.CloseStageMap();
            GameManager.AutomationSetLabUnlocked(null);
        }

        // ZEROSTEP_CAPTURE_SETTINGS=1: 설정 화면(위·아래로 스크롤한 모습, 언어 선택·초기화 확인 창)
        if (Environment.GetEnvironmentVariable("ZEROSTEP_CAPTURE_SETTINGS") == "1")
        {
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(GameMainUIController).GetMethod("ShowSettingPopup", flags)?.Invoke(ui, null);
            yield return WaitRealtime(0.15f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "settings_open");
            yield return WaitRealtime(0.8f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "settings_top");
            var sheet = ui.GetComponent<UnityEngine.UIElements.UIDocument>()?.rootVisualElement.Q<UnityEngine.UIElements.VisualElement>(ClaySettingsSheet.ElementName);
            var scroll = sheet?.Q<UnityEngine.UIElements.ScrollView>();
            if (scroll != null)
            {
                scroll.scrollOffset = new Vector2(0, 5000);
                yield return WaitRealtime(0.3f);
                CaptureBoth(cam, worldRt, uiRt, outDir, "settings_bottom");
            }
            typeof(GameMainUIController).GetMethod("ToggleSoundSwitch", flags)?.Invoke(ui, null);
            typeof(GameMainUIController).GetMethod("BuildClaySettingsSheet", flags)?.Invoke(ui, null);
            yield return WaitRealtime(0.8f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "settings_sound_off");
            typeof(GameMainUIController).GetMethod("ToggleSoundSwitch", flags)?.Invoke(ui, null);
            typeof(GameMainUIController).GetMethod("OpenLanguageSelectionPopup", flags)?.Invoke(ui, null);
            yield return WaitRealtime(0.4f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "settings_language");
            typeof(GameMainUIController).GetMethod("HideLanguageSelectionPopup", flags)?.Invoke(ui, null);
            typeof(GameMainUIController).GetMethod("ShowResetDataConfirmPopup", flags)?.Invoke(ui, null);
            yield return WaitRealtime(0.4f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "settings_reset");
            typeof(GameMainUIController).GetMethod("HideResetDataConfirmPopup", flags)?.Invoke(ui, null);
            typeof(GameMainUIController).GetMethod("HideSettingPopup", flags)?.Invoke(ui, null);
        }

        // ZEROSTEP_CAPTURE_HELP=1: 설정 도움말(이전/다음 내비게이션 포함) 및 주요 타일 애니메이션 단계별 캡처
        if (Environment.GetEnvironmentVariable("ZEROSTEP_CAPTURE_HELP") == "1")
        {
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var openHelp = typeof(GameMainUIController).GetMethod("OpenHelpTutorialFromSettings", flags);
            var nextHelp = typeof(GameMainUIController).GetMethod("ShowNextSettingsTutorial", flags);
            var closeHelp = typeof(GameMainUIController).GetMethod("CloseTutorialPopup", flags);
            var markSeen = typeof(GameMainUIController).GetMethod("MarkTutorialSeenInSettings", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            string[] allIds =
            {
                "basic_stage_1", "tutorial_stage_21_short_circuit", "tutorial_stage_51_cross_blast",
                "tutorial_stage_101_fixed_knot", "tutorial_stage_151_twin_link", "tutorial_stage_201_igniter",
                "tutorial_stage_251_blind_curtain", "tutorial_stage_301_blackout", "tutorial_stage_401_charge",
                "tutorial_stage_451_portal"
            };
            foreach (string id in allIds)
                markSeen?.Invoke(null, new object[] { id });
            gm.LoadStageImmediateForDebug(1);
            yield return WaitRealtime(0.5f);
            closeHelp?.Invoke(ui, null);
            openHelp?.Invoke(ui, null);
            for (int page = 0; page < allIds.Length; page++)
            {
                yield return WaitRealtime(1.8f);
                CaptureBoth(cam, worldRt, uiRt, outDir, $"help_p{page:00}_a");
                yield return WaitRealtime(1.6f);
                CaptureBoth(cam, worldRt, uiRt, outDir, $"help_p{page:00}_b");
                yield return WaitRealtime(1.5f);
                CaptureBoth(cam, worldRt, uiRt, outDir, $"help_p{page:00}_c");
                if (page < allIds.Length - 1)
                    nextHelp?.Invoke(ui, null);
            }
            closeHelp?.Invoke(ui, null);
        }

        // ZEROSTEP_CAPTURE_QUALITY=1: 퀄리티 팩(챕터 팔레트, 보스 스테이지, 지도, 데일리 달력, 도감/트로피, 보스 클리어, 실패 스포트라이트) 시각 캡처
        if (Environment.GetEnvironmentVariable("ZEROSTEP_CAPTURE_QUALITY") == "1")
        {
            gm.AutomationSetFrontier(120);
            StageStarsStore.Clear();
            for (int s = 1; s <= 19; s++)
                StageStarsStore.Record(s, s % 3 == 0 ? 3 : 2, s % 2 == 0);
            DailyChallengeStore.Clear();
            DateTime today = DailyChallengeStore.Today;
            DailyChallengeStore.RecordClear(today.AddDays(-2), 0, out _, out _, out _);
            DailyChallengeStore.RecordClear(today.AddDays(-1), 0, out _, out _, out _);
            DailyChallengeStore.RecordClear(today.AddDays(-1), 1, out _, out _, out _);
            DailyChallengeStore.RecordClear(today.AddDays(-1), 2, out _, out _, out _);
            DailyChallengeStore.RecordClear(today, 0, out _, out _, out _);

            // 1. 챕터 1 보스 (Stage 20) + 챕터 2 (세이지) + 챕터 3 (노을) + 챕터 4 (라벤더)
            int[] paletteStages = { 20, 21, 41, 61 };
            foreach (int st in paletteStages)
            {
                gm.LoadStageImmediateForDebug(st);
                yield return WaitRealtime(0.9f);
                CloseTutorialIfOpen(ui);
                yield return WaitRealtime(0.55f);
                CaptureBoth(cam, worldRt, uiRt, outDir, $"q_stage{st}");
            }

            // 2. 스테이지 지도 (보스 왕관 + 데일리 버튼 + 트로피 버튼 + 연구소 버튼)
            gm.LoadStageImmediateForDebug(20);
            yield return WaitRealtime(0.6f);
            CloseTutorialIfOpen(ui);
            ui.OpenStageMap();
            yield return WaitRealtime(0.45f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "q_stagemap");
            ui.CloseStageMap();
            yield return WaitRealtime(0.25f);

            // 3. 데일리 챌린지 (오늘의 퍼즐 + 월간 도장판)
            ui.OpenDailyChallengeSheet(today);
            yield return WaitRealtime(0.45f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "q_daily");
            ui.CloseDailyChallengeSheet();
            yield return WaitRealtime(0.25f);

            // 4. 도감 & 트로피 (탭 0: 통계·업적 / 탭 1: 타일 도감)
            ui.OpenCollectionSheet(0);
            yield return WaitRealtime(0.45f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "q_collection_stats");
            ui.CloseCollectionSheet();
            yield return WaitRealtime(0.25f);
            ui.OpenCollectionSheet(1);
            yield return WaitRealtime(0.45f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "q_collection_tiles");
            ui.CloseCollectionSheet();
            yield return WaitRealtime(0.25f);

            // 5. 챕터 보스 모자이크 완성 클리어 카드
            ui.ShowStageClearResult(3, true, true, StageChallengeKind.Flawless, true, chapterMosaicNumber: 1, rewardBadgeText: "__boss_hint__");
            yield return WaitRealtime(0.85f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "q_boss_clear");
            typeof(GameMainUIController).GetMethod("DismissClearCard", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.Invoke(ui, null);
            yield return WaitRealtime(0.25f);

            // 6. 실패 원인 스포트라이트 (강제 게임오버 직후 포착)
            gm.LoadStageImmediateForDebug(20);
            yield return WaitRealtime(0.6f);
            CloseTutorialIfOpen(ui);
            gm.AutomationForceGameOver();
            yield return WaitRealtime(0.24f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "q_fail_spotlight");
            float failWait = Time.realtimeSinceStartup;
            while (gm.AutomationGameOverPlaying && Time.realtimeSinceStartup - failWait < 5f)
                yield return null;
        }

        // ZEROSTEP_CAPTURE_FEVER=1: 피버 보드 시작·진행·결과 화면
        if (Environment.GetEnvironmentVariable("ZEROSTEP_CAPTURE_FEVER") == "1")
        {
            while (gm.AutomationGameOverPlaying)
                yield return null;
            gm.AutomationStartFever(10, 7f);
            yield return WaitRealtime(0.25f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "fever_intro");
            yield return WaitRealtime(1.0f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "fever_start");
            yield return WaitRealtime(0.8f);
            List<Vector2Int> feverMoves = gm.AutomationFeverSolution;
            gm.AutomationBeginDrag();
            for (int i = 0; feverMoves != null && i < feverMoves.Count && !gm.AutomationStageCleared; i++)
            {
                gm.AutomationStep(feverMoves[i].x, feverMoves[i].y);
                yield return WaitRealtime(0.07f);
                if (i == feverMoves.Count / 2)
                    CaptureBoth(cam, worldRt, uiRt, outDir, "fever_mid");
            }
            yield return WaitRealtime(0.6f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "fever_next");
            float feverWait = Time.realtimeSinceStartup;
            while (gm.AutomationFeverActive && !gm.AutomationStageCleared && Time.realtimeSinceStartup - feverWait < 12f)
                yield return null;
            yield return WaitRealtime(0.5f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "fever_result");
            yield return WaitRealtime(2.5f);
            CaptureBoth(cam, worldRt, uiRt, outDir, "fever_after");
        }

        if (cam != null)
            cam.targetTexture = null;
        yield return new ExitPlayMode();
    }

    private static void CloseTutorialIfOpen(GameMainUIController ui)
    {
        if (ui == null || !ui.IsTutorialPopupOpen)
            return;
        typeof(GameMainUIController).GetMethod("CloseTutorialPopup", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.Invoke(ui, null);
    }

    private static void CaptureBoth(Camera cam, RenderTexture worldRt, RenderTexture uiRt, string outDir, string name)
    {
        if (cam != null)
            cam.Render();
        SaveRenderTexture(worldRt, Path.Combine(outDir, name + "_world.png"));
        SaveRenderTexture(uiRt, Path.Combine(outDir, name + "_ui.png"));
    }

    private static PanelSettings CreateCapturePanelSettings(RenderTexture rt)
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

    private static void SaveRenderTexture(RenderTexture rt, string path)
    {
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = previous;
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.Destroy(tex);
    }

    private static IEnumerator WaitRealtime(float seconds)
    {
        float start = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - start < seconds)
            yield return null;
    }
}
