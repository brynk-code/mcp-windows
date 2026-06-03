using System.Text.Json;
using ModelContextProtocol.Protocol;
using Sbroenne.WindowsMcp.Tools;

namespace Sbroenne.WindowsMcp.Assessment;

/// <summary>
/// Central policy gate for wrapper-only assessment interaction mode.
/// </summary>
public static class AssessmentInteractionGuard
{
    private static readonly AsyncLocal<string?> AllowedRawPath = new();

    /// <summary>
    /// Gets a value indicating whether wrapper-only mode is enabled.
    /// </summary>
    public static bool IsWrapperOnlyMode => IsTruthy(Environment.GetEnvironmentVariable("MCP_WINDOWS_WRAPPER_ONLY"));

    /// <summary>
    /// Allows raw service/tool paths while an assessment wrapper is running.
    /// </summary>
    /// <param name="wrapperToolName">The wrapper tool that owns the raw internal path.</param>
    /// <returns>A disposable scope that restores the previous context.</returns>
    public static IDisposable AllowRawPath(string wrapperToolName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(wrapperToolName);

        var previous = AllowedRawPath.Value;
        AllowedRawPath.Value = wrapperToolName;
        return new RawPathScope(previous);
    }

    /// <summary>
    /// Determines whether an external raw browser interaction should be blocked.
    /// </summary>
    /// <param name="toolName">The raw tool name.</param>
    /// <param name="kind">The raw interaction kind.</param>
    /// <returns>True when the call should return a policy failure.</returns>
    public static bool BlocksRawBrowserInteraction(string toolName, RawInteractionKind kind)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(toolName);

        if (!IsWrapperOnlyMode || !string.IsNullOrEmpty(AllowedRawPath.Value))
        {
            return false;
        }

        return kind switch
        {
            RawInteractionKind.Find or
            RawInteractionKind.Read or
            RawInteractionKind.Screenshot or
            RawInteractionKind.Click or
            RawInteractionKind.Type => true,
            RawInteractionKind.MouseClickLike => true,
            RawInteractionKind.KeyboardTextEntry => true,
            RawInteractionKind.KeyboardHotkey => false,
            _ => false
        };
    }

    /// <summary>
    /// Serializes a raw interaction blocked result.
    /// </summary>
    /// <param name="toolName">The blocked tool name.</param>
    /// <param name="recoveryHint">The recovery hint for callers.</param>
    /// <returns>JSON error payload.</returns>
    public static string BlockedToolJson(string toolName, string recoveryHint)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(toolName);
        ArgumentException.ThrowIfNullOrWhiteSpace(recoveryHint);

        return JsonSerializer.Serialize(new
        {
            success = false,
            isError = true,
            errorCode = "raw_interaction_blocked",
            error = $"Raw tool '{toolName}' is blocked while MCP_WINDOWS_WRAPPER_ONLY=1.",
            recoverySuggestion = recoveryHint
        }, WindowsToolsBase.JsonOptions);
    }

    /// <summary>
    /// Creates a failed MCP call result for a blocked raw interaction.
    /// </summary>
    public static CallToolResult BlockedToolResult(string toolName, string recoveryHint) =>
        new()
        {
            Content =
            [
                new TextContentBlock
                {
                    Text = BlockedToolJson(toolName, recoveryHint)
                }
            ],
            IsError = true
        };

    private static bool IsTruthy(string? value)
    {
        return !string.IsNullOrWhiteSpace(value) &&
            (value.Equals("1", StringComparison.OrdinalIgnoreCase) ||
             value.Equals("true", StringComparison.OrdinalIgnoreCase) ||
             value.Equals("yes", StringComparison.OrdinalIgnoreCase) ||
             value.Equals("on", StringComparison.OrdinalIgnoreCase));
    }

    private sealed class RawPathScope : IDisposable
    {
        private readonly string? _previous;
        private bool _disposed;

        public RawPathScope(string? previous)
        {
            _previous = previous;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            AllowedRawPath.Value = _previous;
            _disposed = true;
        }
    }
}

/// <summary>
/// Raw interaction categories used by wrapper-only blocking policy.
/// </summary>
public enum RawInteractionKind
{
    /// <summary>Raw UI discovery.</summary>
    Find,

    /// <summary>Raw visible-content reading.</summary>
    Read,

    /// <summary>Raw screenshot capture.</summary>
    Screenshot,

    /// <summary>Raw semantic click.</summary>
    Click,

    /// <summary>Raw semantic text entry.</summary>
    Type,

    /// <summary>Raw mouse click, double-click, right-click, middle-click, drag, or scroll.</summary>
    MouseClickLike,

    /// <summary>Raw keyboard type or sequence action.</summary>
    KeyboardTextEntry,

    /// <summary>Raw keyboard hotkey/window chrome operation.</summary>
    KeyboardHotkey
}
