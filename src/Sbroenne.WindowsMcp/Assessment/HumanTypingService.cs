using System.Diagnostics;
using Sbroenne.WindowsMcp.Input;
using Sbroenne.WindowsMcp.Native;

namespace Sbroenne.WindowsMcp.Assessment;

/// <summary>
/// Executes human typing plans one character at a time.
/// </summary>
public sealed class HumanTypingService
{
    private readonly KeyboardInputService _keyboardInputService;

    /// <summary>
    /// Initializes a new instance of the <see cref="HumanTypingService"/> class.
    /// </summary>
    /// <param name="keyboardInputService">Keyboard input service.</param>
    public HumanTypingService(KeyboardInputService keyboardInputService)
    {
        ArgumentNullException.ThrowIfNull(keyboardInputService);
        _keyboardInputService = keyboardInputService;
    }

    /// <summary>
    /// Executes a typing plan.
    /// </summary>
    /// <param name="plan">The plan to execute.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Execution result.</returns>
    public async Task<HumanTypingExecutionResult> ExecuteAsync(
        HumanTypingPlan plan,
        CancellationToken cancellationToken = default)
    {
        return await ExecuteAsync(plan, expectedForegroundWindowHandle: null, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Executes a typing plan while checking a target-window abort guard before each input.
    /// </summary>
    /// <param name="plan">The plan to execute.</param>
    /// <param name="expectedForegroundWindowHandle">Expected foreground window handle, if focus loss should abort typing.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Execution result.</returns>
    public async Task<HumanTypingExecutionResult> ExecuteAsync(
        HumanTypingPlan plan,
        nint? expectedForegroundWindowHandle,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plan);

        var stopwatch = Stopwatch.StartNew();
        var inserted = 0;
        var backspaces = 0;

        foreach (var step in plan.Steps)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var abortReason = GetAbortReason(expectedForegroundWindowHandle);
            if (abortReason != null)
            {
                return HumanTypingExecutionResult.Fail("typing_cancelled", abortReason) with
                {
                    CharactersInserted = inserted,
                    BackspaceCorrections = backspaces,
                    ElapsedMs = stopwatch.ElapsedMilliseconds
                };
            }

            if (step.DelayBeforeMs > 0)
            {
                abortReason = await DelayWithAbortChecksAsync(
                    step.DelayBeforeMs,
                    expectedForegroundWindowHandle,
                    cancellationToken).ConfigureAwait(false);
                if (abortReason != null)
                {
                    return HumanTypingExecutionResult.Fail("typing_cancelled", abortReason) with
                    {
                        CharactersInserted = inserted,
                        BackspaceCorrections = backspaces,
                        ElapsedMs = stopwatch.ElapsedMilliseconds
                    };
                }
            }

            abortReason = GetAbortReason(expectedForegroundWindowHandle);
            if (abortReason != null)
            {
                return HumanTypingExecutionResult.Fail("typing_cancelled", abortReason) with
                {
                    CharactersInserted = inserted,
                    BackspaceCorrections = backspaces,
                    ElapsedMs = stopwatch.ElapsedMilliseconds
                };
            }

            switch (step.Kind)
            {
                case TypingPlanStepKind.Insert:
                    if (string.IsNullOrEmpty(step.Text) || step.Text.Length != 1)
                    {
                        return HumanTypingExecutionResult.Fail("invalid_typing_plan", "Every insert step must contain exactly one character.");
                    }

                    var typeResult = await _keyboardInputService.TypeCharacterAsync(step.Text[0], cancellationToken).ConfigureAwait(false);
                    if (!typeResult.Success)
                    {
                        return HumanTypingExecutionResult.Fail("send_input_failed", typeResult.Error ?? "Character input failed.");
                    }

                    inserted++;
                    break;

                case TypingPlanStepKind.Backspace:
                    var backspaceResult = await _keyboardInputService.PressKeyAsync("Backspace", cancellationToken: cancellationToken).ConfigureAwait(false);
                    if (!backspaceResult.Success)
                    {
                        return HumanTypingExecutionResult.Fail("send_input_failed", backspaceResult.Error ?? "Backspace input failed.");
                    }

                    backspaces++;
                    break;

                case TypingPlanStepKind.ThinkingPause:
                    break;

                default:
                    return HumanTypingExecutionResult.Fail("invalid_typing_plan", $"Unsupported typing step kind '{step.Kind}'.");
            }
        }

        await Task.Delay(200, cancellationToken).ConfigureAwait(false);
        stopwatch.Stop();

        return new HumanTypingExecutionResult
        {
            Success = true,
            CharactersInserted = inserted,
            BackspaceCorrections = backspaces,
            ElapsedMs = stopwatch.ElapsedMilliseconds
        };
    }

    private static string? GetAbortReason(nint? expectedForegroundWindowHandle)
    {
        if (IsAbortKeyPressed())
        {
            return "Typing cancelled because Escape is pressed.";
        }

        if (expectedForegroundWindowHandle.HasValue)
        {
            var foreground = NativeMethods.GetForegroundWindow();
            if (foreground != expectedForegroundWindowHandle.Value)
            {
                return "Typing cancelled because focus left the target window.";
            }
        }

        return null;
    }

    private static async Task<string?> DelayWithAbortChecksAsync(
        int delayMs,
        nint? expectedForegroundWindowHandle,
        CancellationToken cancellationToken)
    {
        var remainingMs = delayMs;
        while (remainingMs > 0)
        {
            var sliceMs = Math.Min(remainingMs, 100);
            await Task.Delay(sliceMs, cancellationToken).ConfigureAwait(false);
            remainingMs -= sliceMs;

            var abortReason = GetAbortReason(expectedForegroundWindowHandle);
            if (abortReason != null)
            {
                return abortReason;
            }
        }

        return null;
    }

    private static bool IsAbortKeyPressed()
    {
        return (NativeMethods.GetAsyncKeyState(NativeConstants.VK_ESCAPE) & 0x8000) != 0;
    }
}

/// <summary>
/// Human typing execution result.
/// </summary>
public sealed record HumanTypingExecutionResult
{
    /// <summary>Whether execution succeeded.</summary>
    public required bool Success { get; init; }

    /// <summary>Characters inserted excluding backspaces.</summary>
    public int CharactersInserted { get; init; }

    /// <summary>Backspace correction count.</summary>
    public int BackspaceCorrections { get; init; }

    /// <summary>Elapsed execution time in milliseconds.</summary>
    public long ElapsedMs { get; init; }

    /// <summary>Error code if failed.</summary>
    public string? ErrorCode { get; init; }

    /// <summary>Error message if failed.</summary>
    public string? Error { get; init; }

    /// <summary>
    /// Creates a failed result.
    /// </summary>
    /// <param name="errorCode">Error code.</param>
    /// <param name="error">Error message.</param>
    /// <returns>Failed result.</returns>
    public static HumanTypingExecutionResult Fail(string errorCode, string error)
    {
        return new HumanTypingExecutionResult
        {
            Success = false,
            ErrorCode = errorCode,
            Error = error
        };
    }
}
