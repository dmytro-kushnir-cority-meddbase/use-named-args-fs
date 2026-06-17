namespace UseNamedArgs.Tests


open Xunit
open UseNamedArgs.Analyzer
open UseNamedArgs.CodeFixProvider
open UseNamedArgs.Tests.CodeFix.Support
open UseNamedArgs.Tests.Support


// Red tests: code-fix scenarios for records that are known/suspected to be broken.
// Each uses FixedFromClasses so we get the full fix pipeline.


[<Sealed; AbstractClass>]
type private RecordProgram private () =

    // Minimal helper: build the full C# source, apply the fix, return the fixed source.
    static member FixedFromClasses(classes: string): string =
        let source = CSharpProgram.WithClasses(classes)
        let document = Document.SingleFrom(Document.Language.CSharp, source)

        let analyzer = UseNamedArgsAnalyzer()
        let diagnostics = analyzer.Analyze([ document ]) |> Array.ofSeq
        let diagnostic  = diagnostics[0]

        let provider = UseNamedArgsCodeFixProvider()
        let actions  = CodeFixSupport.CodeActionsFor provider document diagnostic
        let action   = actions[0]

        document.WithApplied(action).ToSourceCode()


type CodeFixRecordTests() =


    // RED: when `new Wombat(...)` is passed as an argument to another call its span
    // matches the wrapping ArgumentSyntax span exactly. FindNode returns ArgumentSyntax
    // (not ObjectCreationExpressionSyntax), InvocationAnalysis.Of returns StopAnalysis,
    // and the fix silently does nothing.
    [<Fact>]
    member _.``Record ctor passed as argument to another method is fixed to named args``() =
        let original = @"
            record Wombat(string fileName, int line, int column);
            class Caller
            {
                void Log(Wombat w) {}
                void Bork()
                {
                    Log(new Wombat(""Gizmo.cs"", 9000, 1));
                } }
        "

        let expected = @"
            record Wombat(string fileName, int line, int column);
            class Caller
            {
                void Log(Wombat w) {}
                void Bork()
                {
                    Log(new Wombat(""Gizmo.cs"", line: 9000, column: 1));
                } }
        "

        Assert.That(RecordProgram.FixedFromClasses(original))
              .IsEqualIgnoringWhitespaceTo(CSharpProgram.WithClasses(expected))


    // Standalone positional record called from a separate class.
    // The existing passing test calls new Wombat(...) from INSIDE the record body;
    // this one calls it from outside.
    [<Fact>]
    member _.``Standalone record primary ctor called from outside is fixed to named args``() =
        let original = @"
            record Wombat(string fileName, int line, int column);
            class Caller
            {
                void Bork()
                {
                    new Wombat(""Gizmo.cs"", 9000, 1);
                } }
        "

        let expected = @"
            record Wombat(string fileName, int line, int column);
            class Caller
            {
                void Bork()
                {
                    new Wombat(""Gizmo.cs"", line: 9000, column: 1);
                } }
        "

        Assert.That(RecordProgram.FixedFromClasses(original))
              .IsEqualIgnoringWhitespaceTo(CSharpProgram.WithClasses(expected))


    // record struct primary constructor — value-type record.
    [<Fact>]
    member _.``Record struct primary ctor is fixed to named args``() =
        let original = @"
            record struct Wombat(string fileName, int line, int column);
            class Caller
            {
                void Bork()
                {
                    new Wombat(""Gizmo.cs"", 9000, 1);
                } }
        "

        let expected = @"
            record struct Wombat(string fileName, int line, int column);
            class Caller
            {
                void Bork()
                {
                    new Wombat(""Gizmo.cs"", line: 9000, column: 1);
                } }
        "

        Assert.That(RecordProgram.FixedFromClasses(original))
              .IsEqualIgnoringWhitespaceTo(CSharpProgram.WithClasses(expected))


    // Implicit new(...) for a record — ImplicitObjectCreationExpressionSyntax.
    [<Fact>]
    member _.``Record primary ctor via implicit new is fixed to named args``() =
        let original = @"
            record Wombat(string fileName, int line, int column);
            class Caller
            {
                void Bork()
                {
                    Wombat w = new(""Gizmo.cs"", 9000, 1);
                } }
        "

        let expected = @"
            record Wombat(string fileName, int line, int column);
            class Caller
            {
                void Bork()
                {
                    Wombat w = new(""Gizmo.cs"", line: 9000, column: 1);
                } }
        "

        Assert.That(RecordProgram.FixedFromClasses(original))
              .IsEqualIgnoringWhitespaceTo(CSharpProgram.WithClasses(expected))
