using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// 퀄리티 업그레이드 팩 핵심 시스템 단위 테스트:
/// - 특수 타일 BoardGenerator (120판 생성 + TILE_RULES 정밀 검증 + 결정적 시드)
/// - DailyChallengeStore (도장/완벽도장/연속 스트릭/보상 1회 지급/초기화)
/// - ChapterBossStore (20번째 판 판별/첫 클리어 보상 1회 지급/초기화)
/// - VisualTheme (6종 챕터 팔레트, 전용 한글 폰트, 제로 6종 표정 스프라이트)
/// </summary>
public class QualityPackTests
{
    [SetUp]
    public void SetUp()
    {
        SaveSandbox.Begin();
        ChapterBossStore.Clear();
        DailyChallengeStore.Clear();
    }

    [TearDown]
    public void TearDown()
    {
        SaveSandbox.End();
    }

    [Test]
    public void BoardGenerator_WithSpecialTiles_AlwaysVerifiesAndInjectsSpecials()
    {
        var configs = new (string name, BoardGenerator.Settings settings, BoardGenerator.SpecialOptions specials)[]
        {
            ("DailyEasy", BoardGenerator.Settings.Small, BoardGenerator.SpecialOptions.DailyEasy),
            ("DailyMedium", BoardGenerator.Settings.Medium, BoardGenerator.SpecialOptions.DailyMedium),
            ("DailyHard", BoardGenerator.Settings.Large, BoardGenerator.SpecialOptions.DailyHard),
            ("LabStage15", BoardGenerator.Settings.Medium, BoardGenerator.SpecialOptions.ForLabStage(15, 500)),
        };

        var observedTypes = new HashSet<string>();
        foreach (var cfg in configs)
        {
            int withSpecial = 0;
            for (int seed = 1; seed <= 30; seed++)
            {
                BoardGenerator.Result r = BoardGenerator.Generate(cfg.settings, seed * 97 + 13, cfg.specials);
                Assert.IsNotNull(r, $"{cfg.name} seed {seed}: null result");
                Assert.IsTrue(BoardGenerator.Verify(r.stage, r.solution, out string err), $"{cfg.name} seed {seed}: verify failed: {err}");

                bool hasSpecial = false;
                foreach (CellData c in r.stage.cells)
                {
                    if (!string.IsNullOrEmpty(c.type) && c.type != "Normal")
                    {
                        hasSpecial = true;
                        observedTypes.Add(c.type);
                    }
                }
                if (hasSpecial)
                    withSpecial++;
            }
            Assert.Greater(withSpecial, 20, $"{cfg.name}: expected special tiles in most boards, got {withSpecial}/30");
        }

        Assert.IsTrue(observedTypes.Contains("ShortCircuit"), "ShortCircuit never generated");
        Assert.IsTrue(observedTypes.Contains("CrossBlast"), "CrossBlast never generated");
        Assert.IsTrue(observedTypes.Contains("FixedKnot"), "FixedKnot never generated");
        Assert.IsTrue(observedTypes.Contains("TwinLink"), "TwinLink never generated");
        Assert.IsTrue(observedTypes.Contains("BlindCurtain"), "BlindCurtain never generated");
        Assert.IsTrue(observedTypes.Contains("Charge"), "Charge never generated");
    }

