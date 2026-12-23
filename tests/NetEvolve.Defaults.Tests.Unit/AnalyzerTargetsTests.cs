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

    [Test]
    [MatrixDataSource]
    public async Task ComputeFlags_FreeTextProperty_SetsFlagOnlyForConfiguredValue(
        [Matrix("Title", "PackageTags", "Authors", "Company")] string property,
        [Matrix(";analyzer", "#1 toolkit", "Some 'quoted' value", "   ", "")] string value
    )
    {
        var properties = new Dictionary<string, string> { [property] = value };

        using var evaluated = MSBuildProjectFixture.Evaluate(
            "Foo",
            [CompilerTargetsFile, TargetsFile],
            preSetProperties: properties
        );

        var flag = evaluated.BuildTargetAndGetProperty(
            "GenerateMSBuildEditorConfigFileShouldRun",
            "_NetEvolveHas" + property
        );

        _ = await Assert.That(flag).IsEqualTo(string.IsNullOrWhiteSpace(value) ? "" : "true");
    }

    [Test]
    [Arguments("Some.Assembly.Name", "")]
    [Arguments("Some Author", "true")]
    public async Task ComputeFlags_Authors_IgnoresSdkDefault(string authors, string expected)
    {
        // The .NET SDK sets Authors to AssemblyName when no author is configured.
        var properties = new Dictionary<string, string>
        {
            ["AssemblyName"] = "Some.Assembly.Name",
            ["Authors"] = authors,
        };

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile], preSetProperties: properties);

        var flag = evaluated.BuildTargetAndGetProperty(
            "_NetEvolveDefaultsAnalyzerComputeFlags",
            "_NetEvolveHasAuthors"
        );

        _ = await Assert.That(flag).IsEqualTo(expected);
    }

    [Test]
    [Arguments("Title")]
    [Arguments("PackageTags")]
    [Arguments("Authors")]
    [Arguments("Company")]
    public async Task CompilerVisibleProperties_FreeTextProperty_ExposesFlagInsteadOfText(string property)
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile]);

        var visibleProperties = evaluated.GetItemIncludes("CompilerVisibleProperty");

        using (Assert.Multiple())
        {
            _ = await Assert.That(visibleProperties).Contains("_NetEvolveHas" + property);
            _ = await Assert.That(visibleProperties).DoesNotContain(property);
        }
    }
}
