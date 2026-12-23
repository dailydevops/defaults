namespace NetEvolve.Defaults.Tests.Unit;

using System;
using System.Collections.Generic;
using System.IO;

internal class SupportCSharpierTests
{
    private static readonly string AdditionalFilesTargets = MSBuildProjectFixture.InBuildMultiTargeting(
        "SupportAdditionalFiles.targets"
    );

    private static readonly string CSharpierTargets = MSBuildProjectFixture.InBuildMultiTargeting(
        "SupportCSharpier.targets"
    );

    [Test]
    [Arguments("true", "", "", 1)]
    [Arguments("true", "", "Platform=x64", 1)]
    [Arguments("true", "", "Configuration=Release", 1)]
    [Arguments("true", "true", "", 0)]
    [Arguments("", "", "", 0)]
    public async Task BuildOfTwoProjects_RunsCSharpierExpectedTimes(
        string optIn,
        string bypass,
        string secondProjectProperties,
        int expectedRuns
    )
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", []);
        var directory = evaluated.Directory;
        var runs = Path.Combine(directory, "runs.txt");
        var host = await CreateFakeHostAsync(directory, runs).ConfigureAwait(false);

        // Both spellings point to the same file, like the build and buildMultitargeting folders of CSharpier.MSBuild.
        await WriteProjectAsync(directory, "A", Path.Combine(directory, "tool.dll"), host, optIn, bypass)
            .ConfigureAwait(false);
        await WriteProjectAsync(directory, "B", Path.Combine(directory, "x", "..", "tool.dll"), host, optIn, bypass)
            .ConfigureAwait(false);
        using var parent = MSBuildProjectFixture.Evaluate(
            "Parent",
            [await WriteParentAsync(directory, secondProjectProperties)]
        );

        var success = parent.BuildTarget("BuildAll");

        var actualRuns = File.Exists(runs) ? (await File.ReadAllLinesAsync(runs).ConfigureAwait(false)).Length : 0;
        using (Assert.Multiple())
        {
            _ = await Assert.That(success).IsTrue();
            _ = await Assert.That(actualRuns).IsEqualTo(expectedRuns);
        }
    }

    [Test]
    [Arguments(true, 0, true)]
    [Arguments(true, 1, false)]
    [Arguments(false, 0, false)]
    public async Task Build_WithCSharpierResult_SucceedsOnlyWhenCSharpierSucceeds(
        bool hostExists,
        int exitCode,
        bool expectedSuccess
    )
    {
        using var evaluated = MSBuildProjectFixture.Evaluate("Foo", []);
        var directory = evaluated.Directory;
        var host = hostExists
            ? await CreateFakeHostAsync(directory, Path.Combine(directory, "runs.txt"), exitCode).ConfigureAwait(false)
            : Path.Combine(directory, "missing-host");
        await WriteProjectAsync(directory, "A", Path.Combine(directory, "tool.dll"), host, "true", "")
            .ConfigureAwait(false);
        using var project = MSBuildProjectFixture.Evaluate("Parent", [Path.Combine(directory, "A.proj")]);

        var success = project.BuildTarget("BeforeBuild");

        _ = await Assert.That(success).IsEqualTo(expectedSuccess);
    }

    private static async Task<string> CreateFakeHostAsync(string directory, string runs, int exitCode = 0)
    {
        if (OperatingSystem.IsWindows())
        {
            var batch = Path.Combine(directory, "host.cmd");
            await File.WriteAllTextAsync(batch, $"@echo run>>\"{runs}\"\r\n@exit /b {exitCode}\r\n")
                .ConfigureAwait(false);
            return batch;
        }

        var script = Path.Combine(directory, "host.sh");
        await File.WriteAllTextAsync(script, $"#!/bin/sh\necho run >> \"{runs}\"\nexit {exitCode}\n")
            .ConfigureAwait(false);
        File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        return script;
    }

    private static Task WriteProjectAsync(
        string directory,
        string name,
        string toolPath,
        string host,
        string optIn,
        string bypass
    ) =>
        File.WriteAllTextAsync(
            Path.Combine(directory, name + ".proj"),
            $"""
            <Project>
              <PropertyGroup>
                <NetEvolve_CSharpierOncePerBuild>{optIn}</NetEvolve_CSharpierOncePerBuild>
                <CSharpier_Bypass>{bypass}</CSharpier_Bypass>
                <CSharpier_dotnet_Path>{host}</CSharpier_dotnet_Path>
                <CSharpierDllPath>{toolPath}</CSharpierDllPath>
                <DisableSupportAdditionalFiles>true</DisableSupportAdditionalFiles>
              </PropertyGroup>
              <Import Project="{AdditionalFilesTargets}" />
              <Import Project="{CSharpierTargets}" />
              <Target Name="BeforeBuild" />
            </Project>
            """
        );

    private static async Task<string> WriteParentAsync(string directory, string secondProjectProperties)
    {
        var path = Path.Combine(directory, "parent.targets");
        await File.WriteAllTextAsync(
                path,
                """
                <Project>
                  <Target Name="BuildAll">
                    <MSBuild Projects="$(Children)A.proj" Targets="BeforeBuild" />
                    <MSBuild Projects="$(Children)B.proj" Targets="BeforeBuild" Properties="$(SecondProperties)" />
                  </Target>
                </Project>
                """.Replace("$(Children)", directory + Path.DirectorySeparatorChar, StringComparison.Ordinal).Replace(
                    "$(SecondProperties)",
                    secondProjectProperties,
                    StringComparison.Ordinal
                )
            )
            .ConfigureAwait(false);
        return path;
    }
}
