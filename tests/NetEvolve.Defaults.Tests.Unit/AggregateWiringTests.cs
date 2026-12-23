namespace NetEvolve.Defaults.Tests.Unit;

using System.Collections.Generic;

/// <summary>
/// Exercises the full real-world import chain (build/NetEvolve.Defaults.props|targets -&gt;
/// buildMultiTargeting/NetEvolve.Defaults.props|targets -&gt; Support*.props|targets) the way a consuming
/// project actually references this package, to make sure the individual Support* files documented and
/// tested in isolation elsewhere are wired together correctly.
/// </summary>
internal class AggregateWiringTests
{
    private static readonly string BuildProps = MSBuildProjectFixture.InBuild("NetEvolve.Defaults.props");
    private static readonly string BuildTargets = MSBuildProjectFixture.InBuild("NetEvolve.Defaults.targets");

    [Test]
    public async Task RegularProject_EndToEnd_LeavesIsPackableToSdkAndIsNotATestProject()
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [BuildProps, BuildTargets]);

        await Assert.That(evaluated.GetProperty("IsTestableProject")).IsEqualTo("false");
        await Assert.That(evaluated.GetProperty("IsXampleProject")).IsEqualTo("false");
        await Assert.That(evaluated.GetProperty("IsPackable")).IsEqualTo("");
        await Assert.That(evaluated.GetProperty("IsTestProject")).IsEqualTo("false");
        await Assert.That(evaluated.GetProperty("WarningLevel")).IsEqualTo("9999");
        await Assert.That(evaluated.GetProperty("Copyright")).Contains("Copyright @");
        await Assert.That(evaluated.GetProperty("PackageId")).IsEqualTo("Foo");
    }

    [Test]
    [Arguments("true")]
    [Arguments("false")]
    public async Task RegularProject_EndToEnd_ExplicitIsPackableWins(string isPackable)
    {
        var preSetProperties = new Dictionary<string, string> { ["IsPackable"] = isPackable };

        using var evaluated = MSBuildProjectFixture.Evaluate(
            "Foo",
            [BuildProps, BuildTargets],
            preSetProperties: preSetProperties
        );

        await Assert.That(evaluated.GetProperty("IsPackable")).IsEqualTo(isPackable);
    }

    [Test]
    public async Task AnalyzerTargets_ExposeAuthorsAndAssemblyNameToCompiler()
    {
        var analyzerTargets = MSBuildProjectFixture.InBuild(
            "../../NetEvolve.Defaults.Analyzer/build/NetEvolve.Defaults.Analyzer.targets"
        );

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [analyzerTargets]);

        // NED0007 compares both values, because the .NET SDK defaults Authors to AssemblyName.
        var visibleProperties = evaluated.GetItemIncludes("CompilerVisibleProperty");
        await Assert.That(visibleProperties).Contains("Authors");
        await Assert.That(visibleProperties).Contains("AssemblyName");
    }

    [Test]
    [Arguments("Foo.Tests")]
    [Arguments("Foo.Tests.Unit")]
    public async Task TestProject_EndToEnd_IsNotPackableAndIsATestProject(string projectName)
    {
        using var evaluated = MSBuildProjectFixture.Evaluate(projectName, [BuildProps, BuildTargets]);

        await Assert.That(evaluated.GetProperty("IsTestableProject")).IsEqualTo("true");
        await Assert.That(evaluated.GetProperty("IsPackable")).IsEqualTo("false");
        await Assert.That(evaluated.GetProperty("IsTestProject")).IsEqualTo("true");
        await Assert.That(evaluated.GetProperty("NoWarn")).Contains("CS8604");
        await Assert.That(evaluated.GetProperty("PackageId")).IsEqualTo("");
    }

    [Test]
    [Arguments("Foo", "true")]
    [Arguments("FooTests", "true")]
    [Arguments("Xample.Foo", "true")]
    [Arguments("Foo.Tests", "false")]
    [Arguments("Foo.Tests.Unit", "false")]
    public async Task ExplicitIsTestProject_EndToEnd_IsNeverOverwritten(string projectName, string isTestProject)
    {
        var preSetProperties = new Dictionary<string, string> { ["IsTestProject"] = isTestProject };

        using var evaluated = MSBuildProjectFixture.Evaluate(
            projectName,
            [BuildProps, BuildTargets],
            preSetProperties: preSetProperties
        );

        await Assert.That(evaluated.GetProperty("IsTestProject")).IsEqualTo(isTestProject);
    }

    [Test]
    public async Task XampleProject_EndToEnd_IsNotPackableAndNotATestProject()
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Xample.Foo", [BuildProps, BuildTargets]);

        await Assert.That(evaluated.GetProperty("IsXampleProject")).IsEqualTo("true");
        await Assert.That(evaluated.GetProperty("IsPackable")).IsEqualTo("false");
        await Assert.That(evaluated.GetProperty("IsTestProject")).IsEqualTo("false");
        await Assert.That(evaluated.GetProperty("WarnOnPackingNonPackableProject")).IsEqualTo("false");
    }

    [Test]
    public async Task ToolProject_EndToEnd_IsNotPackableButPublishable()
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo.Tools.License", [BuildProps, BuildTargets]);

        await Assert.That(evaluated.GetProperty("IsToolProject")).IsEqualTo("true");
        await Assert.That(evaluated.GetProperty("IsPackable")).IsEqualTo("false");
        await Assert.That(evaluated.GetProperty("IsPublishable")).IsEqualTo("true");
        await Assert.That(evaluated.GetProperty("IsTestProject")).IsEqualTo("false");
        await Assert.That(evaluated.GetProperty("WarnOnPackingNonPackableProject")).IsEqualTo("false");
    }

    [Test]
    public async Task DisableSupportPackageInformation_SkipsPackageInformationImports()
    {
        var globalProperties = new Dictionary<string, string>
        {
            ["Configuration"] = "Release",
            ["DisableSupportPackageInformation"] = "true",
        };

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [BuildProps, BuildTargets], globalProperties);

        await Assert.That(evaluated.GetProperty("PackageId")).IsEqualTo("");
        await Assert.That(evaluated.GetProperty("GeneratePackageOnBuild")).IsEqualTo("");
    }

    [Test]
    public async Task CiEnvironment_EndToEnd_SetsDeterministicBuildProperties()
    {
        var globalProperties = new Dictionary<string, string> { ["CI"] = "true" };

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [BuildProps, BuildTargets], globalProperties);

        await Assert.That(evaluated.GetProperty("IsContinuousIntegration")).IsEqualTo("true");
        await Assert.That(evaluated.GetProperty("Deterministic")).IsEqualTo("true");
        await Assert.That(evaluated.GetProperty("ContinuousIntegrationBuild")).IsEqualTo("true");
        await Assert.That(evaluated.GetProperty("RestorePackagesWithLockFile")).IsEqualTo("false");
    }
}
