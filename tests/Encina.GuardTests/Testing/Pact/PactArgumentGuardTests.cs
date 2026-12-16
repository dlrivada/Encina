using Encina.Testing.Pact;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;

namespace Encina.GuardTests.Testing.Pact;

/// <summary>Sample command used only to call the generic Pact members with valid type arguments.</summary>
public sealed record PactGuardCommand(Guid Id) : ICommand<PactGuardDto>;

/// <summary>Sample query used only to call the generic Pact members with valid type arguments.</summary>
public sealed record PactGuardQuery(Guid Id) : IQuery<PactGuardDto>;

/// <summary>Sample notification used only to call the generic Pact members with valid type arguments.</summary>
public sealed record PactGuardNotification(Guid Id) : INotification;

/// <summary>Sample response used only to call the generic Pact members with valid type arguments.</summary>
public sealed record PactGuardDto(Guid Id);

/// <summary>
/// Argument guards of the public members of <see cref="EncinaPactConsumerBuilder"/>,
/// <see cref="EncinaPactProviderVerifier"/>, <see cref="EncinaPactFixture"/> and <see cref="PactExtensions"/>.
/// Each test calls the real member with one invalid argument and valid values for the rest.
/// </summary>
public sealed class PactArgumentGuardTests : IDisposable
{
    private static readonly Guid Id = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    private readonly string _pactDirectory = Path.Combine(Path.GetTempPath(), $"pact-guard-{Guid.NewGuid():N}");
    private readonly EncinaPactConsumerBuilder _builder;
    private readonly EncinaPactProviderVerifier _verifier;
    private readonly EncinaPactFixture _fixture;

    public PactArgumentGuardTests()
    {
        _builder = new EncinaPactConsumerBuilder("WebApp", "OrdersApi", _pactDirectory);
        _verifier = new EncinaPactProviderVerifier(Substitute.For<IEncina>(), new ServiceCollection().BuildServiceProvider());
        _fixture = new EncinaPactFixture { PactDirectory = _pactDirectory };
    }

    public void Dispose()
    {
        _builder.Dispose();
        _verifier.Dispose();
        _fixture.Dispose();
        if (Directory.Exists(_pactDirectory))
        {
            Directory.Delete(_pactDirectory, recursive: true);
        }
    }

    // EncinaPactConsumerBuilder

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void ConsumerBuilder_Constructor_InvalidPactDirectory_Throws(string? pactDirectory)
    {
        Should.Throw<ArgumentException>(() => new EncinaPactConsumerBuilder("WebApp", "OrdersApi", pactDirectory!))
            .ParamName.ShouldBe("pactDirectory");
    }

