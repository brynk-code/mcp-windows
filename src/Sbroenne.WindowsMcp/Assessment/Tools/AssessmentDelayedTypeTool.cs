using System.ComponentModel;
using System.Runtime.Versioning;
using ModelContextProtocol.Server;
using Sbroenne.WindowsMcp.Tools;

namespace Sbroenne.WindowsMcp.Assessment.Tools;

/// <summary>
/// MCP tool for assessment delayed typing.
/// </summary>
[SupportedOSPlatform("windows")]
[McpServerToolType]
public static partial class AssessmentDelayedTypeTool
{
    /// <summary>
    /// Backward-compatible entry point that lets tests and helpers omit composition mode.
    /// </summary>
    public static Task<string> ExecuteAsync(
        string windowHandle,
        string screenReadingEvidenceId,
        string text,
        string? elementId,
        int? evidenceElementIndex,
        string? name,
        string? nameContains,
        string? controlType,
        bool clearFirst,
        string? inputPurpose,
        bool sensitiveText,
        bool verifyFinalValue,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(
            windowHandle,
            screenReadingEvidenceId,
            text,
            elementId,
            evidenceElementIndex,
            name,
            nameContains,
            controlType,
            clearFirst,
            inputPurpose,
            sensitiveText,
            verifyFinalValue,
            compositionMode: null,
            cancellationToken);
    }

