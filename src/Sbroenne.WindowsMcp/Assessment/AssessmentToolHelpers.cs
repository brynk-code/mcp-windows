using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Sbroenne.WindowsMcp.Assessment.Tools;
using Sbroenne.WindowsMcp.Native;
using Sbroenne.WindowsMcp.Tools;

namespace Sbroenne.WindowsMcp.Assessment;

internal static class AssessmentToolHelpers
{
    public const int DefaultScreenReadDelayMs = 800;
    public const int DefaultClickDelayMs = 700;
    public const int DefaultTypingStartDelayMs = 700;
    public const int DefaultKeySequenceStartDelayMs = 450;
    public const int DefaultKeySequenceInterStepDelayMs = 90;

    public static string FailureJson(string errorCode, string error, string recoverySuggestion)
    {
        return JsonSerializer.Serialize(new
        {
            success = false,
            isError = true,
            errorCode,
            error,
            recoverySuggestion
        }, WindowsToolsBase.JsonOptions);
    }

    public static string FailureJson(string errorCode, string error, string recoverySuggestion, object data)
    {
        return JsonSerializer.Serialize(new
        {
            success = false,
            isError = true,
            errorCode,
            error,
            recoverySuggestion,
            data
        }, WindowsToolsBase.JsonOptions);
    }

    public static bool TryParseWindowHandle(string windowHandle, out nint handle, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(windowHandle))
        {
            handle = nint.Zero;
            error = "windowHandle is required. Get it from window_management(action='find').";
            return false;
        }

        if (!WindowHandleParser.TryParse(windowHandle, out handle) || handle == nint.Zero)
        {
            error = $"Invalid windowHandle '{windowHandle}'. Expected decimal string from window_management(handle).";
            return false;
        }

        return true;
    }

    public static int GetDelaySetting(string name, int defaultValue)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) && parsed >= 0
            ? parsed
            : defaultValue;
    }

    public static bool IsLiveGamblingActionAllowed()
    {
        var value = Environment.GetEnvironmentVariable("MCP_WINDOWS_ALLOW_LIVE_GAMBLING_ACTIONS");
        return !string.IsNullOrWhiteSpace(value) &&
            (value.Equals("1", StringComparison.OrdinalIgnoreCase) ||
             value.Equals("true", StringComparison.OrdinalIgnoreCase) ||
             value.Equals("yes", StringComparison.OrdinalIgnoreCase));
    }

    public static async Task<AssessmentElementEvidence[]> BuildElementEvidenceAsync(
        IEnumerable<AnnotatedElement> annotatedElements,
        CancellationToken cancellationToken)
    {
        var results = new List<AssessmentElementEvidence>();

        foreach (var annotated in annotatedElements)
        {
            cancellationToken.ThrowIfCancellationRequested();

            UIElementInfo? full = null;
            try
            {
                full = await WindowsToolsBase.UIAutomationService.ResolveElementAsync(annotated.Id, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                // Fall back to annotated metadata if the element went stale.
            }

            results.Add(new AssessmentElementEvidence
            {
                Index = annotated.Index,
                ElementId = annotated.Id,
                Name = full?.Name ?? annotated.Name,
                ControlType = full?.ControlType ?? annotated.Type,
                AutomationId = full?.AutomationId,
                ClassName = full?.ClassName,
                IsPassword = full?.IsPassword,
                SupportedPatterns = full?.SupportedPatterns ?? [],
                Click = annotated.Click,
                Value = full?.IsPassword == true ? null : full?.Value,
                IsEnabled = full?.IsEnabled
            });
        }

        return [.. results];
    }

    public static bool TryResolveTarget(
        AssessmentScreenReadingEvidence evidence,
        string? elementId,
        int? evidenceElementIndex,
        string? name,
        string? nameContains,
        string? controlType,
        out AssessmentElementEvidence? target,
        out string? error)
    {
        target = null;
        error = null;

        IEnumerable<AssessmentElementEvidence> candidates = evidence.AnnotatedElements;

        if (!string.IsNullOrWhiteSpace(elementId))
        {
            candidates = candidates.Where(item => string.Equals(item.ElementId, elementId, StringComparison.Ordinal));
        }

        if (evidenceElementIndex.HasValue)
        {
            candidates = candidates.Where(item => item.Index == evidenceElementIndex.Value);
        }

        if (!string.IsNullOrWhiteSpace(name))
        {
            candidates = candidates.Where(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(nameContains))
        {
            candidates = candidates.Where(item =>
                !string.IsNullOrWhiteSpace(item.Name) &&
                item.Name.Contains(nameContains, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(controlType))
        {
            candidates = candidates.Where(item => string.Equals(item.ControlType, controlType, StringComparison.OrdinalIgnoreCase));
        }

        var matches = candidates.Take(2).ToArray();
        if (matches.Length == 1)
        {
            target = matches[0];
            return true;
        }

        if (matches.Length > 1)
        {
            error = "Multiple evidence targets matched. Provide elementId or evidenceElementIndex.";
            return false;
        }

        error = "No target matched the provided selectors in the screen-reading evidence record.";
        return false;
    }

    public static async Task<AssessmentScreenReadingEvidence?> CapturePostActionSnapshotAsync(
        string windowHandle,
        string reason,
        CancellationToken cancellationToken)
    {
        try
        {
            using (AssessmentInteractionGuard.AllowRawPath("assessment_post_action_snapshot"))
            {
                return await AssessmentScreenReadingSnapshotTool.CaptureSnapshotAsync(
                    windowHandle,
                    reason,
                    includeImage: false,
                    includeChildren: true,
                    language: "en-US",
                    cancellationToken).ConfigureAwait(false);
            }
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    public static (int X, int Y) ToAbsoluteCoordinates(int[] click)
    {
        if (click.Length < 3)
        {
            return (click[0], click[1]);
        }

        var monitor = WindowsToolsBase.MonitorService.GetMonitor(click[2]);
        return monitor == null ? (click[0], click[1]) : (monitor.X + click[0], monitor.Y + click[1]);
    }

    public static string Preview(string? text, int maxLength = 2000)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var normalized = string.Join(" ", text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return normalized.Length <= maxLength ? normalized : normalized[..maxLength];
    }

    public static int CountWords(string text)
    {
        return text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
    }

    public static string HashSensitiveText(string text)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
