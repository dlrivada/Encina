using Encina.DomainModeling;

namespace Encina.GuardTests.DomainModeling;

public class DomainEventDispatchGuardTests
{
    private sealed class CopyTarget() : AggregateRoot<Guid>(Guid.NewGuid());

    [Fact]
    public void CopyEventsFrom_NullSource_ThrowsWithParamName()
        => Should.Throw<ArgumentNullException>(() => new CopyTarget().CopyEventsFrom(null!))
            .ParamName.ShouldBe("source");

    [Fact]
    public void TrackAggregate_NullAggregate_ThrowsWithParamName()
        => Should.Throw<ArgumentNullException>(() => new DomainEventCollector().TrackAggregate(null!))
            .ParamName.ShouldBe("aggregate");

    [Fact]
    public void Constructor_NullEncina_ThrowsWithParamName()
        => Should.Throw<ArgumentNullException>(() =>
                new DomainEventDispatchHelper(null!, Substitute.For<IDomainEventCollector>()))
            .ParamName.ShouldBe("encina");

    [Fact]
    public void Constructor_NullCollector_ThrowsWithParamName()
        => Should.Throw<ArgumentNullException>(() =>
                new DomainEventDispatchHelper(Substitute.For<IEncina>(), null!))
            .ParamName.ShouldBe("collector");

    [Fact]
    public void DomainEventDispatchError_NullError_ThrowsWithParamName()
        => Should.Throw<ArgumentNullException>(() =>
                new DomainEventDispatchError(Substitute.For<IDomainEvent>(), null!))
            .ParamName.ShouldBe("Error");

    [Fact]
    public void DomainEventDispatchError_WithNullError_ThrowsWithParamName()
    {
        var original = new DomainEventDispatchError(Substitute.For<IDomainEvent>(), EncinaError.New("err"));

        Should.Throw<ArgumentNullException>(() => original with { Error = null! })
            .ParamName.ShouldBe("Error");
    }

    [Fact]
    public void DomainEventDispatchError_ValidError_KeepsErrorAndDeconstructs()
    {
        var domainEvent = Substitute.For<IDomainEvent>();
        var error = EncinaError.New("err");

        var (deconstructedEvent, deconstructedError) = new DomainEventDispatchError(domainEvent, error);

        deconstructedEvent.ShouldBeSameAs(domainEvent);
        deconstructedError.ShouldBeSameAs(error);
    }

    [Fact]
    public void CreateAggregateError_NullErrors_ThrowsWithParamName()
        => Should.Throw<ArgumentNullException>(() => DomainEventDispatchErrors.CreateAggregateError(null!))
            .ParamName.ShouldBe("errors");

    [Fact]
    public void CreateAggregateError_EmptyErrors_ReturnsInternalAggregateError()
    {
        var error = DomainEventDispatchErrors.CreateAggregateError([]);

        error.GetCode().IfNone("<none>").ShouldBe(DomainEventDispatchErrors.AggregateDispatchFailedCode);
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
    }
}
