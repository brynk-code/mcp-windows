using System.Text.Json;
using Sbroenne.WindowsMcp.Assessment;
using Sbroenne.WindowsMcp.Assessment.Tools;

namespace Sbroenne.WindowsMcp.Tests.Unit;

public sealed class AssessmentWrapperEvidenceTests
{
    [Fact]
    public void ScreenReadingConfidence_WithTextElementsAndScreenshot_IsCompleteEnoughToAct()
    {
        var confidence = AssessmentScreenReadingAnalyzer.BuildConfidence(
            "Question text and a Check my work button are visible.",
            [
                new AssessmentElementEvidence
                {
                    Index = 1,
                    ElementId = "button-1",
                    Name = "Check my work",
                    ControlType = "Button",
                    Click = [10, 10, 0],
                    IsEnabled = true
                }
            ],
            screenshotSucceeded: true,
            textSucceeded: true);

        Assert.True(confidence.CompleteEnoughToAct);
        Assert.InRange(confidence.Overall, 0.90, 0.98);
        Assert.Contains("uia_text", confidence.Source);
        Assert.Contains("annotated_elements", confidence.Source);
        Assert.Contains("annotated_screenshot", confidence.Source);
    }

    [Fact]
    public void ClickPlan_WithExactTarget_ReportsConfidenceAndCandidateSignals()
    {
        var target = new AssessmentElementEvidence
        {
            Index = 2,
            ElementId = "button-2",
            Name = "Check my work",
            ControlType = "Button",
            SupportedPatterns = ["Invoke"],
            Click = [50, 60, 0],
            IsEnabled = true
        };
        var evidence = new AssessmentScreenReadingEvidence
        {
            EvidenceId = "sr_plan",
            TimestampUtc = DateTimeOffset.UtcNow,
            WindowHandle = "1",
            ScreenReadDelayApplied = true,
            ReadingDelayMs = 1,
            TextPreview = "Check my work",
            Confidence = new ScreenReadingConfidence
            {
                Overall = 0.95,
                Source = ["uia_text", "annotated_elements"],
                CompleteEnoughToAct = true,
                Missing = [],
                StaleAfterMs = 30_000,
                Reason = "test",
                Signals = ["test"]
            },
            AnnotatedElements =
            [
                new AssessmentElementEvidence
                {
                    Index = 1,
                    ElementId = "button-1",
                    Name = "Submit final",
                    ControlType = "Button",
                    Click = [1, 1, 0],
                    IsEnabled = true
                },
                target
            ],
            SourceToolsUsed = ["test"],
            Success = true
        };

        var plan = AssessmentClickPlanner.BuildPlan(
            evidence,
            target,
            elementId: null,
            evidenceElementIndex: null,
            name: "Check my work",
            nameContains: null,
            controlType: "Button");

        Assert.True(plan.Actionable);
        Assert.Equal("button-2", plan.ChosenElementId);
        Assert.InRange(plan.Confidence, 0.50, 0.95);
        var chosen = Assert.Single(plan.Candidates, candidate => candidate.ElementId == "button-2");
        Assert.Contains("name_exact", chosen.Signals);
        Assert.Contains("control_type_match", chosen.Signals);
        Assert.Contains("invoke_pattern_available", chosen.Signals);
    }

    [Fact]
    public void ClickPlan_WithDangerousLabel_RecordsRiskSignal()
    {
        var target = new AssessmentElementEvidence
        {
            Index = 1,
            ElementId = "button-1",
            Name = "Submit final",
            ControlType = "Button",
            Click = [10, 10, 0],
            IsEnabled = true
        };
        var evidence = new AssessmentScreenReadingEvidence
        {
            EvidenceId = "sr_risk",
            TimestampUtc = DateTimeOffset.UtcNow,
            WindowHandle = "1",
            ScreenReadDelayApplied = true,
            ReadingDelayMs = 1,
            Confidence = new ScreenReadingConfidence
            {
                Overall = 0.9,
                Source = ["annotated_elements"],
                CompleteEnoughToAct = true,
                Missing = [],
                StaleAfterMs = 30_000,
                Reason = "test",
                Signals = ["test"]
            },
            AnnotatedElements = [target],
            SourceToolsUsed = ["test"],
            Success = true
        };

        var plan = AssessmentClickPlanner.BuildPlan(
            evidence,
            target,
            elementId: "button-1",
            evidenceElementIndex: null,
            name: null,
            nameContains: null,
            controlType: null);

        Assert.Contains("dangerous_or_irreversible_label", plan.Risks);
        Assert.Contains("dangerous_or_irreversible_label", plan.Candidates[0].Risks);
        Assert.Contains("risk signal", plan.Reason);
    }