    /// <summary>
    /// Applies start delay and human-paced per-character typing into a target resolved from evidence.
    /// </summary>
    [McpServerTool(Name = "assessment_delayed_type", Title = "Assessment Delayed Type", Destructive = true, OpenWorld = false)]
    public static async partial Task<string> ExecuteAsync(
        string windowHandle,
        string screenReadingEvidenceId,
        string text,
        [DefaultValue(null)] string? elementId,
        [DefaultValue(null)] int? evidenceElementIndex,
        [DefaultValue(null)] string? name,
        [DefaultValue(null)] string? nameContains,
        [DefaultValue(null)] string? controlType,
        [DefaultValue(false)] bool clearFirst,
        [DefaultValue(null)] string? inputPurpose,
        [DefaultValue(false)] bool sensitiveText,
        [DefaultValue(true)] bool verifyFinalValue,
        [DefaultValue(null)] string? compositionMode,
        CancellationToken cancellationToken)
    {
        var typingActionId = "type_" + Guid.NewGuid().ToString("N");
        var timestampUtc = DateTimeOffset.UtcNow;

        if (string.IsNullOrEmpty(text))
        {
            return AssessmentToolHelpers.FailureJson("missing_text", "text is required.", "Provide non-empty text to assessment_delayed_type.");
        }

        if (!AssessmentToolHelpers.TryParseWindowHandle(windowHandle, out var expectedWindowHandle, out var handleError))
        {
            return AssessmentToolHelpers.FailureJson("invalid_window_handle", handleError ?? "Invalid window handle.", "Use window_management(action='find') first.");
        }

        if (!AssessmentEvidenceStore.TryGetRecentScreenReading(screenReadingEvidenceId, windowHandle, out var evidence, out var evidenceError) || evidence == null)
        {
            return AssessmentToolHelpers.FailureJson("missing_or_stale_evidence", evidenceError ?? "Missing screen-reading evidence.", "Call assessment_screen_reading_snapshot immediately before typing.");
        }

        if (!AssessmentToolHelpers.TryResolveTarget(
            evidence,
            elementId,
            evidenceElementIndex,
            name,
            nameContains,
            controlType,
            out var target,
            out var targetError) || target == null)
        {
            return AssessmentToolHelpers.FailureJson("target_not_in_evidence", targetError ?? "Target not found in evidence.", "Use an elementId or evidenceElementIndex from assessment_screen_reading_snapshot.");
        }

        var classification = AssessmentTargetClassifier.Classify(
            inputPurpose,
            sensitiveText,
            target,
            evidence.TextPreview,
            text.Length,
            AssessmentToolHelpers.CountWords(text));
        var runtimeSettings = HumanTypingRuntimeSettings.Load();

        var profile = new HumanTypingProfile
        {
            TargetWordsPerMinute = runtimeSettings.GetTargetWordsPerMinute(),
            MinimumWordsPerMinute = runtimeSettings.GetMinimumWordsPerMinute(),
            TargetEffectiveWordsPerMinute = runtimeSettings.GetTargetEffectiveWordsPerMinute(),
            ShortAnswerWordsPerMinute = runtimeSettings.ShortAnswerWordsPerMinute,
            ParagraphResponseWordsPerMinute = runtimeSettings.ParagraphResponseWordsPerMinute,
            EssayWordsPerMinute = runtimeSettings.EssayWordsPerMinute,
            CitationWordsPerMinute = runtimeSettings.CitationWordsPerMinute,
            AllowTypos = classification.IsEligibleFreeText && !classification.IsSensitiveOrExact,
            TypoStyles = runtimeSettings.TypoStyles is { Length: > 0 } ? runtimeSettings.TypoStyles : ["adjacent_key"],
            AllowThinkingPauses = runtimeSettings.AllowThinkingPauses ?? !sensitiveText,
            CompositionMode = GetCompositionMode(compositionMode ?? runtimeSettings.CompositionMode),
            AssignmentType = GetEnum(runtimeSettings.AssignmentType, HumanTypingAssignmentType.Auto),
            Subject = GetEnum(runtimeSettings.Subject, HumanTypingSubject.General),
            PauseIntensity = GetEnum(runtimeSettings.PauseIntensity, HumanTypingPauseIntensity.Normal),
            SentencePauseProbability = runtimeSettings.SentencePauseProbability,
            ParagraphPauseProbability = runtimeSettings.ParagraphPauseProbability,
            SourcePauseProbability = runtimeSettings.SourcePauseProbability,
            MaxSinglePauseSeconds = runtimeSettings.MaxSinglePauseSeconds,
            AllowRareWordBoundaryPause = runtimeSettings.AllowRareWordBoundaryPause ?? true,
            PauseBeforeQuotes = runtimeSettings.PauseBeforeQuotes ?? false,
            PauseAfterCitation = runtimeSettings.PauseAfterCitation ?? true,
            PauseBeforeNewParagraph = runtimeSettings.PauseBeforeNewParagraph ?? true,
            PauseAfterHeading = runtimeSettings.PauseAfterHeading ?? true,
            WarmupCurveEnabled = runtimeSettings.WarmupCurveEnabled ?? true,
            WarmupSlowdownPercent = runtimeSettings.WarmupSlowdownPercent ?? 8,
            WarmupCharacters = runtimeSettings.WarmupCharacters ?? 160,
            FatigueCurveEnabled = runtimeSettings.FatigueCurveEnabled ?? true,
            FatigueSlowdownPercent = runtimeSettings.FatigueSlowdownPercent ?? 6,
            FatigueStartsAfterCharacters = runtimeSettings.FatigueStartsAfterCharacters ?? 1800,
            Burstiness = runtimeSettings.Burstiness ?? 0.18,
            RandomSeed = TryGetSeed()
        };
        var plan = HumanTypingPlanBuilder.Build(text, profile);
        var redactedPlan = sensitiveText ? plan.Redacted() : plan;
        var delayMs = AssessmentToolHelpers.GetDelaySetting("MCP_WINDOWS_TYPING_START_DELAY_MS", AssessmentToolHelpers.DefaultTypingStartDelayMs);
        var longPauseFreshScreenReadRecommended = runtimeSettings.RequireFreshScreenReadAfterLongPause == true &&
            plan.PauseSummary.LongestPauseMs >= 30_000;

        if (runtimeSettings.DryRunPlanOnly == true)
        {
            return WindowsToolsBase.Ok(new
            {
                dryRun = true,
                typingActionId,
                screenReadingEvidenceId,
                targetMetadata = target,
                charactersRequested = plan.CharactersRequested,
                estimatedDurationMs = plan.EstimatedDurationMs,
                preThinkingWordsPerMinute = plan.PreThinkingWordsPerMinute,
                effectiveWordsPerMinute = plan.EffectiveWordsPerMinute,
                thinkingPauseCount = plan.ThinkingPauseCount,
                pauseSummary = plan.PauseSummary,
                pacingDecision = plan.PacingDecision,
                typingPlan = redactedPlan,
                correctionPolicy = plan.CorrectionPolicy,
                correctionEvents = sensitiveText ? plan.CorrectionEvents.Select(item => item.Redacted()).ToArray() : plan.CorrectionEvents,
                sensitiveTextRedacted = sensitiveText,
                targetClassification = classification,
                longPauseFreshScreenReadRecommended,
                typingRuntimeSettings = CreateRuntimeSettingsMetadata(runtimeSettings, profile)
            });
        }

        if (runtimeSettings.MaxRunMinutesBeforeCheckpoint.HasValue &&
            runtimeSettings.MaxRunMinutesBeforeCheckpoint.Value > 0 &&
            plan.EstimatedDurationMs > runtimeSettings.MaxRunMinutesBeforeCheckpoint.Value * 60_000)
        {
            return WindowsToolsBase.Ok(new
            {
                checkpointRequired = true,
                reason = "planned typing duration exceeds maxRunMinutesBeforeCheckpoint",
                typingActionId,
                screenReadingEvidenceId,
                targetMetadata = target,
                charactersRequested = plan.CharactersRequested,
                estimatedDurationMs = plan.EstimatedDurationMs,
                preThinkingWordsPerMinute = plan.PreThinkingWordsPerMinute,
                effectiveWordsPerMinute = plan.EffectiveWordsPerMinute,
                thinkingPauseCount = plan.ThinkingPauseCount,
                pauseSummary = plan.PauseSummary,
                pacingDecision = plan.PacingDecision,
                typingPlan = redactedPlan,
                correctionPolicy = plan.CorrectionPolicy,
                correctionEvents = sensitiveText ? plan.CorrectionEvents.Select(item => item.Redacted()).ToArray() : plan.CorrectionEvents,
                sensitiveTextRedacted = sensitiveText,
                targetClassification = classification,
                typingRuntimeSettings = CreateRuntimeSettingsMetadata(runtimeSettings, profile)
            });
        }

        using (AssessmentInteractionGuard.AllowRawPath("assessment_delayed_type"))
        {
            var focusResult = await WindowsToolsBase.UIAutomationService.FocusElementAsync(target.ElementId, cancellationToken).ConfigureAwait(false);
            if (!focusResult.Success)
            {
                var clickResult = await WindowsToolsBase.UIAutomationService.ClickElementAsync(target.ElementId, windowHandle, cancellationToken).ConfigureAwait(false);
                if (!clickResult.Success)
                {
                    return AssessmentToolHelpers.FailureJson(
                        "target_focus_failed",
                        focusResult.ErrorMessage ?? clickResult.ErrorMessage ?? "Could not focus typing target.",
                        "Call assessment_screen_reading_snapshot again and retry with a fresh evidence target.");
                }
            }

            if (delayMs > 0)
            {
                await Task.Delay(delayMs, cancellationToken).ConfigureAwait(false);
            }

            if (clearFirst)
            {
                var clearResult = await WindowsToolsBase.KeyboardInputService.PressKeyAsync(
                    "a",
                    ModifierKey.Ctrl,
                    1,
                    cancellationToken).ConfigureAwait(false);
                if (!clearResult.Success)
                {
                    return AssessmentToolHelpers.FailureJson("clear_failed", clearResult.Error ?? "Failed to clear the target.", "Retry without clearFirst or use a fresh target.");
                }

                await Task.Delay(80, cancellationToken).ConfigureAwait(false);
            }

            var typingService = new HumanTypingService(WindowsToolsBase.KeyboardInputService);
            var execution = await typingService.ExecuteAsync(plan, expectedWindowHandle, cancellationToken).ConfigureAwait(false);
            var verification = await VerifyFinalValueAsync(
                target,
                windowHandle,
                text,
                clearFirst,
                sensitiveText,
                verifyFinalValue,
                cancellationToken).ConfigureAwait(false);

            var success = execution.Success && (verification.Success != false);
            var record = new AssessmentTypingRecord
            {
                TypingActionId = typingActionId,
                ScreenReadingEvidenceId = screenReadingEvidenceId,
                TimestampUtc = timestampUtc,
                WindowHandle = windowHandle,
                TargetMetadata = target,
                CharactersRequested = plan.CharactersRequested,
                CharactersInserted = execution.CharactersInserted,
                BackspaceCorrections = execution.BackspaceCorrections,
                PreThinkingWordsPerMinute = plan.PreThinkingWordsPerMinute,
                EffectiveWordsPerMinute = plan.EffectiveWordsPerMinute,
                ThinkingPauseCount = plan.ThinkingPauseCount,
                TypingPlan = redactedPlan,
                CorrectionPolicy = plan.CorrectionPolicy,
                CorrectionEvents = sensitiveText ? plan.CorrectionEvents.Select(item => item.Redacted()).ToArray() : plan.CorrectionEvents,
                FinalValueVerification = verification,
                SensitiveTextRedacted = sensitiveText,
                TextHash = sensitiveText ? AssessmentToolHelpers.HashSensitiveText(text) : null,
                Success = success,
                ErrorCode = success ? null : execution.ErrorCode ?? "final_value_verification_failed",
                Error = success ? null : execution.Error ?? verification.Reason ?? "Typing failed."
            };
            AssessmentEvidenceStore.SaveTyping(record);

            if (!success)
            {
                return AssessmentToolHelpers.FailureJson(
                    record.ErrorCode ?? "typing_failed",
                    record.Error ?? "Typing failed.",
                    "Call assessment_screen_reading_snapshot again and retry with a fresh evidence target.");
            }

            return WindowsToolsBase.Ok(new
            {
                typingActionId = record.TypingActionId,
                screenReadingEvidenceId = record.ScreenReadingEvidenceId,
                targetMetadata = record.TargetMetadata,
                charactersRequested = record.CharactersRequested,
                charactersInserted = record.CharactersInserted,
                backspaceCorrections = record.BackspaceCorrections,
                preThinkingWordsPerMinute = record.PreThinkingWordsPerMinute,
                effectiveWordsPerMinute = record.EffectiveWordsPerMinute,
                thinkingPauseCount = record.ThinkingPauseCount,
                estimatedDurationMs = plan.EstimatedDurationMs,
                pauseSummary = plan.PauseSummary,
                pacingDecision = plan.PacingDecision,
                typingPlan = record.TypingPlan,
                correctionPolicy = record.CorrectionPolicy,
                correctionEvents = record.CorrectionEvents,
                finalValueVerification = record.FinalValueVerification,
                sensitiveTextRedacted = record.SensitiveTextRedacted,
                targetClassification = classification,
                longPauseFreshScreenReadRecommended,
                typingRuntimeSettings = CreateRuntimeSettingsMetadata(runtimeSettings, profile)
            });
        }
    }

