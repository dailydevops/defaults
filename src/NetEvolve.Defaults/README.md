# NetEvolve.Defaults

NetEvolve.Defaults is a comprehensive build automation and configuration package that establishes consistent development standards across all NetEvolve projects. It provides standardized configuration files, build properties, analyzer settings, and development guidelines that enforce code quality, consistency, and best practices throughout your project lifecycle.

## Overview

This package encapsulates enterprise-grade configuration standards including:

- **Centralized Build Configuration**: Unified project settings and compilation options across multi-targeted projects
- **Code Analysis & Quality Enforcement**: Automated static analysis with Roslyn analyzers and code style enforcement
- **Language & Compiler Settings**: Modern C# language features with nullable reference types and implicit usings
- **Continuous Integration Support**: Automatic detection and optimization for CI/CD environments
- **NuGet Security Auditing**: Integrated vulnerability scanning for package dependencies
- **Shared Configuration Files**: `.editorconfig`, `.csharpierrc.yaml`, `.csharpierignore`, `.gitignore` and `.gitattributes`, synchronized into the repository root before each build (an existing `.gitignore` is kept)
- **Documentation Generation**: Automatic XML documentation file generation for NuGet packages

## Installation

### Using the NuGet CLI

```bash
dotnet add package NetEvolve.Defaults
```

### Manual Package Reference

Add the following to your project file (`.csproj`, `.fsproj`, or `.vbproj`):

```xml
<PackageReference Include="NetEvolve.Defaults" Version="x.x.x" PrivateAssets="all" />
```

The `PrivateAssets="all"` attribute ensures that the defaults package configuration is only applied to your project and not propagated to consumers of your package.

## Project Configuration

NetEvolve.Defaults automatically configures your project based on its naming conventions and context. All settings can be customized by defining corresponding MSBuild properties in your project file or via the command line.

### Project Classification

The build system automatically categorizes projects based on their names:

#### Test Projects (`IsTestableProject`)

Projects whose name contains `.Tests.` or ends with `.Tests` are automatically identified as testable projects. `IsTestProject` defaults to `true` for them and to `false` for all other projects; a value that is already set, either in your project file or by a referenced test framework package, is never overwritten. These projects receive specialized configurations:

- Specific analyzer rules are relaxed for testing purposes
- Code coverage reporting is excluded for test projects
- Documentation generation can be disabled
- Warnings related to testing are suppressed

**Customization:**

```xml
<PropertyGroup>
  <IsTestableProject>true</IsTestableProject>
</PropertyGroup>
```

#### Example Projects (`IsXampleProject`)

Projects containing `.Xample` or starting with `Xample.` are identified as example/demonstration projects with similar relaxed configurations as test projects.

**Customization:**

```xml
<PropertyGroup>
  <IsXampleProject>true</IsXampleProject>
</PropertyGroup>
```

#### Tool Projects (`IsToolProject`)

Projects containing `.Tools.` in their name (and that are neither test nor example projects) are identified as tool projects. These are executables that belong to the repository but are never shipped as NuGet packages, such as migration runners, maintenance jobs, load test tools or license tools.

- `IsPackable` is set to `false`, so the project is never packed, even though the defaults run after the project file
- `IsPublishable` stays `true`, so the project can still be published as an executable or container
- `WarnOnPackingNonPackableProject` is set to `false`, so packing the whole solution produces no warning

Projects with `PackAsTool` set to `true` (.NET tools distributed via NuGet) are not affected by these settings, regardless of `IsToolProject`.

**Customization:**

```xml
<PropertyGroup>
  <IsToolProject>true</IsToolProject>
</PropertyGroup>
```

#### Regular Projects

For all other projects, `IsPackable` is not changed. A value set in the project file is respected, otherwise the default of the used SDK applies: `true` for `Microsoft.NET.Sdk`, `false` for `Microsoft.NET.Sdk.Web` and `Microsoft.NET.Sdk.Worker`.

**Customization:**

```xml
<PropertyGroup>
  <IsPackable>false</IsPackable>
</PropertyGroup>
```

## Build & Compilation Settings

### Language and Runtime Configuration

