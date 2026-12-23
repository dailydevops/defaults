namespace NetEvolve.Defaults.Tests.Unit;

using System.Collections.Generic;
using System.Text;
using Microsoft.Build.Framework;
using Microsoft.Build.Logging;

internal class SupportMissingAnalyzersTests
{
    private static readonly string TargetsFile = MSBuildProjectFixture.InBuildMultiTargeting(
        "SupportMissingAnalyzers.targets"
    );

    [Test]
    public async Task RecommendedPackage_ContainsExpectedFixedList()
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile]);

        var recommended = evaluated.GetItemIncludes("RecommendedPackage");

        _ = await Assert.That(recommended).Contains("Microsoft.CodeAnalysis.BannedApiAnalyzers");
        _ = await Assert.That(recommended).Contains("Microsoft.CodeAnalysis.NetAnalyzers");
        _ = await Assert.That(recommended).Contains("Microsoft.VisualStudio.Threading.Analyzers");
        _ = await Assert.That(recommended).Contains("NetEvolve.Analyzer");
        _ = await Assert.That(recommended).Contains("NetEvolve.Defaults");
        _ = await Assert.That(recommended).Contains("Roslynator.Analyzers");
        _ = await Assert.That(recommended).Contains("Roslynator.Formatting.Analyzers");
        _ = await Assert.That(recommended).Contains("Roslynator.CodeAnalysis.Analyzers");
        _ = await Assert.That(recommended).Contains("Roslynator.CodeFixes");
        _ = await Assert.That(recommended).Contains("Roslynator.Refactorings");
        _ = await Assert.That(recommended.Count).IsEqualTo(10);
    }

    [Test]
    [Arguments("Debug")]
    [Arguments("Release")]
    public async Task MissingPackage_AnyConfiguration_IsReportedAsWarning(string configuration)
    {
        var globalProperties = new Dictionary<string, string> { ["Configuration"] = configuration };
        var output = new StringBuilder();
        var logger = new ConsoleLogger(LoggerVerbosity.Minimal, message => output.Append(message), null, null);

        using var evaluated = MSBuildProjectFixture.Evaluate(
            "Foo",
            [MSBuildProjectFixture.InBuildMultiTargeting("SupportGeneral.props"), TargetsFile],
            globalProperties
        );

        var success = evaluated.BuildTarget("ValidateRequiredAnalyzerPackages", logger);

        _ = await Assert.That(success).IsTrue();
        _ = await Assert.That(output.ToString()).Contains("warning NED0010");
        _ = await Assert.That(output.ToString()).DoesNotContain("error NED0010");
    }

    [Test]
    public async Task MSBuildWarningsNotAsErrors_PreservesPriorValues()
    {
        var preSetProperties = new Dictionary<string, string> { ["WarningsNotAsErrors"] = "NU1701" };

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile], preSetProperties: preSetProperties);

        _ = await Assert.That(evaluated.GetProperty("MSBuildWarningsNotAsErrors")).IsEqualTo("NU1701;NED0010");
    }
}