    [Test]
    public void DailyChallengeStore_StampsStreakAndMilestones()
    {
        DateTime today = DailyChallengeStore.Today;
        DateTime d1 = today.AddDays(-2);
        DateTime d2 = today.AddDays(-1);
        DateTime d3 = today;

        // 1일차: 초급 클리어 → 도장 찍힘, 스트릭 보상 아직 없음
        Assert.IsTrue(DailyChallengeStore.RecordClear(d1, 0, out int h1, out _, out bool stamp1));
        Assert.IsTrue(stamp1);
        Assert.AreEqual(0, h1);
        Assert.IsTrue(DailyChallengeStore.IsDayStamped(d1));
        Assert.IsFalse(DailyChallengeStore.IsDayPerfect(d1));

        // 2일차: 3단계 모두 클리어 → 완벽 도장
        Assert.IsTrue(DailyChallengeStore.RecordClear(d2, 0, out _, out _, out _));
        Assert.IsTrue(DailyChallengeStore.RecordClear(d2, 1, out _, out _, out _));
        Assert.IsTrue(DailyChallengeStore.RecordClear(d2, 2, out int h2, out _, out bool stamp2));
        Assert.IsFalse(stamp2);
        Assert.AreEqual(0, h2);
        Assert.IsTrue(DailyChallengeStore.IsDayPerfect(d2));

        // 3일차: 3일 연속 달성 → 힌트 +1 보상 1회 지급
        Assert.IsTrue(DailyChallengeStore.RecordClear(d3, 0, out int h3, out int milestone3, out bool stamp3));
        Assert.IsTrue(stamp3);
        Assert.AreEqual(3, milestone3);
        Assert.AreEqual(1, h3);
        Assert.AreEqual(3, DailyChallengeStore.GetCurrentStreak(today));

        // 같은 날 다른 티어 클리어 시 3일 마일스톤 중복 지급 없음
        Assert.IsTrue(DailyChallengeStore.RecordClear(d3, 1, out int h3Dup, out _, out _));
        Assert.AreEqual(0, h3Dup);

        // 캐시 날린 뒤 재로드해도 유지
        DailyChallengeStore.ResetCacheForTests();
        Assert.AreEqual(3, DailyChallengeStore.TotalStampedDays);
        Assert.AreEqual(1, DailyChallengeStore.TotalPerfectDays);
        Assert.AreEqual(3, DailyChallengeStore.GetCurrentStreak(today));

        // 시드 보드 결정성 + 검증
        BoardGenerator.Result bA = DailyChallengeStore.BuildBoard(today, 2);
        BoardGenerator.Result bB = DailyChallengeStore.BuildBoard(today, 2);
        Assert.IsNotNull(bA);
        Assert.AreEqual(bA.seed, bB.seed);
        Assert.AreEqual(bA.stage.cells.Length, bB.stage.cells.Length);
        Assert.IsTrue(BoardGenerator.Verify(bA.stage, bA.solution, out string err), err);
    }

    [Test]
    public void ChapterBossStore_IdentifiesBossStagesAndClaimsOnce()
    {
        Assert.IsFalse(ChapterBossStore.IsBossStage(1));
        Assert.IsFalse(ChapterBossStore.IsBossStage(19));
        Assert.IsTrue(ChapterBossStore.IsBossStage(20));
        Assert.IsTrue(ChapterBossStore.IsBossStage(40));
        Assert.IsTrue(ChapterBossStore.IsBossStage(1000));
        Assert.AreEqual(1, ChapterBossStore.ChapterOneBased(20));
        Assert.AreEqual(2, ChapterBossStore.ChapterOneBased(40));

        Assert.IsTrue(ChapterBossStore.TryClaim(1));
        Assert.IsFalse(ChapterBossStore.TryClaim(1));
        Assert.IsTrue(ChapterBossStore.HasClaimed(1));

        ChapterBossStore.ResetCacheForTests();
        Assert.IsTrue(ChapterBossStore.HasClaimed(1));
        Assert.AreEqual(1, ChapterBossStore.ClaimedCount);
    }

    [Test]
    public void VisualTheme_LoadsCustomFontPalettesAndZeroExpressions()
    {
        Assert.IsNotNull(VisualTheme.ClayUiFont, "ClayRoundKR.ttf not loaded");
        Assert.IsNotNull(VisualTheme.ClayUiBoldFont, "ClayRoundKR_Bold.ttf not loaded");
        Assert.IsNotNull(VisualTheme.ClayNumberTmpFont, "ClayNumberTmpFont not created");

        // 챕터별 배경 팔레트가 서로 다른 색을 갖는지 확인
        Color ch0 = VisualTheme.PaletteForChapter(0).Paper;
        Color ch1 = VisualTheme.PaletteForChapter(1).Paper;
        Color ch2 = VisualTheme.PaletteForChapter(2).Paper;
        Color ch3 = VisualTheme.PaletteForChapter(3).Paper;
        Assert.AreNotEqual(ch0, ch1);
        Assert.AreNotEqual(ch1, ch2);
        Assert.AreNotEqual(ch2, ch3);

        // 보스 스테이지 톤 전환 확인
        VisualTheme.SetActiveThemeForStage(20, isBoss: true);
        Assert.IsTrue(VisualTheme.ActiveIsBossStage);
        Assert.AreEqual(VisualTheme.PaletteForChapter(0).BossPaper, VisualTheme.ActivePaper);

        // 제로 6종 표정 스프라이트가 모두 로드되고 Idle과 구별되는지 확인
        Sprite idle = VisualTheme.ZeroFaceSpriteFor(VisualTheme.ZeroExpression.Idle);
        Assert.IsNotNull(idle);
        foreach (VisualTheme.ZeroExpression expr in Enum.GetValues(typeof(VisualTheme.ZeroExpression)))
        {
            Sprite s = VisualTheme.ZeroFaceSpriteFor(expr);
            Assert.IsNotNull(s, $"Missing Zero face sprite for {expr}");
            if (expr != VisualTheme.ZeroExpression.Idle)
                Assert.AreNotSame(idle, s, $"Zero face {expr} fell back to Idle sprite");
        }
    }
}
