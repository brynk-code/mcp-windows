namespace Sbroenne.WindowsMcp.Assessment;

/// <summary>
/// Human typing plan profile.
/// </summary>
public sealed record HumanTypingProfile
{
    /// <summary>Default human target WPM before thinking pauses.</summary>
    public const double DefaultTargetWordsPerMinute = 80;

    /// <summary>Minimum accepted human typing target WPM.</summary>
    public const double MinimumTargetWordsPerMinute = 60;

    /// <summary>Target WPM before thinking pauses.</summary>
    public double TargetWordsPerMinute { get; init; } = DefaultTargetWordsPerMinute;

    /// <summary>Minimum WPM floor applied to all WPM targets.</summary>
    public double MinimumWordsPerMinute { get; init; } = MinimumTargetWordsPerMinute;

    /// <summary>Optional target effective WPM after thinking pauses.</summary>
    public double? TargetEffectiveWordsPerMinute { get; init; }

    /// <summary>Optional short-answer raw WPM override.</summary>
    public double? ShortAnswerWordsPerMinute { get; init; }

    /// <summary>Optional paragraph-response raw WPM override.</summary>
    public double? ParagraphResponseWordsPerMinute { get; init; }

    /// <summary>Optional essay raw WPM override.</summary>
    public double? EssayWordsPerMinute { get; init; }

    /// <summary>Optional citation/source-heavy raw WPM override.</summary>
    public double? CitationWordsPerMinute { get; init; }

    /// <summary>Adjacent-key typo rate per intended character.</summary>
    public double TypoRate { get; init; } = 0.008;

    /// <summary>Whether adjacent-key typo simulation is allowed.</summary>
    public bool AllowTypos { get; init; }

    /// <summary>Enabled typo styles.</summary>
    public string[] TypoStyles { get; init; } = ["adjacent_key"];

    /// <summary>Whether composition-style thinking pauses are allowed.</summary>
    public bool AllowThinkingPauses { get; init; } = true;

    /// <summary>Composition pause mode. Auto infers from text length and structure.</summary>
    public HumanTypingCompositionMode CompositionMode { get; init; } = HumanTypingCompositionMode.Auto;

    /// <summary>Assignment type hint.</summary>
    public HumanTypingAssignmentType AssignmentType { get; init; } = HumanTypingAssignmentType.Auto;

    /// <summary>Subject profile hint.</summary>
    public HumanTypingSubject Subject { get; init; } = HumanTypingSubject.General;

    /// <summary>Overall pause intensity.</summary>
    public HumanTypingPauseIntensity PauseIntensity { get; init; } = HumanTypingPauseIntensity.Normal;

    /// <summary>Optional sentence pause probability override.</summary>
    public double? SentencePauseProbability { get; init; }

    /// <summary>Optional paragraph pause probability override.</summary>
    public double? ParagraphPauseProbability { get; init; }

    /// <summary>Optional source-heavy pause probability override.</summary>
    public double? SourcePauseProbability { get; init; }

    /// <summary>Optional maximum single pause in seconds.</summary>
    public double? MaxSinglePauseSeconds { get; init; }

    /// <summary>Whether rare complete-word boundary pauses are allowed.</summary>
    public bool AllowRareWordBoundaryPause { get; init; } = true;

    /// <summary>Whether quote boundaries get pauses.</summary>
    public bool PauseBeforeQuotes { get; init; }

    /// <summary>Whether citation boundaries get pauses.</summary>
    public bool PauseAfterCitation { get; init; } = true;

    /// <summary>Whether paragraph starts get extra planning pauses.</summary>
    public bool PauseBeforeNewParagraph { get; init; } = true;

    /// <summary>Whether heading boundaries get pauses.</summary>
    public bool PauseAfterHeading { get; init; } = true;

    /// <summary>Whether first characters are typed slightly slower.</summary>
    public bool WarmupCurveEnabled { get; init; } = true;

    /// <summary>Warmup slowdown percent at the start.</summary>
    public double WarmupSlowdownPercent { get; init; } = 8;

    /// <summary>Warmup length in characters.</summary>
    public int WarmupCharacters { get; init; } = 160;

    /// <summary>Whether long text gradually slows.</summary>
    public bool FatigueCurveEnabled { get; init; } = true;

    /// <summary>Maximum fatigue slowdown percent.</summary>
    public double FatigueSlowdownPercent { get; init; } = 6;

    /// <summary>Character index where fatigue starts.</summary>
    public int FatigueStartsAfterCharacters { get; init; } = 1800;

    /// <summary>Amount of short-run speed variation from 0 to 1.</summary>
    public double Burstiness { get; init; } = 0.18;

    /// <summary>Optional deterministic random seed.</summary>
    public int? RandomSeed { get; init; }
}

/// <summary>
/// Complete delayed typing plan.
/// </summary>
public sealed record HumanTypingPlan
{
    /// <summary>Typing plan steps.</summary>
    public required TypingPlanStep[] Steps { get; init; }

    /// <summary>Requested character count.</summary>
    public required int CharactersRequested { get; init; }

    /// <summary>Inserted character count excluding backspaces.</summary>
    public required int CharactersInserted { get; init; }

    /// <summary>Backspace correction count.</summary>
    public required int BackspaceCorrections { get; init; }

    /// <summary>Pre-thinking WPM.</summary>
    public required double PreThinkingWordsPerMinute { get; init; }

    /// <summary>Effective WPM.</summary>
    public required double EffectiveWordsPerMinute { get; init; }

    /// <summary>Thinking pause count.</summary>
    public required int ThinkingPauseCount { get; init; }

    /// <summary>Estimated total duration in milliseconds.</summary>
    public required long EstimatedDurationMs { get; init; }

    /// <summary>Resolved composition pause mode.</summary>
    public required string CompositionPauseMode { get; init; }

    /// <summary>Pause summary.</summary>
    public required TypingPauseSummary PauseSummary { get; init; }

    /// <summary>Pacing decision details.</summary>
    public required TypingPacingDecision PacingDecision { get; init; }

    /// <summary>Correction policy description.</summary>
    public required string CorrectionPolicy { get; init; }

    /// <summary>Correction events.</summary>
    public required CorrectionEvent[] CorrectionEvents { get; init; }

    /// <summary>
    /// Creates a redacted plan that preserves timing but removes typed content.
    /// </summary>
    /// <returns>A redacted plan.</returns>
    public HumanTypingPlan Redacted()
    {
        return this with
        {
            Steps = Steps.Select(step => step.Redacted()).ToArray(),
            CorrectionEvents = CorrectionEvents.Select(item => item.Redacted()).ToArray()
        };
    }
}

/// <summary>
/// A single typing plan step.
/// </summary>
public sealed record TypingPlanStep
{
    /// <summary>Step kind.</summary>
    public required TypingPlanStepKind Kind { get; init; }

