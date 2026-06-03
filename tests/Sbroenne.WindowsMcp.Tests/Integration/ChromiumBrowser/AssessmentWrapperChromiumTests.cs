using System.Text.Json;
using Sbroenne.WindowsMcp.Assessment;
using Sbroenne.WindowsMcp.Assessment.Tools;

namespace Sbroenne.WindowsMcp.Tests.Integration.ChromiumBrowser;

[Collection("ChromiumBrowser")]
[Trait("Category", "RequiresDesktop")]
[Trait("Category", "ChromiumBrowser")]
public sealed class AssessmentWrapperChromiumTests
{
    private const string SearchInputName = "Docs Search";
    private const string SignInButtonName = "Sign in";
    private const string FocusedButtonMessage = "Sign in button focused";

    [Fact]
    public async Task ScreenReadingSnapshot_LocalChromiumPage_ReturnsEvidence()
    {
        ChromiumBrowserSession.SkipUnlessSupported(ChromiumBrowserKind.Edge);

        using var session = ChromiumBrowserSession.LaunchLocalPage(ChromiumBrowserKind.Edge);

        using var doc = ParseSuccess(await AssessmentScreenReadingSnapshotTool.ExecuteAsync(
            session.WindowHandleString,
            "integration snapshot",
            includeImage: false,
            includeChildren: true,
            language: "en-US",
            CancellationToken.None));

        var root = doc.RootElement;
        Assert.StartsWith("sr_", root.GetProperty("evidenceId").GetString());
        Assert.Contains("Chromium browser smoke page", root.GetProperty("textPreview").GetString() ?? string.Empty);
        Assert.Contains(root.GetProperty("annotatedElements").EnumerateArray(), element => ElementMatches(element, SearchInputName, "Edit"));
    }

    [Fact]
    public async Task DelayedClick_LocalChromiumPage_UsesEvidenceAndCapturesPostSnapshot()
    {
        ChromiumBrowserSession.SkipUnlessSupported(ChromiumBrowserKind.Edge);

        using var session = ChromiumBrowserSession.LaunchLocalPage(ChromiumBrowserKind.Edge);
        var evidenceId = await CaptureEvidenceIdAsync(session, "integration click");

        using var doc = ParseSuccess(await AssessmentDelayedClickTool.ExecuteAsync(
            session.WindowHandleString,
            evidenceId,
            elementId: null,
            evidenceElementIndex: null,
            name: SignInButtonName,
            nameContains: null,
            controlType: "Button",
            postClickSnapshot: true,
            CancellationToken.None));

        var postClickEvidenceId = doc.RootElement.GetProperty("postClickEvidenceId").GetString();
        Assert.False(string.IsNullOrWhiteSpace(postClickEvidenceId));
        Assert.True(
            AssessmentEvidenceStore.TryGetRecentScreenReading(postClickEvidenceId!, session.WindowHandleString, out var postEvidence, out var error),
            error);
        Assert.Contains(FocusedButtonMessage, postEvidence!.TextPreview ?? string.Empty);
    }

    [Fact]
    public async Task DelayedType_LocalChromiumPage_ExactSearchVerifiesFinalValueWithoutTypos()
    {
        ChromiumBrowserSession.SkipUnlessSupported(ChromiumBrowserKind.Edge);

        using var session = ChromiumBrowserSession.LaunchLocalPage(ChromiumBrowserKind.Edge);
        var evidenceId = await CaptureEvidenceIdAsync(session, "integration type");
        const string expectedText = "Lambert wrapper query";

        using var doc = ParseSuccess(await AssessmentDelayedTypeTool.ExecuteAsync(
            session.WindowHandleString,
            evidenceId,
            expectedText,
            elementId: null,
            evidenceElementIndex: null,
            name: SearchInputName,
            nameContains: null,
            controlType: "Edit",
            clearFirst: true,
            inputPurpose: "exact search",
            sensitiveText: false,
            verifyFinalValue: true,
            CancellationToken.None));

        var root = doc.RootElement;
        Assert.Equal(0, root.GetProperty("backspaceCorrections").GetInt32());

        var verification = root.GetProperty("finalValueVerification");
        Assert.True(verification.GetProperty("attempted").GetBoolean());
        Assert.True(verification.GetProperty("success").GetBoolean());
        Assert.Contains(expectedText, verification.GetProperty("finalValuePreview").GetString() ?? string.Empty);

        var classification = root.GetProperty("targetClassification");
        Assert.False(classification.GetProperty("isEligibleFreeText").GetBoolean());
        Assert.True(classification.GetProperty("isSensitiveOrExact").GetBoolean());
    }

    private static async Task<string> CaptureEvidenceIdAsync(ChromiumBrowserSession session, string reason)
    {
        using var doc = ParseSuccess(await AssessmentScreenReadingSnapshotTool.ExecuteAsync(
            session.WindowHandleString,
            reason,
            includeImage: false,
            includeChildren: true,
            language: "en-US",
            CancellationToken.None));

        return doc.RootElement.GetProperty("evidenceId").GetString()!;
    }

    private static JsonDocument ParseSuccess(string json)
    {
        var doc = JsonDocument.Parse(json);
        Assert.True(doc.RootElement.GetProperty("success").GetBoolean(), json);
        return doc;
    }

    private static bool ElementMatches(JsonElement element, string name, string controlType)
    {
        return string.Equals(element.GetProperty("name").GetString(), name, StringComparison.Ordinal) &&
            string.Equals(element.GetProperty("controlType").GetString(), controlType, StringComparison.Ordinal);
    }
}
