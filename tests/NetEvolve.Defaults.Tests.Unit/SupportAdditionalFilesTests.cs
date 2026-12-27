namespace NetEvolve.Defaults.Tests.Unit;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Build.Framework;
using Microsoft.Build.Logging;

internal class SupportAdditionalFilesTests
{
    private const string WriteTask = "Copy";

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
    [Arguments(null)]
    [Arguments("*Undefined*")]
    public async Task UpdateEditorConfig_RepositoryRootNotFound_WritesNothing(string? solutionDir)
    {
        var globalProperties = new Dictionary<string, string>();
        if (solutionDir is not null)
        {
            globalProperties["SolutionDir"] = solutionDir;
        }

        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile], globalProperties);

        var success = evaluated.BuildTarget("UpdateEditorConfig");

        using (Assert.Multiple())
        {
            _ = await Assert.That(success).IsTrue();
            _ = await Assert
                .That(Directory.GetFiles(evaluated.Directory))
                .IsEquivalentTo([Path.Combine(evaluated.Directory, "Foo.csproj")]);
        }
    }

    [Test]
    [Arguments(".git")]
    [Arguments(".git/HEAD")]
    public async Task UpdateEditorConfig_NestedRepository_WritesToInnerRepositoryOnly(string gitFile)
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("inner/src/Foo", [TargetsFile]);
        var inner = Path.Combine(evaluated.Directory, "inner");
        await File.WriteAllTextAsync(Path.Combine(evaluated.Directory, "Directory.Packages.props"), "<Project />")
            .ConfigureAwait(false);
        await CreateGitAsync(evaluated.Directory, ".git/HEAD").ConfigureAwait(false);
        await CreateGitAsync(inner, gitFile).ConfigureAwait(false);

        var success = evaluated.BuildTarget("UpdateEditorConfig");

        using (Assert.Multiple())
        {
            _ = await Assert.That(success).IsTrue();
            _ = await Assert.That(File.Exists(Path.Combine(inner, ".editorconfig"))).IsTrue();
            _ = await Assert.That(File.Exists(Path.Combine(inner, "src", ".editorconfig"))).IsFalse();
            _ = await Assert.That(File.Exists(Path.Combine(evaluated.Directory, ".editorconfig"))).IsFalse();
        }
    }

    [Test]
    public async Task UpdateEditorConfig_DirectoryPackagesPropsBelowGit_WritesNextToDirectoryPackagesProps()
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("inner/src/Foo", [TargetsFile]);
        var inner = Path.Combine(evaluated.Directory, "inner");
        await File.WriteAllTextAsync(Path.Combine(inner, "Directory.Packages.props"), "<Project />")
            .ConfigureAwait(false);
        await CreateGitAsync(evaluated.Directory, ".git/HEAD").ConfigureAwait(false);

        var success = evaluated.BuildTarget("UpdateEditorConfig");

        using (Assert.Multiple())
        {
            _ = await Assert.That(success).IsTrue();
            _ = await Assert.That(File.Exists(Path.Combine(inner, ".editorconfig"))).IsTrue();
            _ = await Assert.That(File.Exists(Path.Combine(evaluated.Directory, ".editorconfig"))).IsFalse();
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
    public async Task UpdateEditorConfig_AllFilesUpToDate_DoesNotWrite()
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile]);
        await File.WriteAllTextAsync(Path.Combine(evaluated.Directory, "Directory.Packages.props"), "<Project />")
            .ConfigureAwait(false);

        // The first build has to write the files, which also proves that the logger sees the write task.
        var first = new RecordingLogger();
        var firstSuccess = evaluated.BuildTarget("UpdateEditorConfig", first);
        var second = new RecordingLogger();
        var secondSuccess = evaluated.BuildTarget("UpdateEditorConfig", second);

        using (Assert.Multiple())
        {
            _ = await Assert.That(firstSuccess).IsTrue();
            _ = await Assert.That(first.Tasks).Contains(WriteTask);
            _ = await Assert.That(secondSuccess).IsTrue();
            _ = await Assert.That(second.Tasks).Contains("GetFileHash");
            _ = await Assert.That(second.Tasks).DoesNotContain(WriteTask);
            _ = await Assert.That(second.Tasks).DoesNotContain("Message");
        }
    }

    [Test]
    public async Task UpdateEditorConfig_OneFileMissing_WritesOnlyThatFile()
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile]);
        await File.WriteAllTextAsync(Path.Combine(evaluated.Directory, "Directory.Packages.props"), "<Project />")
            .ConfigureAwait(false);
        _ = evaluated.BuildTarget("UpdateEditorConfig");
        var missing = Path.Combine(evaluated.Directory, ".gitignore");
        File.Delete(missing);
        var upToDate = Path.Combine(evaluated.Directory, ".editorconfig");
        var lastWriteTime = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(upToDate, lastWriteTime);

        var logger = new RecordingLogger();
        var success = evaluated.BuildTarget("UpdateEditorConfig", logger);

        using (Assert.Multiple())
        {
            _ = await Assert.That(success).IsTrue();
            _ = await Assert.That(logger.WarningsAndErrors).IsEmpty();
            _ = await Assert.That(File.Exists(missing)).IsTrue();
            _ = await Assert.That(File.GetLastWriteTimeUtc(upToDate)).IsEqualTo(lastWriteTime);
        }
    }

    [Test]
    public async Task UpdateEditorConfig_DestinationLocked_SucceedsWithoutWarning()
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", [TargetsFile]);
        await File.WriteAllTextAsync(Path.Combine(evaluated.Directory, "Directory.Packages.props"), "<Project />")
            .ConfigureAwait(false);
        var destination = Path.Combine(evaluated.Directory, ".editorconfig");
        var logger = new RecordingLogger();

        bool success;
        await using (new FileStream(destination, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
        {
            success = evaluated.BuildTarget("UpdateEditorConfig", logger);
        }

        using (Assert.Multiple())
        {
            _ = await Assert.That(success).IsTrue();
            _ = await Assert.That(logger.WarningsAndErrors).IsEmpty();
            _ = await Assert.That(File.Exists(Path.Combine(evaluated.Directory, ".gitignore"))).IsTrue();
        }
    }

    // Inline tasks fail with MSB0001 in a `-mt` build which reuses a build process (dotnet/msbuild#15213).
    [Test]
    public async Task ShippedBuildFiles_DoNotUseInlineTasks()
    {
        var files = Directory
            .GetFiles(
                Path.Combine(MSBuildProjectFixture.BuildMultiTargetingDirectory, ".."),
                "*",
                SearchOption.AllDirectories
            )
            .Where(file => Path.GetExtension(file) is ".props" or ".targets" or ".proj");

        foreach (var file in files)
        {
            _ = await Assert
                .That(await File.ReadAllTextAsync(file).ConfigureAwait(false))
                .DoesNotContain("TaskFactory=");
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

    // A repository has a .git directory, a worktree or submodule has a .git file.
    private static async Task CreateGitAsync(string root, string gitFile)
    {
        var path = Path.Combine(root, gitFile);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, string.Empty).ConfigureAwait(false);
    }

    private sealed class RecordingLogger : ILogger
    {
        public List<string> Tasks { get; } = [];

        public List<string?> WarningsAndErrors { get; } = [];

        public LoggerVerbosity Verbosity { get; set; } = LoggerVerbosity.Diagnostic;

        public string? Parameters { get; set; }

        public void Initialize(IEventSource eventSource)
        {
            eventSource.TaskStarted += (_, e) => Tasks.Add(e.TaskName);
            eventSource.WarningRaised += (_, e) => WarningsAndErrors.Add(e.Message);
            eventSource.ErrorRaised += (_, e) => WarningsAndErrors.Add(e.Message);
        }

        public void Shutdown() { }
    }
}
