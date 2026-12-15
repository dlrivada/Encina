using Shouldly;

namespace Encina.UnitTests.Testing.Architecture.SourceRules;

/// <summary>Pins the engine, the baseline mechanism and rule R1 (#5166) on small source texts.</summary>
public sealed class SourceRuleEngineTests
{
    private static readonly ISourceRule[] R1 = [new CatchMustNotSwallowCancellationRule()];

    [Fact]
    public void R1_ReportsACatchExceptionThatReturnsLeft()
    {
        var violations = Run("""
            class Store
            {
                async Task<Either<EncinaError, int>> Load()
                {
                    try { return await Read(); }
                    catch (Exception ex) { return Left(EncinaErrors.FromException("code", ex)); }
                }
            }
            """);

        var violation = violations.ShouldHaveSingleItem();
        violation.Rule.ShouldBe("R1");
        violation.Line.ShouldBe(6);
        violation.Key.ShouldStartWith("Store.Load#");
    }

    [Fact]
    public void R1_AcceptsACancellationCatchBeforeTheExceptionCatch()
    {
        Run("""
            class Store
            {
                async Task<Either<EncinaError, int>> Load()
                {
                    try { return await Read(); }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex) { return Left(EncinaErrors.FromException("code", ex)); }
                }
            }
            """).ShouldBeEmpty();
    }

    [Fact]
    public void R1_ReportsAnExceptionCatchThatPrecedesTheCancellationCatch()
    {
        Run("""
            class Store
            {
                Either<EncinaError, int> Load()
                {
                    try { return Read(); }
                    catch (Exception ex) { return Left(EncinaErrors.FromException("code", ex)); }
                    catch (OperationCanceledException) { throw; }
                }
            }
            """).ShouldHaveSingleItem();
    }

    [Fact]
    public void R1_AcceptsAFilterThatExcludesCancellation()
    {
        Run("""
            class Store
            {
                Either<EncinaError, int> Load()
                {
                    try { return Read(); }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        return Left(EncinaErrors.FromException("code", ex));
                    }
                }
            }
            """).ShouldBeEmpty();
    }

    [Fact]
    public void R1_AcceptsAFilterOnTheCancellationToken()
    {
        Run("""
            class Store
            {
                Either<EncinaError, int> Load(CancellationToken ct)
                {
                    try { return Read(); }
                    catch (Exception ex) when (!ct.IsCancellationRequested)
                    {
                        return Left(EncinaErrors.FromException("code", ex));
                    }
                }
            }
            """).ShouldBeEmpty();
    }

    [Fact]
    public void R1_AcceptsABodyThatRethrowsCancellation()
    {
        Run("""
            class Store
            {
                Either<EncinaError, int> Load()
                {
                    try { return Read(); }
                    catch (Exception ex)
                    {
                        if (ex is OperationCanceledException) { throw; }
                        return Left(EncinaErrors.FromException("code", ex));
                    }
                }
            }
            """).ShouldBeEmpty();
    }

    [Fact]
    public void R1_AcceptsABodyThatCallsThrowIfCancellationRequested()
    {
        Run("""
            class Store
            {
                Either<EncinaError, int> Load(CancellationToken ct)
                {
                    try { return Read(); }
                    catch (Exception ex)
                    {
                        ct.ThrowIfCancellationRequested();
                        return Left(EncinaErrors.FromException("code", ex));
                    }
                }
            }
            """).ShouldBeEmpty();
    }

    [Fact]
    public void R1_JudgesANestedTryOnItsOwnCatches()
    {
        // The outer cancellation catch does not cover the inner catch (Exception).
        var violations = Run("""
            class Store
            {
                Either<EncinaError, int> Load()
                {
                    try
                    {
                        try { return Read(); }
                        catch (Exception ex) { return Left(EncinaErrors.FromException("code", ex)); }
                    }
                    catch (OperationCanceledException) { throw; }
                }
            }
            """);

        violations.ShouldHaveSingleItem().Line.ShouldBe(8);
    }

    [Fact]
    public void R1_ReportsACatchInsideALambdaUnderTheLambda()
    {
        var violations = Run("""
            class Store
            {
                Func<Either<EncinaError, int>> Make() => () =>
                {
                    try { return Read(); }
                    catch (Exception ex) { return Left(EncinaErrors.FromException("code", ex)); }
                };
            }
            """);

        violations.ShouldHaveSingleItem().Key.ShouldStartWith("Store.Make.<lambda>#");
    }

    [Fact]
    public void R1_IgnoresAReturnThatBelongsToALambdaInsideTheCatch()
    {
        Run("""
            class Store
            {
                void Load()
                {
                    try { Read(); }
                    catch (Exception ex)
                    {
                        Func<Either<EncinaError, int>> report = () => Left(EncinaErrors.FromException("code", ex));
                        report();
                    }
                }
            }
            """).ShouldBeEmpty();
    }

    [Fact]
    public void R1_IgnoresACatchThatDoesNotReturnAFailureValue()
    {
        Run("""
            class Store
            {
                bool Load()
                {
                    try { Read(); return true; }
                    catch (Exception) { return false; }
                }
            }
            """).ShouldBeEmpty();
    }

    [Fact]
    public void R1_IgnoresAFailureNameThatIsNotInAReturnedExpression()
    {
        Run("""
            class Store
            {
                (bool, int) Load()
                {
                    try { return (true, Read()); }
                    catch (Exception)
                    {
                        if (_options.ThrowOnCacheErrors) { throw; }
                        return (false, default);
                    }
                }
            }
            """).ShouldBeEmpty();
    }

