using Encina.Messaging.DeadLetter;
using Encina.Testing.Shouldly;
using LanguageExt;

namespace Encina.UnitTests.Messaging.DeadLetter;

/// <summary>Helpers shared by the unit tests of the persistent dead letter stores.</summary>
internal static class DeadLetterStoreAssertions
{
    /// <summary>The value of a <c>Some</c>; fails the test on <c>None</c>.</summary>
    public static T ShouldBeSome<T>(this Option<T> option)
        => option.Match(Some: value => value, None: () => throw new ShouldAssertException("Expected Some but was None."));

    /// <summary>The value of a <c>Right</c>; fails the test on <c>Left</c>.</summary>
    public static T Right<T>(Either<EncinaError, T> result) => result.ShouldBeRight();

    /// <summary>The error code of a <c>Left</c>; fails the test on <c>Right</c>.</summary>
    public static string CodeOf<T>(Either<EncinaError, T> result)
        => result.ShouldBeLeft().GetCode().IfNone(string.Empty);

    /// <summary>The error code of a <c>Left</c> returned by <paramref name="call"/>; fails the test on <c>Right</c>.</summary>
    public static async Task<string> LeftCode<T>(Task<Either<EncinaError, T>> call)
        => CodeOf(await call);

    /// <summary>The message a successful <c>GetAsync</c> found; fails the test on <c>Left</c> or <c>None</c>.</summary>
    public static IDeadLetterMessage Stored(Either<EncinaError, Option<IDeadLetterMessage>> result)
        => Right(result).ShouldBeSome();
}

/// <summary>Runs an action when disposed.</summary>
internal sealed class ActionDisposable(Action action) : IDisposable
{
    public void Dispose() => action();
}