    private static async Task<FinalValueVerification> VerifyFinalValueAsync(
        AssessmentElementEvidence target,
        string windowHandle,
        string text,
        bool clearFirst,
        bool sensitiveText,
        bool verifyFinalValue,
        CancellationToken cancellationToken)
    {
        if (sensitiveText)
        {
            return new FinalValueVerification
            {
                Attempted = false,
                Reason = "skipped for sensitive text"
            };
        }

        if (!verifyFinalValue)
        {
            return new FinalValueVerification
            {
                Attempted = false,
                Reason = "verifyFinalValue=false"
            };
        }

        var read = await WindowsToolsBase.UIAutomationService.GetTextAsync(
            target.ElementId,
            windowHandle,
            includeChildren: false,
            cancellationToken).ConfigureAwait(false);
        var value = read.Text ?? string.Empty;
        var normalizedValue = NormalizeReadableText(value);
        var normalizedText = NormalizeReadableText(text);
        var matched = clearFirst
            ? string.Equals(normalizedValue, normalizedText, StringComparison.Ordinal) ||
                normalizedValue.Contains(normalizedText, StringComparison.Ordinal)
            : normalizedValue.EndsWith(normalizedText, StringComparison.Ordinal) ||
                normalizedValue.Contains(normalizedText, StringComparison.Ordinal);

        return new FinalValueVerification
        {
            Attempted = true,
            Success = matched,
            Reason = matched ? null : "final readable value did not match requested text",
            FinalValuePreview = AssessmentToolHelpers.Preview(value, 500)
        };
    }

