#pragma warning disable CA2012 // NSubstitute ValueTask stubbing pattern

using System.Reflection;
using System.Text.Json;
using Encina.Diagnostics;
using Encina.gRPC;
using Encina.Testing;
using LanguageExt;
using Microsoft.Extensions.Logging.Testing;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.gRPC;

/// <summary>
/// Characterization tests that pin how <see cref="GrpcEncinaService.SendAsync"/> turns the
/// <see cref="Either{L, R}"/> returned by <see cref="IEncina"/> into the gRPC result (#4659):
/// success bytes, a null <c>Right</c>, a serialization failure, a normal <c>Left</c>, a
/// <c>Left</c> holding a default error and a bottom <c>Either</c> (the unreadable error).
/// </summary>
/// <remarks>
/// LanguageExt rejects null values in <c>Right</c> and <c>Left</c>, so the unset-value cases are
/// forged by setting the state field of a boxed <see cref="Either{L, R}"/> through reflection.
/// Value-type responses are not covered here: they fail with the defect of #3383.
/// </remarks>
public sealed class GrpcEncinaServiceResponseExtractionTests
{
    private const string RequestTypeName = "echo";

    private readonly IEncina _encina = Substitute.For<IEncina>();
    private readonly ITypeResolver _typeResolver = Substitute.For<ITypeResolver>();
    private readonly FakeLogger<GrpcEncinaService> _logger = new();
    private readonly GrpcEncinaService _service;

    public GrpcEncinaServiceResponseExtractionTests()
    {
        _service = new GrpcEncinaService(_encina, _logger, _typeResolver, Options.Create(new EncinaGrpcOptions()));
    }

    [Fact]
    public async Task SendAsync_WhenTheResponseIsARecord_ReturnsTheBytesOfItsSerializationAsTheResponseType()
    {
        // Arrange
        var response = new EchoResponse("hi back", null);
        StubSend<EchoRequest, EchoResponse>(Right<EncinaError, EchoResponse>(response));

        // Act
        var result = await SendEchoAsync();

        // Assert
        result.ShouldBeSuccess().ShouldBe(JsonSerializer.SerializeToUtf8Bytes(response, typeof(EchoResponse)));
        _logger.Collector.GetSnapshot().ShouldNotContain(r => r.Exception != null);
    }

    [Fact]
    public async Task SendAsync_WhenTheResponseIsAString_ReturnsTheBytesOfTheJsonString()
    {
        // Arrange
        _typeResolver.ResolveRequestType(RequestTypeName).Returns(typeof(TextRequest));
        _encina.Send(Arg.Any<TextRequest>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, string>("hello")));

        // Act
        var result = await _service.SendAsync(RequestTypeName, JsonSerializer.SerializeToUtf8Bytes(new TextRequest("hi")));

