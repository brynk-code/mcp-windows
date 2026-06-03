using System.Text.Json.Serialization;

namespace Sbroenne.WindowsMcp.Assessment;

/// <summary>
/// Screen-reading evidence created before any visible-content-dependent action.
/// </summary>
public sealed record AssessmentScreenReadingEvidence
{
    /// <summary>Unique evidence identifier.</summary>
    public required string EvidenceId { get; init; }

    /// <summary>UTC timestamp for the evidence record.</summary>
    public required DateTimeOffset TimestampUtc { get; init; }

    /// <summary>Target window handle.</summary>
    public required string WindowHandle { get; init; }

    /// <summary>Target window metadata.</summary>
    public WindowInfoCompact? TargetWindow { get; init; }

    /// <summary>Caller-supplied reason for the read.</summary>
    public string? Reason { get; init; }

    /// <summary>Whether the screen-reading delay was applied.</summary>
    public required bool ScreenReadDelayApplied { get; init; }

    /// <summary>Reading delay in milliseconds.</summary>
    public required int ReadingDelayMs { get; init; }

    /// <summary>Compact visible text preview.</summary>
    public string? TextPreview { get; init; }

    /// <summary>Confidence summary for the screen-reading evidence.</summary>
    public ScreenReadingConfidence? Confidence { get; init; }

    /// <summary>Annotated screenshot elements.</summary>
    public required AssessmentElementEvidence[] AnnotatedElements { get; init; }

    /// <summary>Optional screenshot file path.</summary>
    public string? ScreenshotFilePath { get; init; }

    /// <summary>Optional inline image metadata.</summary>
    public AssessmentImageMetadata? Image { get; init; }

    /// <summary>Internal source tools/services used by the wrapper.</summary>
    public required string[] SourceToolsUsed { get; init; }

    /// <summary>Whether the read succeeded.</summary>
    public required bool Success { get; init; }

    /// <summary>Error message if the read failed.</summary>
    public string? Error { get; init; }
}

/// <summary>
/// Element metadata captured in an assessment evidence record.
/// </summary>
public sealed record AssessmentElementEvidence
{
    /// <summary>Annotated screenshot index.</summary>
    public required int Index { get; init; }

    /// <summary>Element identifier from UI Automation.</summary>
    public required string ElementId { get; init; }

    /// <summary>Human-readable element name.</summary>
    public string? Name { get; init; }

    /// <summary>Control type.</summary>
    public required string ControlType { get; init; }

    /// <summary>Automation ID if available.</summary>
    public string? AutomationId { get; init; }

    /// <summary>Class name if available.</summary>
    public string? ClassName { get; init; }

    /// <summary>Whether UI Automation marks the element as a password field.</summary>
    public bool? IsPassword { get; init; }

    /// <summary>Supported UI Automation patterns.</summary>
    public string[] SupportedPatterns { get; init; } = [];

    /// <summary>Click point as [x, y, monitorIndex].</summary>
    public required int[] Click { get; init; }

    /// <summary>Current value, omitted for password fields.</summary>
    public string? Value { get; init; }

    /// <summary>Whether the element is enabled.</summary>
    public bool? IsEnabled { get; init; }
}

/// <summary>
/// Image metadata returned by the screen-reading wrapper when requested.
/// </summary>
public sealed record AssessmentImageMetadata
{
    /// <summary>Image format.</summary>
    public string? Format { get; init; }

    /// <summary>Image width in pixels.</summary>
    public int? Width { get; init; }

    /// <summary>Image height in pixels.</summary>
    public int? Height { get; init; }

    /// <summary>Base64 image data when includeImage is true.</summary>
    public string? Data { get; init; }
}

/// <summary>
/// Confidence summary for a screen-reading evidence record.
/// </summary>
public sealed record ScreenReadingConfidence
{
    /// <summary>Overall confidence from 0 to 1.</summary>
    public required double Overall { get; init; }

