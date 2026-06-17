namespace UseNamedArgs.Tests.CodeFix.Support


open System
open System.Collections.Generic
open System.Threading
open Microsoft.CodeAnalysis
open Microsoft.CodeAnalysis.CodeActions
open Microsoft.CodeAnalysis.CodeFixes


module CodeFixSupport =

    let CodeActionsFor (provider: CodeFixProvider)
                       (document: Document)
                       (diagnostic: Diagnostic)
                       : CodeAction[] =
        let codeActions = List<CodeAction>()
        let context = CodeFixContext(document,
                                     diagnostic,
                                     registerCodeFix = Action<_, _>(fun action _ -> codeActions.Add(action)),
                                     cancellationToken = CancellationToken.None)
        provider.RegisterCodeFixesAsync(context).Wait()
        Array.ofSeq codeActions
