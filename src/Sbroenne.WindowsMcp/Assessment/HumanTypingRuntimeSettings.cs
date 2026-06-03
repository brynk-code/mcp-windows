using System.Globalization;
using System.Text.Json;

namespace Sbroenne.WindowsMcp.Assessment;

/// <summary>
/// Live typing settings read at action time so pacing can be tuned without rebuilding.
/// </summary>
public sealed record HumanTypingRuntimeSettings
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip
    };

    /// <summary>Optional target WPM before composition pauses.</summary>
    public double? TargetWordsPerMinute { get; init; }

    /// <summary>Optional minimum WPM floor.</summary>
    public double? MinimumWordsPerMinute { get; init; }

    /// <summary>Optional target effective WPM after composition pauses.</summary>
    public double? TargetEffectiveWordsPerMinute { get; init; }

    /// <summary>Optional raw WPM for short answers.</summary>
    public double? ShortAnswerWordsPerMinute { get; init; }

    /// <summary>Optional raw WPM for paragraph responses.</summary>
    public double? ParagraphResponseWordsPerMinute { get; init; }

    /// <summary>Optional raw WPM for essays.</summary>
    public double? EssayWordsPerMinute { get; init; }

    /// <summary>Optional raw WPM for citation-heavy text.</summary>
    public double? CitationWordsPerMinute { get; init; }

    /// <summary>Optional switch for composition-style thinking pauses.</summary>
    public bool? AllowThinkingPauses { get; init; }

    /// <summary>Optional composition mode override.</summary>
    public string? CompositionMode { get; init; }

    /// <summary>Optional assignment type hint.</summary>
    public string? AssignmentType { get; init; }

    /// <summary>Optional subject profile hint.</summary>
    public string? Subject { get; init; }

    /// <summary>Optional pause intensity hint.</summary>
    public string? PauseIntensity { get; init; }

    /// <summary>Optional sentence-pause probability override.</summary>
    public double? SentencePauseProbability { get; init; }

    /// <summary>Optional paragraph-pause probability override.</summary>
    public double? ParagraphPauseProbability { get; init; }

    /// <summary>Optional source-pause probability override.</summary>
    public double? SourcePauseProbability { get; init; }

    /// <summary>Optional maximum single pause in seconds.</summary>
    public double? MaxSinglePauseSeconds { get; init; }

    /// <summary>Whether rare word-boundary pauses are enabled.</summary>
    public bool? AllowRareWordBoundaryPause { get; init; }

    /// <summary>Whether quote-boundary pauses are enabled.</summary>
    public bool? PauseBeforeQuotes { get; init; }

    /// <summary>Whether citation-boundary pauses are enabled.</summary>
    public bool? PauseAfterCitation { get; init; }

    /// <summary>Whether new-paragraph planning pauses are enabled.</summary>
    public bool? PauseBeforeNewParagraph { get; init; }

    /// <summary>Whether heading-boundary pauses are enabled.</summary>
    public bool? PauseAfterHeading { get; init; }

    /// <summary>Whether warmup slowdown is enabled.</summary>
    public bool? WarmupCurveEnabled { get; init; }

    /// <summary>Warmup slowdown percentage.</summary>
    public double? WarmupSlowdownPercent { get; init; }

    /// <summary>Warmup length in characters.</summary>
    public int? WarmupCharacters { get; init; }

    /// <summary>Whether long-text fatigue slowdown is enabled.</summary>
    public bool? FatigueCurveEnabled { get; init; }

    /// <summary>Maximum fatigue slowdown percentage.</summary>
    public double? FatigueSlowdownPercent { get; init; }

    /// <summary>Character index where fatigue starts.</summary>
    public int? FatigueStartsAfterCharacters { get; init; }

    /// <summary>Short-run motor timing variation from 0 to 1.</summary>
    public double? Burstiness { get; init; }

    /// <summary>Enabled typo styles.</summary>
    public string[]? TypoStyles { get; init; }

    /// <summary>Whether the wrapper should return the plan without typing.</summary>
    public bool? DryRunPlanOnly { get; init; }

    /// <summary>Optional checkpoint threshold in minutes before a long run starts.</summary>
    public double? MaxRunMinutesBeforeCheckpoint { get; init; }

    /// <summary>Whether fresh screen reading is recommended after long pauses.</summary>
    public bool? RequireFreshScreenReadAfterLongPause { get; init; }

    /// <summary>Whether to cancel when focus leaves the target window. The wrapper always enforces this.</summary>
    public bool? CancelOnFocusLoss { get; init; }

    /// <summary>Settings file path that was used, if any.</summary>
    public string? SourcePath { get; init; }

    /// <summary>
    /// Loads runtime settings from the configured file path or the executable directory.
    /// </summary>
    /// <returns>Runtime settings. Defaults are returned when no settings file exists.</returns>
    public static HumanTypingRuntimeSettings Load()
    {
        foreach (var path in GetCandidatePaths())
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                continue;
            }

            try
            {
                var json = File.ReadAllText(path);
                var settings = JsonSerializer.Deserialize<HumanTypingRuntimeSettings>(json, JsonOptions);
                return (settings ?? new HumanTypingRuntimeSettings()) with { SourcePath = path };
            }
            catch (JsonException)
            {
                return new HumanTypingRuntimeSettings { SourcePath = path };
            }
            catch (IOException)
            {
                return new HumanTypingRuntimeSettings { SourcePath = path };
            }
            catch (UnauthorizedAccessException)
            {
                return new HumanTypingRuntimeSettings { SourcePath = path };
            }
        }

        return new HumanTypingRuntimeSettings();
    }

    /// <summary>
    /// Applies the target WPM setting with environment-variable precedence.
    /// </summary>
    /// <returns>Effective target WPM.</returns>
    public double GetTargetWordsPerMinute()
    {
        var configured = TryGetEnvironmentDouble("MCP_WINDOWS_TYPING_WPM") ?? TargetWordsPerMinute;
        var target = configured ?? HumanTypingProfile.DefaultTargetWordsPerMinute;
        return Math.Max(target, GetMinimumWordsPerMinute());
    }

    /// <summary>
    /// Applies the minimum WPM setting with environment-variable precedence.
    /// </summary>
    /// <returns>Effective minimum WPM.</returns>
    public double GetMinimumWordsPerMinute()
    {
        return TryGetEnvironmentDouble("MCP_WINDOWS_TYPING_MIN_WPM") ??
            MinimumWordsPerMinute ??
            HumanTypingProfile.MinimumTargetWordsPerMinute;
    }

    /// <summary>
    /// Applies environment-variable precedence to the optional effective-WPM target.
    /// </summary>
    /// <returns>Effective target WPM, or null when not configured.</returns>
    public double? GetTargetEffectiveWordsPerMinute()
    {
        return TryGetEnvironmentDouble("MCP_WINDOWS_TYPING_EFFECTIVE_WPM") ?? TargetEffectiveWordsPerMinute;
    }

    private static IEnumerable<string?> GetCandidatePaths()
    {
        yield return Environment.GetEnvironmentVariable("MCP_WINDOWS_TYPING_SETTINGS_FILE");
        yield return Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "windows-mcp-schemas",
            "typing-runtime-settings.json"));
        yield return Path.Combine(AppContext.BaseDirectory, "typing-runtime-settings.json");
        yield return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Sbroenne.WindowsMcp",
            "typing-runtime-settings.json");
    }

    private static double? TryGetEnvironmentDouble(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }
}
