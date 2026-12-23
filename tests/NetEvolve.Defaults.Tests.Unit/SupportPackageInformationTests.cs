namespace NetEvolve.Defaults.Tests.Unit;

using System.Collections.Generic;
using System.IO;

internal class SupportPackageInformationTests
{
    private static readonly string PropsFile = MSBuildProjectFixture.InBuildMultiTargeting(
        "SupportPackageInformation.props"
    );
    private static readonly string TargetsFile = MSBuildProjectFixture.InBuildMultiTargeting(
        "SupportPackageInformation.targets"
    );

    [Test]
    public async Task Props_ReleaseBuild_NotInsideVisualStudio_GeneratesPackageOnBuild()
    {
        var globalProperties = new Dictionary<string, string> { ["Configuration"] = "Release" };

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [PropsFile], globalProperties);

        await Assert.That(evaluated.GetProperty("GeneratePackageOnBuild")).IsEqualTo("true");
    }

    [Test]
    [Arguments("")]
    [Arguments("Debug")]
    public async Task PropsAndTargets_NonReleaseBuild_DoesNotGeneratePackageOnBuild(string configuration)
    {
        var globalProperties = new Dictionary<string, string> { ["Configuration"] = configuration };

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [PropsFile, TargetsFile], globalProperties);

        await Assert.That(evaluated.GetProperty("GeneratePackageOnBuild")).IsEqualTo("");
    }

    [Test]
    public async Task PropsAndTargets_DotnetPack_DoesNotGeneratePackageOnBuild()
    {
        // `dotnet pack` passes both properties. Pack skips the build if GeneratePackageOnBuild is true.
        var globalProperties = new Dictionary<string, string>
        {
            ["Configuration"] = "Release",
            ["_IsPacking"] = "true",
        };

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [PropsFile, TargetsFile], globalProperties);

        await Assert.That(evaluated.GetProperty("GeneratePackageOnBuild")).IsEqualTo("");
    }

    [Test]
    [Arguments("Release", "false")]
    [Arguments("Debug", "true")]
    public async Task PropsAndTargets_PreSetValue_IsPreserved(string configuration, string value)
    {
        var globalProperties = new Dictionary<string, string> { ["Configuration"] = configuration };
        var preSetProperties = new Dictionary<string, string> { ["GeneratePackageOnBuild"] = value };

        using var evaluated = MSBuildProjectFixture.Evaluate(
            "Foo",
            [PropsFile, TargetsFile],
            globalProperties,
            preSetProperties
        );

        await Assert.That(evaluated.GetProperty("GeneratePackageOnBuild")).IsEqualTo(value);
    }

    [Test]
    public async Task Props_TestableProject_DoesNotGeneratePackageOnBuild()
    {
        var globalProperties = new Dictionary<string, string>
        {
            ["Configuration"] = "Release",
            ["IsTestableProject"] = "true",
        };

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [PropsFile], globalProperties);

        await Assert.That(evaluated.GetProperty("GeneratePackageOnBuild")).IsEqualTo("");
    }

    [Test]
    public async Task Props_InsideVisualStudio_DoesNotGeneratePackageOnBuild()
    {
        var globalProperties = new Dictionary<string, string>
        {
            ["Configuration"] = "Release",
            ["BuildingInsideVisualStudio"] = "true",
        };

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [PropsFile], globalProperties);

        await Assert.That(evaluated.GetProperty("GeneratePackageOnBuild")).IsEqualTo("");
    }

    [Test]
    public async Task Targets_NonTestable_NonXample_DefaultPackageId_UsesProjectName()
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo.Bar", [TargetsFile]);

        await Assert.That(evaluated.GetProperty("PackageId")).IsEqualTo("Foo.Bar");
        await Assert.That(evaluated.GetProperty("Title")).IsEqualTo("Foo.Bar");
        await Assert.That(evaluated.GetProperty("PublishRepositoryUrl")).IsEqualTo("true");
        await Assert.That(evaluated.GetProperty("RepositoryType")).IsEqualTo("git");
        await Assert.That(evaluated.GetProperty("PackageLicenseExpression")).IsEqualTo("MIT");
        await Assert.That(evaluated.GetProperty("PackageTags")).Contains("netevolve");
    }

    [Test]
    public async Task Targets_TestableProject_SkipsPackageInformationEntirely()
    {
        var globalProperties = new Dictionary<string, string> { ["IsTestableProject"] = "true" };

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo.Bar", [TargetsFile], globalProperties);

        await Assert.That(evaluated.GetProperty("PackageId")).IsEqualTo("");
        await Assert.That(evaluated.GetProperty("PublishRepositoryUrl")).IsEqualTo("");
    }

    [Test]
    public async Task Targets_XampleProject_SkipsPackageInformationEntirely()
    {
        var globalProperties = new Dictionary<string, string> { ["IsXampleProject"] = "true" };

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo.Bar", [TargetsFile], globalProperties);

        await Assert.That(evaluated.GetProperty("PackageId")).IsEqualTo("");
    }

    [Test]
    public async Task Targets_PackageId_PreSetValue_IsPreserved()
    {
        var globalProperties = new Dictionary<string, string> { ["PackageId"] = "Custom.Package" };

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo.Bar", [TargetsFile], globalProperties);

        await Assert.That(evaluated.GetProperty("PackageId")).IsEqualTo("Custom.Package");
    }

    [Test]
    public async Task Targets_Company_NotPreSet_DefaultsToNetEvolve()
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile]);

        await Assert.That(evaluated.GetProperty("Company")).IsEqualTo("NetEvolve");
    }

    [Test]
    public async Task Targets_Company_PreSetAndDifferentFromAuthors_IsPreserved()
    {
        var globalProperties = new Dictionary<string, string> { ["Company"] = "Acme" };

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile], globalProperties);

        await Assert.That(evaluated.GetProperty("Company")).IsEqualTo("Acme");
    }

    [Test]
    public async Task Targets_Company_EqualToAuthors_IsOverriddenToNetEvolve()
    {
        var preSetProperties = new Dictionary<string, string> { ["Company"] = "SameValue", ["Authors"] = "SameValue" };

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile], preSetProperties: preSetProperties);

        await Assert.That(evaluated.GetProperty("Company")).IsEqualTo("NetEvolve");
    }

    [Test]
    public async Task Targets_Authors_NotPreSet_DefaultsToNetEvolveAndSamtrion()
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile]);

        await Assert.That(evaluated.GetProperty("Authors")).IsEqualTo("NetEvolve, samtrion");
    }

    [Test]
    public async Task Targets_Authors_EqualToAssemblyName_IsOverridden()
    {
        var preSetProperties = new Dictionary<string, string> { ["Authors"] = "Foo", ["AssemblyName"] = "Foo" };

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile], preSetProperties: preSetProperties);

        await Assert.That(evaluated.GetProperty("Authors")).IsEqualTo("NetEvolve, samtrion");
    }

    [Test]
    public async Task Targets_Authors_DifferentFromAssemblyName_IsPreserved()
    {
        var globalProperties = new Dictionary<string, string>
        {
            ["Authors"] = "Custom Author",
            ["AssemblyName"] = "Something.Else",
        };

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile], globalProperties);

        await Assert.That(evaluated.GetProperty("Authors")).IsEqualTo("Custom Author");
    }

    [Test]
    public async Task Targets_NoLicenseOrReadmeOnDisk_ItemGroupProducesNoPackageFiles()
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile]);

        await Assert.That(evaluated.GetItemIncludes("None")).IsEmpty();
        await Assert.That(evaluated.GetProperty("PackageReadmeFile")).IsEqualTo("");
    }

    [Test]
    [Arguments("ProjectDir")]
    [Arguments("SolutionDir")]
    public async Task Targets_ReadmeOnDisk_SetsPackageReadmeFileAndPacksReadme(string directoryProperty)
    {
        var directory = Path.GetDirectoryName(MSBuildProjectFixture.BuildDirectory) + Path.DirectorySeparatorChar;
        var globalProperties = new Dictionary<string, string> { [directoryProperty] = directory };

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile], globalProperties);

        await Assert.That(evaluated.GetProperty("PackageReadmeFile")).IsEqualTo("README.md");
        await Assert.That(evaluated.GetItemIncludes("None")).Contains(directory + "README.md");
    }

    [Test]
    public async Task Targets_PackageReadmeFile_PreSetValue_IsPreserved()
    {
        var globalProperties = new Dictionary<string, string> { ["PackageReadmeFile"] = "docs.md" };

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile], globalProperties);

        await Assert.That(evaluated.GetProperty("PackageReadmeFile")).IsEqualTo("docs.md");
    }
}
