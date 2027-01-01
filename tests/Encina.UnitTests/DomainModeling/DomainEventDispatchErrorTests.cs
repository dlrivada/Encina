using Encina.DomainModeling;
using NSubstitute;

namespace Encina.UnitTests.DomainModeling;

/// <summary>
/// Tests for <see cref="DomainEventDispatchError"/> and its validated <c>Error</c> property.
/// </summary>
public class DomainEventDispatchErrorTests
{
    [Fact]
    public void Constructor_ValidError_ExposesEventAndError()
    {
        var domainEvent = Substitute.For<IDomainEvent>();
        var error = EncinaError.New("failure");

        var sut = new DomainEventDispatchError(domainEvent, error);

        sut.DomainEvent.ShouldBeSameAs(domainEvent);
        sut.Error.ShouldBeSameAs(error);
    }

    [Fact]
    public void With_ReplacesError_KeepsEvent()
    {
        var domainEvent = Substitute.For<IDomainEvent>();
        var original = new DomainEventDispatchError(domainEvent, EncinaError.New("first"));
        var other = EncinaError.New("second");

        var copy = original with { Error = other };

        copy.Error.ShouldBeSameAs(other);
        copy.DomainEvent.ShouldBeSameAs(domainEvent);
    }

    [Fact]
    public void Deconstruct_ReturnsEventAndError()
    {
        var domainEvent = Substitute.For<IDomainEvent>();
        var error = EncinaError.New("failure");

        var (deconstructedEvent, deconstructedError) = new DomainEventDispatchError(domainEvent, error);

        deconstructedEvent.ShouldBeSameAs(domainEvent);
        deconstructedError.ShouldBeSameAs(error);
    }
}
