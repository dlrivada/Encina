using Encina.Messaging.Sagas;
using Encina.Testing.Bogus;

namespace Encina.UnitTests.Testing.Bogus;

/// <summary>
/// Unit tests for <see cref="SagaStateFaker"/> and <see cref="FakeSagaState"/>.
/// </summary>
public sealed class SagaStateFakerTests
{
    [Fact]
    public void Generate_Default_ProducesRunningSagaWithoutCompletion()
    {
        var saga = new SagaStateFaker().Generate();

        saga.Status.ShouldBe(SagaStatus.Running);
        saga.SagaId.ShouldNotBe(Guid.Empty);
        saga.SagaType.ShouldNotBeNullOrWhiteSpace();
        saga.Data.ShouldNotBeNullOrWhiteSpace();
        saga.CurrentStep.ShouldBeInRange(0, 3);
        saga.CompletedAtUtc.ShouldBeNull();
        saga.ErrorMessage.ShouldBeNull();
        saga.TimeoutAtUtc.ShouldNotBeNull();
        saga.StartedAtUtc.Kind.ShouldBe(DateTimeKind.Utc);
        saga.LastUpdatedAtUtc.Kind.ShouldBe(DateTimeKind.Utc);
    }

    [Fact]
    public void Generate_NonDefaultLocale_StillProducesRunningSaga()
    {
        var saga = new SagaStateFaker("es").Generate();

        saga.Status.ShouldBe(SagaStatus.Running);
        saga.SagaType.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public void Generate_SameSeed_IsDeterministicAcrossFakers()
    {
        var first = new SagaStateFaker().Generate();
        var second = new SagaStateFaker().Generate();

        second.SagaId.ShouldBe(first.SagaId);
        second.SagaType.ShouldBe(first.SagaType);
        second.Data.ShouldBe(first.Data);
        second.CurrentStep.ShouldBe(first.CurrentStep);
    }

    [Fact]
    public void AsCompleted_SetsCompletedStatusAndCompletionTime()
    {
        var saga = new SagaStateFaker().AsCompleted().Generate();

        saga.Status.ShouldBe(SagaStatus.Completed);
        saga.CompletedAtUtc.ShouldNotBeNull();
        saga.ErrorMessage.ShouldBeNull();
    }

    [Fact]
    public void AsCompensating_SetsCompensatingStatusOnly()
    {
        var saga = new SagaStateFaker().AsCompensating().Generate();

        saga.Status.ShouldBe(SagaStatus.Compensating);
        saga.CompletedAtUtc.ShouldBeNull();
    }

    [Fact]
    public void AsFailed_WithMessage_UsesTheMessageAndCompletionTime()
    {
        var saga = new SagaStateFaker().AsFailed("Compensation failed").Generate();

        saga.Status.ShouldBe(SagaStatus.Failed);
        saga.ErrorMessage.ShouldBe("Compensation failed");
        saga.CompletedAtUtc.ShouldNotBeNull();
    }

    [Fact]
    public void AsFailed_WithoutMessage_GeneratesAnErrorMessage()
    {
        var saga = new SagaStateFaker().AsFailed().Generate();

        saga.Status.ShouldBe(SagaStatus.Failed);
        saga.ErrorMessage.ShouldNotBeNullOrWhiteSpace();
        saga.CompletedAtUtc.ShouldNotBeNull();
    }

    [Fact]
    public void AsTimedOut_SetsTimedOutStatusAndPastTimeout()
    {
        var saga = new SagaStateFaker().AsTimedOut().Generate();

        saga.Status.ShouldBe(SagaStatus.TimedOut);
        saga.CompletedAtUtc.ShouldNotBeNull();
        saga.TimeoutAtUtc.ShouldNotBeNull();
        saga.TimeoutAtUtc!.Value.ShouldBeLessThanOrEqualTo(DateTime.UtcNow);
    }

    [Fact]
    public void WithSagaType_OverridesTheType()
    {
        var saga = new SagaStateFaker().WithSagaType("OrderSaga").Generate();

        saga.SagaType.ShouldBe("OrderSaga");
    }

    [Fact]
    public void WithSagaId_OverridesTheId()
    {
        var id = Guid.Parse("11111111-2222-3333-4444-555555555555");

        var saga = new SagaStateFaker().WithSagaId(id).Generate();

        saga.SagaId.ShouldBe(id);
    }

    [Fact]
    public void WithData_OverridesTheData()
    {
        var saga = new SagaStateFaker().WithData("{\"orderId\":42}").Generate();

        saga.Data.ShouldBe("{\"orderId\":42}");
    }

    [Fact]
    public void AtStep_OverridesTheCurrentStep()
    {
        var saga = new SagaStateFaker().AtStep(7).Generate();

        saga.CurrentStep.ShouldBe(7);
    }

    [Fact]
    public void BuilderMethods_ReturnTheSameFakerForChaining()
    {
        var faker = new SagaStateFaker();

        faker.AsCompleted().ShouldBeSameAs(faker);
        faker.AsCompensating().ShouldBeSameAs(faker);
        faker.AsFailed().ShouldBeSameAs(faker);
        faker.AsTimedOut().ShouldBeSameAs(faker);
        faker.WithSagaType("t").ShouldBeSameAs(faker);
        faker.WithSagaId(Guid.NewGuid()).ShouldBeSameAs(faker);
        faker.WithData("{}").ShouldBeSameAs(faker);
        faker.AtStep(1).ShouldBeSameAs(faker);
    }

    [Fact]
    public void GenerateState_ReturnsTheSagaStateContract()
    {
        var state = new SagaStateFaker().WithSagaType("PaymentSaga").AtStep(2).GenerateState();

        state.ShouldBeOfType<FakeSagaState>();
        state.SagaType.ShouldBe("PaymentSaga");
        state.CurrentStep.ShouldBe(2);
    }

    [Fact]
    public void FakeSagaState_DefaultsAreEmpty()
    {
        var state = new FakeSagaState();

        state.SagaType.ShouldBeEmpty();
        state.Data.ShouldBeEmpty();
        state.Status.ShouldBeEmpty();
        state.ErrorMessage.ShouldBeNull();
        state.CompletedAtUtc.ShouldBeNull();
        state.TimeoutAtUtc.ShouldBeNull();
    }
}
