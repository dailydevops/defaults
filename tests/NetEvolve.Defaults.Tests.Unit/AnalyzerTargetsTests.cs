namespace NetEvolve.Defaults.Tests.Unit;

using System.Collections.Generic;
using System.IO;

internal class AnalyzerTargetsTests
{
    // The compiler targets of the SDK, which contain the target the flags have to be computed for.
    private const string CompilerTargetsFile = @"$(MSBuildToolsPath)\Roslyn\Microsoft.Managed.Core.targets";

    private static readonly string TargetsFile = Path.Combine(
        MSBuildProjectFixture.BuildDirectory,
        "..",
        "..",
        "NetEvolve.Defaults.Analyzer",
        "build",
        "NetEvolve.Defaults.Analyzer.targets"
    );

    [Test]
    public async Task CompilerVisibleProperty_ContainsDescriptionFlagInsteadOfText()
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile]);

        var properties = evaluated.GetItemIncludes("CompilerVisibleProperty");

        using (Assert.Multiple())
        {
            _ = await Assert.That(properties).DoesNotContain("Description");
            _ = await Assert.That(properties).Contains("_NetEvolveHasDescription");
        }
    }

    [Test]
    [Arguments("Some Description", "true")]
    [Arguments("\n  It's a \"text\", (really); $5 100%\n", "true")]
    [Arguments("First\n[Features]\ndotnet_diagnostic.CS0168.severity = error", "true")]
    [Arguments("", "")]
    [Arguments(" \n\t ", "")]
    [Arguments("%0A", "")]
    public async Task Description_BeforeEditorConfigGeneration_ComputesFlag(string description, string expected)
    {
        var properties = new Dictionary<string, string> { ["Description"] = description };

        using var evaluated = MSBuildProjectFixture.Evaluate(
            "Foo",
            [CompilerTargetsFile, TargetsFile],
            preSetProperties: properties
        );

        var flag = evaluated.BuildTargetAndGetProperty(
            "GenerateMSBuildEditorConfigFileShouldRun",
            "_NetEvolveHasDescription"
        );

        _ = await Assert.That(flag).IsEqualTo(expected);
    }

    [Test]
    public async Task Description_NotSet_LeavesFlagEmpty()
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [CompilerTargetsFile, TargetsFile]);

        var flag = evaluated.BuildTargetAndGetProperty(
            "GenerateMSBuildEditorConfigFileShouldRun",
            "_NetEvolveHasDescription"
        );

        _ = await Assert.That(flag).IsEqualTo("");
    }
}
