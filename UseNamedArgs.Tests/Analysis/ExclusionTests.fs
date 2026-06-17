namespace UseNamedArgs.Tests


open Microsoft.CodeAnalysis
open Xunit
open UseNamedArgs.Analyzer
open UseNamedArgs.Tests.Support


// A method with two same-type positional params triggers UseNamedArgs by default.
// These tests verify that exclusions via .editorconfig keys suppress the diagnostic.
//
// Exclusion keys:
//   dotnet_diagnostic.UseNamedArgs.exclude_methods    = TypeName.Method, Method
//   dotnet_diagnostic.UseNamedArgs.exclude_types      = Namespace.Type, Type
//   dotnet_diagnostic.UseNamedArgs.exclude_namespaces = My.Namespace
//
// The test harness supplies these via TestAnalyzerOptions, which mirrors what
// Roslyn reads from .editorconfig at analysis time.


[<RequireQualifiedAccess>]
module private ExclusionDiagnostics =

    let private triggering = CSharpProgram.WithClasses(@"
        class Wombat
        {
            void Gork(int line, int column) {}
            void Bork()
            {
                Gork(9000, 1);
            } }")

    let Of (keyValues: (string * string) list) =
        let analyzer = UseNamedArgsAnalyzer()
        let opts = TestAnalyzerOptions.create keyValues
        analyzer.AnalyzeWithOptions(Document.Language.CSharp, [triggering], opts)

    let WithoutExclusion () =
        let analyzer = UseNamedArgsAnalyzer()
        analyzer.Analyze(Document.Language.CSharp, [triggering])


type ExclusionTests() =


    [<Fact>]
    member _.``Without exclusions triggering method produces a diagnostic``() =
        let diagnostics = ExclusionDiagnostics.WithoutExclusion()
        Assert.NotEmpty(diagnostics)


    [<Fact>]
    member _.``Exclude by simple method name suppresses diagnostic``() =
        let diagnostics =
            ExclusionDiagnostics.Of [
                "dotnet_diagnostic.UseNamedArgs.exclude_methods", "Gork"
            ]
        Assert.Empty(diagnostics)


    [<Fact>]
    member _.``Exclude by TypeName.MethodName suppresses diagnostic``() =
        let diagnostics =
            ExclusionDiagnostics.Of [
                "dotnet_diagnostic.UseNamedArgs.exclude_methods", "Wombat.Gork"
            ]
        Assert.Empty(diagnostics)


    [<Fact>]
    member _.``Exclude by type name suppresses all methods on that type``() =
        let diagnostics =
            ExclusionDiagnostics.Of [
                "dotnet_diagnostic.UseNamedArgs.exclude_types", "Wombat"
            ]
        Assert.Empty(diagnostics)


    [<Fact>]
    member _.``Exclude by unrelated method name does not suppress diagnostic``() =
        let diagnostics =
            ExclusionDiagnostics.Of [
                "dotnet_diagnostic.UseNamedArgs.exclude_methods", "OtherMethod"
            ]
        Assert.NotEmpty(diagnostics)


    [<Fact>]
    member _.``Exclude by unrelated type name does not suppress diagnostic``() =
        let diagnostics =
            ExclusionDiagnostics.Of [
                "dotnet_diagnostic.UseNamedArgs.exclude_types", "Platypus"
            ]
        Assert.NotEmpty(diagnostics)


    [<Fact>]
    member _.``Exclude comma-separated list — matching entry suppresses diagnostic``() =
        let diagnostics =
            ExclusionDiagnostics.Of [
                "dotnet_diagnostic.UseNamedArgs.exclude_methods", "Unrelated, Wombat.Gork, AnotherMethod"
            ]
        Assert.Empty(diagnostics)


    [<Fact>]
    member _.``Empty exclusion values do not suppress diagnostic``() =
        let diagnostics =
            ExclusionDiagnostics.Of [
                "dotnet_diagnostic.UseNamedArgs.exclude_methods", ""
                "dotnet_diagnostic.UseNamedArgs.exclude_types", "   "
            ]
        Assert.NotEmpty(diagnostics)