| Property                    | Default                 | Description                                                                                               |
| --------------------------- | ----------------------- | --------------------------------------------------------------------------------------------------------- |
| `LangVersion`               | `latest`                | C# language version. Set to `preview` to use preview features. Automatically detected in CI environments. |
| `Nullable`                  | `enable`                | Enables nullable reference types throughout the project. Highly recommended for C# 8.0+.                  |
| `ImplicitUsings`            | `enable`                | Automatically imports common namespaces (introduced in .NET 6). Reduces boilerplate code.                 |
| `WarningLevel`              | `9999`                  | Enables all compiler warnings for maximum code quality.                                                   |
| `TreatWarningsAsErrors`     | `true` (Release)        | In Release builds, compiler warnings are treated as build errors.                                         |
| `GenerateDocumentationFile` | `true`                  | Generates XML documentation file from code comments for API documentation.                                |
| `RootNamespace`             | `$(MSBuildProjectName)` | Default root namespace. Matches the project name by default.                                              |
| `AssemblyName`              | `$(MSBuildProjectName)` | Assembly name. Matches the project name by default.                                                       |
| `NeutralLanguage`           | `en`                    | Default language for satellite assemblies. English (en) is the standard.                                  |

**Example:**

```xml
<PropertyGroup>
  <LangVersion>preview</LangVersion>
  <Nullable>enable</Nullable>
</PropertyGroup>
```

### Code Analysis & Compilation

| Property                            | Default                                                             | Description                                                                               |
| ----------------------------------- | ------------------------------------------------------------------- | ----------------------------------------------------------------------------------------- |
| `AnalysisLevel`                     | `latest`                                                            | Roslyn analyzer version. Uses the latest available.                                       |
| `AnalysisMode`                      | `All`                                                               | Analyzer mode: `All`, `Minimal`, or `Recommended`. `All` provides comprehensive analysis. |
| `EnableNETAnalyzers`                | `true`                                                              | Enables built-in .NET analyzers for modern code pattern detection.                        |
| `CodeAnalysisTreatWarningsAsErrors` | `true`                                                              | Code analysis warnings are treated as errors in Release builds.                           |
| `EnforceCodeStyleInBuild`           | `true`                                                              | Code style violations (EditorConfig rules) cause build failures.                          |
| `ReportAnalyzer`                    | `true`                                                              | Enables analyzer performance reporting during build.                                      |
| `RunAnalyzersDuringBuild`           | `true`                                                              | Analyzers run during build operations.                                                    |
| `RunAnalyzersDuringLiveAnalysis`    | `true`                                                              | Analyzers run during IDE analysis for real-time feedback.                                 |
| `Features`                          | `strict`                                                            | Enables strict mode for C# language features.                                             |
| `ErrorLog`                          | `diagnostics-{ProjectName}-{TargetFramework}-{Configuration}.sarif` | SARIF format error log for analysis integration.                                          |

**Example to customize warnings:**

```xml
<PropertyGroup>
  <NoWarn>$(NoWarn);CA1810;CA1031</NoWarn>
</PropertyGroup>
```

**Example to suppress specific warnings in test projects:**

```xml
<ItemGroup>
  <CompilerVisibleProperty Include="IsTestableProject" />
</ItemGroup>
```

### Build Performance

| Property                         | Default          | Description                                                                                        |
| -------------------------------- | ---------------- | -------------------------------------------------------------------------------------------------- |
| `AccelerateBuildsInVisualStudio` | `true`           | Optimizes Visual Studio build performance.                                                         |
| `Deterministic`                  | `true` (CI only) | Produces identical binaries from identical source across builds. Critical for reproducible builds. |

## Continuous Integration

NetEvolve.Defaults automatically detects CI/CD environments and applies optimization settings:

### Automatic CI Detection

The package detects execution in the following CI/CD platforms:

- **GitHub Actions** (`GITHUB_ACTIONS`)
- **Azure DevOps / TFS** (`TF_BUILD`)
- **GitLab CI** (`GITLAB_CI`)
- **Jenkins** (`JENKINS_URL`, `BUILD_ID`, `BUILD_URL`)
- **TeamCity** (`TEAMCITY_VERSION`)
- **AppVeyor** (`APPVEYOR`)
- **Travis CI** (`TRAVIS`)
- **CircleCI** (`CIRCLECI`)
- **AWS CodeBuild** (`CODEBUILD_BUILD_ID`, `AWS_REGION`)
- **Google Cloud Build** (`BUILD_ID`, `PROJECT_ID`)
- **JetBrains Space** (`JB_SPACE_API_URL`)
- **General CI** (`CI`)