    /// <summary>Text unit for insert steps.</summary>
    public string? Text { get; init; }

    /// <summary>Delay before executing this step.</summary>
    public required int DelayBeforeMs { get; init; }

    /// <summary>Whether this insert is an adjacent-key typo.</summary>
    public bool IsTypo { get; init; }

    /// <summary>Optional note.</summary>
    public string? Note { get; init; }

    /// <summary>Creates a redacted copy.</summary>
    /// <returns>A redacted step.</returns>
    public TypingPlanStep Redacted()
    {
        return this with { Text = Kind == TypingPlanStepKind.Insert ? "<redacted>" : Text };
    }
}

/// <summary>
/// Typing plan step kind.
/// </summary>
public enum TypingPlanStepKind
{
    /// <summary>Insert one character.</summary>
    Insert,

    /// <summary>Press backspace once.</summary>
    Backspace,

    /// <summary>Pause without input.</summary>
    ThinkingPause
}

/// <summary>
/// Broad composition context for stochastic thinking pauses.
/// </summary>
public enum HumanTypingCompositionMode
{
    /// <summary>Infer from text length, paragraph count, and source-like signals.</summary>
    Auto,

    /// <summary>Exact or very short text. No composition pauses.</summary>
    ExactOrShort,

    /// <summary>Short answer. Rare, short boundary pauses only.</summary>
    ShortAnswer,

    /// <summary>Paragraph response. Moderate sentence pauses and stronger paragraph pauses.</summary>
    ParagraphResponse,

    /// <summary>Essay, annotated bibliography, or research-heavy prose.</summary>
    Essay
}

/// <summary>
/// Assignment-specific typing profile.
/// </summary>
public enum HumanTypingAssignmentType
{
    /// <summary>Infer from text.</summary>
    Auto,

    /// <summary>General essay.</summary>
    Essay,

    /// <summary>Annotated bibliography.</summary>
    AnnotatedBibliography,

    /// <summary>Discussion post.</summary>
    DiscussionPost,

    /// <summary>Short answer.</summary>
    ShortAnswer,

    /// <summary>Lab response.</summary>
    LabResponse,

    /// <summary>Quiz short-answer response.</summary>
    QuizShortAnswer
}

/// <summary>
/// Subject-specific typing profile.
/// </summary>
public enum HumanTypingSubject
{
    /// <summary>General school writing.</summary>
    General,

    /// <summary>English writing.</summary>
    English,

    /// <summary>History writing.</summary>
    History,

    /// <summary>Science or technical writing.</summary>
    Science,

    /// <summary>Math or accounting work.</summary>
    MathAccounting,

    /// <summary>Business writing.</summary>
    Business
}

/// <summary>
/// Overall pause intensity.
/// </summary>
public enum HumanTypingPauseIntensity
{
    /// <summary>Lower pause frequency and duration.</summary>
    Low,

    /// <summary>Project default pause profile.</summary>
    Normal,

    /// <summary>Higher pause frequency and duration.</summary>
    High
}

/// <summary>
/// Summary of pauses in a generated plan.
/// </summary>
public sealed record TypingPauseSummary
{
    /// <summary>Sentence pause count.</summary>
    public required int SentencePauses { get; init; }

    /// <summary>Paragraph pause count.</summary>
    public required int ParagraphPauses { get; init; }

    /// <summary>Source or citation pause count.</summary>
    public required int SourcePauses { get; init; }

    /// <summary>Hard-word pause count.</summary>
    public required int HardWordPauses { get; init; }

    /// <summary>Rare outlier pause count.</summary>
    public required int OutlierPauses { get; init; }

    /// <summary>Total thinking pause milliseconds.</summary>
    public required long TotalPauseMs { get; init; }

    /// <summary>Longest single pause milliseconds.</summary>
    public required int LongestPauseMs { get; init; }
}

/// <summary>
/// Explanation of pacing decisions used by the generated plan.
/// </summary>
public sealed record TypingPacingDecision
{
    /// <summary>Resolved assignment type.</summary>
    public required string AssignmentType { get; init; }

    /// <summary>Resolved subject profile.</summary>
    public required string Subject { get; init; }

    /// <summary>Resolved pause intensity.</summary>
    public required string PauseIntensity { get; init; }

    /// <summary>Raw WPM target used before effective-WPM scaling.</summary>
    public required double RawTargetWordsPerMinute { get; init; }

    /// <summary>Optional effective WPM target.</summary>
    public double? TargetEffectiveWordsPerMinute { get; init; }

    /// <summary>Human-readable decision signals.</summary>
    public required string[] Signals { get; init; }
}

/// <summary>
/// Adjacent-key typo correction event.
/// </summary>
public sealed record CorrectionEvent
{
    /// <summary>Zero-based intended character index.</summary>
    public required int CharacterIndex { get; init; }

    /// <summary>Intended character.</summary>
    public required string Intended { get; init; }

    /// <summary>Wrong adjacent character.</summary>
    public required string Wrong { get; init; }

    /// <summary>Correction order.</summary>
    public required string[] Order { get; init; }

    /// <summary>Creates a redacted event.</summary>
    /// <returns>A redacted event.</returns>
    public CorrectionEvent Redacted()
    {
        return this with
        {
            Intended = "<redacted>",
            Wrong = "<redacted>",
            Order = [.. Order]
        };
    }
}

/// <summary>
/// Builds human typing plans that average the requested WPM before stochastic thinking pauses.
/// </summary>
public static class HumanTypingPlanBuilder
{
    private const double CharactersPerWord = 5;
    private const int MinimumCharacterDelayMs = 40;

    private enum PauseBoundaryKind
    {
        Sentence,
        Paragraph,
        HardWord,
        RareWord
    }

    private sealed record PauseOpportunity(
        PauseBoundaryKind Kind,
        double Probability,
        int MinimumMs,
        int MaximumMs,
        string Note,
        double OutlierProbability = 0,
        int OutlierMinimumMs = 0,
        int OutlierMaximumMs = 0);

    /// <summary>
    /// Builds a typing plan.
    /// </summary>
    /// <param name="text">Text to type.</param>
    /// <param name="profile">Typing profile.</param>
    /// <returns>A calibrated plan.</returns>
    public static HumanTypingPlan Build(string text, HumanTypingProfile profile)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(profile);

        var random = profile.RandomSeed.HasValue ? new Random(profile.RandomSeed.Value) : Random.Shared;
        var assignmentType = ResolveAssignmentType(text, profile.AssignmentType);
        var compositionMode = ResolveCompositionMode(text, profile.CompositionMode, assignmentType);
        var targetWordsPerMinute = ResolveTargetWordsPerMinute(text, profile, compositionMode);
        var pacingDecision = CreatePacingDecision(text, profile, assignmentType, compositionMode, targetWordsPerMinute);
        var baseDelayMs = 60_000.0 / (targetWordsPerMinute * CharactersPerWord);
        var rawDelays = BuildRawDelays(text, profile);
        var average = rawDelays.Count == 0 ? baseDelayMs : rawDelays.Average();
        var calibration = average <= 0 ? 1.0 : baseDelayMs / average;
        var correctionEvents = new List<CorrectionEvent>();
        var steps = new List<TypingPlanStep>();