    [Fact]
    public void ConsumerBuilder_WithCommandExpectation_NullCommand_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            _builder.WithCommandExpectation<PactGuardCommand, PactGuardDto>(
                null!, Either<EncinaError, PactGuardDto>.Right(new PactGuardDto(Id))))
            .ParamName.ShouldBe("command");
    }

    [Fact]
    public void ConsumerBuilder_WithQueryExpectation_NullQuery_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            _builder.WithQueryExpectation<PactGuardQuery, PactGuardDto>(
                null!, Either<EncinaError, PactGuardDto>.Right(new PactGuardDto(Id))))
            .ParamName.ShouldBe("query");
    }

    [Fact]
    public void ConsumerBuilder_WithNotificationExpectation_NullNotification_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            _builder.WithNotificationExpectation<PactGuardNotification>(null!))
            .ParamName.ShouldBe("notification");
    }

    [Fact]
    public void ConsumerBuilder_WithCommandFailureExpectation_NullCommand_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            _builder.WithCommandFailureExpectation<PactGuardCommand, PactGuardDto>(
                null!, EncinaErrors.Create("encina.validation.invalid", "invalid")))
            .ParamName.ShouldBe("command");
    }

    [Fact]
    public void ConsumerBuilder_WithQueryFailureExpectation_NullQuery_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            _builder.WithQueryFailureExpectation<PactGuardQuery, PactGuardDto>(
                null!, EncinaErrors.Create("encina.validation.invalid", "invalid")))
            .ParamName.ShouldBe("query");
    }

    [Fact]
    public void ConsumerBuilder_WithCommandFailureExpectation_NullError_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            _builder.WithCommandFailureExpectation<PactGuardCommand, PactGuardDto>(new PactGuardCommand(Id), null!))
            .ParamName.ShouldBe("expectedError");
    }

    [Fact]
    public void ConsumerBuilder_WithQueryFailureExpectation_NullError_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            _builder.WithQueryFailureExpectation<PactGuardQuery, PactGuardDto>(new PactGuardQuery(Id), null!))
            .ParamName.ShouldBe("expectedError");
    }

    [Fact]
    public async Task ConsumerBuilder_VerifyAsync_NullTestAction_Throws()
    {
        var ex = await Should.ThrowAsync<ArgumentNullException>(() => _builder.VerifyAsync(null!));
        ex.ParamName.ShouldBe("testAction");
    }

    [Fact]
    public void ConsumerBuilder_Verify_NullTestAction_Throws()
    {
        Should.Throw<ArgumentNullException>(() => _builder.Verify(null!))
            .ParamName.ShouldBe("testAction");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void ConsumerBuilder_Constructor_InvalidConsumerName_Throws(string? consumerName)
    {
        Should.Throw<ArgumentException>(() => new EncinaPactConsumerBuilder(consumerName!, "OrdersApi", _pactDirectory))
            .ParamName.ShouldBe("consumerName");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void ConsumerBuilder_Constructor_InvalidProviderName_Throws(string? providerName)
    {
        Should.Throw<ArgumentException>(() => new EncinaPactConsumerBuilder("WebApp", providerName!, _pactDirectory))
            .ParamName.ShouldBe("providerName");
    }

    // EncinaPactProviderVerifier

    [Fact]
    public void Verifier_Constructor_NullEncina_Throws()
    {
        using var services = new ServiceCollection().BuildServiceProvider();

        Should.Throw<ArgumentNullException>(() => new EncinaPactProviderVerifier(null!, services))
            .ParamName.ShouldBe("encina");
    }

    [Fact]
    public void Verifier_Constructor_NullServiceProvider_Throws()
    {
        Should.Throw<ArgumentNullException>(() => new EncinaPactProviderVerifier(Substitute.For<IEncina>(), null!))
            .ParamName.ShouldBe("serviceProvider");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Verifier_WithProviderName_InvalidName_Throws(string? providerName)
    {
        Should.Throw<ArgumentException>(() => _verifier.WithProviderName(providerName!))
            .ParamName.ShouldBe("providerName");
    }

    [Fact]
    public void Verifier_OnMissingProviderState_NullHandler_Throws()
    {
        Should.Throw<ArgumentNullException>(() => _verifier.OnMissingProviderState(null!))
            .ParamName.ShouldBe("handler");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Verifier_WithProviderState_AsyncAction_InvalidName_Throws(string? stateName)
    {
        Should.Throw<ArgumentException>(() => _verifier.WithProviderState(stateName!, () => Task.CompletedTask))
            .ParamName.ShouldBe("stateName");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Verifier_WithProviderState_ParameterAction_InvalidName_Throws(string? stateName)
    {
        Should.Throw<ArgumentException>(() =>
            _verifier.WithProviderState(stateName!, (IDictionary<string, object> _) => Task.CompletedTask))
            .ParamName.ShouldBe("stateName");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Verifier_WithProviderState_SyncAction_InvalidName_Throws(string? stateName)
    {
        Should.Throw<ArgumentException>(() => _verifier.WithProviderState(stateName!, () => { }))
            .ParamName.ShouldBe("stateName");
    }

    [Fact]
    public void Verifier_WithProviderState_NullAsyncAction_Throws()
    {
        Should.Throw<ArgumentNullException>(() => _verifier.WithProviderState("state", (Func<Task>)null!))
            .ParamName.ShouldBe("setupAction");
    }

    [Fact]
    public void Verifier_WithProviderState_NullParameterAction_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            _verifier.WithProviderState("state", (Func<IDictionary<string, object>, Task>)null!))
            .ParamName.ShouldBe("setupAction");
    }

    [Fact]
    public void Verifier_WithProviderState_NullSyncAction_Throws()
    {
        Should.Throw<ArgumentNullException>(() => _verifier.WithProviderState("state", (Action)null!))
            .ParamName.ShouldBe("setupAction");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Verifier_VerifyAsync_InvalidPath_Throws(string? path)
    {
        var ex = await Should.ThrowAsync<ArgumentException>(() => _verifier.VerifyAsync(path!));
        ex.ParamName.ShouldBe("pactFilePath");
    }

    // EncinaPactFixture

    [Fact]
    public void Fixture_WithEncina_NullEncina_Throws()
    {
        using var services = new ServiceCollection().BuildServiceProvider();

        Should.Throw<ArgumentNullException>(() => _fixture.WithEncina(null!, services))
            .ParamName.ShouldBe("encina");
    }

    [Fact]
    public void Fixture_WithEncina_NullServiceProvider_Throws()
    {
        Should.Throw<ArgumentNullException>(() => _fixture.WithEncina(Substitute.For<IEncina>(), null!))
            .ParamName.ShouldBe("serviceProvider");
    }

    [Fact]
    public void Fixture_WithServices_NullAction_Throws()
    {
        Should.Throw<ArgumentNullException>(() => _fixture.WithServices(null!))
            .ParamName.ShouldBe("configureServices");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Fixture_CreateVerifier_InvalidProviderName_Throws(string? providerName)
    {
        Should.Throw<ArgumentException>(() => _fixture.CreateVerifier(providerName!))
            .ParamName.ShouldBe("providerName");
    }

    [Fact]
    public async Task Fixture_VerifyAsync_AsyncAction_NullConsumer_Throws()
    {
        var ex = await Should.ThrowAsync<ArgumentNullException>(() => _fixture.VerifyAsync(null!, _ => Task.CompletedTask));
        ex.ParamName.ShouldBe("consumer");
    }

    [Fact]
    public async Task Fixture_VerifyAsync_AsyncAction_NullTestAction_Throws()
    {
        var ex = await Should.ThrowAsync<ArgumentNullException>(() => _fixture.VerifyAsync(_builder, (Func<Uri, Task>)null!));
        ex.ParamName.ShouldBe("testAction");
    }

    [Fact]
    public async Task Fixture_VerifyAsync_SyncAction_NullConsumer_Throws()
    {
        var ex = await Should.ThrowAsync<ArgumentNullException>(() => _fixture.VerifyAsync(null!, _ => { }));
        ex.ParamName.ShouldBe("consumer");
    }

    [Fact]
    public async Task Fixture_VerifyAsync_SyncAction_NullTestAction_Throws()
    {
        var ex = await Should.ThrowAsync<ArgumentNullException>(() => _fixture.VerifyAsync(_builder, (Action<Uri>)null!));
        ex.ParamName.ShouldBe("testAction");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Fixture_VerifyProviderAsync_InvalidProviderName_Throws(string? providerName)
    {
        var ex = await Should.ThrowAsync<ArgumentException>(() => _fixture.VerifyProviderAsync(providerName!));
        ex.ParamName.ShouldBe("providerName");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Fixture_CreateConsumer_InvalidConsumerName_Throws(string? consumerName)
    {
        Should.Throw<ArgumentException>(() => _fixture.CreateConsumer(consumerName!, "OrdersApi"))
            .ParamName.ShouldBe("consumerName");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Fixture_CreateConsumer_InvalidProviderName_Throws(string? providerName)
    {
        Should.Throw<ArgumentException>(() => _fixture.CreateConsumer("WebApp", providerName!))
            .ParamName.ShouldBe("providerName");
    }

    [Fact]
    public async Task Fixture_ConfiguredWithServices_InvalidProviderNames_Throw()
    {
        _fixture.WithServices(services => services.AddEncina());

        Should.Throw<ArgumentException>(() => _fixture.CreateVerifier(" "))
            .ParamName.ShouldBe("providerName");
        var ex = await Should.ThrowAsync<ArgumentException>(() => _fixture.VerifyProviderAsync(""));
        ex.ParamName.ShouldBe("providerName");
    }

    [Fact]
    public void Fixture_ConfiguredWithEncina_NullProviderNameStillThrows()
    {
        _fixture.WithEncina(Substitute.For<IEncina>(), new ServiceCollection().BuildServiceProvider());
        _fixture.CreateConsumer("WebApp", "OrdersApi");

        Should.Throw<ArgumentException>(() => _fixture.CreateVerifier(null!))
            .ParamName.ShouldBe("providerName");
    }

    [Fact]
    public void Verifier_ValidRegistrationsFollowedByInvalidOnes_Throw()
    {
        _verifier
            .WithProviderName("OrdersApi")
            .WithStrictProviderStates()
            .OnMissingProviderState(_ => { })
            .WithProviderState("async", () => Task.CompletedTask)
            .WithProviderState("params", (IDictionary<string, object> _) => Task.CompletedTask)
            .WithProviderState("sync", () => { });

        Should.Throw<ArgumentException>(() => _verifier.WithProviderState(" ", () => { }))
            .ParamName.ShouldBe("stateName");
        Should.Throw<ArgumentNullException>(() => _verifier.WithProviderState("other", (Action)null!))
            .ParamName.ShouldBe("setupAction");
    }

    // PactExtensions

    [Fact]
    public void Extensions_CreatePactHttpClient_NullUri_Throws()
    {
        Should.Throw<ArgumentNullException>(() => PactExtensions.CreatePactHttpClient(null!))
            .ParamName.ShouldBe("mockServerUri");
    }

    [Fact]
    public async Task Extensions_SendCommandAsync_NullClient_Throws()
    {
        var ex = await Should.ThrowAsync<ArgumentNullException>(() =>
            PactExtensions.SendCommandAsync<PactGuardCommand, PactGuardDto>(null!, new PactGuardCommand(Id)));
        ex.ParamName.ShouldBe("client");
    }

    [Fact]
    public async Task Extensions_SendCommandAsync_NullCommand_Throws()
    {
        using var client = new HttpClient();

        var ex = await Should.ThrowAsync<ArgumentNullException>(() =>
            client.SendCommandAsync<PactGuardCommand, PactGuardDto>(null!));
        ex.ParamName.ShouldBe("command");
    }

    [Fact]
    public async Task Extensions_SendQueryAsync_NullClient_Throws()
    {
        var ex = await Should.ThrowAsync<ArgumentNullException>(() =>
            PactExtensions.SendQueryAsync<PactGuardQuery, PactGuardDto>(null!, new PactGuardQuery(Id)));
        ex.ParamName.ShouldBe("client");
    }

    [Fact]
    public async Task Extensions_SendQueryAsync_NullQuery_Throws()
    {
        using var client = new HttpClient();

        var ex = await Should.ThrowAsync<ArgumentNullException>(() =>
            client.SendQueryAsync<PactGuardQuery, PactGuardDto>(null!));
        ex.ParamName.ShouldBe("query");
    }

    [Fact]
    public async Task Extensions_PublishNotificationAsync_NullClient_Throws()
    {
        var ex = await Should.ThrowAsync<ArgumentNullException>(() =>
            PactExtensions.PublishNotificationAsync<PactGuardNotification>(null!, new PactGuardNotification(Id)));
        ex.ParamName.ShouldBe("client");
    }

    [Fact]
    public async Task Extensions_PublishNotificationAsync_NullNotification_Throws()
    {
        using var client = new HttpClient();

        var ex = await Should.ThrowAsync<ArgumentNullException>(() =>
            client.PublishNotificationAsync<PactGuardNotification>(null!));
        ex.ParamName.ShouldBe("notification");
    }

    [Fact]
    public async Task Extensions_ReadAsEitherAsync_NullResponse_Throws()
    {
        var ex = await Should.ThrowAsync<ArgumentNullException>(() =>
            PactExtensions.ReadAsEitherAsync<PactGuardDto>(null!));
        ex.ParamName.ShouldBe("response");
    }
}