### CI-Specific Settings

When CI is detected, the following defaults are applied, unless you set the property yourself:

| Property                      | Value   | Purpose                                            |
| ----------------------------- | ------- | -------------------------------------------------- |
| `IsContinuousIntegration`     | `true`  | Indicates CI environment execution.                |
| `ContinuousIntegrationBuild`  | `true`  | Enables CI-specific optimizations in the .NET SDK. |
| `Deterministic`               | `true`  | Ensures reproducible builds across CI runs.        |
| `RestorePackagesWithLockFile` | `false` | Allows dependency resolution flexibility in CI.    |
| `TreatWarningsAsErrors`       | `true`  | All warnings must be resolved in CI builds.        |

> [!NOTE]
> `RestorePackagesWithLockFile` does not reach the restore, because NuGet evaluates projects for restore without the props and targets of referenced packages. If you set it to `true` in your project file or in `Directory.Build.props`, the restore uses the lock file in CI as well.

**Manual Override** (in `Directory.Build.props`, `false` disables the detection):

```xml
<PropertyGroup>
  <IsContinuousIntegration>true</IsContinuousIntegration>
</PropertyGroup>
```

## NuGet Package Generation

### Package Information

For non-test projects built outside Visual Studio, the package is automatically generated during Release builds:

| Property                 | Default          | Description                                                                          |
| ------------------------ | ---------------- | ------------------------------------------------------------------------------------ |
| `GeneratePackageOnBuild` | `true` (Release) | Automatically creates NuGet package during Release build (non-test, non-IDE builds). |

The default does not apply to `dotnet pack`, which builds and packs on its own, also on a clean checkout. `dotnet msbuild -t:Pack` does not build first in the Release configuration, unless `GeneratePackageOnBuild` is `false`.

If `Configuration` is set in the project file instead of the command line or `Directory.Build.props`, the default does not see it.

**Disable package generation:**

```xml
<PropertyGroup>
  <GeneratePackageOnBuild>false</GeneratePackageOnBuild>
</PropertyGroup>
```

A value set in `Directory.Build.props` or in the project file always takes precedence. Set it to `true` to create packages in Debug builds as well. With an explicit `true`, `dotnet pack` requires a previous build.

### Version Information

| Property             | Default               | Description                                                                                                                                              |
| -------------------- | --------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `Company`            | (Not set by defaults) | Company name used in copyright and package metadata.                                                                                                     |
| `CopyrightYearStart` | (Current year)        | Starting year for copyright notice. Auto-calculated from current year.                                                                                   |
| `Copyright`          | Auto-calculated       | Copyright notice. Automatically generated as "Copyright © {Company} {YearStart}" or "Copyright © {Company} {YearStart} - {CurrentYear}" if years differ. |

**Example:**

```xml
<PropertyGroup>
  <Company>NetEvolve</Company>
  <CopyrightYearStart>2020</CopyrightYearStart>
</PropertyGroup>
```

## Security & Vulnerability Management

### NuGet Audit

NetEvolve.Defaults includes comprehensive NuGet vulnerability scanning:

| Property           | Default                      | Description                                                                                                                        |
| ------------------ | ---------------------------- | ---------------------------------------------------------------------------------------------------------------------------------- |
| `NuGetAudit`       | `true`                       | Enables NuGet security audit checks during restore.                                                                                |
| `NuGetAuditMode`   | `all`                        | Audit scope: `all` (direct and transitive dependencies), `direct` (direct dependencies only).                                      |
| `NuGetAuditLevel`  | `low`                        | Minimum severity level: `low`, `moderate`, `high`, `critical`.                                                                     |
| `WarningsAsErrors` | `NU1900-NU1904` (Release/CI) | Security warnings are treated as errors in Release and CI builds.                                                                  |

> [!IMPORTANT]
> The audit runs during restore, and NuGet evaluates projects for restore without the props and targets of referenced packages. The defaults above therefore do not affect the audit; the defaults of the .NET SDK apply instead. For projects that only target frameworks below `net10.0`, including .NET Standard and .NET Framework, the SDK default for `NuGetAuditMode` is `direct`, so vulnerable transitive packages are **not** reported.

To audit transitive packages for every target framework, set the properties in the `Directory.Build.props` of your repository:

