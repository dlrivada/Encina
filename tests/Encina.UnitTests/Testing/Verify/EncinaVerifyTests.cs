using System.Text.Json;
using Encina.Testing.Fakes.Models;
using Encina.Testing.Verify;
using LanguageExt;
using Shouldly;
using VerifyXunit;

namespace Encina.UnitTests.Testing.Verify;

/// <summary>
/// Unit tests for <see cref="EncinaVerify"/>.
/// </summary>
public class EncinaVerifyTests
{
    #region PrepareEither Tests

    [Fact]
    public Task PrepareEither_WithRightValue_ReturnsCorrectSnapshot()
    {
        // Arrange
        var either = Either<string, int>.Right(42);

        // Act
        var result = EncinaVerify.PrepareEither(either);

        // Assert
        return Verifier.Verify(result);
    }

    [Fact]
    public Task PrepareEither_WithLeftValue_ReturnsCorrectSnapshot()
    {
        // Arrange
        var either = Either<string, int>.Left("Error occurred");

        // Act
        var result = EncinaVerify.PrepareEither(either);

        // Assert
        return Verifier.Verify(result);
    }

    [Fact]
    public Task PrepareEither_WithEncinaErrorLeft_ReturnsCorrectSnapshot()
    {
        // Arrange
        var error = EncinaError.New("Validation failed");
        var either = Either<EncinaError, string>.Left(error);

        // Act
        var result = EncinaVerify.PrepareEither(either);

        // Assert
        return Verifier.Verify(result);
    }

    [Fact]
    public Task PrepareEither_WithComplexRightValue_ReturnsCorrectSnapshot()
    {
        // Arrange
        var response = new { OrderId = "ORD-001", Total = 99.99m, Items = new[] { "Item1", "Item2" } };
        var either = Either<EncinaError, object>.Right(response);

        // Act
        var result = EncinaVerify.PrepareEither(either);

        // Assert
        return Verifier.Verify(result);
    }

    #endregion

    #region ExtractSuccess Tests

    [Fact]
    public void ExtractSuccess_WithSuccess_ReturnsValue()
    {
        // Arrange
        var expected = "Success value";
        var either = Either<EncinaError, string>.Right(expected);

        // Act
        var result = EncinaVerify.ExtractSuccess(either);

        // Assert
        result.ShouldBe(expected);
    }

    [Fact]
    public void ExtractSuccess_WithError_ThrowsInvalidOperationException()
    {
        // Arrange
        var error = EncinaError.New("Something went wrong");
        var either = Either<EncinaError, string>.Left(error);

        // Act & Assert
        var ex = Should.Throw<InvalidOperationException>(() => EncinaVerify.ExtractSuccess(either));
        ex.Message.ShouldContain("Expected success but got error");
        ex.Message.ShouldContain("Encina.unknown");
        ex.Message.ShouldNotContain("Something went wrong");
    }

    #endregion

    #region ExtractError Tests

    [Fact]
    public void ExtractError_WithError_ReturnsError()
    {
        // Arrange
        var expected = EncinaError.New("Expected error");
        var either = Either<EncinaError, string>.Left(expected);

        // Act
        var result = EncinaVerify.ExtractError(either);

        // Assert
        result.Message.ShouldBe("Expected error");
    }

    [Fact]
    public void ExtractError_WithSuccess_ThrowsInvalidOperationException()
    {
        // Arrange
        var either = Either<EncinaError, string>.Right("Success");

        // Act & Assert
        var ex = Should.Throw<InvalidOperationException>(() => EncinaVerify.ExtractError(either));
        ex.Message.ShouldContain("Expected error but got success");
    }

    #endregion

    #region PrepareOutboxMessages Tests

