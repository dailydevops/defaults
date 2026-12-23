namespace NetEvolve.Defaults.Analyzer.Diagnostics;

using System;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class IsPackableProjectDiagnosticAnalyzer : DiagnosticAnalyzer
{
    internal static readonly DiagnosticDescriptor _ruleNED0001 = Helper.CreateUsageDescriptor(
        "NED0001",
        customTags: WellKnownDiagnosticTags.CompilationEnd
    );
    internal static readonly DiagnosticDescriptor _ruleNED0002 = Helper.CreateUsageDescriptor(
        "NED0002",
        customTags: WellKnownDiagnosticTags.CompilationEnd
    );
    internal static readonly DiagnosticDescriptor _ruleNED0003 = Helper.CreateUsageDescriptor(
        "NED0003",
        customTags: WellKnownDiagnosticTags.CompilationEnd
    );
    internal static readonly DiagnosticDescriptor _ruleNED0004 = Helper.CreateUsageDescriptor(
        "NED0004",
        customTags: WellKnownDiagnosticTags.CompilationEnd
    );
    internal static readonly DiagnosticDescriptor _ruleNED0005 = Helper.CreateUsageDescriptor(
        "NED0005",
        customTags: WellKnownDiagnosticTags.CompilationEnd
    );
    internal static readonly DiagnosticDescriptor _ruleNED0006 = Helper.CreateUsageDescriptor(
        "NED0006",
        customTags: WellKnownDiagnosticTags.CompilationEnd
    );
    internal static readonly DiagnosticDescriptor _ruleNED0007 = Helper.CreateUsageDescriptor(
        "NED0007",
        customTags: WellKnownDiagnosticTags.CompilationEnd
    );
    internal static readonly DiagnosticDescriptor _ruleNED0008 = Helper.CreateUsageDescriptor(
        "NED0008",
        customTags: WellKnownDiagnosticTags.CompilationEnd
    );
    internal static readonly DiagnosticDescriptor _ruleNED0009 = Helper.CreateUsageDescriptor(
        "NED0009",
        DiagnosticSeverity.Info,
        customTags: WellKnownDiagnosticTags.CompilationEnd
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(
            _ruleNED0001,
            _ruleNED0002,
            _ruleNED0003,
            _ruleNED0004,
            _ruleNED0005,
            _ruleNED0006,
            _ruleNED0007,
            _ruleNED0008,
            _ruleNED0009
        );

    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        // prefer single thread for debugging in development
        if (!Debugger.IsAttached)
        {
            context.EnableConcurrentExecution();
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

        context.RegisterCompilationAction(ctx =>
        {
            var options = ctx.Options.AnalyzerConfigOptionsProvider.GlobalOptions;

            if (!IsTrue(options, "build_property.ispackable"))
            {
                // If the project is not packable, we don't need to analyze it
                return;
            }

            AnalyzeIsKeySet(ctx, options, _ruleNED0001, "build_property.packageid");
            AnalyzeIsKeySet(ctx, options, _ruleNED0002, "build_property.title");
            // NuGet packs 'PackageDescription' and uses 'Description' only as its fallback. Both flags are computed in
            // NetEvolve.Defaults.Analyzer.targets, because the raw text must not reach the analyzer configuration.
            if (!IsTrue(options, "build_property._netevolvehaspackagedescription"))
            {
                AnalyzeIsKeySet(ctx, options, _ruleNED0003, "build_property._netevolvehasdescription");
            }
            AnalyzeIsKeySet(ctx, options, _ruleNED0004, "build_property.packagetags");
            AnalyzeIsKeySet(ctx, options, _ruleNED0005, "build_property.packageprojecturl");

            // With PublishRepositoryUrl, SourceLink provides the RepositoryUrl during pack, after this analyzer ran.
            if (!IsTrue(options, "build_property.publishrepositoryurl"))
            {
                AnalyzeIsKeySet(ctx, options, _ruleNED0006, "build_property.repositoryurl");
            }

            AnalyzeIsKeySet(ctx, options, _ruleNED0007, "build_property.authors", propertyValue =>
                // The .NET SDK defaults Authors to AssemblyName, so an equal value means that no author is configured
                !options.TryGetValue("build_property.assemblyname", out var assemblyName)
                || !string.Equals(propertyValue, assemblyName, StringComparison.Ordinal)
            );
            AnalyzeIsKeySet(ctx, options, _ruleNED0008, "build_property.company");
            AnalyzeIsKeySet(ctx, options, _ruleNED0009, "build_property.copyrightyearstart", propertyValue =>
                int.TryParse(propertyValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var year)
                && year >= 1900
                && year <= 9999
            );
        });
    }

    private static void AnalyzeIsKeySet(
        CompilationAnalysisContext context,
        AnalyzerConfigOptions options,
        DiagnosticDescriptor descriptor,
        string key,
        Func<string, bool>? isValidValue = null
    )
    {
        if (ValidateKey(options, key, isValidValue))
        {
            context.ReportDiagnostic(Diagnostic.Create(descriptor, null));
        }
    }

    private static bool ValidateKey(AnalyzerConfigOptions options, string key, Func<string, bool>? isValidValue)
    {
        var isConfigured = options.TryGetValue(key, out var configuredValue);

        return !isConfigured
            || string.IsNullOrWhiteSpace(configuredValue)
            || (isValidValue is not null && !isValidValue.Invoke(configuredValue!));
    }

    private static bool IsTrue(AnalyzerConfigOptions options, string key) =>
        options.TryGetValue(key, out var value) && bool.TryParse(value, out var result) && result;
}
