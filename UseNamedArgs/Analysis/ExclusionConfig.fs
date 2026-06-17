namespace UseNamedArgs.Analysis


open Microsoft.CodeAnalysis
open Microsoft.CodeAnalysis.Diagnostics


// Reads exclusion rules from .editorconfig (or Directory.Build.props / MSBuild properties).
//
// Supported keys (place under [*.cs] in .editorconfig):
//
//   dotnet_diagnostic.UseNamedArgs.exclude_methods    = TypeName.MethodName|AnotherMethod
//   dotnet_diagnostic.UseNamedArgs.exclude_types      = Namespace.ClassName|SimpleClassName
//   dotnet_diagnostic.UseNamedArgs.exclude_namespaces = My.Namespace|System
//
// Each value is a pipe-separated (|) list of tokens matched against the invoked symbol.
// Commas are not used because editorconfig parsers treat them as syntax errors in values.
// Matching rules:
//   exclude_methods:    token == method name
//                    OR token == "TypeName.MethodName"
//                    OR token == "Full.Namespace.TypeName.MethodName"
//   exclude_types:      token == simple type name
//                    OR token == fully-qualified type name
//   exclude_namespaces: token == exact namespace
//                    OR invoked method's namespace starts with token + "."


type ExclusionConfig = {
    ExcludedMethods:    string Set
    ExcludedTypes:      string Set
    ExcludedNamespaces: string Set
}


module ExclusionConfig =


    let empty = {
        ExcludedMethods    = Set.empty
        ExcludedTypes      = Set.empty
        ExcludedNamespaces = Set.empty
    }


    let private parseList (s: string) =
        s.Split('|')
        |> Array.map (fun x -> x.Trim())
        |> Array.filter (fun x -> x.Length > 0)
        |> Set.ofArray


    let private tryGet key (options: AnalyzerConfigOptions) =
        let mutable value = ""
        if options.TryGetValue(key, &value) && value <> null && value.Trim() <> ""
        then Some value
        else None


    let fromOptions (options: AnalyzerConfigOptions) =
        let get key =
            options |> tryGet key |> Option.map parseList |> Option.defaultValue Set.empty
        { ExcludedMethods    = get "dotnet_diagnostic.UseNamedArgs.exclude_methods"
          ExcludedTypes      = get "dotnet_diagnostic.UseNamedArgs.exclude_types"
          ExcludedNamespaces = get "dotnet_diagnostic.UseNamedArgs.exclude_namespaces" }


    let shouldExclude (methodSymbol: IMethodSymbol) (config: ExclusionConfig) : bool =
        if config = empty then false
        else

        let methodName   = methodSymbol.Name
        let simpleName   = methodSymbol.ContainingType.Name
        let fullTypeName = methodSymbol.ContainingType.ToDisplayString()

        let ns =
            let ns = methodSymbol.ContainingNamespace
            if ns = null || ns.IsGlobalNamespace then ""
            else ns.ToDisplayString()

        let methodExcluded =
            not config.ExcludedMethods.IsEmpty &&
            config.ExcludedMethods |> Set.exists (fun token ->
                token = methodName
                || token = sprintf "%s.%s" simpleName   methodName
                || token = sprintf "%s.%s" fullTypeName methodName)

        let typeExcluded =
            not config.ExcludedTypes.IsEmpty &&
            config.ExcludedTypes |> Set.exists (fun token ->
                token = simpleName || token = fullTypeName)

        let namespaceExcluded =
            not config.ExcludedNamespaces.IsEmpty &&
            ns <> "" &&
            config.ExcludedNamespaces |> Set.exists (fun token ->
                token = ns || ns.StartsWith(token + "."))

        methodExcluded || typeExcluded || namespaceExcluded