    /// <summary>Evidence sources that contributed to confidence.</summary>
    public required string[] Source { get; init; }

    /// <summary>Whether the evidence appears complete enough to act on.</summary>
    public required bool CompleteEnoughToAct { get; init; }

    /// <summary>Missing evidence layers or context.</summary>
    public required string[] Missing { get; init; }

    /// <summary>Recommended staleness window in milliseconds.</summary>
    public required int StaleAfterMs { get; init; }

    /// <summary>Short reason for the confidence decision.</summary>
    public required string Reason { get; init; }

    /// <summary>Signals used to calculate confidence.</summary>
    public required string[] Signals { get; init; }
}

/// <summary>
/// Auditable plan generated before a delayed click.
/// </summary>
public sealed record AssessmentClickPlan
{
    /// <summary>Planned click action.</summary>
    public required string Action { get; init; }

    /// <summary>Evidence identifier used to justify the plan.</summary>
    public required string EvidenceId { get; init; }

    /// <summary>Chosen target element identifier, if any.</summary>
    public string? ChosenElementId { get; init; }

    /// <summary>Chosen annotated evidence index, if any.</summary>
    public int? ChosenIndex { get; init; }

    /// <summary>Overall click confidence from 0 to 1.</summary>
    public required double Confidence { get; init; }

    /// <summary>Whether the plan is actionable.</summary>
    public required bool Actionable { get; init; }

    /// <summary>Short reason for the plan decision.</summary>
    public required string Reason { get; init; }

    /// <summary>Preconditions checked before clicking.</summary>
    public required string[] Preconditions { get; init; }

    /// <summary>Expected verification after clicking.</summary>
    public required string Verification { get; init; }

    /// <summary>Top target candidates considered by the planner.</summary>
    public required AssessmentClickCandidate[] Candidates { get; init; }

    /// <summary>Risks associated with the chosen target or plan.</summary>
    public required string[] Risks { get; init; }
}

/// <summary>
/// Candidate target considered by the delayed-click planner.
/// </summary>
public sealed record AssessmentClickCandidate
{
    /// <summary>Candidate element identifier.</summary>
    public required string ElementId { get; init; }

    /// <summary>Annotated element index.</summary>
    public required int Index { get; init; }

    /// <summary>Control role or type.</summary>
    public string? Role { get; init; }

    /// <summary>Visible or accessible target name.</summary>
    public string? Name { get; init; }

    /// <summary>Candidate score from 0 to 1.</summary>
    public required double Score { get; init; }

    /// <summary>Positive signals that increased the score.</summary>
    public required string[] Signals { get; init; }

    /// <summary>Risk signals for this candidate.</summary>
    public required string[] Risks { get; init; }

    /// <summary>Click point as [x, y, monitorIndex].</summary>
    public required int[] Click { get; init; }
}

/// <summary>
/// Assessment delayed click record.
/// </summary>
public sealed record AssessmentClickRecord
{
    /// <summary>Unique click action identifier.</summary>
    public required string ClickActionId { get; init; }

    /// <summary>Input screen-reading evidence identifier.</summary>
    public required string ScreenReadingEvidenceId { get; init; }

    /// <summary>UTC timestamp for the click action.</summary>
    public required DateTimeOffset TimestampUtc { get; init; }

    /// <summary>Target window handle.</summary>
    public required string WindowHandle { get; init; }

    /// <summary>Resolved target metadata.</summary>
    public AssessmentElementEvidence? TargetMetadata { get; init; }

    /// <summary>Auditable click plan generated before execution.</summary>
    public AssessmentClickPlan? ClickPlan { get; init; }

    /// <summary>Whether the pre-click delay was applied.</summary>
    public required bool ClickDelayApplied { get; init; }

    /// <summary>Click delay in milliseconds.</summary>
    public required int ClickDelayMs { get; init; }

    /// <summary>Internal execution tool used.</summary>
    public string? WindowsMcpTool { get; init; }

