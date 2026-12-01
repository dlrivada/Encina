using Encina.GraphQL;
using LanguageExt;
using Microsoft.Extensions.Logging.Abstractions;

namespace Encina.UnitTests.Transports;

/// <summary>
/// Runs every <c>EncinaErrors</c> producer of <c>Encina.GraphQL</c> and reads the declared category back
/// (#3731, ADR-062): an execution time budget that is exceeded is <c>Timeout</c> (status 500 to 504); wrapped
/// exceptions and the disabled or unimplemented subscriptions are <c>Internal</c>.
/// </summary>
[Trait("Category", "Unit")]
public sealed class GraphQLErrorCategoryTests
{
    private readonly IEncina _encina = Substitute.For<IEncina>();
    private readonly EncinaGraphQLOptions _options = new();

    private GraphQLEncinaBridge CreateBridge()
        => new(_encina, NullLogger<GraphQLEncinaBridge>.Instance, Options.Create(_options));

    private sealed class Query : IRequest<string>;

    private sealed class Mutation : IRequest<string>;

    private sealed class Subscription;

    [Fact]
    public async Task QueryAsync_ExecutionTimeout_DeclaresTimeoutAnswering504()
    {
        _encina.Send(Arg.Any<Query>(), Arg.Any<CancellationToken>())
            .Returns<Either<EncinaError, string>>(_ => throw new OperationCanceledException());

        var result = await CreateBridge().QueryAsync<Query, string>(new Query());

        TransportErrorAssert.Declares(result, "GRAPHQL_TIMEOUT", ErrorCategory.Timeout);
    }

    [Fact]
    public async Task MutateAsync_ExecutionTimeout_DeclaresTimeoutAnswering504()
    {
        _encina.Send(Arg.Any<Mutation>(), Arg.Any<CancellationToken>())
            .Returns<Either<EncinaError, string>>(_ => throw new OperationCanceledException());

        var result = await CreateBridge().MutateAsync<Mutation, string>(new Mutation());

        TransportErrorAssert.Declares(result, "GRAPHQL_TIMEOUT", ErrorCategory.Timeout);
    }

    [Fact]
    public async Task QueryAsync_EncinaThrows_DeclaresInternal()
    {
        _encina.Send(Arg.Any<Query>(), Arg.Any<CancellationToken>())
            .Returns<Either<EncinaError, string>>(_ => throw new InvalidOperationException("boom"));

        var result = await CreateBridge().QueryAsync<Query, string>(new Query());

        TransportErrorAssert.Declares(result, "GRAPHQL_QUERY_FAILED", ErrorCategory.Internal);
    }

    [Fact]
    public async Task MutateAsync_EncinaThrows_DeclaresInternal()
    {
        _encina.Send(Arg.Any<Mutation>(), Arg.Any<CancellationToken>())
            .Returns<Either<EncinaError, string>>(_ => throw new InvalidOperationException("boom"));

        var result = await CreateBridge().MutateAsync<Mutation, string>(new Mutation());

        TransportErrorAssert.Declares(result, "GRAPHQL_MUTATION_FAILED", ErrorCategory.Internal);
    }

    [Theory]
    [InlineData(false, "GRAPHQL_SUBSCRIPTIONS_DISABLED")]
    [InlineData(true, "GRAPHQL_SUBSCRIPTIONS_NOT_IMPLEMENTED")]
    public async Task SubscribeAsync_DisabledOrNotImplemented_DeclaresInternal(bool enabled, string expectedCode)
    {
        _options.EnableSubscriptions = enabled;

        var results = new List<Either<EncinaError, string>>();
        await foreach (var item in CreateBridge().SubscribeAsync<Subscription, string>(new Subscription()))
        {
            results.Add(item);
        }

        results.Count.ShouldBe(1);
        TransportErrorAssert.Declares(results[0], expectedCode, ErrorCategory.Internal);
    }
}