        for (var index = 0; index < text.Length; index++)
        {
            var c = text[index];
            var correctedDelay = RandomDelayAround(rawDelays[index] * calibration, random, 0.78, 1.30, MinimumCharacterDelayMs);
            correctedDelay = ApplySpeedCurves(correctedDelay, text.Length, index, profile, random);

            if (TryCreateCorrectionSteps(c, index, correctedDelay, profile, random, out var correctionSteps, out var correctionEvent))
            {
                steps.AddRange(correctionSteps);
                correctionEvents.Add(correctionEvent);
            }
            else
            {
                steps.Add(new TypingPlanStep
                {
                    Kind = TypingPlanStepKind.Insert,
                    Text = c.ToString(),
                    DelayBeforeMs = correctedDelay
                });
            }

            var thinkingPause = CreateThinkingPause(text, index, compositionMode, profile, random);
            if (thinkingPause != null)
            {
                steps.Add(thinkingPause);
            }
        }

        steps = ApplyEffectiveWordsPerMinuteTarget(steps, text, profile);
        var inserted = steps.Count(step => step.Kind == TypingPlanStepKind.Insert);
        var backspaces = steps.Count(step => step.Kind == TypingPlanStepKind.Backspace);
        var motorDelayMs = steps
            .Where(step => step.Kind != TypingPlanStepKind.ThinkingPause)
            .Sum(step => (double)step.DelayBeforeMs);
        var totalDelayMs = steps.Sum(step => (double)step.DelayBeforeMs);
        var requestedWords = text.Length / CharactersPerWord;
        var preThinkingWpm = motorDelayMs <= 0 ? 0 : requestedWords / (motorDelayMs / 60_000.0);
        var effectiveWpm = totalDelayMs <= 0 ? 0 : requestedWords / (totalDelayMs / 60_000.0);
        var correctionPolicy = profile.AllowTypos
            ? "configured_typo_styles_immediate_correction"
            : "typo_simulation_disabled";

