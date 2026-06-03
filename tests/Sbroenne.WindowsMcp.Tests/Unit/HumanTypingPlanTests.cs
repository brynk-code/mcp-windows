using Sbroenne.WindowsMcp.Assessment;

namespace Sbroenne.WindowsMcp.Tests.Unit;

public sealed class HumanTypingPlanTests
{
    [Fact]
    public void RuntimeSettings_LoadsCopiedTypingSettingsFile()
    {
        var settings = HumanTypingRuntimeSettings.Load();

        Assert.EndsWith("typing-runtime-settings.json", settings.SourcePath, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(80, settings.GetTargetWordsPerMinute());
        Assert.Equal(60, settings.GetMinimumWordsPerMinute());
        Assert.Equal(65, settings.GetTargetEffectiveWordsPerMinute());
        Assert.Equal(82, settings.ShortAnswerWordsPerMinute);
        Assert.Equal(80, settings.ParagraphResponseWordsPerMinute);
        Assert.Equal(78, settings.EssayWordsPerMinute);
        Assert.Equal(68, settings.CitationWordsPerMinute);
        Assert.True(settings.AllowThinkingPauses);
        Assert.Equal("auto", settings.CompositionMode);
        Assert.Equal("auto", settings.AssignmentType);
        Assert.Equal("general", settings.Subject);
        Assert.Equal("normal", settings.PauseIntensity);
        Assert.True(settings.AllowRareWordBoundaryPause);
        Assert.True(settings.PauseBeforeQuotes);
        Assert.True(settings.PauseAfterCitation);
        Assert.True(settings.PauseBeforeNewParagraph);
        Assert.True(settings.PauseAfterHeading);
        Assert.Equal(0.18, settings.Burstiness);
        Assert.Contains("duplicate_key", settings.TypoStyles ?? []);
        Assert.False(settings.DryRunPlanOnly);
        Assert.True(settings.CancelOnFocusLoss);
    }

    [Fact]
    public void Build_WithoutThinkingPauses_AveragesTargetWpmBeforeThinking()
    {
        var text = string.Concat(Enumerable.Repeat("asdf jkl ", 20));

        var plan = HumanTypingPlanBuilder.Build(
            text,
            new HumanTypingProfile
            {
                AllowTypos = false,
                RandomSeed = 4
            });

        Assert.InRange(plan.PreThinkingWordsPerMinute, 74, 88);
        Assert.Equal(plan.CharactersRequested, plan.CharactersInserted);
        Assert.All(plan.Steps.Where(step => step.Kind == TypingPlanStepKind.Insert), step => Assert.Equal(1, step.Text?.Length));
    }

    [Fact]
    public void Build_WithThinkingPauses_LowersEffectiveWpm()
    {
        var text = string.Concat(Enumerable.Repeat(
            "This explanation contains substantial clauses and deliberate sentence endings. It keeps going for enough words to matter.\n\n",
            8));

        var plan = HumanTypingPlanBuilder.Build(
            text,
            new HumanTypingProfile
            {
                AllowTypos = false,
                CompositionMode = HumanTypingCompositionMode.Essay,
                RandomSeed = 12
            });

        Assert.True(plan.ThinkingPauseCount > 0);
        Assert.True(plan.EffectiveWordsPerMinute < plan.PreThinkingWordsPerMinute);
    }

    [Fact]
    public void Build_EssayMode_ParagraphPausesAreStrongerThanSentencePauses()
    {
        var text = string.Concat(Enumerable.Repeat(
            "A researched paragraph makes one claim about the source and then ends carefully. It prepares for the next source.\n\n",
            30));

        var plan = HumanTypingPlanBuilder.Build(
            text,
            new HumanTypingProfile
            {
                AllowTypos = false,
                CompositionMode = HumanTypingCompositionMode.Essay,
                RandomSeed = 123
            });

        var paragraphPauses = plan.Steps
            .Where(step => step.Note?.Contains("paragraph", StringComparison.Ordinal) == true)
            .Select(step => step.DelayBeforeMs)
            .ToArray();
        var sentencePauses = plan.Steps
            .Where(step => step.Note?.Contains("sentence", StringComparison.Ordinal) == true)
            .Select(step => step.DelayBeforeMs)
            .ToArray();

        Assert.NotEmpty(paragraphPauses);
        Assert.NotEmpty(sentencePauses);
        Assert.True(paragraphPauses.Length > sentencePauses.Length);
        Assert.True(paragraphPauses.Average() > sentencePauses.Average());
    }

    [Fact]
    public void Build_LongPausesOnlyOccurAtTextBoundaries()
    {
        var text = string.Concat(Enumerable.Repeat(
            "Complex terminology and transitional thinking can slow a writer. The next idea should still wait for a boundary.\n\n",
            20));

        var plan = HumanTypingPlanBuilder.Build(
            text,
            new HumanTypingProfile
            {
                AllowTypos = false,
                CompositionMode = HumanTypingCompositionMode.Essay,
                RandomSeed = 42
            });

        var typed = string.Empty;
        foreach (var step in plan.Steps)
        {
            if (step.Kind == TypingPlanStepKind.Insert)
            {
                typed += step.Text;
                continue;
            }

            if (step.Kind == TypingPlanStepKind.ThinkingPause)
            {
                Assert.NotEmpty(typed);
                var last = typed[^1];
                Assert.True(
                    char.IsWhiteSpace(last) || ".!?\"')]}".Contains(last, StringComparison.Ordinal),
                    $"Pause occurred after non-boundary character '{last}'.");
            }
        }
    }

    [Fact]
    public void Build_ShortAnswerMode_DoesNotCreateEssayLengthOutliers()
    {
        var text = string.Concat(Enumerable.Repeat(
            "This short answer explains one point. It remains concise.\n\n",
            20));

        var plan = HumanTypingPlanBuilder.Build(
            text,
            new HumanTypingProfile
            {
                AllowTypos = false,
                CompositionMode = HumanTypingCompositionMode.ShortAnswer,
                RandomSeed = 99
            });

        Assert.All(
            plan.Steps.Where(step => step.Kind == TypingPlanStepKind.ThinkingPause),
            step => Assert.InRange(step.DelayBeforeMs, 0, 7_000));
    }

    [Fact]
    public void Build_DefaultParagraphResponse_LandsNearSixtyFiveEffectiveWpm()
    {
        const string text = "This runtime test uses a short essay-shaped response to check the new composition pacing. The first paragraph has multiple sentence endings, so any longer thinking pause should wait for a sentence boundary rather than appearing inside a word.\n\nThe second paragraph gives the planner a stronger paragraph boundary to work with. If the random model is behaving correctly, the typed result should finish at a human pace, preserve every character, and keep cancellation tied to the Notepad window.";

        var plan = HumanTypingPlanBuilder.Build(
            text,
            new HumanTypingProfile
            {
                AllowTypos = false,
                RandomSeed = 12
            });

        Assert.Equal(nameof(HumanTypingCompositionMode.ParagraphResponse), plan.CompositionPauseMode);
        Assert.InRange(plan.PreThinkingWordsPerMinute, 74, 88);
        Assert.InRange(plan.EffectiveWordsPerMinute, 60, 70);
    }

    [Fact]
    public void Build_WithEffectiveWpmTarget_ScalesMotorTiming()
    {
        var text = string.Concat(Enumerable.Repeat("steady typing sample ", 25));

        var plan = HumanTypingPlanBuilder.Build(
            text,
            new HumanTypingProfile
            {
                AllowTypos = false,
                AllowThinkingPauses = false,
                TargetWordsPerMinute = 80,
                TargetEffectiveWordsPerMinute = 65,
                RandomSeed = 8
            });

        Assert.InRange(plan.EffectiveWordsPerMinute, 63, 67);
        Assert.Equal(0, plan.ThinkingPauseCount);
    }

    [Fact]
    public void Build_AutoAnnotatedBibliography_UsesEssaySourcePauses()
    {
        var text = string.Concat(Enumerable.Repeat(
            "Annotated bibliography entry discusses one source in context (Johnson, 2021). The analysis connects the citation to the claim.\n\n",
            5));

        var plan = HumanTypingPlanBuilder.Build(
            text,
            new HumanTypingProfile
            {
                AllowTypos = false,
                SentencePauseProbability = 1,
                ParagraphPauseProbability = 1,
                SourcePauseProbability = 1,
                RandomSeed = 24
            });

        Assert.Equal(nameof(HumanTypingCompositionMode.Essay), plan.CompositionPauseMode);
        Assert.Equal(nameof(HumanTypingAssignmentType.AnnotatedBibliography), plan.PacingDecision.AssignmentType);
        Assert.True(plan.PauseSummary.SourcePauses > 0);
    }

    [Fact]
    public void Build_WithDuplicateTypoStyle_UsesDuplicateRepairOrder()
    {
        var plan = HumanTypingPlanBuilder.Build(
            "asdf",
            new HumanTypingProfile
            {
                AllowTypos = true,
                TypoRate = 1,
                TypoStyles = ["duplicate_key"],
                AllowThinkingPauses = false,
                RandomSeed = 123
            });

        Assert.Equal(4, plan.CorrectionEvents.Length);
        Assert.All(plan.CorrectionEvents, correction => Assert.Equal(["correct_char", "duplicate_char", "backspace"], correction.Order));
        for (var i = 0; i < plan.Steps.Length; i += 3)
        {
            Assert.Equal(TypingPlanStepKind.Insert, plan.Steps[i].Kind);
            Assert.True(plan.Steps[i + 1].IsTypo);
            Assert.Equal(TypingPlanStepKind.Backspace, plan.Steps[i + 2].Kind);
        }
    }

    [Fact]
    public void Build_WithMaxSinglePauseSeconds_ClampsThinkingPauses()
    {
        var text = string.Concat(Enumerable.Repeat(
            "A paragraph with a source signal (2021) ends here. It forces boundary pauses for this test.\n\n",
            4));

        var plan = HumanTypingPlanBuilder.Build(
            text,
            new HumanTypingProfile
            {
                AllowTypos = false,
                CompositionMode = HumanTypingCompositionMode.Essay,
                SentencePauseProbability = 1,
                ParagraphPauseProbability = 1,
                SourcePauseProbability = 1,
                MaxSinglePauseSeconds = 2,
                RandomSeed = 45
            });

        Assert.Contains(plan.Steps, step => step.Kind == TypingPlanStepKind.ThinkingPause);
        Assert.All(
            plan.Steps.Where(step => step.Kind == TypingPlanStepKind.ThinkingPause),
            step => Assert.InRange(step.DelayBeforeMs, 0, 2_000));
        Assert.InRange(plan.PauseSummary.LongestPauseMs, 1, 2_000);
    }

    [Fact]
    public void Build_WithForcedTypos_UsesAdjacentWrongCharBackspaceCorrectOrder()
    {
        var plan = HumanTypingPlanBuilder.Build(
            "asdf",
            new HumanTypingProfile
            {
                AllowTypos = true,
                TypoRate = 1,
                RandomSeed = 123
            });

        Assert.Equal(4, plan.CorrectionEvents.Length);
        foreach (var correction in plan.CorrectionEvents)
        {
            Assert.Equal(["wrong_char", "backspace", "correct_char"], correction.Order);
            Assert.True(QwertyAdjacency.IsAdjacentAlphabeticSubstitution(correction.Intended[0], correction.Wrong[0]));
        }

        for (var i = 0; i < plan.Steps.Length; i += 3)
        {
            Assert.True(plan.Steps[i].IsTypo);
            Assert.Equal(TypingPlanStepKind.Backspace, plan.Steps[i + 1].Kind);
            Assert.Equal(TypingPlanStepKind.Insert, plan.Steps[i + 2].Kind);
        }
    }
}