    [Fact]
    public async Task DelayedClick_WithoutEvidence_ReturnsMissingOrStaleEvidence()
    {
        var json = await AssessmentDelayedClickTool.ExecuteAsync(
            "1",
            "missing-evidence",
            null,
            null,
            null,
            null,
            null,
            false,
            CancellationToken.None);

        AssertErrorCode(json, "missing_or_stale_evidence");
    }

    [Fact]
    public async Task DelayedType_WithoutEvidence_ReturnsMissingOrStaleEvidence()
    {
        var json = await AssessmentDelayedTypeTool.ExecuteAsync(
            "1",
            "missing-evidence",
            "hello",
            null,
            null,
            null,
            null,
            null,
            false,
            null,
            false,
            true,
            CancellationToken.None);

        AssertErrorCode(json, "missing_or_stale_evidence");
    }

    [Fact]
    public async Task DelayedKeySequence_WithoutEvidence_ReturnsMissingOrStaleEvidence()
    {
        var json = await AssessmentDelayedKeySequenceTool.ExecuteAsync(
            "1",
            "missing-evidence",
            """[{"key":"tab"}]""",
            null,
            null,
            false,
            CancellationToken.None);

        AssertErrorCode(json, "missing_or_stale_evidence");
    }

    [Fact]
    public async Task DelayedClick_WithStaleEvidence_ReturnsMissingOrStaleEvidence()
    {
        var previousEvidenceDir = Environment.GetEnvironmentVariable("MCP_WINDOWS_EVIDENCE_DIR");
        var tempDir = Path.Combine(Path.GetTempPath(), "mcp-evidence-tests", Guid.NewGuid().ToString("N"));

        try
        {
            Environment.SetEnvironmentVariable("MCP_WINDOWS_EVIDENCE_DIR", tempDir);
            var evidence = new AssessmentScreenReadingEvidence
            {
                EvidenceId = "sr_stale_" + Guid.NewGuid().ToString("N"),
                TimestampUtc = DateTimeOffset.UtcNow.AddMinutes(-20),
                WindowHandle = "1",
                ScreenReadDelayApplied = true,
                ReadingDelayMs = 1,
                AnnotatedElements =
                [
                    new AssessmentElementEvidence
                    {
                        Index = 1,
                        ElementId = "element-1",
                        Name = "OK",
                        ControlType = "Button",
                        Click = [1, 1, 0]
                    }
                ],
                SourceToolsUsed = ["test"],
                Success = true
            };
            AssessmentEvidenceStore.SaveScreenReading(evidence);

            var json = await AssessmentDelayedClickTool.ExecuteAsync(
                "1",
                evidence.EvidenceId,
                null,
                1,
                null,
                null,
                null,
                false,
                CancellationToken.None);

            AssertErrorCode(json, "missing_or_stale_evidence");
        }
        finally
        {
            Environment.SetEnvironmentVariable("MCP_WINDOWS_EVIDENCE_DIR", previousEvidenceDir);
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task DelayedType_WithStaleEvidence_ReturnsMissingOrStaleEvidence()
    {
        var previousEvidenceDir = Environment.GetEnvironmentVariable("MCP_WINDOWS_EVIDENCE_DIR");
        var tempDir = Path.Combine(Path.GetTempPath(), "mcp-evidence-tests", Guid.NewGuid().ToString("N"));

        try
        {
            Environment.SetEnvironmentVariable("MCP_WINDOWS_EVIDENCE_DIR", tempDir);
            var evidence = new AssessmentScreenReadingEvidence
            {
                EvidenceId = "sr_stale_" + Guid.NewGuid().ToString("N"),
                TimestampUtc = DateTimeOffset.UtcNow.AddMinutes(-20),
                WindowHandle = "1",
                ScreenReadDelayApplied = true,
                ReadingDelayMs = 1,
                AnnotatedElements =
                [
                    new AssessmentElementEvidence
                    {
                        Index = 1,
                        ElementId = "element-1",
                        Name = "Message",
                        ControlType = "Edit",
                        Click = [1, 1, 0]
                    }
                ],
                SourceToolsUsed = ["test"],
                Success = true
            };
            AssessmentEvidenceStore.SaveScreenReading(evidence);

            var json = await AssessmentDelayedTypeTool.ExecuteAsync(
                "1",
                evidence.EvidenceId,
                "hello",
                null,
                1,
                null,
                null,
                null,
                false,
                null,
                false,
                true,
                CancellationToken.None);

            AssertErrorCode(json, "missing_or_stale_evidence");
        }
        finally
        {
            Environment.SetEnvironmentVariable("MCP_WINDOWS_EVIDENCE_DIR", previousEvidenceDir);
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task DelayedKeySequence_WithStaleEvidence_ReturnsMissingOrStaleEvidence()
    {
        var previousEvidenceDir = Environment.GetEnvironmentVariable("MCP_WINDOWS_EVIDENCE_DIR");
        var tempDir = Path.Combine(Path.GetTempPath(), "mcp-evidence-tests", Guid.NewGuid().ToString("N"));

        try
        {
            Environment.SetEnvironmentVariable("MCP_WINDOWS_EVIDENCE_DIR", tempDir);
            var evidence = new AssessmentScreenReadingEvidence
            {
                EvidenceId = "sr_stale_" + Guid.NewGuid().ToString("N"),
                TimestampUtc = DateTimeOffset.UtcNow.AddMinutes(-20),
                WindowHandle = "1",
                ScreenReadDelayApplied = true,
                ReadingDelayMs = 1,
                AnnotatedElements = [],
                SourceToolsUsed = ["test"],
                Success = true
            };
            AssessmentEvidenceStore.SaveScreenReading(evidence);

            var json = await AssessmentDelayedKeySequenceTool.ExecuteAsync(
                "1",
                evidence.EvidenceId,
                """[{"key":"tab"}]""",
                null,
                null,
                false,
                CancellationToken.None);

            AssertErrorCode(json, "missing_or_stale_evidence");
        }
        finally
        {
            Environment.SetEnvironmentVariable("MCP_WINDOWS_EVIDENCE_DIR", previousEvidenceDir);
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task DelayedKeySequence_WithLongTextStep_ReturnsInvalidKeySequence()
    {
        var previousEvidenceDir = Environment.GetEnvironmentVariable("MCP_WINDOWS_EVIDENCE_DIR");
        var previousMaxText = Environment.GetEnvironmentVariable("MCP_WINDOWS_KEY_TEXT_STEP_MAX_CHARS");
        var tempDir = Path.Combine(Path.GetTempPath(), "mcp-evidence-tests", Guid.NewGuid().ToString("N"));

        try
        {
            Environment.SetEnvironmentVariable("MCP_WINDOWS_EVIDENCE_DIR", tempDir);
            Environment.SetEnvironmentVariable("MCP_WINDOWS_KEY_TEXT_STEP_MAX_CHARS", "5");
            var evidence = new AssessmentScreenReadingEvidence
            {
                EvidenceId = "sr_fresh_" + Guid.NewGuid().ToString("N"),
                TimestampUtc = DateTimeOffset.UtcNow,
                WindowHandle = "1",
                ScreenReadDelayApplied = true,
                ReadingDelayMs = 1,
                AnnotatedElements = [],
                SourceToolsUsed = ["test"],
                Success = true
            };
            AssessmentEvidenceStore.SaveScreenReading(evidence);

            var json = await AssessmentDelayedKeySequenceTool.ExecuteAsync(
                "1",
                evidence.EvidenceId,
                """[{"text":"too long"}]""",
                null,
                null,
                false,
                CancellationToken.None);

            AssertErrorCode(json, "invalid_key_sequence");
        }
        finally
        {
            Environment.SetEnvironmentVariable("MCP_WINDOWS_EVIDENCE_DIR", previousEvidenceDir);
            Environment.SetEnvironmentVariable("MCP_WINDOWS_KEY_TEXT_STEP_MAX_CHARS", previousMaxText);
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    private static void AssertErrorCode(string json, string expectedErrorCode)
    {
        using var doc = JsonDocument.Parse(json);
        Assert.False(doc.RootElement.GetProperty("success").GetBoolean());
        Assert.Equal(expectedErrorCode, doc.RootElement.GetProperty("errorCode").GetString());
    }
}