    /// <summary>Post-click screen-reading evidence identifier.</summary>
    public string? PostClickEvidenceId { get; init; }

    /// <summary>Whether the click succeeded.</summary>
    public required bool Success { get; init; }

    /// <summary>Error code if failed.</summary>
    public string? ErrorCode { get; init; }

    /// <summary>Error message if failed.</summary>
    public string? Error { get; init; }
}

/// <summary>
/// Assessment delayed typing record.
/// </summary>
public sealed record AssessmentTypingRecord
{
    /// <summary>Unique typing action identifier.</summary>
    public required string TypingActionId { get; init; }

    /// <summary>Input screen-reading evidence identifier.</summary>
    public required string ScreenReadingEvidenceId { get; init; }

    /// <summary>UTC timestamp for the typing action.</summary>
    public required DateTimeOffset TimestampUtc { get; init; }

    /// <summary>Target window handle.</summary>
    public required string WindowHandle { get; init; }

    /// <summary>Resolved target metadata.</summary>
    public AssessmentElementEvidence? TargetMetadata { get; init; }

    /// <summary>Requested character count.</summary>
    public required int CharactersRequested { get; init; }

    /// <summary>Inserted character count excluding backspaces.</summary>
    public required int CharactersInserted { get; init; }

    /// <summary>Number of backspace corrections.</summary>
    public required int BackspaceCorrections { get; init; }

    /// <summary>Pre-thinking words per minute.</summary>
    public required double PreThinkingWordsPerMinute { get; init; }

    /// <summary>Effective words per minute after pauses and corrections.</summary>
    public required double EffectiveWordsPerMinute { get; init; }

    /// <summary>Number of thinking pauses in the plan.</summary>
    public required int ThinkingPauseCount { get; init; }

    /// <summary>Typing plan. Redacted for sensitive text.</summary>
    public HumanTypingPlan? TypingPlan { get; init; }

    /// <summary>Correction policy description.</summary>
    public required string CorrectionPolicy { get; init; }

    /// <summary>Correction events. Redacted for sensitive text.</summary>
    public required CorrectionEvent[] CorrectionEvents { get; init; }

    /// <summary>Final value verification result.</summary>
    public required FinalValueVerification FinalValueVerification { get; init; }

    /// <summary>Whether sensitive text was redacted from logs and response.</summary>
    public required bool SensitiveTextRedacted { get; init; }

    /// <summary>Optional text hash for non-reversible test correlation.</summary>
    public string? TextHash { get; init; }

    /// <summary>Whether the typing action succeeded.</summary>
    public required bool Success { get; init; }

    /// <summary>Error code if failed.</summary>
    public string? ErrorCode { get; init; }

    /// <summary>Error message if failed.</summary>
    public string? Error { get; init; }
}

/// <summary>
/// Assessment delayed key-sequence record.
/// </summary>
public sealed record AssessmentKeySequenceRecord
{
    /// <summary>Unique key-sequence action identifier.</summary>
    public required string KeySequenceActionId { get; init; }

    /// <summary>Input screen-reading evidence identifier.</summary>
    public required string ScreenReadingEvidenceId { get; init; }

    /// <summary>UTC timestamp for the key-sequence action.</summary>
    public required DateTimeOffset TimestampUtc { get; init; }

    /// <summary>Target window handle.</summary>
    public required string WindowHandle { get; init; }

    /// <summary>Caller-supplied purpose for the key sequence.</summary>
    public string? ActionPurpose { get; init; }

    /// <summary>Whether the pre-action delay was applied.</summary>
    public required bool KeyDelayApplied { get; init; }

    /// <summary>Pre-action delay in milliseconds.</summary>
    public required int KeyDelayMs { get; init; }

    /// <summary>Inter-step delay in milliseconds.</summary>
    public required int InterStepDelayMs { get; init; }

