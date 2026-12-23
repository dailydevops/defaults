# NetEvolve.Defaults.Analyzer

NetEvolve.Defaults.Analyzer is a comprehensive diagnostic analyzer package that enforces consistent and high-quality NuGet package configurations across your projects. Built on the Roslyn compiler platform, it validates project file metadata, package properties, and build settings at the end of each compilation—ensuring that all packable projects meet enterprise-grade quality standards and best practices.

## Overview

This analyzer package is an integral part of the [NetEvolve.Defaults](https://github.com/dailydevops/defaults/tree/main/src/NetEvolve.Defaults) ecosystem and focuses on maintaining consistency and quality in NuGet package configurations. It automatically validates critical aspects of your projects including:

- **Package Metadata Validation**: Ensures all required package properties (PackageId, Title, Description, PackageTags, etc.) are properly configured
- **Repository Information**: Validates project URL and repository URL for discoverability
- **Author & Company Details**: Validates authors, company, and copyright start year
- **Outdated Settings**: Detects the outdated `DirEngineering` and `DirEngineeringSettings` properties
- **Build Diagnostics**: Reports findings at the end of the compilation, with a link to the rule documentation

## Installation

### Using the .NET CLI

```bash
dotnet add package NetEvolve.Defaults.Analyzer
```

### Manual Package Reference

Add the following to your C# project file (`.csproj`). The analyzer supports C# projects only:

```xml
<PackageReference Include="NetEvolve.Defaults.Analyzer" Version="x.x.x" PrivateAssets="all" />
```

> **Note**: The `PrivateAssets="all"` attribute is recommended to prevent the analyzer from being included as a transitive dependency in projects that consume your package.

## Diagnostic Rules

The analyzer enforces the following diagnostic rules:

| Rule ID | Category | Severity | Description |
|---------|----------|----------|-------------|
| NED0001 | Usage | Warning | Missing or incomplete `<PackageId>` configuration |
| NED0002 | Usage | Warning | Missing or incomplete `<Title>` configuration |
| NED0003 | Usage | Warning | Missing or incomplete `<Description>` configuration |
| NED0004 | Usage | Warning | Missing or incomplete `<PackageTags>` configuration |
| NED0005 | Usage | Warning | Missing or incomplete `<PackageProjectUrl>` configuration |
| NED0006 | Usage | Warning | Missing or incomplete `<RepositoryUrl>` configuration |
| NED0007 | Usage | Warning | Missing or incomplete `<Authors>` configuration |
| NED0008 | Usage | Warning | Missing or incomplete `<Company>` configuration |
| NED0009 | Usage | Info | Missing or incomplete `<CopyrightYearStart>` configuration |
| OLD0001 | Usage | Warning | Project still sets the outdated `<DirEngineering>` or `<DirEngineeringSettings>` property |

For detailed information about each rule, including remediation steps and examples, consult the [diagnostic documentation](https://github.com/dailydevops/defaults/tree/main/docs/usage).

## Recommended Configuration

### For NuGet Packages

To ensure optimal analyzer effectiveness for packable projects, configure your project file with:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    
    <!-- Package Metadata -->
    <PackageId>Your.Package.Namespace</PackageId>
    <PackageVersion>1.0.0</PackageVersion>
    <Title>Your Package Title</Title>
    <Description>Brief description of your package's purpose and functionality</Description>
    <PackageTags>tag1;tag2;tag3</PackageTags>
    <Authors>Your Name;Other Contributors</Authors>
    <Company>Your Organization</Company>
    <RepositoryUrl>https://github.com/owner/repo</RepositoryUrl>
    <RepositoryType>git</RepositoryType>
    <PackageProjectUrl>https://github.com/owner/repo</PackageProjectUrl>
    <PackageLicenseExpression>MIT</PackageLicenseExpression>
    <BugReportUrl>https://github.com/owner/repo/issues</BugReportUrl>
    <CopyrightYearStart>2025</CopyrightYearStart>
    <Copyright>Copyright (c) 2025 Your Organization. All rights reserved.</Copyright>
  </PropertyGroup>
</Project>
```

### For Non-Packable Projects

The rules NED0001 to NED0009 apply only if `IsPackable` is `true`. Set it to `false` for projects that are not published as a package (e.g., test projects, console applications):

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <IsPackable>false</IsPackable>
    <TargetFramework>net8.0</TargetFramework>
  </PropertyGroup>
</Project>
```

## Features

- **Zero Configuration**: Works out-of-the-box with sensible defaults; no additional setup required
- **Build Feedback**: Reports diagnostics during the build, not as live feedback while typing
- **Actionable Messages**: Every diagnostic includes clear descriptions and remediation guidance
- **Development Dependency**: Automatically excluded from package transitive dependencies
- **Performance Optimized**: Efficient compilation-end analysis minimizes build time impact
- **Multi-Targeting Support**: Works seamlessly with projects targeting multiple frameworks

## Integration with NetEvolve.Defaults

This analyzer is designed to complement the [NetEvolve.Defaults](https://github.com/dailydevops/defaults/tree/main/src/NetEvolve.Defaults) build configuration package. Together, they provide:

- Unified quality standards across your organization
- Automated enforcement of best practices and conventions
- Seamless integration with modern .NET development workflows
- Consistent NuGet package quality and discoverability

For complete project standardization, install both packages in your projects:

```bash
dotnet add package NetEvolve.Defaults
dotnet add package NetEvolve.Defaults.Analyzer
```

## Suppressing Diagnostics

The diagnostics describe project properties and have no source location. Therefore, `#pragma warning disable` and severity entries in an `.editorconfig` file have no effect. Use one of the following methods instead.

Add the rule ID to `NoWarn` in your project file, or in `Directory.Build.props` for all projects:

```xml
<PropertyGroup>
  <NoWarn>$(NoWarn);NED0001</NoWarn>
</PropertyGroup>
```

Alternatively, set the severity in a `.globalconfig` file in the project directory or one of its parent directories:

```ini
is_global = true

dotnet_diagnostic.NED0001.severity = none
```

The `.globalconfig` file also accepts other severities, for example `error` to enforce a rule.

## Troubleshooting

### Analyzer not appearing in diagnostics

Ensure the package reference includes `PrivateAssets="all"`:

```xml
<PackageReference Include="NetEvolve.Defaults.Analyzer" Version="x.x.x" PrivateAssets="all" />
```

### False positives on non-packable projects

Verify that non-packable projects have `<IsPackable>false</IsPackable>` set in their project files.

### Build errors after installation

Clean and rebuild your solution:

```bash
dotnet clean
dotnet build
```

## Documentation

- [Diagnostic Rules Documentation](https://github.com/dailydevops/defaults/tree/main/docs/usage)
- [NetEvolve.Defaults Documentation](https://github.com/dailydevops/defaults/tree/main/src/NetEvolve.Defaults)
- [Microsoft Roslyn Analyzer Documentation](https://docs.microsoft.com/en-us/dotnet/fundamentals/code-analysis/overview)

## License

This project is part of the NetEvolve ecosystem. Please refer to the [LICENSE](https://github.com/dailydevops/defaults/blob/main/LICENSE) file for licensing details.