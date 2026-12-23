using Encina.Refit;
using Encina.Refit.Benchmarks;
using Encina.Testing.Shouldly;
using LanguageExt;
using Microsoft.Extensions.Logging.Abstractions;
using Refit;

namespace Encina.UnitTests.Refit;

/// <summary>
/// Tests of the local stub endpoint and the result unwrapping that the Refit benchmarks rely on (#5626).
/// </summary>
public class RefitBenchmarkSupportTests
{
    public interface IStubTodoApi
    {
        [Get("/todos/{id}")]
        Task<StubTodo> GetTodoAsync(int id);
    }

    public sealed class StubTodo
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
    }

    public sealed record StubTodoRequest(int Id) : IRestApiRequest<IStubTodoApi, StubTodo>
    {
        public Task<StubTodo> ExecuteAsync(IStubTodoApi apiClient, CancellationToken cancellationToken) =>
            apiClient.GetTodoAsync(Id);
    }

    private static RestApiRequestHandler<StubTodoRequest, IStubTodoApi, StubTodo> CreateHandler()
    {
        var http = new HttpClient(new StubTodoHandler()) { BaseAddress = new Uri("http://todo-api.invalid") };
        var client = RestService.For<IStubTodoApi>(http);
        return new RestApiRequestHandler<StubTodoRequest, IStubTodoApi, StubTodo>(
            client, NullLogger<RestApiRequestHandler<StubTodoRequest, IStubTodoApi, StubTodo>>.Instance);
    }

    [Fact]
    public async Task Handle_AgainstTheStubEndpoint_ReturnsTheTodoWithoutNetwork()
    {
        var result = await CreateHandler().Handle(new StubTodoRequest(7), CancellationToken.None);

        var todo = BenchmarkResult.Unwrap(result);
        todo.Id.ShouldBe(7);
        todo.Title.ShouldBe("todo 7");
    }

    [Fact]
    public async Task Stub_AnUnknownPath_AnswersNotFound()
    {
        var http = new HttpClient(new StubTodoHandler()) { BaseAddress = new Uri("http://todo-api.invalid") };
        var response = await http.GetAsync("/unknown");

        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.NotFound);
    }

    [Fact]
    public void Unwrap_OnLeft_ThrowsWithTheErrorCodeAndNeverTheMessage()
    {
        Either<EncinaError, int> left = EncinaErrors.Create("test.code", "secret-detail-message");

        var ex = Should.Throw<InvalidOperationException>(() => BenchmarkResult.Unwrap(left));

        ex.Message.ShouldContain("test.code");
        ex.Message.ShouldNotContain("secret-detail-message");
    }

    [Fact]
    public void Unwrap_OnRight_ReturnsTheValue()
    {
        Either<EncinaError, int> right = 42;

        BenchmarkResult.Unwrap(right).ShouldBe(42);
    }
}
