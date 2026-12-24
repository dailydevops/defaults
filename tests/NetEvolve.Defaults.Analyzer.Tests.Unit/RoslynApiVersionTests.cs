namespace NetEvolve.Defaults.Analyzer.Tests.Unit;

using System;
using System.Linq;

internal class RoslynApiVersionTests
{
    [Test]
    public async Task AnalyzerAssembly_ReferencedRoslynVersion_MatchesPackageFolder()
    {
        // The package folder 'analyzers/dotnet/roslyn4.4/cs' promises that a Roslyn 4.4 compiler can load the assembly.
        var reference = typeof(Helper)
            .Assembly.GetReferencedAssemblies()
            .Single(x => x.Name == "Microsoft.CodeAnalysis");

        await Assert.That(reference.Version).IsEqualTo(new Version(4, 4, 0, 0));
    }
}
