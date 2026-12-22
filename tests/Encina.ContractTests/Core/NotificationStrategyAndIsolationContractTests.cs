#pragma warning disable CA1859 // the strategy is exercised through its contract interface on purpose

using Encina.Dispatchers.Strategies;
using Encina.Modules.Isolation;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using static LanguageExt.Prelude;

namespace Encina.ContractTests.Core;

/// <summary>
/// Contracts of the notification dispatch strategy (every handler runs once, one failure is returned as it is,
/// several are aggregated), of the module isolation error (stable code, the unauthorized schemas in its details), of a
/// stream without a handler and of <c>EitherHelpers</c> (category of a failure, cancellation propagates), proven on the
/// real implementations (#3718).
/// </summary>
public sealed class NotificationStrategyAndIsolationContractTests
{
    private sealed record Note : INotification;

    private static readonly object FirstHandler = new();
    private static readonly object SecondHandler = new();
    private static readonly object ThirdHandler = new();

    private static INotificationDispatchStrategy Strategy => new ParallelWhenAllDispatchStrategy();

    private static Task<Either<EncinaError, Unit>> Succeeds() => Task.FromResult(Right<EncinaError, Unit>(Unit.Default));

    private static Task<Either<EncinaError, Unit>> Fails(string code) =>
        Task.FromResult(Left<EncinaError, Unit>(EncinaErrors.Create(code, ErrorCategory.Conflict, "failed")));

    [Fact]
    public async Task Strategy_RunsEveryHandlerOnce()
    {
        var calls = 0;

        var result = await Strategy.DispatchAsync<Note>(
            [FirstHandler, SecondHandler, ThirdHandler],
            new Note(),
            (_, _, _) =>
            {
                Interlocked.Increment(ref calls);
                return Succeeds();
            },
            CancellationToken.None);

        result.IsRight.ShouldBeTrue();
        calls.ShouldBe(3);
    }

    [Fact]
    public async Task Strategy_OneFailure_IsReturnedUnchanged()
    {
        var result = await Strategy.DispatchAsync<Note>(
            [FirstHandler, SecondHandler],
            new Note(),
            (handler, _, _) => ReferenceEquals(handler, FirstHandler) ? Fails("test.only_failure") : Succeeds(),
            CancellationToken.None);

        result.IsLeft.ShouldBeTrue();
        _ = result.IfLeft(error => error.GetCode().IfNone(string.Empty).ShouldBe("test.only_failure"));
    }

    [Fact]
    public async Task Strategy_SeveralFailures_AreAggregatedWithTheirCount()
    {
        var result = await Strategy.DispatchAsync<Note>(
            [FirstHandler, SecondHandler, ThirdHandler],
            new Note(),
            (handler, _, _) => ReferenceEquals(handler, ThirdHandler) ? Succeeds() : Fails("test.one_of_many"),
            CancellationToken.None);

        result.IsLeft.ShouldBeTrue();
        _ = result.IfLeft(error =>
        {
            error.GetCode().IfNone(string.Empty).ShouldBe(EncinaErrorCodes.NotificationMultipleFailures);
            error.GetDetails()["error_count"].ShouldBe(2);
        });
    }

    [Fact]
    public void IsolationViolation_ErrorCarriesTheStableCodeAndTheUnauthorizedSchemas()
    {
        var exception = new ModuleIsolationViolationException("orders", ["billing", "orders"], ["orders"], "SELECT 1");

        var error = exception.ToEncinaError();

        error.GetCode().IfNone(string.Empty).ShouldBe(ModuleIsolationViolationException.ErrorCode);
        var details = error.GetDetails();
        details["moduleName"].ShouldBe("orders");
        ((IEnumerable<string>)details["unauthorizedSchemas"]!).ShouldBe(["billing"]);
        details["sqlStatement"].ShouldBe("SELECT 1");
    }

    [Fact]
    public void IsolationViolation_WithoutSql_OmitsTheStatementFromTheDetails()
    {
        var error = new ModuleIsolationViolationException("orders", ["billing"], ["orders"]).ToEncinaError();

        error.GetDetails().ContainsKey("sqlStatement").ShouldBeFalse();
    }

    #region StreamDispatcher

    private sealed record Unhandled : IStreamRequest<int>;

    [Fact]
    public async Task Stream_WithoutAHandler_YieldsOneInternalLeft()
    {
        var services = new ServiceCollection();
        services.AddEncina();
        using var provider = services.BuildServiceProvider();
        var encina = provider.GetRequiredService<IEncina>();

        var items = new List<Either<EncinaError, int>>();
        await foreach (var item in encina.Stream(new Unhandled(), CancellationToken.None))
        {
            items.Add(item);
        }

        var error = items.ShouldHaveSingleItem().Match(Right: _ => default, Left: left => left);
        error.GetCode().IfNone(string.Empty).ShouldBe(EncinaErrorCodes.HandlerMissing);
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
    }

    #endregion

    #region EitherHelpers

    private const string HelperCode = "test.helper_failed";

    [Fact]
    public async Task TryAsync_SuccessfulOperations_ReturnTheirValues()
    {
        var results = new[]
        {
            (await EitherHelpers.TryAsync(() => Task.CompletedTask, HelperCode)).Map(_ => 1),
            (await EitherHelpers.TryAsync(() => Task.CompletedTask, HelperCode, "context")).Map(_ => 1),
            await EitherHelpers.TryAsync(() => Task.FromResult(1), HelperCode),
            await EitherHelpers.TryAsync(() => Task.FromResult(1), HelperCode, "context")
        };

        foreach (var result in results)
        {
            result.Match(Right: value => value, Left: _ => -1).ShouldBe(1);
        }
    }

    [Fact]
    public async Task TryAsync_FailingOperations_ReturnAnInternalLeftWithTheCallerCode()
    {
        var failure = new InvalidOperationException("boom");

        var results = new[]
        {
            (await EitherHelpers.TryAsync(() => Task.FromException(failure), HelperCode)).Map(_ => 1),
            (await EitherHelpers.TryAsync(() => Task.FromException(failure), HelperCode, "context")).Map(_ => 1),
            await EitherHelpers.TryAsync(() => Task.FromException<int>(failure), HelperCode),
            await EitherHelpers.TryAsync(() => Task.FromException<int>(failure), HelperCode, "context")
        };

        foreach (var result in results)
        {
            var error = result.Match(Right: _ => default, Left: left => left);
            result.IsLeft.ShouldBeTrue();
            error.GetCode().IfNone(string.Empty).ShouldBe(HelperCode);
            error.GetCategory().ShouldBe(ErrorCategory.Internal);
        }
    }

    [Fact]
    public async Task TryAsync_Cancellation_PropagatesInsteadOfBecomingAnError()
    {
        var cancelled = new OperationCanceledException();

        await Should.ThrowAsync<OperationCanceledException>(
            () => EitherHelpers.TryAsync(() => Task.FromException(cancelled), HelperCode));
        await Should.ThrowAsync<OperationCanceledException>(
            () => EitherHelpers.TryAsync(() => Task.FromException(cancelled), HelperCode, "context"));
        await Should.ThrowAsync<OperationCanceledException>(
            () => EitherHelpers.TryAsync(() => Task.FromException<int>(cancelled), HelperCode));
        await Should.ThrowAsync<OperationCanceledException>(
            () => EitherHelpers.TryAsync(() => Task.FromException<int>(cancelled), HelperCode, "context"));
    }

    #endregion
}
