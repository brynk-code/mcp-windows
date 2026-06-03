using System.ComponentModel;
using System.Globalization;
using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.Json.Serialization;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Sbroenne.WindowsMcp.Automation.Tools;
using Sbroenne.WindowsMcp.Native;
using Sbroenne.WindowsMcp.Serialization;
using Sbroenne.WindowsMcp.Tools;

namespace Sbroenne.WindowsMcp.Assessment.Tools;

/// <summary>
/// Non-static MCP surface used when wrapper-only mode is enabled.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed partial class WrapperOnlyToolSurface
{
    /// <summary>
    /// Launches an application and returns window metadata for setup.
    /// </summary>
    [McpServerTool(Name = "app", Title = "Launch Application", Destructive = true, OpenWorld = false)]
    public static Task<CallToolResult> AppAsync(
        string programPath,
        [DefaultValue(null)] string? arguments,
        [DefaultValue(null)] string? workingDirectory,
        [DefaultValue(true)] bool waitForWindow,
        [DefaultValue(null)] int? timeoutMs,
        CancellationToken cancellationToken)
    {
        return AppTool.ExecuteAsync(programPath, arguments, workingDirectory, waitForWindow, timeoutMs, cancellationToken);
    }

    /// <summary>
    /// Finds, activates, positions, and closes existing windows for setup.
    /// </summary>
    [McpServerTool(Name = "window_management", Title = "Window Management", Destructive = true, OpenWorld = false)]
    public static Task<CallToolResult> WindowManagementAsync(
        WindowAction action,
        [DefaultValue(null)] string? handle,
        [DefaultValue(null)] string? title,
        [DefaultValue(null)] string? processName,
        [DefaultValue(null)] string? filter,
        [DefaultValue(false)] bool regex,
        [DefaultValue(false)] bool includeAllDesktops,
        [DefaultValue(null)] int? x,
        [DefaultValue(null)] int? y,
        [DefaultValue(null)] int? width,
        [DefaultValue(null)] int? height,
        [DefaultValue(null)] int? timeoutMs,
        [DefaultValue(null)] string? target,
        [DefaultValue(null)] int? monitorIndex,
        [DefaultValue(null)] string? state,
        [DefaultValue(null)] string? excludeTitle,
        [DefaultValue(false)] bool discardChanges,
        CancellationToken cancellationToken)
    {
        return WindowManagementTool.ExecuteAsync(
            action,
            handle,
            title,
            processName,
            filter,
            regex,
            includeAllDesktops,
            x,
            y,
            width,
            height,
            timeoutMs,
            target,
            monitorIndex,
            state,
            excludeTitle,
            discardChanges,
            cancellationToken);
    }

    /// <summary>
    /// Saves desktop application files through the built-in Save As workflow.
    /// </summary>
    [McpServerTool(Name = "file_save", Title = "Save File", Destructive = true, OpenWorld = false)]
    public static Task<CallToolResult> FileSaveAsync(
        string windowHandle,
        [DefaultValue(null)] string? filePath,
        [DefaultValue(false)] bool includeDiagnostics,
        CancellationToken cancellationToken)
    {
        return UIFileTool.ExecuteAsync(windowHandle, filePath, includeDiagnostics, cancellationToken);
    }

    /// <summary>
    /// Creates a visible screen-reading evidence record for a target window.
    /// </summary>
    [McpServerTool(Name = "assessment_screen_reading_snapshot", Title = "Assessment Screen Reading Snapshot", ReadOnly = true, Idempotent = false, OpenWorld = false)]
    public static Task<CallToolResult> AssessmentScreenReadingSnapshotAsync(
        string windowHandle,
        [DefaultValue(null)] string? reason,
        [DefaultValue(false)] bool includeImage,
        [DefaultValue(true)] bool includeChildren,
        [DefaultValue("en-US")] string? language,
        CancellationToken cancellationToken)
    {
        return ToCallToolResultAsync(AssessmentScreenReadingSnapshotTool.ExecuteAsync(
            windowHandle,
            reason,
            includeImage,
            includeChildren,
            language,
            cancellationToken));
    }

    /// <summary>
    /// Applies a delay and clicks a target resolved from recent screen-reading evidence.
    /// </summary>
    [McpServerTool(Name = "assessment_delayed_click", Title = "Assessment Delayed Click", Destructive = true, OpenWorld = false)]
    public static Task<CallToolResult> AssessmentDelayedClickAsync(
        string windowHandle,
        string screenReadingEvidenceId,
        [DefaultValue(null)] string? elementId,
        [DefaultValue(null)] int? evidenceElementIndex,
        [DefaultValue(null)] string? name,
        [DefaultValue(null)] string? nameContains,
        [DefaultValue(null)] string? controlType,
        [DefaultValue(true)] bool postClickSnapshot,
        CancellationToken cancellationToken)
    {
        return ToCallToolResultAsync(AssessmentDelayedClickTool.ExecuteAsync(
            windowHandle,
            screenReadingEvidenceId,
            elementId,
            evidenceElementIndex,
            name,
            nameContains,
            controlType,
            postClickSnapshot,
            cancellationToken));
    }

    /// <summary>
    /// Applies start delay and human-paced per-character typing into a target resolved from evidence.
    /// </summary>
    [McpServerTool(Name = "assessment_delayed_type", Title = "Assessment Delayed Type", Destructive = true, OpenWorld = false)]
    public static Task<CallToolResult> AssessmentDelayedTypeAsync(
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
        return ToCallToolResultAsync(AssessmentDelayedTypeTool.ExecuteAsync(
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
            compositionMode,
            cancellationToken));
    }

    /// <summary>
    /// Applies a start delay, verifies foreground focus, and sends keyboard navigation steps.
    /// </summary>
    [McpServerTool(Name = "assessment_delayed_key_sequence", Title = "Assessment Delayed Key Sequence", Destructive = true, OpenWorld = false)]
    public static Task<CallToolResult> AssessmentDelayedKeySequenceAsync(
        string windowHandle,
        string screenReadingEvidenceId,
        string sequence,
        [DefaultValue(null)] string? actionPurpose,
        [DefaultValue(null)] int? interStepDelayMs,
        [DefaultValue(false)] bool postActionSnapshot,
        CancellationToken cancellationToken)
    {
        return ToCallToolResultAsync(AssessmentDelayedKeySequenceTool.ExecuteAsync(
            windowHandle,
            screenReadingEvidenceId,
            sequence,
            actionPurpose,
            interStepDelayMs,
            postActionSnapshot,
            cancellationToken));
    }

    private static async Task<CallToolResult> ToCallToolResultAsync(Task<string> resultTask)
    {
        var json = await resultTask.ConfigureAwait(false);
        var isError = true;

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var reportsFailure = root.TryGetProperty("success", out var success) &&
                success.ValueKind == JsonValueKind.False;
            var reportsError = root.TryGetProperty("isError", out var error) &&
                error.ValueKind == JsonValueKind.True;
            isError = reportsFailure || reportsError;
        }
        catch (JsonException)
        {
            // Assessment tools are required to return JSON. Treat malformed output as a tool error.
        }

        return new CallToolResult
        {
            Content = [new TextContentBlock { Text = json }],
            IsError = isError
        };
    }
}