    private static string NormalizeReadableText(string value)
    {
        return value
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');
    }

    private static int? TryGetSeed()
    {
        var seed = Environment.GetEnvironmentVariable("MCP_WINDOWS_TYPING_RANDOM_SEED");
        return int.TryParse(seed, out var parsed) ? parsed : null;
    }

    private static HumanTypingCompositionMode GetCompositionMode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return HumanTypingCompositionMode.Auto;
        }

        var normalized = value.Trim().Replace("-", "_", StringComparison.Ordinal).ToLowerInvariant();
        return normalized switch
        {
            "auto" => HumanTypingCompositionMode.Auto,
            "none" or "disabled" or "exact" or "exact_or_short" => HumanTypingCompositionMode.ExactOrShort,
            "short" or "short_answer" => HumanTypingCompositionMode.ShortAnswer,
            "paragraph" or "paragraph_response" => HumanTypingCompositionMode.ParagraphResponse,
            "essay" or "long_form" or "annotated_bib" or "annotated_bibliography" or "research" => HumanTypingCompositionMode.Essay,
            _ => HumanTypingCompositionMode.Auto
        };
    }

    private static TEnum GetEnum<TEnum>(string? value, TEnum fallback)
        where TEnum : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return fallback;
        }

        var normalized = NormalizeEnumName(value);
        foreach (var option in Enum.GetValues<TEnum>())
        {
            if (NormalizeEnumName(option.ToString()).Equals(normalized, StringComparison.Ordinal))
            {
                return option;
            }
        }

        return fallback;
    }

    private static string NormalizeEnumName(string value)
    {
        return value
            .Trim()
            .Replace("-", string.Empty, StringComparison.Ordinal)
            .Replace("_", string.Empty, StringComparison.Ordinal)
            .ToLowerInvariant();
    }

    private static object CreateRuntimeSettingsMetadata(
        HumanTypingRuntimeSettings runtimeSettings,
        HumanTypingProfile profile)
    {
        return new
        {
            runtimeSettings.SourcePath,
            profile.TargetWordsPerMinute,
            profile.MinimumWordsPerMinute,
            profile.TargetEffectiveWordsPerMinute,
            profile.ShortAnswerWordsPerMinute,
            profile.ParagraphResponseWordsPerMinute,
            profile.EssayWordsPerMinute,
            profile.CitationWordsPerMinute,
            profile.AllowThinkingPauses,
            profile.CompositionMode,
            profile.AssignmentType,
            profile.Subject,
            profile.PauseIntensity,
            profile.SentencePauseProbability,
            profile.ParagraphPauseProbability,
            profile.SourcePauseProbability,
            profile.MaxSinglePauseSeconds,
            profile.AllowRareWordBoundaryPause,
            profile.PauseBeforeQuotes,
            profile.PauseAfterCitation,
            profile.PauseBeforeNewParagraph,
            profile.PauseAfterHeading,
            profile.WarmupCurveEnabled,
            profile.WarmupSlowdownPercent,
            profile.WarmupCharacters,
            profile.FatigueCurveEnabled,
            profile.FatigueSlowdownPercent,
            profile.FatigueStartsAfterCharacters,
            profile.Burstiness,
            profile.TypoStyles,
            runtimeSettings.DryRunPlanOnly,
            runtimeSettings.MaxRunMinutesBeforeCheckpoint,
            runtimeSettings.RequireFreshScreenReadAfterLongPause,
            ConfiguredCancelOnFocusLoss = runtimeSettings.CancelOnFocusLoss,
            EnforcedCancelOnFocusLoss = true
        };
    }
}
