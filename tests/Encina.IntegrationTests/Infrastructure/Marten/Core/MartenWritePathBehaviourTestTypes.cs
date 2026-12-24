using Marten;

namespace Encina.IntegrationTests.Infrastructure.Marten.Core;

/// <summary>Event used by <see cref="MartenWritePathBehaviourIntegrationTests"/>.</summary>
public sealed record WritePathNoteAdded(string Text);

/// <summary>Document that is not multi-tenanted.</summary>
public sealed class WritePathSharedNote
{
    public Guid Id { get; set; }

    public string Text { get; set; } = string.Empty;
}

/// <summary>Document mapped as multi-tenanted by the stores that need it.</summary>
public sealed class WritePathTenantNote
{
    public Guid Id { get; set; }

    public string Text { get; set; } = string.Empty;
}

/// <summary>
/// Runs an action in <c>BeforeSaveChangesAsync</c>, before the session's <c>SaveChangesAsync</c> commits, so a
/// test can order the writes of two sessions.
/// </summary>
internal sealed class BeforeSaveListener(Func<CancellationToken, Task> beforeSave) : DocumentSessionListenerBase
{
    public override Task BeforeSaveChangesAsync(IDocumentSession session, CancellationToken token) =>
        beforeSave(token);
}

/// <summary>
/// Releases its participants only once all of them have arrived.
/// </summary>
internal sealed class Rendezvous(int participants)
{
    private readonly TaskCompletionSource _allArrived = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _remaining = participants;

    public Task ArriveAsync(CancellationToken ct)
    {
        if (Interlocked.Decrement(ref _remaining) == 0)
        {
            _allArrived.SetResult();
        }

        // The deadline only turns a participant that never arrives into a failure instead of a hang.
        return _allArrived.Task.WaitAsync(TimeSpan.FromSeconds(30), ct);
    }
}
