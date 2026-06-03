namespace Sbroenne.WindowsMcp.Assessment;

/// <summary>
/// Conservatively classifies assessment typing targets.
/// </summary>
public static class AssessmentTargetClassifier
{
    private static readonly string[] SensitiveOrExactTerms =
    [
        "password", "email", "phone", "code", "otp", "number", "date", "url", "search",
        "username", "account", "payment", "amount", "stake", "bet", "bet slip", "betslip",
        "deposit", "withdraw", "cashier", "kyc", "ssn", "dob", "address", "id",
        "identity", "verification", "verify identity", "exact", "short answer", "fill in",
        "token", "credential", "pin", "card", "bank", "routing"
    ];

    private static readonly string[] FreeTextPurposeTerms =
    [
        "free text", "note", "comment", "explanation", "description", "message", "textarea",
        "essay", "feedback", "reason", "details"
    ];

    private static readonly string[] FreeTextControlTypes =
    [
        "Document", "Edit", "TextBox", "Pane"
    ];

    /// <summary>
    /// Classifies a typing target.
    /// </summary>
    /// <param name="inputPurpose">Caller-supplied purpose.</param>
    /// <param name="sensitiveText">Whether the caller marked text sensitive.</param>
    /// <param name="target">Target element metadata.</param>
    /// <param name="evidenceText">Visible text from evidence.</param>
    /// <param name="textLength">Text length to be typed.</param>
    /// <param name="wordCount">Word count to be typed.</param>
    /// <returns>A conservative target classification.</returns>
    public static TargetClassification Classify(
        string? inputPurpose,
        bool sensitiveText,
        AssessmentElementEvidence? target,
        string? evidenceText,
        int textLength,
        int wordCount)
    {
        var signals = new List<string>();

        if (sensitiveText)
        {
            signals.Add("caller_sensitive_text");
            return Sensitive("caller marked sensitiveText=true", signals);
        }

        if (target == null)
        {
            signals.Add("missing_target_metadata");
            return Sensitive("target metadata is unknown", signals);
        }

        if (target.IsPassword == true)
        {
            signals.Add("uia_is_password");
            return Sensitive("target is a password field", signals);
        }

        var haystacks = new[]
        {
            inputPurpose,
            target.Name,
            target.AutomationId,
            target.ClassName,
            target.ControlType,
            evidenceText
        };

        foreach (var term in SensitiveOrExactTerms)
        {
            if (ContainsAny(haystacks, term))
            {
                signals.Add($"matched_sensitive_term:{term}");
            }
        }

        if (signals.Count > 0)
        {
            return Sensitive("target metadata suggests sensitive, exact, structured, money, account, or identity entry", signals);
        }

        if (textLength < 80 || wordCount < 12)
        {
            signals.Add("short_text");
            return new TargetClassification(false, true, "text is too short for free-text typo simulation", [.. signals]);
        }

        var purposeLooksFreeText = ContainsAny([inputPurpose], FreeTextPurposeTerms);
        if (purposeLooksFreeText)
        {
            signals.Add("free_text_input_purpose");
        }

        var typeLooksFreeText = FreeTextControlTypes.Any(type =>
            string.Equals(type, target.ControlType, StringComparison.OrdinalIgnoreCase));
        if (typeLooksFreeText)
        {
            signals.Add($"free_text_control_type:{target.ControlType}");
        }

        var nameLooksLongFreeText = ContainsAny([target.Name, target.AutomationId, target.ClassName], FreeTextPurposeTerms);
        if (nameLooksLongFreeText)
        {
            signals.Add("free_text_target_label");
        }

        if (purposeLooksFreeText && (typeLooksFreeText || nameLooksLongFreeText))
        {
            return new TargetClassification(true, false, "eligible long free-text target", [.. signals]);
        }

        signals.Add("insufficient_positive_free_text_signals");
        return new TargetClassification(false, true, "unknown or insufficiently classified target", [.. signals]);
    }

    /// <summary>
    /// Determines whether a target label should be blocked by gambling safety policy.
    /// </summary>
    /// <param name="target">Resolved target metadata.</param>
    /// <returns>True when the action implies live wagering, money movement, payment, or KYC.</returns>
    public static bool IsBlockedGamblingAction(AssessmentElementEvidence? target)
    {
        if (target == null)
        {
            return false;
        }

        var haystacks = new[] { target.Name, target.AutomationId, target.ClassName };
        var blocked = new[]
        {
            "place bet", "submit bet", "confirm wager", "deposit", "withdraw",
            "cashier", "add payment", "verify identity", "kyc"
        };

        return ContainsAny(haystacks, blocked);
    }

    private static TargetClassification Sensitive(string reason, List<string> signals)
    {
        return new TargetClassification(false, true, reason, [.. signals]);
    }

    private static bool ContainsAny(IEnumerable<string?> haystacks, string term)
    {
        return haystacks.Any(haystack =>
            !string.IsNullOrWhiteSpace(haystack) &&
            haystack.Contains(term, StringComparison.OrdinalIgnoreCase));
    }

    private static bool ContainsAny(IEnumerable<string?> haystacks, IEnumerable<string> terms)
    {
        return terms.Any(term => ContainsAny(haystacks, term));
    }
}

/// <summary>
/// Conservative classification result for a typing target.
/// </summary>
/// <param name="IsEligibleFreeText">Whether typo simulation may be enabled.</param>
/// <param name="IsSensitiveOrExact">Whether the target is sensitive, exact, structured, or unknown.</param>
/// <param name="Reason">Classification reason.</param>
/// <param name="MatchedSignals">Matched classification signals.</param>
public sealed record TargetClassification(
    bool IsEligibleFreeText,
    bool IsSensitiveOrExact,
    string Reason,
    string[] MatchedSignals);
