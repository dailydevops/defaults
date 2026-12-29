namespace NetEvolve.Defaults.Analyzer.Diagnostics;

using System.Collections.Immutable;
using System.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class OldProjectSupportDiagnosticAnalyzer : DiagnosticAnalyzer
{
    internal static readonly DiagnosticDescriptor _ruleOLD0001 = Helper.CreateUsageDescriptor(
        "OLD0001",
        customTags: WellKnownDiagnosticTags.CompilationEnd
    );

    private static readonly ImmutableArray<DiagnosticDescriptor> _supportedDiagnostics = ImmutableArray.Create(
        _ruleOLD0001
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => _supportedDiagnostics;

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

            if (
                IsConfigured(options, "build_property.direngineering")
                || IsConfigured(options, "build_property.direngineeringsettings")
            )
            {
                ctx.ReportDiagnostic(Diagnostic.Create(_ruleOLD0001, null));
            }
        });
    }

    private static bool IsConfigured(AnalyzerConfigOptions options, string key)
    {
        var isConfigured = options.TryGetValue(key, out var configuredValue);

        return isConfigured && !string.IsNullOrWhiteSpace(configuredValue);
    }
}
