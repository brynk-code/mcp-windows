using System.Diagnostics;
using System.Text.Json;
using Sbroenne.WindowsMcp.Tools;

namespace Sbroenne.WindowsMcp.Tests.Unit;

public sealed class WrapperOnlyToolDiscoveryTests
{
    [Fact]
    public async Task ToolsList_WhenWrapperOnly_ExposesOnlyWrapperAndSetupTools()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var cancellationToken = cts.Token;
        var serverDllPath = typeof(WindowManagementTool).Assembly.Location;

        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = GetDotnetExecutable(),
                Arguments = $"\"{serverDllPath}\"",
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            }
        };
        process.StartInfo.Environment["MCP_WINDOWS_WRAPPER_ONLY"] = "1";

        Assert.True(process.Start(), "Failed to start MCP server process.");

        try
        {
            await SendJsonRpcAsync(process, new
            {
                jsonrpc = "2.0",
                id = 1,
                method = "initialize",
                @params = new
                {
                    protocolVersion = "2024-11-05",
                    capabilities = new { },
                    clientInfo = new { name = "windows-mcp-test-client", version = "1.0" }
                }
            }, cancellationToken);
            _ = await ReadJsonRpcResponseAsync(process, id: 1, cancellationToken);

            await SendJsonRpcAsync(process, new
            {
                jsonrpc = "2.0",
                id = 2,
                method = "tools/list",
                @params = new { }
            }, cancellationToken);

            var response = await ReadJsonRpcResponseAsync(process, id: 2, cancellationToken);
            var toolNames = ExtractToolNames(response);

            Assert.Contains("app", toolNames);
            Assert.Contains("window_management", toolNames);
            Assert.Contains("file_save", toolNames);
            Assert.Contains("assessment_screen_reading_snapshot", toolNames);
            Assert.Contains("assessment_delayed_click", toolNames);
            Assert.Contains("assessment_delayed_type", toolNames);
            Assert.Contains("assessment_delayed_key_sequence", toolNames);

            Assert.DoesNotContain("ui_find", toolNames);
            Assert.DoesNotContain("ui_read", toolNames);
            Assert.DoesNotContain("screenshot_control", toolNames);
            Assert.DoesNotContain("ui_click", toolNames);
            Assert.DoesNotContain("ui_type", toolNames);
            Assert.DoesNotContain("mouse_control", toolNames);
            Assert.DoesNotContain("keyboard_control", toolNames);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
    }

    private static string GetDotnetExecutable()
    {
        var localDotnet = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".dotnet",
            "dotnet.exe");
        return File.Exists(localDotnet) ? localDotnet : "dotnet";
    }

    private static async Task SendJsonRpcAsync(Process process, object payload, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(payload);
        await process.StandardInput.WriteLineAsync(json.AsMemory(), cancellationToken);
        await process.StandardInput.FlushAsync(cancellationToken);
    }

    private static async Task<JsonElement> ReadJsonRpcResponseAsync(Process process, int id, CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var line = await process.StandardOutput.ReadLineAsync(cancellationToken);
            Assert.False(line is null, "Server stdout ended unexpectedly.");

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            using var doc = JsonDocument.Parse(line);
            var root = doc.RootElement;
            if (root.TryGetProperty("id", out var responseId) &&
                responseId.ValueKind == JsonValueKind.Number &&
                responseId.GetInt32() == id)
            {
                return JsonDocument.Parse(root.GetRawText()).RootElement;
            }
        }
    }

    private static List<string> ExtractToolNames(JsonElement listResponse)
    {
        var names = new List<string>();
        var tools = listResponse.GetProperty("result").GetProperty("tools");
        foreach (var tool in tools.EnumerateArray())
        {
            names.Add(tool.GetProperty("name").GetString() ?? string.Empty);
        }

        return names;
    }
}
