namespace NetEvolve.Defaults.Tests.Unit;

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Build.Framework;
using Microsoft.Build.Logging;

internal class SupportAdditionalFilesTests
{
    private static readonly string TargetsFile = MSBuildProjectFixture.InBuildMultiTargeting(
        "SupportAdditionalFiles.targets"
    );

    private static readonly string EditorConfigTemplate = Path.Combine(
        MSBuildProjectFixture.BuildMultiTargetingDirectory,
        "..",
        "configurations",
        "template.editorconfig"
    );

    private static readonly string GitIgnoreTemplate = Path.Combine(
        MSBuildProjectFixture.BuildMultiTargetingDirectory,
        "..",
        "configurations",
        "template.gitignore"
    );

    [Test]
    public async Task TargetFrameworksSet_IsCrossTargetingProjectIsTrue()
    {
        var globalProperties = new Dictionary<string, string> { ["TargetFrameworks"] = "net8.0;net9.0" };

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile], globalProperties);

        _ = await Assert.That(evaluated.GetProperty("IsCrossTargetingProject")).IsEqualTo("true");
    }

    [Test]
    public async Task TargetFrameworksNotSet_IsCrossTargetingProject_DefaultsToFalse()
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile]);

        _ = await Assert.That(evaluated.GetProperty("IsCrossTargetingProject")).IsEqualTo("false");
    }

    [Test]
    public async Task TargetFrameworksNotSet_UpdateEditorConfig_CopiesEditorConfig()
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile]);
        await File.WriteAllTextAsync(Path.Combine(evaluated.Directory, "Directory.Packages.props"), "<Project />")
            .ConfigureAwait(false);

        var success = evaluated.BuildTarget("UpdateEditorConfig");

        using (Assert.Multiple())
        {
            _ = await Assert.That(success).IsTrue();
            _ = await Assert.That(File.Exists(Path.Combine(evaluated.Directory, ".editorconfig"))).IsTrue();
        }
    }

    [Test]
    public async Task TargetFrameworksSet_CrossTargetingInnerBuild_UpdateEditorConfig_DoesNotRun()
    {
        var globalProperties = new Dictionary<string, string>
        {
            ["TargetFrameworks"] = "net8.0;net9.0",
            ["IsCrossTargetingBuild"] = "false",
        };

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile], globalProperties);
        await File.WriteAllTextAsync(Path.Combine(evaluated.Directory, "Directory.Packages.props"), "<Project />")
            .ConfigureAwait(false);

        var success = evaluated.BuildTarget("UpdateEditorConfig");

        using (Assert.Multiple())
        {
            _ = await Assert.That(success).IsTrue();
            _ = await Assert.That(File.Exists(Path.Combine(evaluated.Directory, ".editorconfig"))).IsFalse();
        }
    }

    [Test]
    public async Task UpdateEditorConfig_DestinationDiffers_IsReplacedWithoutLeavingTemporaryFiles()
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile]);
        await File.WriteAllTextAsync(Path.Combine(evaluated.Directory, "Directory.Packages.props"), "<Project />")
            .ConfigureAwait(false);
        var destination = Path.Combine(evaluated.Directory, ".editorconfig");
        await File.WriteAllTextAsync(destination, "root = true").ConfigureAwait(false);

        var success = evaluated.BuildTarget("UpdateEditorConfig");

        using (Assert.Multiple())
        {
            _ = await Assert.That(success).IsTrue();
            _ = await Assert
                .That(await File.ReadAllTextAsync(destination).ConfigureAwait(false))
                .IsEqualTo(await File.ReadAllTextAsync(EditorConfigTemplate).ConfigureAwait(false));
            _ = await Assert.That(Directory.GetFiles(evaluated.Directory, "*.tmp")).IsEmpty();
        }
    }

    [Test]
    public async Task UpdateEditorConfig_DestinationEqualsTemplate_IsNotRewritten()
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile]);
        await File.WriteAllTextAsync(Path.Combine(evaluated.Directory, "Directory.Packages.props"), "<Project />")
            .ConfigureAwait(false);
        var destination = Path.Combine(evaluated.Directory, ".editorconfig");
        File.Copy(EditorConfigTemplate, destination);
        var lastWriteTime = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(destination, lastWriteTime);

        var success = evaluated.BuildTarget("UpdateEditorConfig");

        using (Assert.Multiple())
        {
            _ = await Assert.That(success).IsTrue();
            _ = await Assert.That(File.GetLastWriteTimeUtc(destination)).IsEqualTo(lastWriteTime);
        }
    }

    [Test]
    public async Task UpdateEditorConfig_GitIgnoreExists_IsKept()
    {
        const string customized = ".env\nsecrets.local.json\n";
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile]);
        await File.WriteAllTextAsync(Path.Combine(evaluated.Directory, "Directory.Packages.props"), "<Project />")
            .ConfigureAwait(false);
        var destination = Path.Combine(evaluated.Directory, ".gitignore");
        await File.WriteAllTextAsync(destination, customized).ConfigureAwait(false);

        var success = evaluated.BuildTarget("UpdateEditorConfig");

        using (Assert.Multiple())
        {
            _ = await Assert.That(success).IsTrue();
            _ = await Assert.That(await File.ReadAllTextAsync(destination).ConfigureAwait(false)).IsEqualTo(customized);
        }
    }

    [Test]
    public async Task UpdateEditorConfig_GitIgnoreMissing_IsCreatedFromTemplate()
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile]);
        await File.WriteAllTextAsync(Path.Combine(evaluated.Directory, "Directory.Packages.props"), "<Project />")
            .ConfigureAwait(false);

        var success = evaluated.BuildTarget("UpdateEditorConfig");

        using (Assert.Multiple())
        {
            _ = await Assert.That(success).IsTrue();
            _ = await Assert
                .That(
                    await File.ReadAllTextAsync(Path.Combine(evaluated.Directory, ".gitignore")).ConfigureAwait(false)
                )
                .IsEqualTo(await File.ReadAllTextAsync(GitIgnoreTemplate).ConfigureAwait(false));
        }
    }

    [Test]
    public async Task UpdateEditorConfig_NormalVerbosity_LogsCreatedAndReplacedFiles()
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile]);
        await File.WriteAllTextAsync(Path.Combine(evaluated.Directory, "Directory.Packages.props"), "<Project />")
            .ConfigureAwait(false);
        var replaced = Path.Combine(evaluated.Directory, ".editorconfig");
        var kept = Path.Combine(evaluated.Directory, ".gitignore");
        await File.WriteAllTextAsync(replaced, "root = true").ConfigureAwait(false);
        await File.WriteAllTextAsync(kept, ".env").ConfigureAwait(false);
        var output = new StringBuilder();
        var logger = new ConsoleLogger(LoggerVerbosity.Normal, text => output.Append(text), null, null);

        var success = evaluated.BuildTarget("UpdateEditorConfig", logger);
        var log = output.ToString();

        using (Assert.Multiple())
        {
            _ = await Assert.That(success).IsTrue();
            _ = await Assert.That(log).Contains($"Replaced '{replaced}'");
            foreach (var created in new[] { ".csharpierrc.yaml", ".csharpierignore", ".gitattributes" })
            {
                _ = await Assert.That(log).Contains($"Created '{Path.Combine(evaluated.Directory, created)}'");
            }
            _ = await Assert.That(log).DoesNotContain($"'{kept}'");
        }
    }

    [Test]
    public async Task DisableSupportAdditionalFiles_UpdateEditorConfig_DoesNotRun()
    {
        var globalProperties = new Dictionary<string, string> { ["DisableSupportAdditionalFiles"] = "true" };

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile], globalProperties);
        await File.WriteAllTextAsync(Path.Combine(evaluated.Directory, "Directory.Packages.props"), "<Project />")
            .ConfigureAwait(false);

        var success = evaluated.BuildTarget("UpdateEditorConfig");

        using (Assert.Multiple())
        {
            _ = await Assert.That(success).IsTrue();
            _ = await Assert.That(File.Exists(Path.Combine(evaluated.Directory, ".editorconfig"))).IsFalse();
        }
    }
}
