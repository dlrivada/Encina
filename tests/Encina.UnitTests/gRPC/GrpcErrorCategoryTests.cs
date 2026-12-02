#pragma warning disable CA2012 // NSubstitute ValueTask stubbing pattern

using System.Reflection;
using System.Text.Json;
using Encina.gRPC;
using Encina.Testing;
using LanguageExt;
using Microsoft.Extensions.Logging.Testing;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.gRPC;

/// <summary>
/// Pins the <see cref="ErrorCategory"/> of every error <see cref="GrpcEncinaService"/> creates and
/// the HTTP status the core table maps it to (#4703, ADR-062). <c>GRPC_SEND_METHOD_NOT_FOUND</c> and
/// <c>GRPC_PUBLISH_METHOD_NOT_FOUND</c> cannot be reached with the real <see cref="IEncina"/>, which
/// always declares both generic methods; only the completeness scan guards them.
/// </summary>
public sealed class GrpcErrorCategoryTests
{
    private readonly IEncina _encina = Substitute.For<IEncina>();
    private readonly ITypeResolver _typeResolver = Substitute.For<ITypeResolver>();
    private readonly GrpcEncinaService _service;

    public GrpcErrorCategoryTests()
    {
        _service = new GrpcEncinaService(
            _encina,
            new FakeLogger<GrpcEncinaService>(),
            _typeResolver,
            Options.Create(new EncinaGrpcOptions()));
    }

    public static TheoryData<string, string, ErrorCategory, int> Rows => new()
    {
        { "serialize", "GRPC_SERIALIZE_FAILED", ErrorCategory.Internal, 500 },
        { "send", "GRPC_SEND_FAILED", ErrorCategory.Internal, 500 },
        { "publish", "GRPC_PUBLISH_FAILED", ErrorCategory.Internal, 500 },
        { "streaming", "GRPC_STREAMING_NOT_IMPLEMENTED", ErrorCategory.Internal, 500 },
        { "null-response", "GRPC_NULL_RESPONSE", ErrorCategory.Internal, 500 },
        { "extraction", "GRPC_ERROR_EXTRACTION_FAILED", ErrorCategory.Internal, 500 },
        { "response-type", "GRPC_RESPONSE_TYPE_NOT_FOUND", ErrorCategory.Internal, 500 },
        { "send-type-not-found", "GRPC_TYPE_NOT_FOUND", ErrorCategory.Internal, 500 },
        { "publish-type-not-found", "GRPC_TYPE_NOT_FOUND", ErrorCategory.Internal, 500 },
        { "send-bad-json", "GRPC_DESERIALIZE_FAILED", ErrorCategory.InvalidRequest, 400 },
        { "publish-bad-json", "GRPC_DESERIALIZE_FAILED", ErrorCategory.InvalidRequest, 400 },
        { "send-null-json", "GRPC_DESERIALIZE_FAILED", ErrorCategory.InvalidRequest, 400 },
    };

    [Theory]
    [MemberData(nameof(Rows))]
    public async Task Error_DeclaresItsCategoryAndStatus(string scenario, string code, ErrorCategory category, int status)
    {
        // Act
        var error = await ProduceAsync(scenario);

        // Assert
        error.GetCode().IfNone(string.Empty).ShouldBe(code);
        error.GetCategory().ShouldBe(category);
        error.GetStatusCode().ShouldBe(status);
    }

    private async Task<EncinaError> ProduceAsync(string scenario)
    {
        switch (scenario)
        {
            case "serialize":
                var cyclic = new Cyclic();
                cyclic.Next = cyclic;
                StubSend(Right<EncinaError, Reply>(new Reply(cyclic)));
                return (await SendAsync()).ShouldBeError();
            case "send":
                _typeResolver.ResolveRequestType("echo").Returns(typeof(Echo));
                _encina.Send(Arg.Any<Echo>(), Arg.Any<CancellationToken>())
                    .Returns<ValueTask<Either<EncinaError, Reply>>>(_ => throw new InvalidOperationException("boom"));
                return (await SendAsync()).ShouldBeError();
            case "publish":
                _typeResolver.ResolveNotificationType("note").Returns(typeof(Note));
                _encina.Publish(Arg.Any<Note>(), Arg.Any<CancellationToken>())
                    .Returns<ValueTask<Either<EncinaError, Unit>>>(_ => throw new InvalidOperationException("boom"));
                return (await _service.PublishAsync("note", JsonSerializer.SerializeToUtf8Bytes(new Note("n")))).ShouldBeError();
            case "streaming":
                var first = await _service.StreamAsync("echo", []).FirstAsync();
                return first.ShouldBeError();
            case "null-response":
                StubSend(ForgeEither("IsRight"));
                return (await SendAsync()).ShouldBeError();
            case "extraction":
                StubSend(default);
                return (await SendAsync()).ShouldBeError();
            case "response-type":
                _typeResolver.ResolveRequestType("plain").Returns(typeof(Plain));
                return (await _service.SendAsync("plain", JsonSerializer.SerializeToUtf8Bytes(new Plain("p")))).ShouldBeError();
            case "send-type-not-found":
                return (await _service.SendAsync("missing", "{}"u8.ToArray())).ShouldBeError();
            case "publish-type-not-found":
                return (await _service.PublishAsync("missing", "{}"u8.ToArray())).ShouldBeError();
            case "send-bad-json":
                _typeResolver.ResolveRequestType("echo").Returns(typeof(Echo));
                return (await _service.SendAsync("echo", "{invalid"u8.ToArray())).ShouldBeError();
            case "publish-bad-json":
                _typeResolver.ResolveNotificationType("note").Returns(typeof(Note));
                return (await _service.PublishAsync("note", "{invalid"u8.ToArray())).ShouldBeError();
            case "send-null-json":
                _typeResolver.ResolveRequestType("echo").Returns(typeof(Echo));
                return (await _service.SendAsync("echo", "null"u8.ToArray())).ShouldBeError();
            default:
                throw new ArgumentOutOfRangeException(nameof(scenario), scenario, "Unknown scenario.");
        }
    }

    private void StubSend(Either<EncinaError, Reply> outcome)
    {
        _typeResolver.ResolveRequestType("echo").Returns(typeof(Echo));
        _encina.Send(Arg.Any<Echo>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(outcome));
    }

    private ValueTask<Either<EncinaError, byte[]>> SendAsync() =>
        _service.SendAsync("echo", JsonSerializer.SerializeToUtf8Bytes(new Echo("hi")));

    private static Either<EncinaError, Reply> ForgeEither(string stateName)
    {
        object boxed = default(Either<EncinaError, Reply>);
        var stateField = typeof(Either<EncinaError, Reply>).GetField(
            "State",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!;
        stateField.SetValue(boxed, Enum.Parse(stateField.FieldType, stateName));

        return (Either<EncinaError, Reply>)boxed;
    }

    public sealed class Cyclic
    {
        public Cyclic? Next { get; set; }
    }

    public sealed record Reply(Cyclic? Loop);

    public sealed record Echo(string Text) : ICommand<Reply>;

    public sealed record Note(string Text) : INotification;

    public sealed record Plain(string Text);
}
