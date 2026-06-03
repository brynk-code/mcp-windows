namespace Sbroenne.WindowsMcp.Assessment;

/// <summary>
/// Builds compact confidence summaries for assessment screen-reading evidence.
/// </summary>
public static class AssessmentScreenReadingAnalyzer
{
    private const int DefaultStaleAfterMs = 30_000;

    /// <summary>
    /// Builds a confidence object from the available screen-reading sources.
    /// </summary>
    /// <param name="text">Visible text gathered by UI Automation or OCR.</param>
    /// <param name="elements">Annotated UI elements captured for the window.</param>
    /// <param name="screenshotSucceeded">Whether screenshot capture succeeded.</param>
    /// <param name="textSucceeded">Whether text extraction succeeded.</param>
    /// <returns>A compact screen-reading confidence summary.</returns>
    public static ScreenReadingConfidence BuildConfidence(
        string? text,
        AssessmentElementEvidence[] elements,
        bool screenshotSucceeded,
        bool textSucceeded)
    {
        ArgumentNullException.ThrowIfNull(elements);

        var source = new List<string>();
        var signals = new List<string>();
        var missing = new List<string>();
        var score = 0.10;
        var hasText = textSucceeded && !string.IsNullOrWhiteSpace(text);
        var hasElements = elements.Length > 0;

        if (hasText)
        {
            source.Add("uia_text");
            signals.Add("visible_text_present");
            score += 0.35;
        }
        else
        {
            missing.Add("visible_text");
        }

        if (hasElements)
        {
            source.Add("annotated_elements");
            signals.Add($"annotated_elements:{elements.Length}");
            score += 0.30;
        }
        else
        {
            missing.Add("annotated_elements");
        }

        if (screenshotSucceeded)
        {
            source.Add("annotated_screenshot");
            signals.Add("screenshot_available");
            score += 0.20;
        }
        else
        {
            missing.Add("screenshot");
        }

        if (elements.Any(item => item.IsEnabled == false))
        {
            signals.Add("disabled_controls_present");
            score -= 0.03;
        }

        if (ContainsAny(text, ["loading", "please wait", "spinner", "working"]))
        {
            signals.Add("loading_text_present");
            missing.Add("settled_page_state");
            score -= 0.18;
        }

        if (ContainsAny(text, ["modal", "dialog", "popup", "unsaved", "are you sure"]))
        {
            signals.Add("dialog_or_warning_text_present");
            score -= 0.08;
        }

        if (!hasText && !hasElements)
        {
            missing.Add("actionable_visible_context");
        }

        var rounded = Math.Round(Math.Clamp(score, 0, 0.98), 2);
        var completeEnoughToAct = rounded >= 0.55 && !missing.Contains("actionable_visible_context", StringComparer.Ordinal);

        return new ScreenReadingConfidence
        {
            Overall = rounded,
            Source = [.. source.Distinct(StringComparer.Ordinal)],
            CompleteEnoughToAct = completeEnoughToAct,
            Missing = [.. missing.Distinct(StringComparer.Ordinal)],
            StaleAfterMs = GetStaleAfterMs(),
            Reason = BuildReason(completeEnoughToAct, hasText, hasElements, screenshotSucceeded),
            Signals = [.. signals.Distinct(StringComparer.Ordinal)]
        };
    }

    private static int GetStaleAfterMs()
    {
        var configured = AssessmentToolHelpers.GetDelaySetting(
            "MCP_WINDOWS_SCREEN_READING_STALE_AFTER_MS",
            DefaultStaleAfterMs);
        return configured == 0 ? DefaultStaleAfterMs : configured;
    }

    private static string BuildReason(
        bool completeEnoughToAct,
        bool hasText,
        bool hasElements,
        bool screenshotSucceeded)
    {
        if (completeEnoughToAct)
        {
            return "visible text or annotated targets are available for action planning";
        }

        if (!hasText && !hasElements)
        {
            return "no visible text or annotated target evidence was available";
        }

        return screenshotSucceeded
            ? "partial evidence is available but missing context lowers confidence"
            : "text or target evidence is available but screenshot evidence is missing";
    }

    private static bool ContainsAny(string? text, IEnumerable<string> terms)
    {
        return !string.IsNullOrWhiteSpace(text) &&
            terms.Any(term => text.Contains(term, StringComparison.OrdinalIgnoreCase));
    }
}
