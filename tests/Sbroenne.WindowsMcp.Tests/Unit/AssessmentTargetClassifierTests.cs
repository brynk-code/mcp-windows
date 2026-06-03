using Sbroenne.WindowsMcp.Assessment;

namespace Sbroenne.WindowsMcp.Tests.Unit;

public sealed class AssessmentTargetClassifierTests
{
    [Fact]
    public void Classify_LongCommentEdit_ReturnsEligibleFreeText()
    {
        var target = CreateTarget(name: "Comment", controlType: "Edit");

        var result = AssessmentTargetClassifier.Classify(
            "comment message",
            sensitiveText: false,
            target,
            evidenceText: "Comment",
            textLength: 140,
            wordCount: 22);

        Assert.True(result.IsEligibleFreeText);
        Assert.False(result.IsSensitiveOrExact);
    }

    [Fact]
    public void Classify_AmountField_ReturnsSensitiveOrExact()
    {
        var target = CreateTarget(name: "Stake amount", controlType: "Edit");

        var result = AssessmentTargetClassifier.Classify(
            "amount",
            sensitiveText: false,
            target,
            evidenceText: "Stake amount",
            textLength: 120,
            wordCount: 20);

        Assert.False(result.IsEligibleFreeText);
        Assert.True(result.IsSensitiveOrExact);
        Assert.Contains(result.MatchedSignals, signal => signal.Contains("amount", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Classify_PasswordField_ReturnsSensitiveOrExact()
    {
        var target = CreateTarget(name: "Password", controlType: "Edit") with { IsPassword = true };

        var result = AssessmentTargetClassifier.Classify(
            "password",
            sensitiveText: false,
            target,
            evidenceText: "Password",
            textLength: 120,
            wordCount: 20);

        Assert.False(result.IsEligibleFreeText);
        Assert.True(result.IsSensitiveOrExact);
    }

    [Fact]
    public void Classify_UnknownShortField_DisablesTypoSimulation()
    {
        var target = CreateTarget(name: "Answer", controlType: "Edit");

        var result = AssessmentTargetClassifier.Classify(
            null,
            sensitiveText: false,
            target,
            evidenceText: null,
            textLength: 12,
            wordCount: 2);

        Assert.False(result.IsEligibleFreeText);
        Assert.True(result.IsSensitiveOrExact);
    }

    [Theory]
    [InlineData("Place Bet")]
    [InlineData("Deposit")]
    [InlineData("Verify Identity")]
    public void IsBlockedGamblingAction_ForMoneyWagerOrKycLabels_ReturnsTrue(string name)
    {
        Assert.True(AssessmentTargetClassifier.IsBlockedGamblingAction(CreateTarget(name, "Button")));
    }

    private static AssessmentElementEvidence CreateTarget(string name, string controlType)
    {
        return new AssessmentElementEvidence
        {
            Index = 1,
            ElementId = "element-1",
            Name = name,
            ControlType = controlType,
            Click = [10, 10, 0],
            SupportedPatterns = ["Value"]
        };
    }
}