    [Fact]
    public void Baseline_RejectsADuplicateEntry() =>
        Should.Throw<InvalidOperationException>(() => SourceRuleBaseline.Parse("{\"R1\": {\"src/A.cs\": [\"A.M#1\", \"A.M#1\"]}}"));

    [Fact]
    public void R1_IgnoresCatchesOfOtherTypes()
    {
        Run("""
            class Store
            {
                Either<EncinaError, int> Load()
                {
                    try { return Read(); }
                    catch (InvalidOperationException ex) { return Left(EncinaErrors.FromException("code", ex)); }
                    catch { return Left(EncinaErrors.Create("code", "failed")); }
                }
            }
            """).ShouldBeEmpty();
    }

    [Fact]
    public void R1_ReportsTheQualifiedSystemExceptionAndAnErrorsHelper()
    {
        Run("""
            class Store
            {
                EncinaError Load()
                {
                    try { Read(); return default; }
                    catch (System.Exception ex) { return StoreErrors.Failed(ex); }
                }
            }
            """).ShouldHaveSingleItem();
    }

    [Fact]
    public void Key_DoesNotChangeWhenTheCodeMovesToAnotherLine()
    {
        const string violation = "catch (Exception ex) { return Left(EncinaErrors.FromException(\"code\", ex)); }";
        var first = Run($"class A {{ Either<EncinaError, int> M() {{ try {{ return R(); }} {violation} }} }}");
        var moved = Run($"// comment\n\n\nclass A\n{{\n    Either<EncinaError, int> M()\n    {{\n        try {{ return R(); }}\n        /* note */ {violation}\n    }}\n}}");

        moved.ShouldHaveSingleItem().Key.ShouldBe(first.ShouldHaveSingleItem().Key);
        moved[0].Line.ShouldNotBe(first[0].Line);
    }

    [Fact]
    public void Key_DistinguishesTwoIdenticalCatchesInOneMethod()
    {
        var violations = Run("""
            class A
            {
                Either<EncinaError, int> M()
                {
                    try { return R(); } catch (Exception ex) { return Left(EncinaErrors.FromException("c", ex)); }
                    try { return R(); } catch (Exception ex) { return Left(EncinaErrors.FromException("c", ex)); }
                }
            }
            """);

        violations.Count.ShouldBe(2);
        violations[1].Key.ShouldBe(violations[0].Key + "~2");
    }

    [Theory]
    [InlineData("class A { A() { try { } catch (Exception ex) { return Left(E(ex)); } } }", "A..ctor#")]
    [InlineData("class A { int P { get { try { } catch (Exception ex) { return Left(E(ex)); } } } }", "A.P.get#")]
    [InlineData("class A { void M() { void Local() { try { } catch (Exception ex) { return Left(E(ex)); } } } }", "A.M.Local#")]
    [InlineData("class A { class B { void M() { try { } catch (Exception ex) { return Left(E(ex)); } } } }", "A.B.M#")]
    public void Key_NamesTheEnclosingMember(string source, string prefix) =>
        Run(source).ShouldHaveSingleItem().Key.ShouldStartWith(prefix);

    [Fact]
    public void Baseline_RoundTripsAndComparesNewAndStaleEntries()
    {
        var current = new[]
        {
            new SourceViolation("R1", "src/A.cs", 3, "A.M#aaaa0001"),
            new SourceViolation("R1", "src/B.cs", 9, "B.N#bbbb0002"),
        };
        var baseline = SourceRuleBaseline.Parse(SourceRuleBaseline.From(current).Serialize());

        baseline.Count("R1").ShouldBe(2);
        baseline.Compare(current).ShouldSatisfyAllConditions(
            result => result.New.ShouldBeEmpty(),
            result => result.Stale.ShouldBeEmpty());

        var (added, _) = baseline.Compare([.. current, new SourceViolation("R1", "src/C.cs", 1, "C.O#cccc0003")]);
        added.ShouldHaveSingleItem().File.ShouldBe("src/C.cs");

        var (_, stale) = baseline.Compare([current[0]]);
        stale.ShouldHaveSingleItem().ShouldBe("R1|src/B.cs|B.N#bbbb0002");
    }

    [Fact]
    public void Baseline_SerializesOneSortedLinePerFile()
    {
        var text = SourceRuleBaseline.From(
        [
            new SourceViolation("R1", "src/B.cs", 1, "B.Z#2"),
            new SourceViolation("R1", "src/A.cs", 1, "A.<lambda>#9"),
            new SourceViolation("R1", "src/A.cs", 1, "A.M#1"),
        ]).Serialize();

        text.ShouldBe(
            "{\n  \"R1\": {\n    \"src/A.cs\": [\"A.<lambda>#9\", \"A.M#1\"],\n    \"src/B.cs\": [\"B.Z#2\"]\n  }\n}\n");
    }

    [Fact]
    public void Engine_ReportsSyntaxErrorsWithFileAndLine() =>
        SourceRuleEngine.AnalyzeFile("src/Broken.cs", "class A {\n  void M( { }\n}", R1).SyntaxErrors
            .ShouldNotBeEmpty();

    [Theory]
    [InlineData("src/Encina/Bin/Thing.cs", false)]
    [InlineData("src/Encina/bin/Debug/net11.0/Thing.cs", true)]
    [InlineData("src/Encina.X/obj/Thing.g.cs", true)]
    public void Engine_JudgesBuildOutputOnTheRelativePath(string relativePath, bool expected) =>
        SourceRuleEngine.IsBuildOutput(relativePath).ShouldBe(expected);

    private static IReadOnlyList<SourceViolation> Run(string source) => SourceRuleEngine.Analyze("src/Test.cs", source, R1);
}
