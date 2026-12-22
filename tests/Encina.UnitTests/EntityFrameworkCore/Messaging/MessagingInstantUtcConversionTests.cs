using Encina.EntityFrameworkCore.Inbox;
using Encina.EntityFrameworkCore.Outbox;
using Encina.EntityFrameworkCore.Sagas;
using Encina.EntityFrameworkCore.Scheduling;
using Encina.UnitTests.Support;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Encina.UnitTests.EntityFrameworkCore.Messaging;

/// <summary>
/// The outbox, inbox, saga and scheduled message configurations persist every instant as UTC (#5403): a
/// <see cref="DateTimeKind.Local"/> instant is converted, a <see cref="DateTimeKind.Utc"/> one is kept and an
/// <see cref="DateTimeKind.Unspecified"/> one is relabelled UTC. Tests that need a non-UTC local zone run under
/// <see cref="ProcessTimeZoneOverride"/>, so a conversion replaced by <c>DateTime.SpecifyKind(v, Utc)</c> fails them.
/// </summary>
[Collection(ProcessTimeZoneIsolation.Name)]
public sealed class MessagingInstantUtcConversionTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public static TheoryData<Type, string> InstantProperties => new()
    {
        { typeof(OutboxMessage), nameof(OutboxMessage.CreatedAtUtc) },
        { typeof(OutboxMessage), nameof(OutboxMessage.ProcessedAtUtc) },
        { typeof(OutboxMessage), nameof(OutboxMessage.NextRetryAtUtc) },
        { typeof(InboxMessage), nameof(InboxMessage.ReceivedAtUtc) },
        { typeof(InboxMessage), nameof(InboxMessage.ProcessedAtUtc) },
        { typeof(InboxMessage), nameof(InboxMessage.NextRetryAtUtc) },
        { typeof(InboxMessage), nameof(InboxMessage.ExpiresAtUtc) },
        { typeof(SagaState), nameof(SagaState.StartedAtUtc) },
        { typeof(SagaState), nameof(SagaState.LastUpdatedAtUtc) },
        { typeof(SagaState), nameof(SagaState.CompletedAtUtc) },
        { typeof(SagaState), nameof(SagaState.TimeoutAtUtc) },
        { typeof(ScheduledMessage), nameof(ScheduledMessage.ScheduledAtUtc) },
        { typeof(ScheduledMessage), nameof(ScheduledMessage.CreatedAtUtc) },
        { typeof(ScheduledMessage), nameof(ScheduledMessage.ProcessedAtUtc) },
        { typeof(ScheduledMessage), nameof(ScheduledMessage.NextRetryAtUtc) },
        { typeof(ScheduledMessage), nameof(ScheduledMessage.LastExecutedAtUtc) },
    };

    public void Dispose() => _connection.Dispose();

    private MessagingContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<MessagingContext>().UseSqlite(_connection).Options;
        return new MessagingContext(options);
    }

    private static IProperty FindProperty(Type entity, string property)
    {
        var options = new DbContextOptionsBuilder<MessagingContext>()
            .UseSqlite("DataSource=:memory:")
            .Options;
        using var context = new MessagingContext(options);
        return context.GetService<IDesignTimeModel>().Model.FindEntityType(entity).ShouldNotBeNull()
            .FindProperty(property).ShouldNotBeNull();
    }

    private async Task<DateTime> ReadRawAsync(string table, string column)
    {
        await using var command = _connection.CreateCommand();
        command.CommandText = $"SELECT \"{column}\" FROM \"{table}\"";
        var raw = (string)(await command.ExecuteScalarAsync())!;
        return DateTime.Parse(raw, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None);
    }

    [Theory]
    [MemberData(nameof(InstantProperties))]
    public void Configure_ConvertsEveryInstantToUtc(Type entity, string property)
    {
        var converter = FindProperty(entity, property).GetValueConverter().ShouldNotBeNull();

        // Under a non-UTC zone, an Unspecified instant that is converted instead of relabelled changes its ticks.
        using var zone = new ProcessTimeZoneOverride();
        var unspecified = new DateTime(2026, 3, 15, 12, 0, 0, DateTimeKind.Unspecified);
        ProcessTimeZoneOverride.SkipWhenLocalIsUtc(unspecified.ToUniversalTime());
        var read = (DateTime)converter.ConvertFromProvider(unspecified)!;
        var written = (DateTime)converter.ConvertToProvider(unspecified)!;

        read.Kind.ShouldBe(DateTimeKind.Utc);
        read.Ticks.ShouldBe(unspecified.Ticks);
        written.Kind.ShouldBe(DateTimeKind.Utc);
        written.Ticks.ShouldBe(unspecified.Ticks);
    }

    [Theory]
    [MemberData(nameof(InstantProperties))]
    public void Configure_ConvertsALocalInstantToItsUtcEquivalentOnWrite(Type entity, string property)
    {
        var converter = FindProperty(entity, property).GetValueConverter().ShouldNotBeNull();
        var local = new DateTime(2026, 3, 15, 12, 0, 0, DateTimeKind.Local);

        using var zone = new ProcessTimeZoneOverride();
        var expected = local.ToUniversalTime();
        ProcessTimeZoneOverride.SkipWhenLocalIsUtc(expected);

        var written = (DateTime)converter.ConvertToProvider(local)!;

        written.Kind.ShouldBe(DateTimeKind.Utc);
        written.ShouldBe(expected);
    }

    [Fact]
    public void Configure_KeepsAUtcInstantUnchangedOnWrite()
    {
        var converter = FindProperty(typeof(OutboxMessage), nameof(OutboxMessage.CreatedAtUtc)).GetValueConverter().ShouldNotBeNull();
        var utc = new DateTime(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);

        using var zone = new ProcessTimeZoneOverride();

        var written = (DateTime)converter.ConvertToProvider(utc)!;

        written.ShouldBe(utc);
        written.Kind.ShouldBe(DateTimeKind.Utc);
    }

    [Fact]
    public async Task SaveChanges_OutboxMessageWithLocalInstants_PersistsTheUtcInstants()
    {
        using var zone = new ProcessTimeZoneOverride();
        var local = new DateTime(2026, 3, 15, 12, 0, 0, DateTimeKind.Local);
        var expected = local.ToUniversalTime();
        ProcessTimeZoneOverride.SkipWhenLocalIsUtc(expected);

        await _connection.OpenAsync(TestContext.Current.CancellationToken);
        await using (var context = CreateContext())
        {
            await context.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
            context.Outbox.Add(new OutboxMessage
            {
                Id = Guid.NewGuid(),
                NotificationType = "T",
                Content = "{}",
                CreatedAtUtc = local,
                ProcessedAtUtc = local,
                NextRetryAtUtc = local
            });
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        (await ReadRawAsync("OutboxMessages", "CreatedAtUtc")).ShouldBe(expected);
        (await ReadRawAsync("OutboxMessages", "ProcessedAtUtc")).ShouldBe(expected);
        (await ReadRawAsync("OutboxMessages", "NextRetryAtUtc")).ShouldBe(expected);
    }

    [Fact]
    public async Task SaveChanges_SagaAndScheduledMessageWithLocalInstants_PersistTheUtcInstants()
    {
        using var zone = new ProcessTimeZoneOverride();
        var local = new DateTime(2026, 3, 15, 12, 0, 0, DateTimeKind.Local);
        var expected = local.ToUniversalTime();
        ProcessTimeZoneOverride.SkipWhenLocalIsUtc(expected);

        await _connection.OpenAsync(TestContext.Current.CancellationToken);
        await using (var context = CreateContext())
        {
            await context.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
            context.Sagas.Add(new SagaState
            {
                SagaId = Guid.NewGuid(),
                SagaType = "S",
                Data = "{}",
                Status = SagaStatus.Running,
                StartedAtUtc = local,
                LastUpdatedAtUtc = local,
                TimeoutAtUtc = local
            });
            context.Scheduled.Add(new ScheduledMessage
            {
                Id = Guid.NewGuid(),
                RequestType = "R",
                Content = "{}",
                ScheduledAtUtc = local,
                CreatedAtUtc = local,
                LastExecutedAtUtc = local
            });
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        (await ReadRawAsync("SagaStates", "StartedAtUtc")).ShouldBe(expected);
        (await ReadRawAsync("SagaStates", "TimeoutAtUtc")).ShouldBe(expected);
        (await ReadRawAsync("ScheduledMessages", "ScheduledAtUtc")).ShouldBe(expected);
        (await ReadRawAsync("ScheduledMessages", "LastExecutedAtUtc")).ShouldBe(expected);
    }

    [Fact]
    public async Task ExecuteUpdate_InboxMessageWithALocalInstant_PersistsTheUtcInstant()
    {
        using var zone = new ProcessTimeZoneOverride();
        var local = new DateTime(2026, 3, 15, 12, 0, 0, DateTimeKind.Local);
        var expected = local.ToUniversalTime();
        ProcessTimeZoneOverride.SkipWhenLocalIsUtc(expected);

        await _connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var context = CreateContext();
        await context.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        context.Inbox.Add(new InboxMessage
        {
            MessageId = "m1",
            RequestType = "R",
            ReceivedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(1)
        });
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        await context.Inbox.Where(m => m.MessageId == "m1").ExecuteUpdateAsync(
            s => s.SetProperty(m => m.ProcessedAtUtc, local).SetProperty(m => m.NextRetryAtUtc, (DateTime?)local),
            TestContext.Current.CancellationToken);

        (await ReadRawAsync("InboxMessages", "ProcessedAtUtc")).ShouldBe(expected);
        (await ReadRawAsync("InboxMessages", "NextRetryAtUtc")).ShouldBe(expected);
    }

    private sealed class MessagingContext : DbContext
    {
        public MessagingContext(DbContextOptions<MessagingContext> options) : base(options)
        {
        }

        public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();

        public DbSet<InboxMessage> Inbox => Set<InboxMessage>();

        public DbSet<SagaState> Sagas => Set<SagaState>();

        public DbSet<ScheduledMessage> Scheduled => Set<ScheduledMessage>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
            modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
            modelBuilder.ApplyConfiguration(new SagaStateConfiguration());
            modelBuilder.ApplyConfiguration(new ScheduledMessageConfiguration());
        }
    }
}
