namespace NetEvolve.Defaults.Analyzer.Tests.Integration;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Packs the analyzer and uses it the way a consumer does: restored from a feed and loaded by the SDK compiler.
/// </summary>
internal sealed partial class AnalyzerPackageTests
{
    private const string PackageId = "NetEvolve.Defaults.Analyzer";
    private const string PackageVersion = "0.0.0-e2e";

    private const string CompleteMetadata = """
        <PackageId>Contoso.Sample</PackageId>
        <Title>Contoso Sample</Title>
        <Description>Sample package.</Description>
        <PackageTags>sample;contoso</PackageTags>
        <PackageProjectUrl>https://example.com/sample</PackageProjectUrl>
        <RepositoryUrl>https://example.com/sample.git</RepositoryUrl>
        <Authors>Jane Doe</Authors>
        <Company>Contoso</Company>
        <CopyrightYearStart>2024</CopyrightYearStart>
        """;

    private static DirectoryInfo _root = null!;

    private static string PackagePath => Path.Combine(_root.FullName, $"{PackageId}.{PackageVersion}.nupkg");

    [Before(Class)]
    public static async Task PackAnalyzerAsync(CancellationToken cancellationToken)
    {
        _root = Directory.CreateTempSubdirectory("netevolve-defaults-e2e-");

        var configuration = typeof(AnalyzerPackageTests)
            .Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!
            .Configuration;

        // The project reference has already built the analyzer. NuspecOutputPath keeps the source tree untouched.
        await RunDotNetAsync(
                cancellationToken,
                "pack",
                Path.Combine(FindRepoRoot(), "src", PackageId, PackageId + ".csproj"),
                "--no-build",
                "--configuration",
                configuration,
                "--output",
                _root.FullName,
                "-p:GeneratePackageOnBuild=false",
                $"-p:PackageVersion={PackageVersion}",
                $"-p:NuspecOutputPath={Path.Combine(_root.FullName, "nuspec")}"
            )
            .ConfigureAwait(false);
    }

