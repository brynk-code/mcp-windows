namespace Sbroenne.WindowsMcp.Assessment;

/// <summary>
/// Builds auditable target plans for assessment delayed clicks.
/// </summary>
public static class AssessmentClickPlanner
{
    private static readonly string[] DangerousTerms =
    [
        "submit", "finish", "final", "purchase", "buy", "pay", "delete", "remove",
        "discard", "withdraw", "deposit", "place bet", "submit bet", "cashier",
        "verify identity", "kyc", "sign out", "log out"
    ];

    /// <summary>
    /// Builds an auditable click plan from screen-reading evidence and caller selectors.
    /// </summary>
    /// <param name="evidence">Screen-reading evidence used for target discovery.</param>
    /// <param name="chosenTarget">Target selected by strict evidence resolution, if any.</param>
    /// <param name="elementId">Optional element identifier selector.</param>
    /// <param name="evidenceElementIndex">Optional annotated element index selector.</param>
    /// <param name="name">Optional exact name selector.</param>
    /// <param name="nameContains">Optional name-contains selector.</param>
    /// <param name="controlType">Optional control type selector.</param>
    /// <returns>An auditable click plan.</returns>
    public static AssessmentClickPlan BuildPlan(
        AssessmentScreenReadingEvidence evidence,
        AssessmentElementEvidence? chosenTarget,
        string? elementId,
        int? evidenceElementIndex,
        string? name,
        string? nameContains,
        string? controlType)
    {
        ArgumentNullException.ThrowIfNull(evidence);

        var candidates = evidence.AnnotatedElements
            .Select(item => ScoreCandidate(item, elementId, evidenceElementIndex, name, nameContains, controlType))
            .OrderByDescending(item => item.Score)
            .ThenBy(item => item.Index)
            .Take(8)
            .ToArray();
        var chosenCandidate = chosenTarget == null
            ? null
            : candidates.FirstOrDefault(item =>
                string.Equals(item.ElementId, chosenTarget.ElementId, StringComparison.Ordinal) &&
                item.Index == chosenTarget.Index);
        var risks = chosenCandidate?.Risks ?? [];
        var confidence = chosenCandidate?.Score ?? 0;
        var confidenceAdjusted = evidence.Confidence == null
            ? confidence
            : Math.Round(confidence * Math.Max(0.25, evidence.Confidence.Overall), 2);
        var actionable = chosenTarget != null && confidenceAdjusted >= 0.35;

        return new AssessmentClickPlan
        {
            Action = "click",
            EvidenceId = evidence.EvidenceId,
            ChosenElementId = chosenTarget?.ElementId,
            ChosenIndex = chosenTarget?.Index,
            Confidence = confidenceAdjusted,
            Actionable = actionable,
            Reason = BuildReason(chosenTarget, confidenceAdjusted, risks),
            Preconditions =
            [
                "screen_reading_evidence_recent",
                "target_resolved_from_evidence",
                "foreground_window_verified_by_wrapper",
                "click_delay_required"
            ],
            Verification = "fresh screen read should confirm the expected page or control state changed",
            Candidates = candidates,
            Risks = [.. risks]
        };
    }

    private static AssessmentClickCandidate ScoreCandidate(
        AssessmentElementEvidence item,
        string? elementId,
        int? evidenceElementIndex,
        string? name,
        string? nameContains,
        string? controlType)
    {
        var signals = new List<string>();
        var risks = new List<string>();
        var score = 0.08;

        if (!string.IsNullOrWhiteSpace(elementId) &&
            string.Equals(item.ElementId, elementId, StringComparison.Ordinal))
        {
            signals.Add("element_id_exact");
            score += 0.45;
        }

        if (evidenceElementIndex.HasValue && item.Index == evidenceElementIndex.Value)
        {
            signals.Add("evidence_index_exact");
            score += 0.40;
        }

        if (!string.IsNullOrWhiteSpace(name) &&
            string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase))
        {
            signals.Add("name_exact");
            score += 0.30;
        }

        if (!string.IsNullOrWhiteSpace(nameContains) &&
            !string.IsNullOrWhiteSpace(item.Name) &&
            item.Name.Contains(nameContains, StringComparison.OrdinalIgnoreCase))
        {
            signals.Add("name_contains");
            score += 0.22;
        }

        if (!string.IsNullOrWhiteSpace(controlType) &&
            string.Equals(item.ControlType, controlType, StringComparison.OrdinalIgnoreCase))
        {
            signals.Add("control_type_match");
            score += 0.15;
        }

        if (item.IsEnabled == true)
        {
            signals.Add("enabled");
            score += 0.08;
        }
        else if (item.IsEnabled == false)
        {
            risks.Add("disabled_control");
            score -= 0.12;
        }

        if (item.Click.Length >= 2)
        {
            signals.Add("click_point_available");
            score += 0.05;
        }
        else
        {
            risks.Add("missing_click_point");
            score -= 0.18;
        }

        if (item.SupportedPatterns.Any(pattern => pattern.Contains("Invoke", StringComparison.OrdinalIgnoreCase)))
        {
            signals.Add("invoke_pattern_available");
            score += 0.04;
        }

        AddRiskSignals(item, risks);

        return new AssessmentClickCandidate
        {
            ElementId = item.ElementId,
            Index = item.Index,
            Role = item.ControlType,
            Name = item.Name,
            Score = Math.Round(Math.Clamp(score, 0, 0.99), 2),
            Signals = [.. signals.Distinct(StringComparer.Ordinal)],
            Risks = [.. risks.Distinct(StringComparer.Ordinal)],
            Click = item.Click
        };
    }

    private static void AddRiskSignals(AssessmentElementEvidence item, List<string> risks)
    {
        var haystacks = new[] { item.Name, item.AutomationId, item.ClassName };
        if (DangerousTerms.Any(term => ContainsAny(haystacks, term)))
        {
            risks.Add("dangerous_or_irreversible_label");
        }

        if (ContainsAny(haystacks, "address and search") ||
            ContainsAny(haystacks, "address bar"))
        {
            risks.Add("browser_chrome_possible");
        }
    }

    private static string BuildReason(
        AssessmentElementEvidence? target,
        double confidence,
        string[] risks)
    {
        if (target == null)
        {
            return "no strict evidence target was resolved";
        }

        if (risks.Length > 0)
        {
            return $"target resolved with {risks.Length} risk signal(s)";
        }

        return confidence >= 0.70
            ? "target resolved from strong evidence selectors"
            : "target resolved from evidence with moderate confidence";
    }

    private static bool ContainsAny(IEnumerable<string?> haystacks, string term)
    {
        return haystacks.Any(haystack =>
            !string.IsNullOrWhiteSpace(haystack) &&
            haystack.Contains(term, StringComparison.OrdinalIgnoreCase));
    }
}
