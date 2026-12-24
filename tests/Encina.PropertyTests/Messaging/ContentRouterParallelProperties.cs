using Encina.Messaging.ContentRouter;

using Microsoft.Extensions.Logging.Abstractions;

using static LanguageExt.Prelude;

using Router = Encina.Messaging.ContentRouter.ContentRouter;

namespace Encina.PropertyTests.Messaging;

/// <summary>
/// Parallel routing returns results in priority order whatever order the handlers finish in (#3810).
/// </summary>
public sealed class ContentRouterParallelProperties
{
    [Property(MaxTest = 50)]
    public async Task<bool> ParallelResults_FollowPriorityOrder(PositiveInt size, int seed)
    {
        var count = 2 + (size.Get % 7);
        var releaseOrder = Enumerable.Range(0, count).ToArray();
        new Random(seed).Shuffle(releaseOrder);

        // Inline continuations: each SetResult completes a route before the next release.
        var releases = Enumerable.Range(0, count).Select(_ => new TaskCompletionSource()).ToArray();
        var started = Enumerable.Range(0, count)
            .Select(_ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously))
            .ToArray();
        var builder = ContentRouterBuilder.Create<object, int>();

        async Task<Either<EncinaError, int>> HandleAsync(int index)
        {
            await releases[index].Task.ConfigureAwait(false);
            return Right<EncinaError, int>(index);
        }

        for (var i = 0; i < count; i++)
        {
            var index = i;
            builder.When(_ => true).WithPriority(index).RouteTo((_, _) =>
            {
                var pending = HandleAsync(index);
                started[index].SetResult();
                return new ValueTask<Either<EncinaError, int>>(pending);
            });
        }

        var options = new ContentRouterOptions
        {
            AllowMultipleMatches = true,
            EvaluateInParallel = true,
            MaxDegreeOfParallelism = count
        };
        var router = new Router(options, NullLogger<Router>.Instance);
        var routing = router.RouteAsync(builder.Build(), new object()).AsTask();
        await Task.WhenAll(started.Select(s => s.Task)).WaitAsync(TimeSpan.FromSeconds(30));
        await Task.Run(() =>
        {
            foreach (var index in releaseOrder)
            {
                releases[index].SetResult();
            }
        });

        var result = await routing.WaitAsync(TimeSpan.FromSeconds(30));

        return result.RightAsEnumerable()
            .SelectMany(r => r.RouteResults.Select(x => x.Result))
            .SequenceEqual(Enumerable.Range(0, count));
    }
}