/// <summary>
/// Wrapper-only keyboard navigation tool for menus and dialogs.
/// </summary>
[SupportedOSPlatform("windows")]
public static class AssessmentDelayedKeySequenceTool
{
    /// <summary>
    /// Applies a start delay, verifies foreground focus, and sends keyboard navigation steps.
    /// </summary>
    public static async Task<string> ExecuteAsync(
        string windowHandle,
        string screenReadingEvidenceId,
        string sequence,
        string? actionPurpose,
        int? interStepDelayMs,
        bool postActionSnapshot,
        CancellationToken cancellationToken)
    {
        var keySequenceActionId = "keys_" + Guid.NewGuid().ToString("N");
        var timestampUtc = DateTimeOffset.UtcNow;

        try
        {
            if (!AssessmentToolHelpers.TryParseWindowHandle(windowHandle, out var expectedWindowHandle, out var handleError))
            {
                return AssessmentToolHelpers.FailureJson("invalid_window_handle", handleError ?? "Invalid window handle.", "Use window_management(action='find') first.");
            }

            if (!AssessmentEvidenceStore.TryGetRecentScreenReading(screenReadingEvidenceId, windowHandle, out _, out var evidenceError))
            {
                return AssessmentToolHelpers.FailureJson("missing_or_stale_evidence", evidenceError ?? "Missing screen-reading evidence.", "Call assessment_screen_reading_snapshot immediately before sending keys.");
            }

            if (!TryParseSequence(sequence, out var steps, out var sequenceError))
            {
                return AssessmentToolHelpers.FailureJson("invalid_key_sequence", sequenceError, "Provide a JSON array of steps, each with either key/modifiers or short text.");
            }

            var startDelayMs = AssessmentToolHelpers.GetDelaySetting(
                "MCP_WINDOWS_KEY_SEQUENCE_START_DELAY_MS",
                AssessmentToolHelpers.DefaultKeySequenceStartDelayMs);
            var configuredInterStepDelayMs = ResolveInterStepDelay(interStepDelayMs);
            var targetProcessId = GetProcessId(expectedWindowHandle);
            var stepsExecuted = 0;

            using var timeoutCts = new CancellationTokenSource(WindowsToolsBase.TimeoutMs);
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);
            var linkedToken = linkedCts.Token;

            using (AssessmentInteractionGuard.AllowRawPath("assessment_delayed_key_sequence"))
            {
                var activationResult = await WindowsToolsBase.WindowService.ActivateWindowAsync(expectedWindowHandle, linkedToken).ConfigureAwait(false);
                if (!activationResult.Success)
                {
                    return SaveAndFail(
                        "target_activation_failed",
                        activationResult.Error ?? "Failed to activate target window.",
                        "Use window_management(action='find') again and retry against the current foreground app.",
                        keySequenceActionId,
                        screenReadingEvidenceId,
                        timestampUtc,
                        windowHandle,
                        actionPurpose,
                        startDelayMs,
                        configuredInterStepDelayMs,
                        steps,
                        stepsExecuted,
                        keyDelayApplied: false,
                        foregroundWindowVerified: false);
                }

                var preDelayCheck = await DelayWithForegroundChecksAsync(startDelayMs, expectedWindowHandle, targetProcessId, linkedToken).ConfigureAwait(false);
                if (!preDelayCheck.Verified)
                {
                    return SaveAndFail(
                        "focus_lost",
                        preDelayCheck.Error ?? "Target app was not foreground before the key sequence started.",
                        "Refocus the target app, take a fresh screen-reading snapshot, and retry.",
                        keySequenceActionId,
                        screenReadingEvidenceId,
                        timestampUtc,
                        windowHandle,
                        actionPurpose,
                        startDelayMs,
                        configuredInterStepDelayMs,
                        steps,
                        stepsExecuted,
                        keyDelayApplied: false,
                        foregroundWindowVerified: false);
                }

                foreach (var step in steps)
                {
                    var focusCheck = CheckForegroundTarget(expectedWindowHandle, targetProcessId);
                    if (!focusCheck.Verified)
                    {
                        return SaveAndFail(
                            "focus_lost",
                            focusCheck.Error ?? "Target app lost foreground focus during the key sequence.",
                            "Take a fresh screen-reading snapshot after refocusing the target app.",
                            keySequenceActionId,
                            screenReadingEvidenceId,
                            timestampUtc,
                            windowHandle,
                            actionPurpose,
                            startDelayMs,
                            configuredInterStepDelayMs,
                            steps,
                            stepsExecuted,
                            keyDelayApplied: true,
                            foregroundWindowVerified: false);
                    }

                    var result = step.Text is null
                        ? await WindowsToolsBase.KeyboardInputService.PressKeyAsync(step.Key!, step.Modifiers, 1, linkedToken).ConfigureAwait(false)
                        : await WindowsToolsBase.KeyboardInputService.TypeTextAsync(step.Text, linkedToken).ConfigureAwait(false);

                    if (!result.Success)
                    {
                        return SaveAndFail(
                            "key_sequence_failed",
                            result.Error ?? "Keyboard input failed.",
                            "Take a fresh screen-reading snapshot and retry the smallest safe key sequence.",
                            keySequenceActionId,
                            screenReadingEvidenceId,
                            timestampUtc,
                            windowHandle,
                            actionPurpose,
                            startDelayMs,
                            configuredInterStepDelayMs,
                            steps,
                            stepsExecuted,
                            keyDelayApplied: true,
                            foregroundWindowVerified: true);
                    }

                    stepsExecuted++;

                    var delayAfterStep = step.DelayMs ?? configuredInterStepDelayMs;
                    if (stepsExecuted < steps.Length && delayAfterStep > 0)
                    {
                        var postStepDelayCheck = await DelayWithForegroundChecksAsync(delayAfterStep, expectedWindowHandle, targetProcessId, linkedToken).ConfigureAwait(false);
                        if (!postStepDelayCheck.Verified)
                        {
                            return SaveAndFail(
                                "focus_lost",
                                postStepDelayCheck.Error ?? "Target app lost foreground focus between key steps.",
                                "Take a fresh screen-reading snapshot after refocusing the target app.",
                                keySequenceActionId,
                                screenReadingEvidenceId,
                                timestampUtc,
                                windowHandle,
                                actionPurpose,
                                startDelayMs,
                                configuredInterStepDelayMs,
                                steps,
                                stepsExecuted,
                                keyDelayApplied: true,
                                foregroundWindowVerified: false);
                        }
                    }
                }

                AssessmentScreenReadingEvidence? postEvidence = null;
                if (postActionSnapshot)
                {
                    postEvidence = await AssessmentToolHelpers.CapturePostActionSnapshotAsync(
                        windowHandle,
                        "post-key-sequence verification",
                        linkedToken).ConfigureAwait(false);
                }

                var record = new AssessmentKeySequenceRecord
                {
                    KeySequenceActionId = keySequenceActionId,
                    ScreenReadingEvidenceId = screenReadingEvidenceId,
                    TimestampUtc = timestampUtc,
                    WindowHandle = windowHandle,
                    ActionPurpose = actionPurpose,
                    KeyDelayApplied = true,
                    KeyDelayMs = startDelayMs,
                    InterStepDelayMs = configuredInterStepDelayMs,
                    Steps = RedactSteps(steps),
                    StepsExecuted = stepsExecuted,
                    ForegroundWindowVerified = true,
                    PostActionEvidenceId = postEvidence?.EvidenceId,
                    WindowsMcpTool = "keyboard_control.sequence",
                    Success = true
                };
                AssessmentEvidenceStore.SaveKeySequence(record);

                return WindowsToolsBase.Ok(new
                {
                    keySequenceActionId = record.KeySequenceActionId,
                    screenReadingEvidenceId = record.ScreenReadingEvidenceId,
                    actionPurpose = record.ActionPurpose,
                    keyDelayApplied = record.KeyDelayApplied,
                    keyDelayMs = record.KeyDelayMs,
                    interStepDelayMs = record.InterStepDelayMs,
                    stepsRequested = steps.Length,
                    stepsExecuted = record.StepsExecuted,
                    foregroundWindowVerified = record.ForegroundWindowVerified,
                    windowsMcpTool = record.WindowsMcpTool,
                    postActionEvidenceId = record.PostActionEvidenceId
                });
            }
        }
        catch (OperationCanceledException)
        {
            return AssessmentToolHelpers.FailureJson(
                "key_sequence_cancelled",
                $"Key sequence was cancelled or timed out after {WindowsToolsBase.TimeoutMs}ms.",
                "Use a smaller key sequence, or increase MCP_WINDOWS_TIMEOUT_MS for long dialog workflows.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return WindowsToolsBase.SerializeToolError("assessment_delayed_key_sequence", ex);
        }
    }

