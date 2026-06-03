using System.ComponentModel;
using System.Runtime.Versioning;
using ModelContextProtocol.Server;
using Sbroenne.WindowsMcp.Tools;

namespace Sbroenne.WindowsMcp.Assessment.Tools;

/// <summary>
/// MCP tool for assessment delayed clicks.
/// </summary>
[SupportedOSPlatform("windows")]
[McpServerToolType]
public static partial class AssessmentDelayedClickTool
{
    /// <summary>
    /// Applies a delay and clicks a target resolved from recent screen-reading evidence.
    /// </summary>
    [McpServerTool(Name = "assessment_delayed_click", Title = "Assessment Delayed Click", Destructive = true, OpenWorld = false)]
    public static async partial Task<string> ExecuteAsync(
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
        var clickActionId = "click_" + Guid.NewGuid().ToString("N");
        var timestampUtc = DateTimeOffset.UtcNow;

        if (!AssessmentToolHelpers.TryParseWindowHandle(windowHandle, out _, out var handleError))
        {
            return AssessmentToolHelpers.FailureJson("invalid_window_handle", handleError ?? "Invalid window handle.", "Use window_management(action='find') first.");
        }

        if (!AssessmentEvidenceStore.TryGetRecentScreenReading(screenReadingEvidenceId, windowHandle, out var evidence, out var evidenceError) || evidence == null)
        {
            return AssessmentToolHelpers.FailureJson("missing_or_stale_evidence", evidenceError ?? "Missing screen-reading evidence.", "Call assessment_screen_reading_snapshot immediately before clicking.");
        }

        var resolvedTarget = AssessmentToolHelpers.TryResolveTarget(
            evidence,
            elementId,
            evidenceElementIndex,
            name,
            nameContains,
            controlType,
            out var target,
            out var targetError);
        var clickPlan = AssessmentClickPlanner.BuildPlan(
            evidence,
            target,
            elementId,
            evidenceElementIndex,
            name,
            nameContains,
            controlType);

        if (!resolvedTarget || target == null)
        {
            return AssessmentToolHelpers.FailureJson(
                "target_not_in_evidence",
                targetError ?? "Target not found in evidence.",
                "Use an elementId or evidenceElementIndex from assessment_screen_reading_snapshot.",
                new { clickPlan });
        }

        if (AssessmentTargetClassifier.IsBlockedGamblingAction(target) && !AssessmentToolHelpers.IsLiveGamblingActionAllowed())
        {
            var policyEvent = new AssessmentPolicyEvent
            {
                EventId = "policy_" + Guid.NewGuid().ToString("N"),
                TimestampUtc = DateTimeOffset.UtcNow,
                EventCode = "gambling_safety_blocked",
                ToolName = "assessment_delayed_click",
                WindowHandle = windowHandle,
                ScreenReadingEvidenceId = screenReadingEvidenceId,
                TargetMetadata = target,
                Message = "Blocked live wagering, payment, cashier, or KYC-like control."
            };
            AssessmentEvidenceStore.SavePolicyEvent(policyEvent);

            var blockedRecord = new AssessmentClickRecord
            {
                ClickActionId = clickActionId,
                ScreenReadingEvidenceId = screenReadingEvidenceId,
                TimestampUtc = timestampUtc,
                WindowHandle = windowHandle,
                TargetMetadata = target,
                ClickPlan = clickPlan,
                ClickDelayApplied = false,
                ClickDelayMs = 0,
                Success = false,
                ErrorCode = "gambling_safety_blocked",
                Error = policyEvent.Message
            };
            AssessmentEvidenceStore.SaveClick(blockedRecord);

            return AssessmentToolHelpers.FailureJson(
                "gambling_safety_blocked",
                policyEvent.Message,
                "Use sandbox/test controls, or set MCP_WINDOWS_ALLOW_LIVE_GAMBLING_ACTIONS=1 only in explicit non-default test configuration.",
                new { clickPlan });
        }

        var delayMs = AssessmentToolHelpers.GetDelaySetting("MCP_WINDOWS_CLICK_DELAY_MS", AssessmentToolHelpers.DefaultClickDelayMs);

        using (AssessmentInteractionGuard.AllowRawPath("assessment_delayed_click"))
        {
            if (delayMs > 0)
            {
                await Task.Delay(delayMs, cancellationToken).ConfigureAwait(false);
            }

            UIAutomationResult? semanticResult = null;
            MouseControlResult? mouseResult = null;
            string executionTool;

            if (!string.IsNullOrWhiteSpace(target.ElementId))
            {
                semanticResult = await WindowsToolsBase.UIAutomationService.ClickElementAsync(
                    target.ElementId,
                    windowHandle,
                    cancellationToken).ConfigureAwait(false);
                executionTool = "ui_automation.click";
            }
            else
            {
                executionTool = "mouse_control.click";
            }

            if (semanticResult is not { Success: true } && target.Click.Length >= 2)
            {
                var (x, y) = AssessmentToolHelpers.ToAbsoluteCoordinates(target.Click);
                mouseResult = await WindowsToolsBase.MouseInputService.ClickAsync(x, y, cancellationToken: cancellationToken).ConfigureAwait(false);
                executionTool = "mouse_control.click";
            }

            var success = semanticResult?.Success == true || mouseResult?.Success == true;
            AssessmentScreenReadingEvidence? postEvidence = null;
            if (success && postClickSnapshot)
            {
                postEvidence = await AssessmentToolHelpers.CapturePostActionSnapshotAsync(
                    windowHandle,
                    "post-click verification",
                    cancellationToken).ConfigureAwait(false);
            }

            var error = semanticResult?.ErrorMessage ?? mouseResult?.Error;
            var record = new AssessmentClickRecord
            {
                ClickActionId = clickActionId,
                ScreenReadingEvidenceId = screenReadingEvidenceId,
                TimestampUtc = timestampUtc,
                WindowHandle = windowHandle,
                TargetMetadata = target,
                ClickPlan = clickPlan,
                ClickDelayApplied = true,
                ClickDelayMs = delayMs,
                WindowsMcpTool = executionTool,
                PostClickEvidenceId = postEvidence?.EvidenceId,
                Success = success,
                ErrorCode = success ? null : "click_failed",
                Error = success ? null : error ?? "Click failed."
            };
            AssessmentEvidenceStore.SaveClick(record);

            if (!success)
            {
                return AssessmentToolHelpers.FailureJson(
                    "click_failed",
                    record.Error ?? "Click failed.",
                    "Call assessment_screen_reading_snapshot again and retry with a fresh evidence target.",
                    new { clickPlan = record.ClickPlan });
            }

            return WindowsToolsBase.Ok(new
            {
                clickActionId = record.ClickActionId,
                screenReadingEvidenceId = record.ScreenReadingEvidenceId,
                targetMetadata = record.TargetMetadata,
                clickPlan = record.ClickPlan,
                clickDelayApplied = record.ClickDelayApplied,
                clickDelayMs = record.ClickDelayMs,
                windowsMcpTool = record.WindowsMcpTool,
                postClickEvidenceId = record.PostClickEvidenceId
            });
        }
    }
}