```xml
<Project>
  <PropertyGroup>
    <NuGetAudit>true</NuGetAudit>
    <NuGetAuditMode>all</NuGetAuditMode>
    <NuGetAuditLevel>low</NuGetAuditLevel>
  </PropertyGroup>
</Project>
```

The `WarningsAsErrors` default has the same limitation: `dotnet restore` reports findings as warnings only. Release builds still fail on them, because `TreatWarningsAsErrors` is active there; Debug builds in CI do not. To fail the restore itself, add this property to the same `PropertyGroup`:

```xml
<WarningsAsErrors>$(WarningsAsErrors);NU1900;NU1901;NU1902;NU1903;NU1904</WarningsAsErrors>
```

**Custom configuration (`Directory.Build.props` or project file):**

```xml
<PropertyGroup>
  <NuGetAudit>true</NuGetAudit>
  <NuGetAuditMode>direct</NuGetAuditMode>
  <NuGetAuditLevel>high</NuGetAuditLevel>
</PropertyGroup>
```

## Platform & Framework Support

### Target Framework Configuration

| Property                          | Default           | Description                                                                |
| --------------------------------- | ----------------- | -------------------------------------------------------------------------- |
| `CheckEolTargetFramework`         | `false` (Release) | Suppresses warnings about end-of-life target frameworks in Release builds. |
| `SuppressTfmSupportBuildWarnings` | `true` (Release)  | Suppresses target framework support warnings in Release builds.            |

## Advanced Settings

### Diagnostic Output

| Property         | Default                                                             | Description                                                                         |
| ---------------- | ------------------------------------------------------------------- | ----------------------------------------------------------------------------------- |
| `ErrorLog`       | `diagnostics-{ProjectName}-{TargetFramework}-{Configuration}.sarif` | Generates SARIF v2.1 format diagnostic reports for integration with analysis tools. |
| `ReportAnalyzer` | `true`                                                              | Reports analyzer performance metrics during build.                                  |

**Example:**

```xml
<PropertyGroup>
  <ErrorLog>custom-diagnostics.sarif</ErrorLog>
</PropertyGroup>
```

An empty `ErrorLog` in the project file or in `Directory.Build.props` selects the default. To turn the report off, set the empty value in `Directory.Build.targets`.

### Preview Feature Support

NetEvolve.Defaults supports C# preview features:

```xml
<PropertyGroup>
  <LangVersion>preview</LangVersion>
</PropertyGroup>
```

## Suppressed Warnings

### Global Suppressions

The following warnings are globally suppressed as they conflict with modern C# practices:

- **CA1810**: Do not initialize static fields on type. (Initialization design pattern)
- **CA1031**: Do not catch general exception types. (Often necessary in middleware/handlers)
- **RCS1163**: Unused parameter. (Disabled in `.editorconfig` because `IDE0060` already covers this diagnostic)

### Test Project Suppressions

Test projects additionally suppress:

- **CS8604**: Possible null reference argument
- **CA2007**: Consider calling ConfigureAwait on awaitable
- **CA1707**: Identifiers should not contain underscores (xUnit naming)
- **IDE1006**: Naming style (test method naming)
- **CA1822**: Mark members as static (test utilities)
- **And others** for testing-specific patterns

**Override suppressions:**

```xml
<PropertyGroup>
  <NoWarn>$(NoWarn);CA1234</NoWarn>
</PropertyGroup>
```

### Non-Error Warnings

The following warnings are always treated as warnings, never errors:

- **CA5394**: Do not use insecure randomness
- **NU1701**: Package compatibility issues
- **CS0618**: Obsolete members (sometimes necessary for compatibility)
- **S1133**: Deprecated code patterns
- **NU1510**: Package not directly referenced
- **NED0010**: Missing recommended analyzer package

## Recommended Analyzer Packages

NetEvolve.Defaults recommends the following analyzer packages for maximum code quality. A build warning (`NED0010`) is emitted for each recommended package that is not referenced in the project:

| Package                                      | Purpose                                                   |
| -------------------------------------------- | --------------------------------------------------------- |
| `Microsoft.CodeAnalysis.BannedApiAnalyzers`  | Enforces restrictions on banned APIs across the codebase  |
| `Microsoft.CodeAnalysis.NetAnalyzers`        | Built-in .NET platform analyzers for modern code patterns |
| `Microsoft.VisualStudio.Threading.Analyzers` | Detects threading and async/await anti-patterns           |
| `NetEvolve.Analyzer`                         | NetEvolve Roslyn analyzers and code fixes                 |
| `NetEvolve.Defaults`                         | Standardized build configuration and compiler settings    |
| `Roslynator.Analyzers`                       | Extensive Roslyn-based diagnostic rules                   |
| `Roslynator.CodeAnalysis.Analyzers`          | Roslyn-specific code analysis diagnostics                 |
| `Roslynator.CodeFixes`                       | Automated code fixes for Roslynator diagnostics           |
| `Roslynator.Formatting.Analyzers`            | Code formatting diagnostics via Roslynator                |
| `Roslynator.Refactorings`                    | Roslyn-based refactoring suggestions                      |

### Suppressing NED0010

To suppress the warning for a specific package, add its name to the `DisableRecommendedPackage` property:

```xml
<PropertyGroup>
  <DisableRecommendedPackage>Roslynator.Refactorings</DisableRecommendedPackage>
</PropertyGroup>
```

To suppress multiple packages, separate their names with semicolons:

```xml
<PropertyGroup>
  <DisableRecommendedPackage>Roslynator.Refactorings;Microsoft.VisualStudio.Threading.Analyzers</DisableRecommendedPackage>
</PropertyGroup>
```

## Common Customization Scenarios

### Creating a Public Library

```xml
<PropertyGroup>
  <GenerateDocumentationFile>true</GenerateDocumentationFile>
  <IncludeSymbols>true</IncludeSymbols>
  <SymbolPackageFormat>snupkg</SymbolPackageFormat>
  <Company>YourCompany</Company>
  <Description>Your package description</Description>
</PropertyGroup>
```

### Creating a Console Application

```xml
<PropertyGroup>
  <OutputType>Exe</OutputType>
  <IsTestableProject>false</IsTestableProject>
  <GenerateDocumentationFile>false</GenerateDocumentationFile>
</PropertyGroup>
```

### Strict Quality Enforcement

```xml
<PropertyGroup>
  <EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
  <CodeAnalysisTreatWarningsAsErrors>true</CodeAnalysisTreatWarningsAsErrors>
  <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  <NuGetAudit>true</NuGetAudit>
  <NuGetAuditLevel>low</NuGetAuditLevel>
</PropertyGroup>
```

### Relaxed Configuration (Development/Testing)

```xml
<PropertyGroup>
  <TreatWarningsAsErrors>false</TreatWarningsAsErrors>
  <CodeAnalysisTreatWarningsAsErrors>false</CodeAnalysisTreatWarningsAsErrors>
  <NuGetAudit>false</NuGetAudit>
</PropertyGroup>
```

## Shared Configuration Files

NetEvolve.Defaults ships templates for the following repository configuration files:

| File                | Purpose                                                                                                       |
| ------------------- | ------------------------------------------------------------------------------------------------------------- |
| `.editorconfig`     | Formatting standards, naming conventions, code style rules and Roslyn analyzer severities for IDEs and builds |
| `.csharpierrc.yaml` | Pinned CSharpier formatting options                                                                           |
| `.csharpierignore`  | Paths excluded from CSharpier formatting                                                                      |
| `.gitignore`        | Files and folders excluded from Git                                                                           |
| `.gitattributes`    | Git line-ending and diff settings                                                                             |

Once per build, before the first project builds, these files are synchronized into the repository root: the solution directory when building a solution, otherwise the nearest folder at or above the project that contains `Directory.Packages.props` or `.git`. If there is no such folder, nothing is written. A file is only written when its content differs from the template, and then via a temporary file that replaces the destination, so projects building in parallel never read a truncated file. The replacement is not guaranteed to be atomic: while an outdated file is replaced, it can be missing for a short time. Every created or replaced file is logged with its path at normal verbosity.

The `.gitignore` is only created when it is missing. An existing `.gitignore` is never changed, so later template updates have to be merged manually.