    [Fact]
    public Task PrepareOutboxMessages_WithMessages_ReturnsCorrectSnapshot()
    {
        // Arrange
        var messages = new List<FakeOutboxMessage>
        {
            new()
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                NotificationType = "OrderCreated",
                Content = "{\"orderId\": \"ORD-001\"}",
                RetryCount = 0
            },
            new()
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                NotificationType = "OrderShipped",
                Content = "{\"orderId\": \"ORD-001\", \"trackingNumber\": \"TRK-123\"}",
                RetryCount = 2,
                ErrorMessage = "Timeout"
            }
        };

        // Act
        var result = EncinaVerify.PrepareOutboxMessages(messages);

        // Assert
        return Verifier.Verify(result);
    }

    [Fact]
    public void PrepareOutboxMessages_WithNull_ThrowsArgumentNullException()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() => EncinaVerify.PrepareOutboxMessages(null!));
    }

    #endregion

    #region PrepareSagaState Tests

    [Fact]
    public Task PrepareSagaState_WithValidState_ReturnsCorrectSnapshot()
    {
        // Arrange
        var sagaState = new FakeSagaState
        {
            SagaId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
            SagaType = "OrderFulfillmentSaga",
            Status = "Completed",
            CurrentStep = 3,
            Data = "{\"orderId\": \"ORD-001\", \"customerId\": \"CUST-001\"}"
        };

        // Act
        var result = EncinaVerify.PrepareSagaState(sagaState);

        // Assert
        return Verifier.Verify(result);
    }

    [Fact]
    public Task PrepareSagaState_WithError_ReturnsCorrectSnapshot()
    {
        // Arrange
        var sagaState = new FakeSagaState
        {
            SagaId = Guid.Parse("44444444-4444-4444-4444-444444444444"),
            SagaType = "PaymentSaga",
            Status = "Failed",
            CurrentStep = 1,
            Data = "{\"paymentId\": \"PAY-001\"}",
            ErrorMessage = "Payment gateway timeout"
        };

        // Act
        var result = EncinaVerify.PrepareSagaState(sagaState);

        // Assert
        return Verifier.Verify(result);
    }

    [Fact]
    public void PrepareSagaState_WithNull_ThrowsArgumentNullException()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() => EncinaVerify.PrepareSagaState(null!));
    }

    #endregion

    #region PrepareTestScenario Tests

    private static JsonElement Snapshot(object scenario)
        => JsonSerializer.SerializeToElement(scenario, scenario.GetType());

    [Fact]
    public void PrepareTestScenario_WithoutSideEffects_ReturnsResultOnly()
    {
        // Arrange
        var result = Either<EncinaError, string>.Right("ok");

        // Act
        var snapshot = Snapshot(EncinaVerify.PrepareTestScenario(result));

        // Assert
        var either = snapshot.GetProperty("Result");
        either.GetProperty("IsRight").GetBoolean().ShouldBeTrue();
        either.GetProperty("Value").GetString().ShouldBe("ok");
        snapshot.GetProperty("OutboxMessages").ValueKind.ShouldBe(JsonValueKind.Null);
        snapshot.GetProperty("SagaStates").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public void PrepareTestScenario_WithOutboxMessagesOnly_IncludesOutboxAndOmitsSagas()
    {
        // Arrange
        var result = Either<EncinaError, string>.Right("ok");
        var messages = new List<FakeOutboxMessage>
        {
            new() { Id = Guid.NewGuid(), NotificationType = "OrderCreated", Content = "{}" }
        };

        // Act
        var snapshot = Snapshot(EncinaVerify.PrepareTestScenario(result, outboxMessages: messages));

        // Assert
        var outbox = snapshot.GetProperty("OutboxMessages");
        outbox.GetArrayLength().ShouldBe(1);
        outbox[0].GetProperty("NotificationType").GetString().ShouldBe("OrderCreated");
        snapshot.GetProperty("SagaStates").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public void PrepareTestScenario_WithSagaStatesOnly_IncludesSagasAndOmitsOutbox()
    {
        // Arrange
        var result = Either<EncinaError, string>.Right("ok");
        var sagas = new List<FakeSagaState>
        {
            new() { SagaId = Guid.NewGuid(), SagaType = "PaymentSaga", Status = "Running", CurrentStep = 2, Data = "{}" }
        };

        // Act
        var snapshot = Snapshot(EncinaVerify.PrepareTestScenario(result, sagaStates: sagas));

        // Assert
        snapshot.GetProperty("OutboxMessages").ValueKind.ShouldBe(JsonValueKind.Null);
        var states = snapshot.GetProperty("SagaStates");
        states.GetArrayLength().ShouldBe(1);
        states[0].GetProperty("SagaType").GetString().ShouldBe("PaymentSaga");
        states[0].GetProperty("CurrentStep").GetInt32().ShouldBe(2);
    }

    [Fact]
    public void PrepareTestScenario_WithErrorResultAndBothCollections_IncludesAll()
    {
        // Arrange
        var result = Either<EncinaError, string>.Left(EncinaError.New("boom"));
        var messages = new List<FakeOutboxMessage>
        {
            new() { Id = Guid.NewGuid(), NotificationType = "A", Content = "{}" },
            new() { Id = Guid.NewGuid(), NotificationType = "B", Content = "{}" }
        };
        var sagas = new List<FakeSagaState>
        {
            new() { SagaId = Guid.NewGuid(), SagaType = "S", Status = "Failed", Data = "{}" }
        };

        // Act
        var snapshot = Snapshot(EncinaVerify.PrepareTestScenario(result, messages, sagas));

        // Assert
        snapshot.GetProperty("Result").GetProperty("IsRight").GetBoolean().ShouldBeFalse();
        snapshot.GetProperty("OutboxMessages").GetArrayLength().ShouldBe(2);
        snapshot.GetProperty("SagaStates").GetArrayLength().ShouldBe(1);
    }

    #endregion
}