    [After(Class)]
    public static void DeleteTemporaryFiles()
    {
        try
        {
            _root.Delete(recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Best effort cleanup, temp directories are periodically cleaned by the OS anyway.
        }
    }

    [Test]
    public async Task Pack_AnalyzerAssemblies_ReferenceNoNewerRoslynThanTheirFolder(CancellationToken cancellationToken)
    {
        using var package = await ZipFile.OpenReadAsync(PackagePath, cancellationToken);
        var assemblies = package
            .Entries.Where(entry =>
                entry.FullName.StartsWith("analyzers/dotnet/", StringComparison.Ordinal)
                && entry.Name.EndsWith(".dll", StringComparison.Ordinal)
            )
            .ToArray();

        _ = await Assert.That(assemblies).IsNotEmpty();

        using (Assert.Multiple())
        {
            foreach (var assembly in assemblies)
            {
                var folder = RoslynFolder().Match(assembly.FullName);
                if (!folder.Success)
                {
                    continue;
                }

                var referenced = await ReadRoslynVersionAsync(assembly, cancellationToken);

                _ = await Assert
                    .That(new Version(referenced.Major, referenced.Minor))
                    .IsLessThanOrEqualTo(Version.Parse(folder.Groups[1].Value))
                    .Because(assembly.FullName);
            }
        }
    }

    [Test]
    public async Task Build_WithoutMetadata_ReportsMissingMetadata(CancellationToken cancellationToken)
    {
        var ids = await BuildConsumerAsync(string.Empty, cancellationToken);

        using (Assert.Multiple())
        {
            foreach (var expected in new[] { "NED0002", "NED0003", "NED0004", "NED0005", "NED0006", "NED0009" })
            {
                _ = await Assert.That(ids).Contains(expected);
            }
        }
    }

    [Test]
    public async Task Build_WithCompleteMetadata_ReportsNothing(CancellationToken cancellationToken)
    {
        var ids = await BuildConsumerAsync(CompleteMetadata, cancellationToken);

        _ = await Assert.That(ids).IsEmpty();
    }

    /// <summary>
    /// Covers valid values that are easily damaged on the way from the project file to the analyzer.
    /// </summary>
    [Test]
    public async Task Build_WithUnusualMetadata_ReportsNothing(CancellationToken cancellationToken)
    {
        var metadata = CompleteMetadata
            .Replace("Sample package.", "First line.\n[Second line]", StringComparison.Ordinal)
            .Replace("sample;contoso", ";sample;contoso", StringComparison.Ordinal)
            .Replace(
                "<RepositoryUrl>https://example.com/sample.git</RepositoryUrl>",
                "<PublishRepositoryUrl>true</PublishRepositoryUrl>",
                StringComparison.Ordinal
            );

        var ids = await BuildConsumerAsync(metadata, cancellationToken);

        _ = await Assert.That(ids).IsEmpty();
    }

    /// <summary>
    /// Builds a small project that references the package and returns the reported analyzer IDs, including AD0001 and
    /// CS8032, which the compiler reports when an analyzer crashes or cannot be loaded.
    /// </summary>
    private static async Task<string[]> BuildConsumerAsync(string metadata, CancellationToken cancellationToken)
    {
        var directory = _root.CreateSubdirectory(Guid.NewGuid().ToString("N")).FullName;

        await File.WriteAllTextAsync(
            Path.Combine(directory, "nuget.config"),
            $"""
            <configuration>
              <packageSources>
                <clear />
                <add key="local" value="{_root.FullName}" />
              </packageSources>
              <packageSourceMapping>
                <clear />
              </packageSourceMapping>
            </configuration>
            """,
            cancellationToken
        );
        await File.WriteAllTextAsync(
            Path.Combine(directory, "Sample.cs"),
            "internal sealed class Sample { }",
            cancellationToken
        );

        // The target framework of the running SDK ships its reference assemblies, so nothing has to be downloaded.
        // The own packages folder avoids a stale package in the global cache.
        var project = Path.Combine(directory, "Sample.csproj");
        await File.WriteAllTextAsync(
            project,
            $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <Import Project="$(MSBuildToolsPath)/Microsoft.NETCoreSdk.BundledVersions.props" />
              <PropertyGroup>
                <TargetFramework>net$(BundledNETCoreAppTargetFrameworkVersion)</TargetFramework>
                <RestorePackagesPath>$(MSBuildProjectDirectory)/packages</RestorePackagesPath>
                <ErrorLog>$(MSBuildProjectDirectory)/diagnostics.sarif,version=2.1</ErrorLog>
                {metadata}
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="{PackageId}" Version="{PackageVersion}" PrivateAssets="all" />
              </ItemGroup>
            </Project>
            """,
            cancellationToken
        );

        await RunDotNetAsync(cancellationToken, "build", project);

        using var log = JsonDocument.Parse(
            await File.ReadAllTextAsync(Path.Combine(directory, "diagnostics.sarif"), cancellationToken)
        );

        return
        [
            .. log
                .RootElement.GetProperty("runs")[0]
                .GetProperty("results")
                .EnumerateArray()
                .Select(result => result.GetProperty("ruleId").GetString()!)
                .Where(id => id.StartsWith("NED", StringComparison.Ordinal) || id is "AD0001" or "CS8032")
                .Distinct(StringComparer.Ordinal),
        ];
    }

    private static async Task RunDotNetAsync(CancellationToken cancellationToken, params IEnumerable<string> arguments)
    {
        // Without the build servers no process survives the test and locks the temporary files.
        var startInfo = new ProcessStartInfo("dotnet", [.. arguments, "--disable-build-servers"])
        {
            WorkingDirectory = _root.FullName,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        using var process = Process.Start(startInfo)!;
        var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var error = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"dotnet {string.Join(' ', startInfo.ArgumentList)} failed:{Environment.NewLine}{await output}{await error}"
            );
        }
    }

    private static async Task<Version> ReadRoslynVersionAsync(
        ZipArchiveEntry assembly,
        CancellationToken cancellationToken
    )
    {
        using var content = new MemoryStream();
        await using (var stream = await assembly.OpenAsync(cancellationToken))
        {
            await stream.CopyToAsync(content, cancellationToken);
        }

        content.Position = 0;
        using var peReader = new PEReader(content);
        var metadata = peReader.GetMetadataReader();

        return metadata
            .AssemblyReferences.Select(metadata.GetAssemblyReference)
            .Single(reference => metadata.GetString(reference.Name) == "Microsoft.CodeAnalysis")
            .Version;
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Defaults.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException("Could not locate repository root containing Defaults.slnx.");
    }

    [GeneratedRegex(@"/roslyn(\d+\.\d+)/")]
    private static partial Regex RoslynFolder();
}