    /// <summary>Requested steps with typed text redacted to previews.</summary>
    public required AssessmentKeySequenceStep[] Steps { get; init; }

    /// <summary>Number of steps completed before success or failure.</summary>
    public required int StepsExecuted { get; init; }

    /// <summary>Whether foreground stayed on the target app before and during execution.</summary>
    public required bool ForegroundWindowVerified { get; init; }

    /// <summary>Post-action screen-reading evidence identifier.</summary>
    public string? PostActionEvidenceId { get; init; }

    /// <summary>Internal execution tool used.</summary>
    public string? WindowsMcpTool { get; init; }

    /// <summary>Whether the key sequence succeeded.</summary>
    public required bool Success { get; init; }

    /// <summary>Error code if failed.</summary>
    public string? ErrorCode { get; init; }

    /// <summary>Error message if failed.</summary>
    public string? Error { get; init; }
}

/// <summary>
/// One delayed key-sequence step. Use either Key or Text, not both.
/// </summary>
public sealed record AssessmentKeySequenceStep
{
    /// <summary>Keyboard key to press.</summary>
    public string? Key { get; init; }

    /// <summary>Modifier keys held while pressing Key.</summary>
    public ModifierKey Modifiers { get; init; } = ModifierKey.None;

    /// <summary>Short exact text to type, intended for dialog/ribbon fields only.</summary>
    public string? Text { get; init; }

    /// <summary>Optional delay after this step.</summary>
    public int? DelayMs { get; init; }

    /// <summary>Optional human-readable step note.</summary>
    public string? Note { get; init; }
}

/// <summary>
/// Final value verification metadata.
/// </summary>
public sealed record FinalValueVerification
{
    /// <summary>Whether verification was attempted.</summary>
    public required bool Attempted { get; init; }

    /// <summary>Whether verification succeeded.</summary>
    public bool? Success { get; init; }

    /// <summary>Reason verification was skipped or failed.</summary>
    public string? Reason { get; init; }

    /// <summary>Preview of the final readable value, omitted for sensitive text.</summary>
    public string? FinalValuePreview { get; init; }
}

/// <summary>
/// Generic policy event recorded in the JSONL audit stream.
/// </summary>
public sealed record AssessmentPolicyEvent
{
    /// <summary>Unique event identifier.</summary>
    public required string EventId { get; init; }

    /// <summary>UTC timestamp.</summary>
    public required DateTimeOffset TimestampUtc { get; init; }

    /// <summary>Policy event code.</summary>
    public required string EventCode { get; init; }

    /// <summary>Target wrapper tool.</summary>
    public required string ToolName { get; init; }

    /// <summary>Target window handle.</summary>
    public string? WindowHandle { get; init; }

    /// <summary>Related evidence identifier.</summary>
    public string? ScreenReadingEvidenceId { get; init; }

    /// <summary>Resolved target metadata.</summary>
    public AssessmentElementEvidence? TargetMetadata { get; init; }

    /// <summary>Event message.</summary>
    public required string Message { get; init; }
}

/// <summary>
/// JSONL envelope for audit records.
/// </summary>
public sealed record AssessmentEvidenceEnvelope
{
    /// <summary>Record type.</summary>
    public required string RecordType { get; init; }

    /// <summary>UTC timestamp.</summary>
    public required DateTimeOffset TimestampUtc { get; init; }

    /// <summary>Record payload.</summary>
    public required object Record { get; init; }
}

/// <summary>
/// Response shape used by assessment wrappers.
/// </summary>
public sealed record AssessmentToolResponse
{
    /// <summary>Whether the wrapper succeeded.</summary>
    public required bool Success { get; init; }

    /// <summary>Error code if failed.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ErrorCode { get; init; }

    /// <summary>Error message if failed.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Error { get; init; }

    /// <summary>Recovery suggestion if failed.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? RecoverySuggestion { get; init; }

    /// <summary>Response payload.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public object? Data { get; init; }
}
