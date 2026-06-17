namespace UseNamedArgs.Tests.Support


open System.Collections.Immutable
open Microsoft.CodeAnalysis
open Microsoft.CodeAnalysis.Diagnostics


// Minimal in-memory implementation of AnalyzerConfigOptions, used to
// supply .editorconfig-style key/value pairs in unit tests.
type TestAnalyzerConfigOptions(options: Map<string, string>) =
    inherit AnalyzerConfigOptions()

    override _.TryGetValue(key: string, value: byref<string>) =
        match options |> Map.tryFind key with
        | Some v -> value <- v; true
        | None   -> value <- ""; false


// Minimal AnalyzerConfigOptionsProvider that returns the same key/value map
// for every syntax tree (equivalent to a global .editorconfig section [*]).
type TestAnalyzerConfigOptionsProvider(options: Map<string, string>) =
    inherit AnalyzerConfigOptionsProvider()

    let configOptions = TestAnalyzerConfigOptions(options) :> AnalyzerConfigOptions

    override _.GlobalOptions                           = configOptions
    override _.GetOptions(_syntaxTree: SyntaxTree)     = configOptions
    override _.GetOptions(_textFile: AdditionalText)   = configOptions


module TestAnalyzerOptions =

    let create (keyValues: (string * string) list) =
        let provider = TestAnalyzerConfigOptionsProvider(Map.ofList keyValues)
        AnalyzerOptions(ImmutableArray<AdditionalText>.Empty, provider)
