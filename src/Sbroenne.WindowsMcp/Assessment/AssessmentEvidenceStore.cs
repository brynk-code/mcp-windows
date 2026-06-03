using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using Sbroenne.WindowsMcp.Tools;

namespace Sbroenne.WindowsMcp.Assessment;

/// <summary>
/// JSONL-backed assessment evidence store.
/// </summary>
public static class AssessmentEvidenceStore
{
    private static readonly ConcurrentDictionary<string, AssessmentScreenReadingEvidence> ScreenReadings = new(StringComparer.Ordinal);
    private static readonly object FileLock = new();

    /// <summary>
    /// Maximum age for screen-reading evidence.
    /// </summary>
    public static TimeSpan RecentEvidenceMaxAge => TimeSpan.FromMinutes(GetPositiveInt("MCP_WINDOWS_EVIDENCE_MAX_AGE_MINUTES", 10));

    /// <summary>
    /// Saves screen-reading evidence.
    /// </summary>
    /// <param name="evidence">The evidence record.</param>
    public static void SaveScreenReading(AssessmentScreenReadingEvidence evidence)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        ScreenReadings[evidence.EvidenceId] = evidence;
        Append("screen_reading", evidence.TimestampUtc, evidence);
    }

    /// <summary>
    /// Tries to get recent screen-reading evidence for a window.
    /// </summary>
    /// <param name="evidenceId">Evidence identifier.</param>
    /// <param name="windowHandle">Expected window handle.</param>
    /// <param name="evidence">Resolved evidence.</param>
    /// <param name="error">Error message when evidence is invalid.</param>
    /// <returns>True when recent matching evidence exists.</returns>
    public static bool TryGetRecentScreenReading(
        string evidenceId,
        string windowHandle,
        out AssessmentScreenReadingEvidence? evidence,
        out string? error)
    {
        evidence = null;
        error = null;

        if (string.IsNullOrWhiteSpace(evidenceId))
        {
            error = "screenReadingEvidenceId is required.";
            return false;
        }

        if (!ScreenReadings.TryGetValue(evidenceId, out var found))
        {
            error = $"Screen-reading evidence '{evidenceId}' was not found in this MCP server process.";
            return false;
        }

        if (!found.Success)
        {
            error = $"Screen-reading evidence '{evidenceId}' did not succeed.";
            return false;
        }

        if (!string.Equals(found.WindowHandle, windowHandle, StringComparison.Ordinal))
        {
            error = $"Screen-reading evidence '{evidenceId}' belongs to window '{found.WindowHandle}', not '{windowHandle}'.";
            return false;
        }

        var age = DateTimeOffset.UtcNow - found.TimestampUtc;
        if (age > RecentEvidenceMaxAge)
        {
            error = string.Create(CultureInfo.InvariantCulture, $"Screen-reading evidence '{evidenceId}' is stale ({age.TotalSeconds:F0}s old).");
            return false;
        }

        evidence = found;
        return true;
    }

    /// <summary>
    /// Appends a click record to the JSONL store.
    /// </summary>
    /// <param name="record">The click record.</param>
    public static void SaveClick(AssessmentClickRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        Append("delayed_click", record.TimestampUtc, record);
    }

    /// <summary>
    /// Appends a typing record to the JSONL store.
    /// </summary>
    /// <param name="record">The typing record.</param>
    public static void SaveTyping(AssessmentTypingRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        Append("delayed_type", record.TimestampUtc, record);
    }

    /// <summary>
    /// Appends a key-sequence record to the JSONL store.
    /// </summary>
    /// <param name="record">The key-sequence record.</param>
    public static void SaveKeySequence(AssessmentKeySequenceRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        Append("delayed_key_sequence", record.TimestampUtc, record);
    }

    /// <summary>
    /// Appends a policy event to the JSONL store.
    /// </summary>
    /// <param name="record">The policy event.</param>
    public static void SavePolicyEvent(AssessmentPolicyEvent record)
    {
        ArgumentNullException.ThrowIfNull(record);
        Append("policy_event", record.TimestampUtc, record);
    }

    private static void Append(string recordType, DateTimeOffset timestampUtc, object record)
    {
        var envelope = new AssessmentEvidenceEnvelope
        {
            RecordType = recordType,
            TimestampUtc = timestampUtc,
            Record = record
        };

        var directory = GetEvidenceDirectory();
        Directory.CreateDirectory(directory);

        var filePath = Path.Combine(directory, $"{timestampUtc:yyyy-MM-dd}.jsonl");
        var json = JsonSerializer.Serialize(envelope, WindowsToolsBase.JsonOptions);

        lock (FileLock)
        {
            File.AppendAllText(filePath, json + Environment.NewLine);
        }
    }

    private static string GetEvidenceDirectory()
    {
        var overrideDir = Environment.GetEnvironmentVariable("MCP_WINDOWS_EVIDENCE_DIR");
        if (!string.IsNullOrWhiteSpace(overrideDir))
        {
            return overrideDir;
        }

        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(localAppData, "Sbroenne.WindowsMcp", "evidence");
    }

    private static int GetPositiveInt(string name, int defaultValue)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) && parsed > 0
            ? parsed
            : defaultValue;
    }
}