    private static bool TryParseSequence(string sequence, out AssessmentKeySequenceStep[] steps, out string error)
    {
        steps = [];
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(sequence))
        {
            error = "sequence is required.";
            return false;
        }

        KeySequenceInputStep[] parsed;
        try
        {
            parsed = JsonSerializer.Deserialize<KeySequenceInputStep[]>(sequence, McpJsonOptions.Default) ?? [];
        }
        catch (JsonException ex)
        {
            error = $"Invalid sequence JSON: {ex.Message}";
            return false;
        }

        if (parsed.Length == 0)
        {
            error = "sequence must include at least one step.";
            return false;
        }

        var maxSteps = GetPositiveInt("MCP_WINDOWS_KEY_SEQUENCE_MAX_STEPS", 80);
        if (parsed.Length > maxSteps)
        {
            error = $"sequence has {parsed.Length} steps; maximum is {maxSteps}.";
            return false;
        }

        var maxTextStepChars = GetPositiveInt("MCP_WINDOWS_KEY_TEXT_STEP_MAX_CHARS", 120);
        var normalized = new List<AssessmentKeySequenceStep>(parsed.Length);

        for (var i = 0; i < parsed.Length; i++)
        {
            var item = parsed[i];
            var hasKey = !string.IsNullOrWhiteSpace(item.Key);
            var hasText = item.Text != null;

            if (hasKey == hasText)
            {
                error = $"Step {i + 1} must include exactly one of key or text.";
                return false;
            }

            if (item.DelayMs is < 0)
            {
                error = $"Step {i + 1} delay_ms cannot be negative.";
                return false;
            }

            if (hasText && item.Text!.Length > maxTextStepChars)
            {
                error = $"Step {i + 1} text is {item.Text.Length} characters; maximum is {maxTextStepChars}. Use assessment_delayed_type for longer text.";
                return false;
            }

            normalized.Add(new AssessmentKeySequenceStep
            {
                Key = hasKey ? item.Key!.Trim() : null,
                Modifiers = item.Modifiers,
                Text = item.Text,
                DelayMs = item.DelayMs,
                Note = item.Note
            });
        }

