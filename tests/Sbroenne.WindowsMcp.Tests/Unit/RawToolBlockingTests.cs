using System.Text.Json;
using ModelContextProtocol.Protocol;
using Sbroenne.WindowsMcp.Automation.Tools;
using Sbroenne.WindowsMcp.Models;
using Sbroenne.WindowsMcp.Tools;

namespace Sbroenne.WindowsMcp.Tests.Unit;

public sealed class RawToolBlockingTests
{
    [Fact]
    public async Task RawInteractionTools_WhenWrapperOnly_ReturnRawInteractionBlocked()
    {
        var previous = Environment.GetEnvironmentVariable("MCP_WINDOWS_WRAPPER_ONLY");
        try
        {
            Environment.SetEnvironmentVariable("MCP_WINDOWS_WRAPPER_ONLY", "1");

            await AssertBlockedAsync(await UIFindTool.ExecuteAsync(
                "1", null, null, null, null, null, null, null, 1, false, false, null, null, 5000, false, CancellationToken.None));

            await AssertBlockedAsync(await UIReadTool.ExecuteAsync(
                "1", null, null, null, null, null, null, 1, false, null, false, CancellationToken.None));

            await AssertBlockedAsync(await UIClickTool.ExecuteAsync(
                "1", null, null, null, null, null, null, 1, false, CancellationToken.None));

            await AssertBlockedAsync(await UITypeTool.ExecuteAsync(
                "1", "text", null, null, null, null, null, null, 1, false, false, CancellationToken.None));

            await AssertBlockedAsync(await ScreenshotControlTool.ExecuteAsync(
                null, true, null, null, null, null, null, null, null, false, null, null, null, null, false, CancellationToken.None));

            await AssertBlockedAsync(await MouseControlTool.ExecuteAsync(
                MouseAction.Click, null, null, null, null, null, null, 1, null, null, null, null, null, null, CancellationToken.None));

            await AssertBlockedAsync(await KeyboardControlTool.ExecuteAsync(
                "1", KeyboardAction.Type, "text", null, null, 1, null, null, false, CancellationToken.None));
        }
        finally
        {
            Environment.SetEnvironmentVariable("MCP_WINDOWS_WRAPPER_ONLY", previous);
        }
    }

    private static Task AssertBlockedAsync(CallToolResult result)
    {
        Assert.True(result.IsError);
        var textBlock = Assert.Single(result.Content.OfType<TextContentBlock>());
        using var doc = JsonDocument.Parse(textBlock.Text);
        Assert.False(doc.RootElement.GetProperty("success").GetBoolean());
        Assert.Equal("raw_interaction_blocked", doc.RootElement.GetProperty("errorCode").GetString());
        return Task.CompletedTask;
    }
}