        // Assert
        result.ShouldBeSuccess().ShouldBe("\"hello\""u8.ToArray());
    }

    [Fact]
    public async Task SendAsync_WhenTheRightValueIsNull_ReturnsNullResponseWithTheRequestAndResponseTypeNames()
    {
        // Arrange
        StubSend<EchoRequest, EchoResponse>(ForgeEither<EchoResponse>("IsRight"));

        // Act
        var result = await SendEchoAsync();

        // Assert
        var error = result.ShouldBeErrorWithCode("GRPC_NULL_RESPONSE");
        error.Message.ShouldBe(
            "The response for request 'echo' was null. Expected a non-null value of type 'EchoResponse'.");
        _logger.Collector.GetSnapshot().ShouldNotContain(r => r.Exception != null);
    }

    [Fact]
    public async Task SendAsync_WhenSerializationThrowsJsonException_ReturnsSerializeFailedCarryingTheOriginalJsonException()
    {
        // Arrange
        var cyclic = new Cyclic();
        cyclic.Next = cyclic;
        StubSend<EchoRequest, EchoResponse>(Right<EncinaError, EchoResponse>(new EchoResponse("loop", cyclic)));

        // Act
        var result = await SendEchoAsync();

        // Assert
        var error = result.ShouldBeErrorWithCode("GRPC_SERIALIZE_FAILED");
        error.Message.ShouldBe("Failed to serialize response for request of type 'echo'.");
        error.Exception.IfNoneUnsafe((Exception?)null).ShouldBeOfType<JsonException>();
    }

    [Fact]
    public async Task SendAsync_WhenSerializationThrowsJsonException_LogsAGrpcSerializationExceptionWrappingTheJsonException()
    {
        // Arrange
        var cyclic = new Cyclic();
        cyclic.Next = cyclic;
        StubSend<EchoRequest, EchoResponse>(Right<EncinaError, EchoResponse>(new EchoResponse("loop", cyclic)));

        // Act
        await SendEchoAsync();

        // Assert
        var logged = _logger.Collector.GetSnapshot().Single(r => r.Exception is not null).Exception;
        var redacted = logged.ShouldBeOfType<RedactedException>();
        redacted.Message.ShouldBe(typeof(GrpcSerializationException).FullName);
        redacted.InnerExceptions.Count.ShouldBe(1);
        redacted.InnerExceptions[0].Message.ShouldBe(typeof(JsonException).FullName);
    }

    [Fact]
    public async Task SendAsync_WhenEncinaReturnsALeft_ReturnsTheSameErrorInstance()
    {
        // Arrange
        var downstream = EncinaErrors.Create("DOWNSTREAM_ERROR", "downstream");
        StubSend<EchoRequest, EchoResponse>(Left<EncinaError, EchoResponse>(downstream));

        // Act
        var result = await SendEchoAsync();

        // Assert
        result.ShouldBeError().ShouldBe(downstream);
        _logger.Collector.GetSnapshot().ShouldNotContain(r => r.Exception != null);
    }

    [Fact]
    public async Task SendAsync_WhenTheLeftHoldsADefaultError_ReturnsThatDefaultErrorUnchanged()
    {
        // Arrange: EncinaError is a struct, so a Left whose value was never set carries default(EncinaError).
        StubSend<EchoRequest, EchoResponse>(ForgeEither<EchoResponse>("IsLeft"));

        // Act
        var result = await SendEchoAsync();

        // Assert
        result.ShouldBeError().ShouldBe(default(EncinaError));
        _logger.Collector.GetSnapshot().ShouldNotContain(r => r.Exception != null);
    }

    [Fact]
    public async Task SendAsync_WhenTheEitherIsBottom_ReturnsErrorExtractionFailedWithTheRequestTypeName()
    {
        // Arrange: a bottom Either is neither Right nor Left, so IfLeft never yields an error.
        StubSend<EchoRequest, EchoResponse>(default);

        // Act
        var result = await SendEchoAsync();

        // Assert
        var error = result.ShouldBeErrorWithCode("GRPC_ERROR_EXTRACTION_FAILED");
        error.Message.ShouldBe("Failed to extract error from Either.Left for type 'echo'.");
        _logger.Collector.GetSnapshot().ShouldNotContain(r => r.Exception != null);
    }

    private void StubSend<TRequest, TResponse>(Either<EncinaError, TResponse> outcome)
        where TRequest : IRequest<TResponse>
    {
        _typeResolver.ResolveRequestType(RequestTypeName).Returns(typeof(TRequest));
        _encina.Send(Arg.Any<TRequest>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(outcome));
    }

    private ValueTask<Either<EncinaError, byte[]>> SendEchoAsync() =>
        _service.SendAsync(RequestTypeName, JsonSerializer.SerializeToUtf8Bytes(new EchoRequest("hi")));

    /// <summary>
    /// Builds an <see cref="Either{L, R}"/> in the given state with a null value, which the
    /// LanguageExt factories refuse.
    /// </summary>
    private static Either<EncinaError, T> ForgeEither<T>(string stateName)
    {
        object boxed = default(Either<EncinaError, T>);
        var stateField = typeof(Either<EncinaError, T>).GetField(
            "State",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!;
        stateField.SetValue(boxed, Enum.Parse(stateField.FieldType, stateName));

        return (Either<EncinaError, T>)boxed;
    }

    public sealed class Cyclic
    {
        public Cyclic? Next { get; set; }
    }

    public sealed record EchoResponse(string Text, Cyclic? Loop);

    public sealed record EchoRequest(string Text) : ICommand<EchoResponse>;

    public sealed record TextRequest(string Text) : ICommand<string>;
}
