using System.Text.Json;
using Sbroenne.WindowsMcp.Assessment;

namespace Sbroenne.WindowsMcp.Tests.Unit;

public sealed class AssessmentInteractionGuardTests
{
    [Fact]
    public void BlocksRawBrowserInteraction_WhenWrapperOnly_ReturnsTrue()
    {
        var previous = Environment.GetEnvironmentVariable("MCP_WINDOWS_WRAPPER_ONLY");
        try
        {
            Environment.SetEnvironmentVariable("MCP_WINDOWS_WRAPPER_ONLY", "1");

            Assert.True(AssessmentInteractionGuard.BlocksRawBrowserInteraction("ui_read", RawInteractionKind.Read));
            Assert.True(AssessmentInteractionGuard.BlocksRawBrowserInteraction("ui_click", RawInteractionKind.Click));
            Assert.False(AssessmentInteractionGuard.BlocksRawBrowserInteraction("keyboard_control", RawInteractionKind.KeyboardHotkey));
        }
        finally
        {
            Environment.SetEnvironmentVariable("MCP_WINDOWS_WRAPPER_ONLY", previous);
        }
    }

    [Fact]
    public void AllowRawPath_WhenWrapperOnly_SuppressesBlockingInsideScope()
    {
        var previous = Environment.GetEnvironmentVariable("MCP_WINDOWS_WRAPPER_ONLY");
        try
        {
            Environment.SetEnvironmentVariable("MCP_WINDOWS_WRAPPER_ONLY", "1");

            using (AssessmentInteractionGuard.AllowRawPath("assessment_delayed_type"))
            {
                Assert.False(AssessmentInteractionGuard.BlocksRawBrowserInteraction("ui_type", RawInteractionKind.Type));
            }

            Assert.True(AssessmentInteractionGuard.BlocksRawBrowserInteraction("ui_type", RawInteractionKind.Type));
        }
        finally
        {
            Environment.SetEnvironmentVariable("MCP_WINDOWS_WRAPPER_ONLY", previous);
        }
    }

    [Fact]
    public void BlockedToolJson_ReturnsRawInteractionBlockedPayload()
    {
        var json = AssessmentInteractionGuard.BlockedToolJson("ui_read", "Use assessment_screen_reading_snapshot.");

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        Assert.False(root.GetProperty("success").GetBoolean());
        Assert.Equal("raw_interaction_blocked", root.GetProperty("errorCode").GetString());
        Assert.Contains("assessment_screen_reading_snapshot", root.GetProperty("recoverySuggestion").GetString(), StringComparison.Ordinal);
    }
}