> [!WARNING]
> Local edits to these files, except `.gitignore`, are overwritten on the next build. To maintain them yourself, set `DisableSupportAdditionalFiles` to `true` (see [Disable Specific Features](https://github.com/dailydevops/defaults/tree/main/src/NetEvolve.Defaults#disable-specific-features)).

The `.csharpierrc.yaml` pins the CSharpier options derived from the `.editorconfig` (C#: `printWidth` 120, `indentSize` 4, spaces, `lf`; XML/MSBuild files: `printWidth` 200, `indentSize` 2). CSharpier prefers `.csharpierrc.yaml` over `.editorconfig`, so formatting stays stable even when the `.editorconfig` is unreadable for a moment. Keep both files consistent when overriding either of them.

## Run CSharpier Once per Build

`CSharpier.MSBuild` formats (or checks) each project directory separately, so a solution build starts CSharpier once per project. Opt in to a single run over the repository root instead:

```xml
<PropertyGroup>
  <NetEvolve_CSharpierOncePerBuild>true</NetEvolve_CSharpierOncePerBuild>
</PropertyGroup>
```

Set the property in `Directory.Build.props`. The package then disables the per-project run of `CSharpier.MSBuild`, and all projects wait for one shared run over the repository root (see [Shared Configuration Files](#shared-configuration-files)) before they build. You still reference `CSharpier.MSBuild` yourself.

* The run covers every file below the repository root, including files outside of project folders, such as `Directory.Build.props`. A `check` can therefore report files that were not checked before.
* Building a single project also processes the whole repository.
* The build fails when CSharpier exits with an error or cannot be started; MSBuild then reports `MSB3073` in addition to the formatting errors. The projects still compile, so compiler errors are reported in the same build.
* Projects with different `CSharpier_Check`, `CSharpier_LogLevel` or `CSharpier_UnformattedAsWarnings` values cause one run per distinct combination. `CSharpier.MSBuild` enables `CSharpier_Check` by default for `Release`, so set it explicitly if a build mixes configurations.
* `CSharpier_Bypass` set to `true` still skips CSharpier. Setting it in a single project does not exclude that project's files from the shared run; use `.csharpierignore` for that.
* `CSharpier.MSBuild` logs `CSharpier bypassed because CSharpier_Bypass is set to 'true'` for each project. This message is expected.

## MSBuild Integration

All NetEvolve.Defaults settings are implemented as MSBuild properties and can be overridden at any level:

### Override Priority (highest to lowest)

1. Command-line properties: `dotnet build -p:PropertyName=Value`
2. Project file (`.csproj`): `<PropertyGroup>` elements
3. `Directory.Build.props`: Shared project settings
4. NetEvolve.Defaults package properties

The package sets a default only when the property is still empty. Lists such as `NoWarn` and `WarningsNotAsErrors` are extended instead.

The package evaluates its defaults after `Directory.Build.props`, but before the project file. Set properties that other defaults depend on, such as `IsTestableProject`, `IsContinuousIntegration` or `TreatWarningsAsErrors`, in `Directory.Build.props` or on the command line.

**Example override via command line:**

```bash
dotnet build -p:TreatWarningsAsErrors=false
```

## Dependency Management

NetEvolve.Defaults requires:

- **.NET 5.0 or higher** for consumption as a package reference
- **C# 9.0 or higher** for projects using this package

No additional NuGet dependencies are introduced to your project.

## Support & Troubleshooting

### Disable Specific Features

Disable package information generation:

```xml
<PropertyGroup>
  <DisableSupportPackageInformation>true</DisableSupportPackageInformation>
</PropertyGroup>
```

Disable the synchronization of `.editorconfig`, `.csharpierrc.yaml`, `.csharpierignore`, `.gitignore` and `.gitattributes`:

```xml
<PropertyGroup>
  <DisableSupportAdditionalFiles>true</DisableSupportAdditionalFiles>
</PropertyGroup>
```

### Diagnostic Reports

Build diagnostic reports are generated as SARIF files (one per project, target framework, and configuration) for integration with analysis tools and IDE extensions.

## Version History

Refer to the project's [CHANGELOG](https://github.com/dailydevops/defaults/blob/main/README.md) for version-specific changes and compatibility information.

## Contributing

We welcome contributions! Please ensure all code contributions:

- Follow the code style defined in `.editorconfig`
- Pass all code analysis checks
- Include comprehensive XML documentation
- Have appropriate test coverage

## Further reading

- [Standardize or Drift: One Defaults Package for All Your Solutions](https://daily-devops.net/posts/netevolve-defaults-build-automation/): why this package exists and what it costs

---

> [!NOTE]
> **Made with ❤️ by the NetEvolve Team**
> Visit us at [https://daily-devops.net](https://daily-devops.net) for more information about our services and solutions.
