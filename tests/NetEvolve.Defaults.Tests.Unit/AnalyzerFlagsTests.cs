namespace NetEvolve.Defaults.Tests.Unit;

using System.Collections.Generic;
using System.IO;

internal class AnalyzerFlagsTests
{
    private static readonly string TargetsFile = Path.Combine(
        MSBuildProjectFixture.AnalyzerBuildDirectory,
        "NetEvolve.Defaults.Analyzer.targets"
    );

    [Test]
    [Arguments("", "false")]
    [Arguments("   ", "false")]
    [Arguments("Package Description", "false")]
    [Arguments("Some description", "true")]
    [Arguments("\n  It's a description;\n  [Features]\n", "true")]
    public async Task HasPackageDescription_ReflectsPackageDescription(string packageDescription, string expected)
    {
        var properties = new Dictionary<string, string> { ["PackageDescription"] = packageDescription };

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile], preSetProperties: properties);

        var flag = evaluated.BuildTargetAndGetProperty(
            "_NetEvolveDefaultsAnalyzerComputeFlags",
            "_NetEvolveHasPackageDescription"
        );

        await Assert.That(flag).IsEqualTo(expected);
    }

    [Test]
    public async Task PackageDescription_RawText_IsNotCompilerVisible()
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile]);

        var visibleProperties = evaluated.GetItemIncludes("CompilerVisibleProperty");

        await Assert.That(visibleProperties).Contains("_NetEvolveHasPackageDescription");
        await Assert.That(visibleProperties).DoesNotContain("PackageDescription");
    }
}