        steps = [.. normalized];
        return true;
    }

    private static int ResolveInterStepDelay(int? interStepDelayMs)
    {
        if (interStepDelayMs is >= 0)
        {
            return interStepDelayMs.Value;
        }

        return AssessmentToolHelpers.GetDelaySetting(
            "MCP_WINDOWS_KEY_SEQUENCE_INTER_STEP_DELAY_MS",
            AssessmentToolHelpers.DefaultKeySequenceInterStepDelayMs);
    }

    private static async Task<ForegroundCheck> DelayWithForegroundChecksAsync(
        int delayMs,
        nint expectedWindowHandle,
        uint targetProcessId,
        CancellationToken cancellationToken)
    {
        var initial = CheckForegroundTarget(expectedWindowHandle, targetProcessId);
        if (!initial.Verified || delayMs <= 0)
        {
            return initial;
        }

        var remaining = delayMs;
        while (remaining > 0)
        {
            var chunk = Math.Min(remaining, 100);
            await Task.Delay(chunk, cancellationToken).ConfigureAwait(false);
            remaining -= chunk;

            var check = CheckForegroundTarget(expectedWindowHandle, targetProcessId);
            if (!check.Verified)
            {
                return check;
            }
        }

        return CheckForegroundTarget(expectedWindowHandle, targetProcessId);
    }

    private static ForegroundCheck CheckForegroundTarget(nint expectedWindowHandle, uint targetProcessId)
    {
        var foregroundWindow = NativeMethods.GetForegroundWindow();
        var foregroundProcessId = GetProcessId(foregroundWindow);

        if (foregroundWindow == expectedWindowHandle)
        {
            return new ForegroundCheck(
                true,
                null,
                FormatWindowHandle(foregroundWindow),
                targetProcessId,
                foregroundProcessId);
        }

        if (targetProcessId != 0 && foregroundProcessId == targetProcessId)
        {
            return new ForegroundCheck(
                true,
                null,
                FormatWindowHandle(foregroundWindow),
                targetProcessId,
                foregroundProcessId);
        }

        return new ForegroundCheck(
            false,
            $"Foreground window '{FormatWindowHandle(foregroundWindow)}' is not the target app.",
            FormatWindowHandle(foregroundWindow),
            targetProcessId,
            foregroundProcessId);
    }

    private static uint GetProcessId(nint windowHandle)
    {
        if (windowHandle == nint.Zero)
        {
            return 0;
        }

        _ = NativeMethods.GetWindowThreadProcessId(windowHandle, out var processId);
        return processId;
    }

    private static string FormatWindowHandle(nint windowHandle)
    {
        return windowHandle.ToInt64().ToString(CultureInfo.InvariantCulture);
    }

    private static string SaveAndFail(
        string errorCode,
        string error,
        string recoverySuggestion,
        string keySequenceActionId,
        string screenReadingEvidenceId,
        DateTimeOffset timestampUtc,
        string windowHandle,
        string? actionPurpose,
        int keyDelayMs,
        int interStepDelayMs,
        AssessmentKeySequenceStep[] steps,
        int stepsExecuted,
        bool keyDelayApplied,
        bool foregroundWindowVerified)
    {
        var record = new AssessmentKeySequenceRecord
        {
            KeySequenceActionId = keySequenceActionId,
            ScreenReadingEvidenceId = screenReadingEvidenceId,
            TimestampUtc = timestampUtc,
            WindowHandle = windowHandle,
            ActionPurpose = actionPurpose,
            KeyDelayApplied = keyDelayApplied,
            KeyDelayMs = keyDelayMs,
            InterStepDelayMs = interStepDelayMs,
            Steps = RedactSteps(steps),
            StepsExecuted = stepsExecuted,
            ForegroundWindowVerified = foregroundWindowVerified,
            WindowsMcpTool = "keyboard_control.sequence",
            Success = false,
            ErrorCode = errorCode,
            Error = error
        };
        AssessmentEvidenceStore.SaveKeySequence(record);

        return AssessmentToolHelpers.FailureJson(errorCode, error, recoverySuggestion);
    }

    private static AssessmentKeySequenceStep[] RedactSteps(AssessmentKeySequenceStep[] steps)
    {
        return steps.Select(step => step with
        {
            Text = step.Text == null ? null : AssessmentToolHelpers.Preview(step.Text, 80)
        }).ToArray();
    }

    private static int GetPositiveInt(string name, int defaultValue)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) && parsed > 0
            ? parsed
            : defaultValue;
    }

    private sealed record ForegroundCheck(
        bool Verified,
        string? Error,
        string ForegroundWindowHandle,
        uint TargetProcessId,
        uint ForegroundProcessId);

    private sealed record KeySequenceInputStep
    {
        [JsonPropertyName("key")]
        public string? Key { get; init; }

        [JsonPropertyName("modifiers")]
        [JsonConverter(typeof(ModifierKeyConverter))]
        public ModifierKey Modifiers { get; init; } = ModifierKey.None;

        [JsonPropertyName("text")]
        public string? Text { get; init; }

        [JsonPropertyName("delay_ms")]
        public int? DelayMs { get; init; }

        [JsonPropertyName("note")]
        public string? Note { get; init; }
    }
}