        return new HumanTypingPlan
        {
            Steps = [.. steps],
            CharactersRequested = text.Length,
            CharactersInserted = inserted,
            BackspaceCorrections = backspaces,
            PreThinkingWordsPerMinute = Math.Round(preThinkingWpm, 2),
            EffectiveWordsPerMinute = Math.Round(effectiveWpm, 2),
            ThinkingPauseCount = steps.Count(step => step.Kind == TypingPlanStepKind.ThinkingPause),
            EstimatedDurationMs = (long)Math.Round(totalDelayMs, MidpointRounding.AwayFromZero),
            CompositionPauseMode = compositionMode.ToString(),
            PauseSummary = BuildPauseSummary(steps),
            PacingDecision = pacingDecision,
            CorrectionPolicy = correctionPolicy,
            CorrectionEvents = [.. correctionEvents]
        };
    }

    private static List<double> BuildRawDelays(string text, HumanTypingProfile profile)
    {
        var delays = new List<double>(text.Length);
        char? previous = null;

        for (var index = 0; index < text.Length; index++)
        {
            var c = text[index];
            var factor = GetKeyDifficulty(c, text, index, profile);
            if (previous.HasValue)
            {
                factor *= GetTransitionFactor(previous.Value, c);
            }

            delays.Add(218.18 * factor);
            previous = c;
        }

        return delays;
    }

    private static double GetKeyDifficulty(char c, string text, int index, HumanTypingProfile profile)
    {
        var lower = char.ToLowerInvariant(c);
        var factor = 1.0;

        if ("qwertyuiopzxcvbnm".Contains(lower, StringComparison.Ordinal))
        {
            factor *= 1.08;
        }

        if ("qazp".Contains(lower, StringComparison.Ordinal))
        {
            factor *= 1.15;
        }
        else if ("wsxol".Contains(lower, StringComparison.Ordinal))
        {
            factor *= 1.08;
        }

        if (char.IsDigit(c))
        {
            factor *= 1.20;
        }

        if (char.IsPunctuation(c) || char.IsSymbol(c))
        {
            factor *= 1.25;
        }

        if (char.IsUpper(c) || "~!@#$%^&*()_+{}|:\"<>?".Contains(c, StringComparison.Ordinal))
        {
            factor *= 1.15;
        }

        if (IsWithinSourceLikeRegion(text, index))
        {
            factor *= ResolveCitationSlowdown(profile);
        }

        if (IsInsideParenthetical(text, index) || IsNearPageNumber(text, index))
        {
            factor *= 1.08;
        }

        if (IsInsideCommonWord(text, index))
        {
            factor *= 0.94;
        }

        return factor;
    }

    private static double GetTransitionFactor(char previous, char current)
    {
        var previousFinger = GetFinger(previous);
        var currentFinger = GetFinger(current);
        if (previousFinger == 0 || currentFinger == 0)
        {
            return 1.0;
        }

        if (previousFinger == currentFinger)
        {
            return 1.18;
        }

        var previousHand = previousFinger < 0 ? -1 : 1;
        var currentHand = currentFinger < 0 ? -1 : 1;
        return previousHand == currentHand ? 1.06 : 0.94;
    }

    private static int GetFinger(char c)
    {
        var lower = char.ToLowerInvariant(c);
        return lower switch
        {
            'q' or 'a' or 'z' => -5,
            'w' or 's' or 'x' => -4,
            'e' or 'd' or 'c' => -3,
            'r' or 't' or 'f' or 'g' or 'v' or 'b' => -2,
            'y' or 'u' or 'h' or 'j' or 'n' or 'm' => 2,
            'i' or 'k' => 3,
            'o' or 'l' => 4,
            'p' => 5,
            _ => 0
        };
    }

    private static TypingPlanStep? CreateThinkingPause(
        string text,
        int index,
        HumanTypingCompositionMode compositionMode,
        HumanTypingProfile profile,
        Random random)
    {
        if (!profile.AllowThinkingPauses || compositionMode == HumanTypingCompositionMode.ExactOrShort)
        {
            return null;
        }

        var opportunity = GetPauseOpportunity(text, index, compositionMode, profile);
        if (opportunity == null || random.NextDouble() >= opportunity.Probability)
        {
            return null;
        }

        var delayMs = RandomBetween(random, opportunity.MinimumMs, opportunity.MaximumMs);
        var note = opportunity.Note;
        if (opportunity.OutlierProbability > 0 &&
            random.NextDouble() < opportunity.OutlierProbability)
        {
            delayMs = RandomBetween(random, opportunity.OutlierMinimumMs, opportunity.OutlierMaximumMs);
            note += "_outlier";
        }

        delayMs = ApplyPauseIntensity(delayMs, profile.PauseIntensity);
        if (profile.MaxSinglePauseSeconds.HasValue)
        {
            delayMs = Math.Min(delayMs, Math.Max(0, (int)Math.Round(profile.MaxSinglePauseSeconds.Value * 1000, MidpointRounding.AwayFromZero)));
        }

        return new TypingPlanStep
        {
            Kind = TypingPlanStepKind.ThinkingPause,
            DelayBeforeMs = delayMs,
            Note = note
        };
    }

    private static PauseOpportunity? GetPauseOpportunity(
        string text,
        int index,
        HumanTypingCompositionMode compositionMode,
        HumanTypingProfile profile)
    {
        if (profile.PauseBeforeNewParagraph && IsParagraphBreakAt(text, index))
        {
            return CreateParagraphOpportunity(text, index, compositionMode, profile);
        }

        if (profile.PauseAfterHeading &&
            IsHeadingBoundaryAt(text, index) &&
            compositionMode != HumanTypingCompositionMode.ShortAnswer)
        {
            return new PauseOpportunity(PauseBoundaryKind.Paragraph, 0.58, 4_000, 16_000, "heading_boundary_thinking_pause");
        }

        if (profile.PauseBeforeQuotes &&
            IsBeforeQuoteAt(text, index) &&
            compositionMode is HumanTypingCompositionMode.Essay or HumanTypingCompositionMode.ParagraphResponse)
        {
            return new PauseOpportunity(PauseBoundaryKind.Sentence, 0.36, 2_000, 10_000, "quote_boundary_thinking_pause");
        }

        if (profile.PauseAfterCitation &&
            IsCitationBoundaryAt(text, index) &&
            compositionMode == HumanTypingCompositionMode.Essay)
        {
            return new PauseOpportunity(PauseBoundaryKind.Sentence, 0.52, 5_000, 22_000, "citation_boundary_thinking_pause", 0.04, 30_000, 75_000);
        }

        if (IsSentenceBoundaryAt(text, index))
        {
            return CreateSentenceOpportunity(text, index, compositionMode, profile);
        }

        if (IsWordBoundaryAt(text, index))
        {
            var previousWordLength = CountPreviousWordLength(text, index);
            if (previousWordLength >= 10)
            {
                return compositionMode switch
                {
                    HumanTypingCompositionMode.Essay => new PauseOpportunity(PauseBoundaryKind.HardWord, 0.34, 250, 1400, "hard_word_hesitation"),
                    HumanTypingCompositionMode.ParagraphResponse => new PauseOpportunity(PauseBoundaryKind.HardWord, 0.22, 180, 950, "hard_word_hesitation"),
                    HumanTypingCompositionMode.ShortAnswer => new PauseOpportunity(PauseBoundaryKind.HardWord, 0.08, 120, 500, "hard_word_hesitation"),
                    _ => null
                };
            }

            if (profile.AllowRareWordBoundaryPause &&
                compositionMode == HumanTypingCompositionMode.Essay &&
                previousWordLength >= 4 &&
                !IsNearSentenceBoundary(text, index))
            {
                return new PauseOpportunity(PauseBoundaryKind.RareWord, 0.003, 8_000, 25_000, "rare_word_boundary_thinking_pause");
            }
        }

        return null;
    }

    private static PauseOpportunity? CreateParagraphOpportunity(
        string text,
        int index,
        HumanTypingCompositionMode compositionMode,
        HumanTypingProfile profile)
    {
        var sourceHeavy = HasNearbySourceSignal(text, index);
        var opportunity = compositionMode switch
        {
            HumanTypingCompositionMode.Essay when sourceHeavy =>
                new PauseOpportunity(PauseBoundaryKind.Paragraph, 0.86, 20_000, 90_000, "source_heavy_paragraph_boundary_thinking_pause", 0.10, 90_000, 120_000),
            HumanTypingCompositionMode.Essay =>
                new PauseOpportunity(PauseBoundaryKind.Paragraph, 0.78, 10_000, 45_000, "paragraph_boundary_thinking_pause", 0.04, 90_000, 120_000),
            HumanTypingCompositionMode.ParagraphResponse =>
                new PauseOpportunity(PauseBoundaryKind.Paragraph, 0.66, 6_000, 22_000, "paragraph_boundary_thinking_pause", 0.03, 25_000, 45_000),
            HumanTypingCompositionMode.ShortAnswer =>
                new PauseOpportunity(PauseBoundaryKind.Paragraph, 0.24, 1_500, 7_000, "short_answer_paragraph_boundary_pause"),
            _ => null
        };
        return ApplyPauseProbabilityOverrides(opportunity, profile, sourceHeavy, isParagraph: true);
    }

    private static PauseOpportunity? CreateSentenceOpportunity(
        string text,
        int index,
        HumanTypingCompositionMode compositionMode,
        HumanTypingProfile profile)
    {
        var sourceHeavy = HasNearbySourceSignal(text, index);
        var opportunity = compositionMode switch
        {
            HumanTypingCompositionMode.Essay when sourceHeavy =>
                new PauseOpportunity(PauseBoundaryKind.Sentence, 0.42, 5_000, 25_000, "source_heavy_sentence_boundary_thinking_pause", 0.03, 45_000, 90_000),
            HumanTypingCompositionMode.Essay =>
                new PauseOpportunity(PauseBoundaryKind.Sentence, 0.28, 1_500, 8_000, "sentence_boundary_thinking_pause", 0.01, 30_000, 60_000),
            HumanTypingCompositionMode.ParagraphResponse =>
                new PauseOpportunity(PauseBoundaryKind.Sentence, 0.18, 1_000, 5_000, "sentence_boundary_thinking_pause"),
            HumanTypingCompositionMode.ShortAnswer =>
                new PauseOpportunity(PauseBoundaryKind.Sentence, 0.05, 500, 2_500, "short_answer_sentence_boundary_pause"),
            _ => null
        };
        return ApplyPauseProbabilityOverrides(opportunity, profile, sourceHeavy, isParagraph: false);
    }

    private static int CountPreviousWordLength(string text, int whitespaceIndex)
    {
        var count = 0;
        for (var i = whitespaceIndex - 1; i >= 0 && char.IsLetter(text[i]); i--)
        {
            count++;
        }

        return count;
    }

    private static HumanTypingAssignmentType ResolveAssignmentType(string text, HumanTypingAssignmentType requested)
    {
        if (requested != HumanTypingAssignmentType.Auto)
        {
            return requested;
        }

        var wordCount = CountWords(text);
        var paragraphBreaks = CountParagraphBreaks(text);
        var sourceSignals = HasAnySourceSignal(text);
        if (text.Contains("annotated bibliography", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("bibliography", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("works cited", StringComparison.OrdinalIgnoreCase) ||
            (sourceSignals && paragraphBreaks >= 3))
        {
            return HumanTypingAssignmentType.AnnotatedBibliography;
        }

        if (text.Contains("discussion post", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("classmate", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("respond to", StringComparison.OrdinalIgnoreCase))
        {
            return HumanTypingAssignmentType.DiscussionPost;
        }

        if (text.Contains("hypothesis", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("experiment", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("lab", StringComparison.OrdinalIgnoreCase))
        {
            return HumanTypingAssignmentType.LabResponse;
        }

        if (wordCount < 70 && paragraphBreaks == 0)
        {
            return HumanTypingAssignmentType.ShortAnswer;
        }

        return wordCount >= 180 || paragraphBreaks >= 2 || sourceSignals
            ? HumanTypingAssignmentType.Essay
            : HumanTypingAssignmentType.DiscussionPost;
    }

    private static HumanTypingCompositionMode ResolveCompositionMode(
        string text,
        HumanTypingCompositionMode requested,
        HumanTypingAssignmentType assignmentType)
    {
        if (requested != HumanTypingCompositionMode.Auto)
        {
            return requested;
        }

        var wordCount = CountWords(text);
        var paragraphBreaks = CountParagraphBreaks(text);
        if (assignmentType == HumanTypingAssignmentType.QuizShortAnswer)
        {
            return wordCount < 12 ? HumanTypingCompositionMode.ExactOrShort : HumanTypingCompositionMode.ShortAnswer;
        }

        if (assignmentType == HumanTypingAssignmentType.ShortAnswer)
        {
            return wordCount < 12 || text.Length < 80
                ? HumanTypingCompositionMode.ExactOrShort
                : HumanTypingCompositionMode.ShortAnswer;
        }

        if (assignmentType is HumanTypingAssignmentType.Essay or HumanTypingAssignmentType.AnnotatedBibliography)
        {
            return HumanTypingCompositionMode.Essay;
        }

        if (assignmentType is HumanTypingAssignmentType.DiscussionPost or HumanTypingAssignmentType.LabResponse)
        {
            return wordCount >= 250 || paragraphBreaks >= 2 || HasAnySourceSignal(text)
                ? HumanTypingCompositionMode.Essay
                : HumanTypingCompositionMode.ParagraphResponse;
        }

        if (wordCount < 12 || text.Length < 80)
        {
            return HumanTypingCompositionMode.ExactOrShort;
        }

        if (wordCount < 70 && paragraphBreaks == 0)
        {
            return HumanTypingCompositionMode.ShortAnswer;
        }

        if (wordCount >= 250 || paragraphBreaks >= 2 || HasAnySourceSignal(text))
        {
            return HumanTypingCompositionMode.Essay;
        }

        return HumanTypingCompositionMode.ParagraphResponse;
    }

    private static double ResolveTargetWordsPerMinute(
        string text,
        HumanTypingProfile profile,
        HumanTypingCompositionMode compositionMode)
    {
        var target = profile.TargetWordsPerMinute;
        if (HasAnySourceSignal(text) && profile.CitationWordsPerMinute.HasValue)
        {
            target = profile.CitationWordsPerMinute.Value;
        }
        else
        {
            target = compositionMode switch
            {
                HumanTypingCompositionMode.ShortAnswer when profile.ShortAnswerWordsPerMinute.HasValue =>
                    profile.ShortAnswerWordsPerMinute.Value,
                HumanTypingCompositionMode.ParagraphResponse when profile.ParagraphResponseWordsPerMinute.HasValue =>
                    profile.ParagraphResponseWordsPerMinute.Value,
                HumanTypingCompositionMode.Essay when profile.EssayWordsPerMinute.HasValue =>
                    profile.EssayWordsPerMinute.Value,
                _ => target
            };
        }

        target *= profile.Subject switch
        {
            HumanTypingSubject.English => 0.98,
            HumanTypingSubject.History => 0.96,
            HumanTypingSubject.Science => 0.94,
            HumanTypingSubject.MathAccounting => 0.90,
            HumanTypingSubject.Business => 1.00,
            _ => 1.00
        };

        return Math.Max(Math.Max(1, profile.MinimumWordsPerMinute), target);
    }

    private static TypingPacingDecision CreatePacingDecision(
        string text,
        HumanTypingProfile profile,
        HumanTypingAssignmentType assignmentType,
        HumanTypingCompositionMode compositionMode,
        double targetWordsPerMinute)
    {
        var signals = new List<string>
        {
            $"assignment:{assignmentType}",
            $"composition:{compositionMode}",
            $"word_count:{CountWords(text)}",
            $"paragraph_breaks:{CountParagraphBreaks(text)}"
        };

        if (HasAnySourceSignal(text))
        {
            signals.Add("source_signals:true");
        }

        if (profile.TargetEffectiveWordsPerMinute.HasValue)
        {
            signals.Add($"target_effective_wpm:{Math.Round(profile.TargetEffectiveWordsPerMinute.Value, 2)}");
        }

        if (profile.CitationWordsPerMinute.HasValue)
        {
            signals.Add($"citation_wpm:{Math.Round(profile.CitationWordsPerMinute.Value, 2)}");
        }

        return new TypingPacingDecision
        {
            AssignmentType = assignmentType.ToString(),
            Subject = profile.Subject.ToString(),
            PauseIntensity = profile.PauseIntensity.ToString(),
            RawTargetWordsPerMinute = Math.Round(targetWordsPerMinute, 2),
            TargetEffectiveWordsPerMinute = profile.TargetEffectiveWordsPerMinute,
            Signals = [.. signals]
        };
    }

    private static int ApplySpeedCurves(
        int delayMs,
        int textLength,
        int index,
        HumanTypingProfile profile,
        Random random)
    {
        var multiplier = 1.0;
        if (profile.WarmupCurveEnabled && profile.WarmupCharacters > 0 && index < profile.WarmupCharacters)
        {
            var remaining = 1.0 - (index / (double)profile.WarmupCharacters);
            multiplier *= 1.0 + (Math.Max(0, profile.WarmupSlowdownPercent) / 100.0 * remaining);
        }

        if (profile.FatigueCurveEnabled &&
            profile.FatigueStartsAfterCharacters >= 0 &&
            index > profile.FatigueStartsAfterCharacters)
        {
            var span = Math.Max(1, textLength - profile.FatigueStartsAfterCharacters);
            var progress = Math.Clamp((index - profile.FatigueStartsAfterCharacters) / (double)span, 0, 1);
            multiplier *= 1.0 + (Math.Max(0, profile.FatigueSlowdownPercent) / 100.0 * progress);
        }

        var burstiness = Math.Clamp(profile.Burstiness, 0, 1);
        if (burstiness > 0)
        {
            multiplier *= 1.0 + ((random.NextDouble() * 2.0) - 1.0) * burstiness * 0.25;
        }

        return Math.Max(MinimumCharacterDelayMs, (int)Math.Round(delayMs * multiplier, MidpointRounding.AwayFromZero));
    }

    private static bool TryCreateCorrectionSteps(
        char c,
        int index,
        int correctedDelay,
        HumanTypingProfile profile,
        Random random,
        out TypingPlanStep[] correctionSteps,
        out CorrectionEvent correctionEvent)
    {
        correctionSteps = [];
        correctionEvent = new CorrectionEvent
        {
            CharacterIndex = index,
            Intended = c.ToString(),
            Wrong = string.Empty,
            Order = []
        };

        if (!profile.AllowTypos ||
            !char.IsAsciiLetter(c) ||
            random.NextDouble() >= profile.TypoRate)
        {
            return false;
        }

        var styles = GetEnabledTypoStyles(profile, c);
        if (styles.Length == 0)
        {
            return false;
        }

        var style = styles[random.Next(styles.Length)];
        switch (style)
        {
            case "duplicate_key":
                correctionSteps =
                [
                    new TypingPlanStep
                    {
                        Kind = TypingPlanStepKind.Insert,
                        Text = c.ToString(),
                        DelayBeforeMs = correctedDelay
                    },
                    new TypingPlanStep
                    {
                        Kind = TypingPlanStepKind.Insert,
                        Text = c.ToString(),
                        DelayBeforeMs = RandomBetween(random, 75, 220),
                        IsTypo = true
                    },
                    new TypingPlanStep
                    {
                        Kind = TypingPlanStepKind.Backspace,
                        DelayBeforeMs = RandomBetween(random, 120, 420)
                    }
                ];
                correctionEvent = correctionEvent with
                {
                    Wrong = c.ToString(),
                    Order = ["correct_char", "duplicate_char", "backspace"]
                };
                return true;

            case "capitalization":
                var wrongCase = char.IsUpper(c) ? char.ToLowerInvariant(c) : char.ToUpperInvariant(c);
                correctionSteps =
                [
                    new TypingPlanStep
                    {
                        Kind = TypingPlanStepKind.Insert,
                        Text = wrongCase.ToString(),
                        DelayBeforeMs = correctedDelay,
                        IsTypo = true
                    },
                    new TypingPlanStep
                    {
                        Kind = TypingPlanStepKind.Backspace,
                        DelayBeforeMs = RandomBetween(random, 180, 520)
                    },
                    new TypingPlanStep
                    {
                        Kind = TypingPlanStepKind.Insert,
                        Text = c.ToString(),
                        DelayBeforeMs = RandomBetween(random, 80, 260)
                    }
                ];
                correctionEvent = correctionEvent with
                {
                    Wrong = wrongCase.ToString(),
                    Order = ["wrong_case_char", "backspace", "correct_char"]
                };
                return true;

            case "omission":
                correctionSteps =
                [
                    new TypingPlanStep
                    {
                        Kind = TypingPlanStepKind.ThinkingPause,
                        DelayBeforeMs = RandomBetween(random, 220, 900),
                        Note = "omission_repair_pause"
                    },
                    new TypingPlanStep
                    {
                        Kind = TypingPlanStepKind.Insert,
                        Text = c.ToString(),
                        DelayBeforeMs = correctedDelay
                    }
                ];
                correctionEvent = correctionEvent with
                {
                    Wrong = "<omitted>",
                    Order = ["omission_pause", "correct_char"]
                };
                return true;

            default:
                var wrong = PreserveCase(c, PickAdjacent(c, random));
                correctionSteps =
                [
                    new TypingPlanStep
                    {
                        Kind = TypingPlanStepKind.Insert,
                        Text = wrong.ToString(),
                        DelayBeforeMs = correctedDelay,
                        IsTypo = true
                    },
                    new TypingPlanStep
                    {
                        Kind = TypingPlanStepKind.Backspace,
                        DelayBeforeMs = RandomBetween(random, 120, 420)
                    },
                    new TypingPlanStep
                    {
                        Kind = TypingPlanStepKind.Insert,
                        Text = c.ToString(),
                        DelayBeforeMs = RandomBetween(random, 70, 260)
                    }
                ];
                correctionEvent = correctionEvent with
                {
                    Wrong = wrong.ToString(),
                    Order = ["wrong_char", "backspace", "correct_char"]
                };
                return true;
        }
    }

    private static string[] GetEnabledTypoStyles(HumanTypingProfile profile, char c)
    {
        string[] requested = profile.TypoStyles.Length == 0 ? ["adjacent_key"] : profile.TypoStyles;
        return requested
            .Select(NormalizeTypoStyle)
            .Where(style => style switch
            {
                "adjacent_key" => QwertyAdjacency.GetAdjacentLetters(c).Count > 0,
                "duplicate_key" => true,
                "capitalization" => char.IsLetter(c),
                "omission" => true,
                _ => false
            })
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    private static string NormalizeTypoStyle(string? style)
    {
        var normalized = (style ?? string.Empty)
            .Trim()
            .Replace("-", "_", StringComparison.Ordinal)
            .ToLowerInvariant();
        return normalized switch
        {
            "adjacent" or "adjacentkey" or "nearby_key" => "adjacent_key",
            "duplicate" or "double_key" => "duplicate_key",
            "case" or "wrong_case" => "capitalization",
            "skip" or "missed_key" => "omission",
            _ => normalized
        };
    }

    private static List<TypingPlanStep> ApplyEffectiveWordsPerMinuteTarget(
        List<TypingPlanStep> steps,
        string text,
        HumanTypingProfile profile)
    {
        if (!profile.TargetEffectiveWordsPerMinute.HasValue || profile.TargetEffectiveWordsPerMinute.Value <= 0)
        {
            return steps;
        }

        var requestedWords = text.Length / CharactersPerWord;
        if (requestedWords <= 0)
        {
            return steps;
        }

        var targetTotalMs = requestedWords / profile.TargetEffectiveWordsPerMinute.Value * 60_000.0;
        var pauseMs = steps
            .Where(step => step.Kind == TypingPlanStepKind.ThinkingPause)
            .Sum(step => (double)step.DelayBeforeMs);
        var motorMs = steps
            .Where(step => step.Kind != TypingPlanStepKind.ThinkingPause)
            .Sum(step => (double)step.DelayBeforeMs);
        var targetMotorMs = targetTotalMs - pauseMs;
        if (motorMs <= 0 || targetMotorMs <= MinimumCharacterDelayMs)
        {
            return steps;
        }

        var scale = targetMotorMs / motorMs;
        return steps
            .Select(step => step.Kind == TypingPlanStepKind.ThinkingPause
                ? step
                : step with { DelayBeforeMs = ScaleMotorDelay(step.DelayBeforeMs, scale, step.Kind) })
            .ToList();
    }

    private static int ScaleMotorDelay(int delayMs, double scale, TypingPlanStepKind kind)
    {
        var minimum = kind == TypingPlanStepKind.Backspace ? 60 : MinimumCharacterDelayMs;
        return Math.Max(minimum, (int)Math.Round(delayMs * scale, MidpointRounding.AwayFromZero));
    }

    private static TypingPauseSummary BuildPauseSummary(IReadOnlyCollection<TypingPlanStep> steps)
    {
        var thinkingPauses = steps
            .Where(step => step.Kind == TypingPlanStepKind.ThinkingPause)
            .ToArray();
        return new TypingPauseSummary
        {
            SentencePauses = thinkingPauses.Count(step => step.Note?.Contains("sentence", StringComparison.Ordinal) == true),
            ParagraphPauses = thinkingPauses.Count(step =>
                step.Note?.Contains("paragraph", StringComparison.Ordinal) == true ||
                step.Note?.Contains("heading", StringComparison.Ordinal) == true),
            SourcePauses = thinkingPauses.Count(step =>
                step.Note?.Contains("source", StringComparison.Ordinal) == true ||
                step.Note?.Contains("citation", StringComparison.Ordinal) == true),
            HardWordPauses = thinkingPauses.Count(step => step.Note?.Contains("hard_word", StringComparison.Ordinal) == true),
            OutlierPauses = thinkingPauses.Count(step => step.Note?.Contains("outlier", StringComparison.Ordinal) == true),
            TotalPauseMs = thinkingPauses.Sum(step => (long)step.DelayBeforeMs),
            LongestPauseMs = thinkingPauses.Length == 0 ? 0 : thinkingPauses.Max(step => step.DelayBeforeMs)
        };
    }

    private static int ApplyPauseIntensity(int delayMs, HumanTypingPauseIntensity intensity)
    {
        var factor = intensity switch
        {
            HumanTypingPauseIntensity.Low => 0.75,
            HumanTypingPauseIntensity.High => 1.25,
            _ => 1.0
        };
        return Math.Max(0, (int)Math.Round(delayMs * factor, MidpointRounding.AwayFromZero));
    }

    private static PauseOpportunity? ApplyPauseProbabilityOverrides(
        PauseOpportunity? opportunity,
        HumanTypingProfile profile,
        bool sourceHeavy,
        bool isParagraph)
    {
        if (opportunity == null)
        {
            return null;
        }

        var probability = sourceHeavy && profile.SourcePauseProbability.HasValue
            ? profile.SourcePauseProbability.Value
            : isParagraph
                ? profile.ParagraphPauseProbability ?? opportunity.Probability
                : profile.SentencePauseProbability ?? opportunity.Probability;
        probability *= profile.PauseIntensity switch
        {
            HumanTypingPauseIntensity.Low => 0.75,
            HumanTypingPauseIntensity.High => 1.15,
            _ => 1.0
        };
        return opportunity with { Probability = Math.Clamp(probability, 0, 1) };
    }

    private static int RandomDelayAround(
        double centerMs,
        Random random,
        double minimumFactor,
        double maximumFactor,
        int absoluteMinimumMs)
    {
        var minimum = Math.Max(absoluteMinimumMs, (int)Math.Round(centerMs * minimumFactor, MidpointRounding.AwayFromZero));
        var maximum = Math.Max(minimum, (int)Math.Round(centerMs * maximumFactor, MidpointRounding.AwayFromZero));
        return RandomBetween(random, minimum, maximum);
    }

    private static int RandomBetween(Random random, int minimumInclusive, int maximumInclusive)
    {
        if (maximumInclusive < minimumInclusive)
        {
            (minimumInclusive, maximumInclusive) = (maximumInclusive, minimumInclusive);
        }

        return random.Next(minimumInclusive, maximumInclusive + 1);
    }

    private static bool IsParagraphBreakAt(string text, int index)
    {
        if (text[index] != '\n')
        {
            return false;
        }

        var lineFeedCount = 0;
        for (var i = index; i >= 0 && (text[i] == '\n' || text[i] == '\r'); i--)
        {
            if (text[i] == '\n')
            {
                lineFeedCount++;
            }
        }

        return lineFeedCount >= 2;
    }

    private static bool IsSentenceBoundaryAt(string text, int index)
    {
        var c = text[index];
        if (IsSentenceTerminator(c))
        {
            return !IsLikelyAbbreviation(text, index) &&
                (index + 1 >= text.Length || !IsClosingSentenceCharacter(text[index + 1])) &&
                HasBoundaryAfter(text, index + 1);
        }

        return IsClosingSentenceCharacter(c) &&
            index > 0 &&
            IsSentenceTerminator(text[index - 1]) &&
            HasBoundaryAfter(text, index + 1);
    }

    private static bool IsWordBoundaryAt(string text, int index)
    {
        return index > 0 &&
            text[index] is not '\n' and not '\r' &&
            char.IsWhiteSpace(text[index]) &&
            char.IsLetterOrDigit(text[index - 1]);
    }

    private static bool IsNearSentenceBoundary(string text, int index)
    {
        var start = Math.Max(0, index - 3);
        var end = Math.Min(text.Length - 1, index + 3);
        for (var i = start; i <= end; i++)
        {
            if (IsSentenceTerminator(text[i]) || text[i] is '\n' or '\r')
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasBoundaryAfter(string text, int index)
    {
        if (index >= text.Length)
        {
            return true;
        }

        return char.IsWhiteSpace(text[index]) || IsClosingSentenceCharacter(text[index]);
    }

    private static bool IsSentenceTerminator(char c)
    {
        return c is '.' or '!' or '?';
    }

    private static bool IsClosingSentenceCharacter(char c)
    {
        return c is '"' or '\'' or ')' or ']' or '}';
    }

    private static bool IsLikelyAbbreviation(string text, int index)
    {
        if (text[index] != '.')
        {
            return false;
        }

        if (index > 0 && index + 1 < text.Length && char.IsDigit(text[index - 1]) && char.IsDigit(text[index + 1]))
        {
            return true;
        }

        var tokenEnd = index - 1;
        var tokenStart = tokenEnd;
        while (tokenStart >= 0 && char.IsLetter(text[tokenStart]))
        {
            tokenStart--;
        }

        var token = text[(tokenStart + 1)..(tokenEnd + 1)];
        if (token.Length == 0)
        {
            return false;
        }

        if (token.Length == 1)
        {
            return true;
        }

        return token.Equals("Mr", StringComparison.OrdinalIgnoreCase) ||
            token.Equals("Mrs", StringComparison.OrdinalIgnoreCase) ||
            token.Equals("Ms", StringComparison.OrdinalIgnoreCase) ||
            token.Equals("Dr", StringComparison.OrdinalIgnoreCase) ||
            token.Equals("Prof", StringComparison.OrdinalIgnoreCase) ||
            token.Equals("Sr", StringComparison.OrdinalIgnoreCase) ||
            token.Equals("Jr", StringComparison.OrdinalIgnoreCase) ||
            token.Equals("St", StringComparison.OrdinalIgnoreCase) ||
            token.Equals("vs", StringComparison.OrdinalIgnoreCase) ||
            token.Equals("etc", StringComparison.OrdinalIgnoreCase) ||
            token.Equals("p", StringComparison.OrdinalIgnoreCase) ||
            token.Equals("pp", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsWithinSourceLikeRegion(string text, int index)
    {
        return HasNearbySourceSignal(text, index);
    }

    private static double ResolveCitationSlowdown(HumanTypingProfile profile)
    {
        if (profile.CitationWordsPerMinute.HasValue && profile.CitationWordsPerMinute.Value > 0)
        {
            return Math.Clamp(profile.TargetWordsPerMinute / profile.CitationWordsPerMinute.Value, 1.0, 1.50);
        }

        return 1.12;
    }

    private static bool IsInsideParenthetical(string text, int index)
    {
        var start = Math.Max(0, index - 120);
        var openIndex = -1;
        for (var i = index; i >= start; i--)
        {
            if (text[i] is '\n' or '\r' or '.' or '!' or '?')
            {
                break;
            }

            if (text[i] == ')')
            {
                return false;
            }

            if (text[i] == '(')
            {
                openIndex = i;
                break;
            }
        }

        if (openIndex < 0)
        {
            return false;
        }

        var end = Math.Min(text.Length - 1, index + 80);
        for (var i = index; i <= end; i++)
        {
            if (text[i] is '\n' or '\r' or '.' or '!' or '?')
            {
                return true;
            }

            if (text[i] == ')')
            {
                return true;
            }
        }

        return true;
    }

    private static bool IsNearPageNumber(string text, int index)
    {
        var start = Math.Max(0, index - 16);
        var length = Math.Min(text.Length - start, 32);
        var window = text.Substring(start, length);
        return (window.Contains(" p.", StringComparison.OrdinalIgnoreCase) ||
                window.Contains(" pp.", StringComparison.OrdinalIgnoreCase) ||
                window.Contains("page ", StringComparison.OrdinalIgnoreCase)) &&
            window.Any(char.IsDigit);
    }

    private static bool IsInsideCommonWord(string text, int index)
    {
        if (!char.IsLetter(text[index]))
        {
            return false;
        }

        var start = index;
        while (start > 0 && char.IsLetter(text[start - 1]))
        {
            start--;
        }

        var end = index;
        while (end + 1 < text.Length && char.IsLetter(text[end + 1]))
        {
            end++;
        }

        var word = text[start..(end + 1)];
        return word.Equals("the", StringComparison.OrdinalIgnoreCase) ||
            word.Equals("and", StringComparison.OrdinalIgnoreCase) ||
            word.Equals("that", StringComparison.OrdinalIgnoreCase) ||
            word.Equals("with", StringComparison.OrdinalIgnoreCase) ||
            word.Equals("this", StringComparison.OrdinalIgnoreCase) ||
            word.Equals("from", StringComparison.OrdinalIgnoreCase) ||
            word.Equals("have", StringComparison.OrdinalIgnoreCase) ||
            word.Equals("for", StringComparison.OrdinalIgnoreCase) ||
            word.Equals("was", StringComparison.OrdinalIgnoreCase) ||
            word.Equals("are", StringComparison.OrdinalIgnoreCase) ||
            word.Equals("not", StringComparison.OrdinalIgnoreCase) ||
            word.Equals("but", StringComparison.OrdinalIgnoreCase) ||
            word.Equals("you", StringComparison.OrdinalIgnoreCase) ||
            word.Equals("all", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsHeadingBoundaryAt(string text, int index)
    {
        if (text[index] is not '\n' and not '\r')
        {
            return false;
        }

        var lineEnd = index;
        var lineStart = lineEnd - 1;
        while (lineStart >= 0 && text[lineStart] is not '\n' and not '\r')
        {
            lineStart--;
        }

        var line = text[(lineStart + 1)..lineEnd].Trim();
        if (line.Length is < 3 or > 70 || line.Any(char.IsDigit))
        {
            return false;
        }

        return !line.Any(IsSentenceTerminator) &&
            (char.IsUpper(line[0]) || line.Contains(':'));
    }

    private static bool IsBeforeQuoteAt(string text, int index)
    {
        if (!char.IsWhiteSpace(text[index]))
        {
            return false;
        }

        for (var i = index + 1; i < text.Length; i++)
        {
            if (text[i] is '"' or '\'')
            {
                return true;
            }

            if (!char.IsWhiteSpace(text[i]))
            {
                return false;
            }
        }

        return false;
    }

    private static bool IsCitationBoundaryAt(string text, int index)
    {
        return IsSentenceBoundaryAt(text, index) && HasNearbySourceSignal(text, index);
    }

    private static bool HasNearbySourceSignal(string text, int index)
    {
        var start = Math.Max(0, index - 160);
        var length = Math.Min(text.Length - start, 320);
        return HasAnySourceSignal(text.Substring(start, length));
    }

    private static bool HasAnySourceSignal(string text)
    {
        return text.Contains("doi", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("http", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("quotation", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("citation", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("bibliography", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("works cited", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("references", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("et al", StringComparison.OrdinalIgnoreCase) ||
            text.Contains(" p.", StringComparison.OrdinalIgnoreCase) ||
            text.Contains(" pp.", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("according to", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("quoted", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("(202", StringComparison.OrdinalIgnoreCase);
    }

    private static int CountWords(string text)
    {
        var count = 0;
        var inWord = false;
        foreach (var c in text)
        {
            if (char.IsLetterOrDigit(c))
            {
                if (!inWord)
                {
                    count++;
                    inWord = true;
                }
            }
            else
            {
                inWord = false;
            }
        }

        return count;
    }

    private static int CountParagraphBreaks(string text)
    {
        var count = 0;
        for (var index = 0; index < text.Length; index++)
        {
            if (IsParagraphBreakAt(text, index))
            {
                count++;
            }
        }

        return count;
    }

    private static char PickAdjacent(char c, Random random)
    {
        var adjacent = QwertyAdjacency.GetAdjacentLetters(c);
        return adjacent[random.Next(adjacent.Count)];
    }

    private static char PreserveCase(char intended, char wrong)
    {
        return char.IsUpper(intended) ? char.ToUpperInvariant(wrong) : wrong;
    }
}
