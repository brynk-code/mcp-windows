using System.ComponentModel;
using System.Runtime.Versioning;
using ModelContextProtocol.Server;
using Sbroenne.WindowsMcp.Tools;

namespace Sbroenne.WindowsMcp.Assessment.Tools;

/// <summary>
/// MCP tool for assessment screen-reading evidence.
/// </summary>
[SupportedOSPlatform("windows")]
[McpServerToolType]
public static partial class AssessmentScreenReadingSnapshotTool
{
    /// <summary>
    /// Creates a visible screen-reading evidence record for a target window.
    /// </summary>
    [McpServerTool(Name = "assessment_screen_reading_snapshot", Title = "Assessment Screen Reading Snapshot", ReadOnly = true, Idempotent = false, OpenWorld = false)]
    public static async partial Task<string> ExecuteAsync(
        string windowHandle,
        [DefaultValue(null)] string? reason,
        [DefaultValue(false)] bool includeImage,
        [DefaultValue(true)] bool includeChildren,
        [DefaultValue("en-US")] string? language,
        CancellationToken cancellationToken)
    {
        var evidence = await CaptureSnapshotAsync(windowHandle, reason, includeImage, includeChildren, language, cancellationToken).ConfigureAwait(false);
        if (evidence.Success)
        {
            return WindowsToolsBase.Ok(new
            {
                evidenceId = evidence.EvidenceId,
                timestampUtc = evidence.TimestampUtc,
                windowHandle = evidence.WindowHandle,
                targetWindow = evidence.TargetWindow,
                reason = evidence.Reason,
                screenReadDelayApplied = evidence.ScreenReadDelayApplied,
                readingDelayMs = evidence.ReadingDelayMs,
                textPreview = evidence.TextPreview,
                confidence = evidence.Confidence,
                annotatedElements = evidence.AnnotatedElements,
                screenshotFilePath = evidence.ScreenshotFilePath,
                image = evidence.Image,
                sourceToolsUsed = evidence.SourceToolsUsed
            });
        }

        return AssessmentToolHelpers.FailureJson(
            "screen_reading_failed",
            evidence.Error ?? "Screen-reading snapshot failed.",
            "Use window_management to find and activate the target window, then retry assessment_screen_reading_snapshot.");
    }

    internal static async Task<AssessmentScreenReadingEvidence> CaptureSnapshotAsync(
        string windowHandle,
        string? reason,
        bool includeImage,
        bool includeChildren,
        string? language,
        CancellationToken cancellationToken)
    {
        var evidenceId = "sr_" + Guid.NewGuid().ToString("N");
        var timestampUtc = DateTimeOffset.UtcNow;

        if (!AssessmentToolHelpers.TryParseWindowHandle(windowHandle, out var handle, out var handleError))
        {
            var failed = CreateFailed(evidenceId, timestampUtc, windowHandle, reason, handleError ?? "Invalid window handle.");
            AssessmentEvidenceStore.SaveScreenReading(failed);
            return failed;
        }

        var delayMs = AssessmentToolHelpers.GetDelaySetting(
            "MCP_WINDOWS_SCREEN_READING_DELAY_MS",
            AssessmentToolHelpers.DefaultScreenReadDelayMs);

        try
        {
            using (AssessmentInteractionGuard.AllowRawPath("assessment_screen_reading_snapshot"))
            {
                var activation = await WindowsToolsBase.WindowService.ActivateWindowAsync(handle, cancellationToken).ConfigureAwait(false);
                if (!activation.Success)
                {
                    var failed = CreateFailed(evidenceId, timestampUtc, windowHandle, reason, activation.Error ?? "Window activation failed.");
                    AssessmentEvidenceStore.SaveScreenReading(failed);
                    return failed;
                }

                if (delayMs > 0)
                {
                    await Task.Delay(delayMs, cancellationToken).ConfigureAwait(false);
                }

                var screenshot = await WindowsToolsBase.AnnotatedScreenshotService.CaptureAsync(
                    windowHandle,
                    controlTypeFilter: null,
                    maxElements: 75,
                    searchDepth: 15,
                    ImageFormat.Jpeg,
                    quality: 70,
                    interactiveOnly: true,
                    cancellationToken).ConfigureAwait(false);

                var textResult = await WindowsToolsBase.UIAutomationService.GetTextAsync(
                    elementId: null,
                    windowHandle,
                    includeChildren,
                    cancellationToken).ConfigureAwait(false);

                var windowInfo = await WindowsToolsBase.WindowService.GetWindowInfoAsync(handle, cancellationToken).ConfigureAwait(false);
                var elements = screenshot.Success && screenshot.Elements != null
                    ? await AssessmentToolHelpers.BuildElementEvidenceAsync(screenshot.Elements, cancellationToken).ConfigureAwait(false)
                    : [];
                var confidence = AssessmentScreenReadingAnalyzer.BuildConfidence(
                    textResult.Text,
                    elements,
                    screenshot.Success,
                    textResult.Success);

                var evidence = new AssessmentScreenReadingEvidence
                {
                    EvidenceId = evidenceId,
                    TimestampUtc = timestampUtc,
                    WindowHandle = windowHandle,
                    TargetWindow = windowInfo == null ? null : WindowInfoCompact.FromFull(windowInfo),
                    Reason = reason,
                    ScreenReadDelayApplied = true,
                    ReadingDelayMs = delayMs,
                    TextPreview = AssessmentToolHelpers.Preview(textResult.Text),
                    Confidence = confidence,
                    AnnotatedElements = elements,
                    Image = includeImage
                        ? new AssessmentImageMetadata
                        {
                            Data = screenshot.ImageData,
                            Format = screenshot.ImageFormat,
                            Width = screenshot.Width,
                            Height = screenshot.Height
                        }
                        : new AssessmentImageMetadata
                        {
                            Format = screenshot.ImageFormat,
                            Width = screenshot.Width,
                            Height = screenshot.Height
                        },
                    SourceToolsUsed = ["window_management.activate", "annotated_screenshot_service", "ui_automation.get_text"],
                    Success = screenshot.Success || textResult.Success,
                    Error = screenshot.Success || textResult.Success
                        ? null
                        : screenshot.ErrorMessage ?? textResult.ErrorMessage ?? "No screen-reading source succeeded."
                };

                AssessmentEvidenceStore.SaveScreenReading(evidence);
                return evidence;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var failed = CreateFailed(evidenceId, timestampUtc, windowHandle, reason, ex.Message);
            AssessmentEvidenceStore.SaveScreenReading(failed);
            return failed;
        }
    }

    private static AssessmentScreenReadingEvidence CreateFailed(
        string evidenceId,
        DateTimeOffset timestampUtc,
        string windowHandle,
        string? reason,
        string error)
    {
        return new AssessmentScreenReadingEvidence
        {
            EvidenceId = evidenceId,
            TimestampUtc = timestampUtc,
            WindowHandle = windowHandle,
            Reason = reason,
            ScreenReadDelayApplied = false,
            ReadingDelayMs = 0,
            Confidence = AssessmentScreenReadingAnalyzer.BuildConfidence(null, [], false, false),
            AnnotatedElements = [],
            SourceToolsUsed = [],
            Success = false,
            Error = error
        };
    }
}
