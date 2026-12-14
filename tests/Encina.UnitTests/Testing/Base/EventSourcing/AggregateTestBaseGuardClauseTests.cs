using Encina.DomainModeling;
using Encina.Testing;
using Encina.Testing.EventSourcing;
using Shouldly;

namespace Encina.UnitTests.Testing.Base.EventSourcing;

/// <summary>
/// State-order checks for <see cref="AggregateTestBase{TAggregate,TId}"/> (Given before When, When before Then).
/// The argument checks are covered in <c>Encina.GuardTests</c>.
/// </summary>
public sealed class AggregateTestBaseGuardClauseTests
{
    #region Given

    [Fact]
    public void Given_WithEmptyEvents_ShouldNotThrow()
    {
        // Arrange
        var test = new GuardTestOrderAggregate();

        // Act
        var act = () => test.TestGiven([]);

        // Assert - Empty array is valid (creates aggregate with no history)
        Should.NotThrow(act);
    }

    #endregion

    #region When

    [Fact]
    public void When_WithoutPriorGiven_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var test = new GuardTestOrderAggregate();

        // Act
        var act = () => test.TestWhen(order => { });

        // Assert
        var ex = Should.Throw<InvalidOperationException>(act);
        ex.Message.ShouldContain("Given()");
    }

    [Fact]
    public async Task WhenAsync_WithoutPriorGiven_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var test = new GuardTestOrderAggregate();

        // Act
        Func<Task> act = () => test.TestWhenAsync(async order => await Task.CompletedTask);

        // Assert
        var ex = await Should.ThrowAsync<InvalidOperationException>(act);
        ex.Message.ShouldContain("Given()");
    }

    #endregion

    #region Then

    [Fact]
    public void Then_WithoutPriorWhen_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var test = new GuardTestOrderAggregate();
        test.TestGivenEmpty();

        // Act
        var act = () => test.TestThen<OrderCreated>();

        // Assert
        var ex = Should.Throw<InvalidOperationException>(act);
        ex.Message.ShouldContain("When()");
    }

    [Fact]
    public void ThenEvents_WithoutPriorWhen_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var test = new GuardTestOrderAggregate();
        test.TestGivenEmpty();

        // Act
        var act = () => test.TestThenEvents(typeof(OrderCreated));

        // Assert
        var ex = Should.Throw<InvalidOperationException>(act);
        ex.Message.ShouldContain("When()");
    }

    [Fact]
    public void ThenNoEvents_WithoutPriorWhen_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var test = new GuardTestOrderAggregate();
        test.TestGivenEmpty();

        // Act
        var act = () => test.TestThenNoEvents();

        // Assert
        var ex = Should.Throw<InvalidOperationException>(act);
        ex.Message.ShouldContain("When()");
    }

    [Fact]
    public void ThenState_WithoutPriorWhen_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var test = new GuardTestOrderAggregate();
        test.TestGivenEmpty();

        // Act
        var act = () => test.TestThenState(order => { });

        // Assert
        var ex = Should.Throw<InvalidOperationException>(act);
        ex.Message.ShouldContain("When()");
    }

    #endregion

    #region ThenThrows

    [Fact]
    public void ThenThrows_WithoutPriorWhen_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var test = new GuardTestOrderAggregate();
        test.TestGivenEmpty();

        // Act
        var act = () => test.TestThenThrows<Exception>();

        // Assert
        var ex = Should.Throw<InvalidOperationException>(act);
        ex.Message.ShouldContain("When()");
    }

    [Fact]
    public void ThenThrows_WhenNoExceptionWasThrown_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var test = new GuardTestOrderAggregate();
        test.TestGivenEmpty();
        test.TestWhen(order => { }); // No exception

        // Act
        var act = () => test.TestThenThrows<Exception>();

        // Assert
        var ex = Should.Throw<InvalidOperationException>(act);
        ex.Message.ShouldContain("no exception was thrown");
    }

    #endregion

    #region Accessors

    [Fact]
    public void GetUncommittedEvents_WithoutPriorWhen_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var test = new GuardTestOrderAggregate();
        test.TestGivenEmpty();

        // Act
        var act = () => test.GetTestUncommittedEvents();

        // Assert
        var ex = Should.Throw<InvalidOperationException>(act);
        ex.Message.ShouldContain("When()");
    }

    [Fact]
    public void Aggregate_WithoutPriorWhen_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var test = new GuardTestOrderAggregate();
        test.TestGivenEmpty();

        // Act
        var act = () => _ = test.GetTestAggregate();

        // Assert
        var ex = Should.Throw<InvalidOperationException>(act);
        ex.Message.ShouldContain("When()");
    }

    #endregion

    #region Test Helper Classes

    private sealed class GuardTestOrderAggregate : AggregateTestBase<TestAggregate, Guid>
    {
        public void TestGiven(params object[] events) => Given(events);
        public void TestGivenEmpty() => GivenEmpty();
        public void TestWhen(Action<TestAggregate> action) => When(action);
        public Task TestWhenAsync(Func<TestAggregate, Task> action) => WhenAsync(action);
        public TEvent TestThen<TEvent>() where TEvent : class => Then<TEvent>();
        public void TestThenEvents(params Type[] eventTypes) => ThenEvents(eventTypes);
        public void TestThenNoEvents() => ThenNoEvents();
        public void TestThenState(Action<TestAggregate> validator) => ThenState(validator);
        public TException TestThenThrows<TException>() where TException : Exception => ThenThrows<TException>();
        public IReadOnlyList<object> GetTestUncommittedEvents() => GetUncommittedEvents();
        public TestAggregate GetTestAggregate() => Aggregate;
    }

    private sealed class TestAggregate : AggregateBase<Guid>
    {
        protected override void Apply(object domainEvent)
        {
            // No state: the remaining tests never raise or replay an event
        }
    }

    private sealed record OrderCreated(Guid OrderId, string CustomerId);

    #endregion
}
