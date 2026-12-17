using Encina.Dispatchers.Strategies;
using Encina.Modules.Isolation;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using static LanguageExt.Prelude;

namespace Encina.GuardTests.Core;

/// <summary>
/// Guard tests for the files #3718 touches: <see cref="ModuleIsolationViolationException"/> checks its arguments,
/// <c>ParallelWhenAllDispatchStrategy</c> checks none (its entry point takes the handler list as given), so its
/// tests pin the accepted inputs, and <c>StreamDispatcher</c> is driven through a valid stream.
/// </summary>
public sealed class CoreErrorCategoryGuardTests
{
    private sealed record Feed : IStreamRequest<int>;

    private sealed class FeedHandler : IStreamRequestHandler<Feed, int>
    {
        public async IAsyncEnumerable<Either<EncinaError, int>> Handle(
            Feed request,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            yield return Right<EncinaError, int>(1);
            yield return Right<EncinaError, int>(2);
        }
    }

    private sealed record Note : INotification;

    private static readonly string[] Attempted = ["billing"];
    private static readonly string[] Allowed = ["orders"];

    private static Task<Either<EncinaError, Unit>> Succeeds() => Task.FromResult(Right<EncinaError, Unit>(Unit.Default));

    #region ModuleIsolationViolationException

    [Fact]
    public void ModuleIsolationViolation_NullModuleName_Throws()
    {
        var act = () => new ModuleIsolationViolationException(null!, Attempted, Allowed);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("moduleName");
    }

    [Fact]
    public void ModuleIsolationViolation_NullAttemptedSchemas_Throws()
    {
        var act = () => new ModuleIsolationViolationException("orders", null!, Allowed);

        Should.Throw<ArgumentNullException>(act);
    }

    [Fact]
    public void ModuleIsolationViolation_NullAllowedSchemas_Throws()
    {
        var act = () => new ModuleIsolationViolationException("orders", Attempted, null!);

        Should.Throw<ArgumentNullException>(act);
    }

    [Fact]
    public void ModuleIsolationViolation_NullSqlStatement_IsAccepted()
    {
        var exception = new ModuleIsolationViolationException("orders", Attempted, Allowed, null);

        exception.SqlStatement.ShouldBeNull();
        exception.UnauthorizedSchemas.ShouldBe(["billing"]);
        exception.ToEncinaError().GetCode().IfNone(string.Empty).ShouldBe(ModuleIsolationViolationException.ErrorCode);
    }

    #endregion

    #region ParallelWhenAllDispatchStrategy

    [Fact]
    public async Task ParallelWhenAll_EmptyHandlerList_ReturnsSuccessWithoutInvoking()
    {
        var strategy = new ParallelWhenAllDispatchStrategy();
        var invoked = 0;

        var result = await strategy.DispatchAsync<Note>(
            [],
            new Note(),
            (_, _, _) =>
            {
                invoked++;
                return Succeeds();
            },
            CancellationToken.None);

        result.IsRight.ShouldBeTrue();
        invoked.ShouldBe(0);
    }

    [Fact]
    public async Task ParallelWhenAll_NullEntriesAmongHandlers_AreSkipped()
    {
        var strategy = new ParallelWhenAllDispatchStrategy();
        var seen = new List<object>();

        var result = await strategy.DispatchAsync<Note>(
            [null!, "first", null!, "second"],
            new Note(),
            (handler, _, _) =>
            {
                lock (seen)
                {
                    seen.Add(handler);
                }

                return Succeeds();
            },
            CancellationToken.None);

        result.IsRight.ShouldBeTrue();
        seen.Count.ShouldBe(2);
    }

    [Fact]
    public void ParallelWhenAll_ExplicitDegreeOfParallelism_IsAccepted()
    {
        var strategy = new ParallelWhenAllDispatchStrategy(2);

        strategy.ShouldNotBeNull();
    }

    #endregion

    #region StreamDispatcher

    [Fact]
    public async Task Stream_RequestWithAHandler_YieldsItsItems()
    {
        var services = new ServiceCollection();
        services.AddEncina();
        services.AddScoped<IStreamRequestHandler<Feed, int>, FeedHandler>();
        using var provider = services.BuildServiceProvider();
        var encina = provider.GetRequiredService<IEncina>();

        var values = new List<int>();
        await foreach (var item in encina.Stream(new Feed(), CancellationToken.None))
        {
            values.Add(item.Match(Right: value => value, Left: _ => -1));
        }

        values.ShouldBe([1, 2]);
    }

    #endregion
}
