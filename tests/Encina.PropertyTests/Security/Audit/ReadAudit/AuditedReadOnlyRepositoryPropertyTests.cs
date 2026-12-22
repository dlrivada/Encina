using System.Linq.Expressions;
using Encina.DomainModeling;
using Encina.Security.Audit;
using Encina.Testing.FsCheck;
using Encina.Testing.Identity;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using LanguageExt;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Shouldly;
using AuditPagedResult = global::Encina.Security.Audit.PagedResult<global::Encina.Security.Audit.ReadAuditEntry>;

namespace Encina.PropertyTests.Security.Audit.ReadAudit;

/// <summary>
/// Property-based tests for <see cref="AuditedReadOnlyRepository{TEntity, TId}"/>.
/// The decorator contract: the inner result is returned unchanged, every audited read records one
/// entry, an audit failure never changes or blocks the read, and an unknown caller is audited, not excluded.
/// The inner repository and the store are in-memory fakes whose calls complete synchronously, so the
/// fire-and-forget audit write is deterministic. Sampling is exercised only at the rates 0 and 1.
/// </summary>
public sealed class AuditedReadOnlyRepositoryPropertyTests : PropertyTestBase
{
    private static readonly string?[] UserIds = ["alice", "bob", "carol", "u-42", "svc-user"];
    private static readonly string?[] TenantIds = [null, "acme", "tenant-1", "t-99"];
    private static readonly string?[] CorrelationIds = ["c-1", "trace-abc", "corr-7", "x"];
    private static readonly string?[] Purposes = [null, "Patient care review", "Compliance audit", "Billing"];
    private static readonly string[] MetadataKeys = ["elevation_id", "ticket", "method", "reason", "case"];

    #region Generators

    private static Gen<Scenario> ScenarioGen =>
        from id in ArbMap.Default.GeneratorFor<Guid>()
        from count in Gen.Choose(0, 6)
        from found in Gen.Elements(true, false)
        from page in Gen.Choose(1, 50)
        from size in Gen.Choose(1, 100)
        from user in Gen.Elements(UserIds)
        from tenant in Gen.Elements(TenantIds)
        from corr in Gen.Elements(CorrelationIds)
        from purpose in Gen.Elements(Purposes)
        from keyMask in Gen.Choose(0, (1 << MetadataKeys.Length) - 1)
        from valueSeed in Gen.Choose(0, 1000)
        from ticks in Gen.Choose(0, int.MaxValue)
        select new Scenario(
            id, count, found, page, size, user!, tenant, corr!, purpose, keyMask, valueSeed,
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero).AddSeconds(ticks));

    private static Arbitrary<Scenario> ScenarioArb => Arb.From(ScenarioGen);

    #endregion

    #region P1 — inner result is returned unchanged

    [EncinaProperty]
    public Property EveryReadMethod_ReturnsExactlyTheInnerResult()
    {
        return Prop.ForAll(ScenarioArb, s =>
        {
            var h = new Harness(s, samplingRate: 1.0);
            var sut = h.Create();

            foreach (var call in h.Calls(sut))
            {
                var actual = call.Invoke().GetAwaiter().GetResult();
                if (!Equals(actual, call.Expected))
                {
                    return false;
                }
            }

            return true;
        });
    }

    #endregion

    #region P2 — one entry per read, with the documented content

    [EncinaProperty]
    public Property EveryReadMethod_RecordsExactlyOneEntryWithTheDocumentedContent()
    {
        return Prop.ForAll(ScenarioArb, s =>
        {
            var h = new Harness(s, samplingRate: 1.0);
            var sut = h.Create();
            var calls = h.Calls(sut);

            foreach (var call in calls)
            {
                var before = h.Store.Entries.Count;
                call.Invoke().GetAwaiter().GetResult();

                if (h.Store.Entries.Count != before + 1)
                {
                    return false;
                }

                var entry = h.Store.Entries[^1];
                var ok = entry.EntityType == nameof(AuditedEntity)
                    && entry.EntityId == call.EntityId
                    && entry.EntityCount == call.Count
                    && entry.UserId == s.UserId
                    && entry.TenantId == s.TenantId
                    && entry.CorrelationId == s.CorrelationId
                    && entry.Purpose == s.Purpose
                    && entry.AccessMethod == ReadAccessMethod.Repository
                    && entry.AccessedAtUtc == h.Time.GetUtcNow()
                    && Equals(entry.Metadata["method"], call.Method);
                if (!ok)
                {
                    return false;
                }
            }

            return h.Store.Entries.Count == calls.Count;
        });
    }

    #endregion

    #region P3 — metadata

    [EncinaProperty]
    public Property Metadata_HoldsEveryContextKey_AndMethodIsAlwaysTheDecoratorsOwn()
    {
        return Prop.ForAll(ScenarioArb, s =>
        {
            var h = new Harness(s, samplingRate: 1.0);
            var sut = h.Create();

            foreach (var call in h.Calls(sut))
            {
                call.Invoke().GetAwaiter().GetResult();
                var entry = h.Store.Entries[^1];

                foreach (var (key, value) in h.DeclaredMetadata)
                {
                    if (key == "method")
                    {
                        continue;
                    }

                    if (!entry.Metadata.TryGetValue(key, out var actual) || !Equals(actual, value))
                    {
                        return false;
                    }
                }

                var expectedKeys = h.DeclaredMetadata.Keys.Append("method").Distinct().Count();
                if (entry.Metadata.Count != expectedKeys || !Equals(entry.Metadata["method"], call.Method))
                {
                    return false;
                }
            }

            return true;
        });
    }

    #endregion

    #region P4 — an audit failure never changes the read

    [EncinaProperty]
    public Property FailingStore_NeverChangesTheResult_NorLetsAnExceptionOut()
    {
        var modeGen = Arb.From(Gen.Elements(StoreMode.Throws, StoreMode.ReturnsFaultedTask, StoreMode.ReturnsLeft));

        return Prop.ForAll(ScenarioArb, modeGen, (s, mode) =>
        {
            var h = new Harness(s, samplingRate: 1.0, mode);
            var sut = h.Create();
            var calls = h.Calls(sut);

            foreach (var call in calls)
            {
                object? actual;
                try
                {
                    actual = call.Invoke().GetAwaiter().GetResult();
                }
                catch (Exception)
                {
                    return false;
                }

                if (!Equals(actual, call.Expected))
                {
                    return false;
                }
            }

            // The store was reached once per read; nothing is asserted about its failure reporting.
            return h.Store.CallCount == calls.Count;
        });
    }

    #endregion

    #region P5 — exclusions record nothing

    [EncinaProperty]
    public Property SamplingZero_NeverRecords()
    {
        return Prop.ForAll(ScenarioArb, s =>
        {
            var h = new Harness(s, samplingRate: 0.0);
            var sut = h.Create();
            RunAll(h, sut);
            return h.Store.CallCount == 0;
        });
    }

    [EncinaProperty]
    public Property EntityTypeNotRegistered_NeverRecords()
    {
        return Prop.ForAll(ScenarioArb, s =>
        {
            var h = new Harness(s, samplingRate: null);
            var sut = h.Create();
            RunAll(h, sut);
            return h.Store.CallCount == 0;
        });
    }

    [EncinaProperty]
    public Property AuditingDisabledGlobally_NeverRecords()
    {
        return Prop.ForAll(ScenarioArb, s =>
        {
            var h = new Harness(s, samplingRate: 1.0);
            h.Options.Enabled = false;
            var sut = h.Create();
            RunAll(h, sut);
            return h.Store.CallCount == 0;
        });
    }

    [EncinaProperty]
    public Property ExcludeSystemAccess_WithServiceIdentity_NeverRecords()
    {
        return Prop.ForAll(ScenarioArb, s =>
        {
            var h = new Harness(s, samplingRate: 1.0, identity: TestIdentity.Service("batch-job"));
            h.Options.ExcludeSystemAccess = true;
            var sut = h.Create();
            RunAll(h, sut);
            return h.Store.CallCount == 0;
        });
    }

    [EncinaProperty]
    public Property ExcludeSystemAccess_WithUserOrAnonymousIdentity_StillRecordsEveryRead()
    {
        var anonymousGen = Arb.From(Gen.Elements(true, false));

        return Prop.ForAll(ScenarioArb, anonymousGen, (s, anonymous) =>
        {
            var identity = anonymous ? TestIdentity.Anonymous : TestIdentity.User(s.UserId);
            var h = new Harness(s, samplingRate: 1.0, identity: identity);
            h.Options.ExcludeSystemAccess = true;
            var sut = h.Create();
            var calls = h.Calls(sut);
            RunAll(calls);

            return h.Store.Entries.Count == calls.Count
                && h.Store.Entries.All(e => e.UserId == (anonymous ? null : s.UserId));
        });
    }

    [EncinaProperty]
    public Property ServiceIdentity_WithoutExcludeSystemAccess_StillRecordsEveryRead()
    {
        return Prop.ForAll(ScenarioArb, s =>
        {
            var h = new Harness(s, samplingRate: 1.0, identity: TestIdentity.Service("batch-job"));
            var sut = h.Create();
            var calls = h.Calls(sut);
            RunAll(calls);
            return h.Store.Entries.Count == calls.Count;
        });
    }

    #endregion

    #region P6 — AnyAsync and CountAsync are pass-through

    [EncinaProperty]
    public Property AnyAndCount_ReturnTheInnerValue_AndNeverRecord()
    {
        return Prop.ForAll(ScenarioArb, s =>
        {
            var h = new Harness(s, samplingRate: 1.0);
            var sut = h.Create();

            var spec = new AllSpec();
            Expression<Func<AuditedEntity, bool>> predicate = e => true;

            var ok = sut.AnyAsync(spec).GetAwaiter().GetResult() == s.Found
                && sut.AnyAsync(predicate).GetAwaiter().GetResult() == s.Found
                && sut.CountAsync(spec).GetAwaiter().GetResult() == s.Count
                && sut.CountAsync().GetAwaiter().GetResult() == s.Count;

            return ok && h.Store.CallCount == 0;
        });
    }

    #endregion

    #region P7 — a missing principal or purpose is surfaced, not denied

    [EncinaProperty]
    public Property MissingPrincipalOrPurpose_WithRequirePurpose_StillRecordsOneEntryWithNullFields()
    {
        var anonymousGen = Arb.From(Gen.Elements(true, false));

        return Prop.ForAll(ScenarioArb, anonymousGen, (s, anonymous) =>
        {
            var identity = anonymous ? TestIdentity.Anonymous : TestIdentity.User(s.UserId);
            var h = new Harness(s, samplingRate: 1.0, identity: identity);
            h.Options.RequirePurpose = true;
            var sut = h.Create();

            var result = sut.GetAllAsync().GetAwaiter().GetResult();

            var entry = h.Store.Entries.SingleOrDefault();
            return entry is not null
                && ReferenceEquals(result, h.AllItems)
                && entry.UserId == (anonymous ? null : s.UserId)
                && entry.Purpose == s.Purpose;
        });
    }

    #endregion

    #region P8 — a failing inner read reaches the caller and is not audited

    [EncinaProperty]
    public Property FailingInnerRead_PropagatesTheSameException_AndRecordsNothing()
    {
        var modeGen = Arb.From(Gen.Elements(InnerMode.Throws, InnerMode.ReturnsFaultedTask));

        return Prop.ForAll(ScenarioArb, modeGen, (s, mode) =>
        {
            var h = new Harness(s, samplingRate: 1.0);
            h.Inner.Mode = mode;
            var sut = h.Create();

            foreach (var call in h.Calls(sut))
            {
                Exception? caught = null;
                try
                {
                    call.Invoke().GetAwaiter().GetResult();
                }
                catch (Exception ex)
                {
                    caught = ex;
                }

                if (!ReferenceEquals(caught, h.Inner.Failure))
                {
                    return false;
                }
            }

            return h.Store.CallCount == 0;
        });
    }

    #endregion

    #region Helpers

    // Derived from the generated id so a replayed seed rebuilds the same entities; index 0 is the id itself.
    private static Guid DeriveId(Guid seed, int index)
    {
        var bytes = seed.ToByteArray();
        bytes[15] ^= (byte)index;
        return new Guid(bytes);
    }

    private static void RunAll(Harness h, AuditedReadOnlyRepository<AuditedEntity, Guid> sut) =>
        RunAll(h.Calls(sut));

    private static void RunAll(IReadOnlyList<Call> calls)
    {
        foreach (var call in calls)
        {
            call.Invoke().GetAwaiter().GetResult();
        }
    }

    private sealed record Scenario(
        Guid Id,
        int Count,
        bool Found,
        int Page,
        int Size,
        string UserId,
        string? TenantId,
        string CorrelationId,
        string? Purpose,
        int KeyMask,
        int ValueSeed,
        DateTimeOffset Start);

    private sealed record Call(string Method, string? EntityId, int Count, Func<Task<object?>> Invoke, object? Expected);

    private enum StoreMode
    {
        Records,
        Throws,
        ReturnsFaultedTask,
        ReturnsLeft
    }

    private enum InnerMode
    {
        Answers,
        Throws,
        ReturnsFaultedTask
    }

    private sealed class Harness
    {
        public Harness(
            Scenario scenario,
            double? samplingRate,
            StoreMode mode = StoreMode.Records,
            RequestIdentity? identity = null)
        {
            Scenario = scenario;
            Time = new FakeTimeProvider(scenario.Start);
            Store = new RecordingStore(mode);

            var entities = new List<AuditedEntity>();
            for (var i = 0; i < scenario.Count; i++)
            {
                entities.Add(new AuditedEntity { Id = DeriveId(scenario.Id, i) });
            }

            AllItems = entities.AsReadOnly();
            Inner = new FakeInner(scenario, AllItems);

            RequestContext = Substitute.For<IRequestContext>();
            RequestContext.Identity.Returns(identity ?? TestIdentity.User(scenario.UserId));
            RequestContext.TenantId.Returns(scenario.TenantId);
            RequestContext.CorrelationId.Returns(scenario.CorrelationId);

            AuditContext = new ReadAuditContext();
            if (scenario.Purpose is not null)
            {
                AuditContext.WithPurpose(scenario.Purpose);
            }

            for (var i = 0; i < MetadataKeys.Length; i++)
            {
                if ((scenario.KeyMask & (1 << i)) != 0)
                {
                    var value = $"{MetadataKeys[i]}-{scenario.ValueSeed}";
                    DeclaredMetadata[MetadataKeys[i]] = value;
                    AuditContext.WithMetadata(MetadataKeys[i], value);
                }
            }

            if (samplingRate is not null)
            {
                Options.AuditReadsFor<AuditedEntity>(samplingRate.Value);
            }
        }

        public Scenario Scenario { get; }

        public FakeTimeProvider Time { get; }

        public RecordingStore Store { get; }

        public IReadOnlyList<AuditedEntity> AllItems { get; }

        public FakeInner Inner { get; }

        public IRequestContext RequestContext { get; }

        public ReadAuditContext AuditContext { get; }

        public ReadAuditOptions Options { get; } = new();

        public Dictionary<string, string> DeclaredMetadata { get; } = [];

        public AuditedReadOnlyRepository<AuditedEntity, Guid> Create() =>
            new(
                Inner,
                Store,
                RequestContext,
                AuditContext,
                Options,
                Time,
                NullLogger<AuditedReadOnlyRepository<AuditedEntity, Guid>>.Instance);

        public IReadOnlyList<Call> Calls(AuditedReadOnlyRepository<AuditedEntity, Guid> sut)
        {
            var s = Scenario;
            var spec = new AllSpec();
            Expression<Func<AuditedEntity, bool>> predicate = e => true;
            var idCount = s.Found ? 1 : 0;

            return
            [
                new Call("GetById", s.Id.ToString(), idCount,
                    async () => await sut.GetByIdAsync(s.Id), Inner.ById),
                new Call("GetAll", null, s.Count,
                    async () => await sut.GetAllAsync(), AllItems),
                new Call("Find", null, s.Count,
                    async () => await sut.FindAsync(spec), AllItems),
                new Call("FindByPredicate", null, s.Count,
                    async () => await sut.FindAsync(predicate), AllItems),
                new Call("FindOne", null, idCount,
                    async () => await sut.FindOneAsync(spec), Inner.ById),
                new Call("GetPaged", null, s.Count,
                    async () => await sut.GetPagedAsync(s.Page, s.Size), Inner.Paged),
                new Call("GetPagedWithSpec", null, s.Count,
                    async () => await sut.GetPagedAsync(spec, s.Page, s.Size), Inner.Paged)
            ];
        }
    }

    private sealed class FakeInner : IReadOnlyRepository<AuditedEntity, Guid>
    {
        private readonly Scenario _s;
        private readonly IReadOnlyList<AuditedEntity> _all;

        public FakeInner(Scenario s, IReadOnlyList<AuditedEntity> all)
        {
            _s = s;
            _all = all;
            ById = s.Found
                ? Option<AuditedEntity>.Some(new AuditedEntity { Id = s.Id })
                : Option<AuditedEntity>.None;
            Paged = new global::Encina.DomainModeling.PagedResult<AuditedEntity>(all, s.Page, s.Size, s.Count + s.Size);
        }

        public Option<AuditedEntity> ById { get; }

        public global::Encina.DomainModeling.PagedResult<AuditedEntity> Paged { get; }

        public InnerMode Mode { get; set; }

        public InvalidOperationException Failure { get; } = new("inner failure");

        public Task<Option<AuditedEntity>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Read(ById);

        public Task<IReadOnlyList<AuditedEntity>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Read(_all);

        public Task<IReadOnlyList<AuditedEntity>> FindAsync(
            Specification<AuditedEntity> specification,
            CancellationToken cancellationToken = default) => Read(_all);

        public Task<Option<AuditedEntity>> FindOneAsync(
            Specification<AuditedEntity> specification,
            CancellationToken cancellationToken = default) => Read(ById);

        public Task<IReadOnlyList<AuditedEntity>> FindAsync(
            Expression<Func<AuditedEntity, bool>> predicate,
            CancellationToken cancellationToken = default) => Read(_all);

        public Task<bool> AnyAsync(
            Specification<AuditedEntity> specification,
            CancellationToken cancellationToken = default) => Task.FromResult(_s.Found);

        public Task<bool> AnyAsync(
            Expression<Func<AuditedEntity, bool>> predicate,
            CancellationToken cancellationToken = default) => Task.FromResult(_s.Found);

        public Task<int> CountAsync(
            Specification<AuditedEntity> specification,
            CancellationToken cancellationToken = default) => Task.FromResult(_s.Count);

        public Task<int> CountAsync(CancellationToken cancellationToken = default) => Task.FromResult(_s.Count);

        public Task<global::Encina.DomainModeling.PagedResult<AuditedEntity>> GetPagedAsync(
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default) => Read(Paged);

        public Task<global::Encina.DomainModeling.PagedResult<AuditedEntity>> GetPagedAsync(
            Specification<AuditedEntity> specification,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default) => Read(Paged);

        private Task<T> Read<T>(T value) => Mode switch
        {
            InnerMode.Throws => throw Failure,
            InnerMode.ReturnsFaultedTask => Task.FromException<T>(Failure),
            _ => Task.FromResult(value)
        };
    }

    private sealed class RecordingStore(StoreMode mode) : IReadAuditStore
    {
        public List<ReadAuditEntry> Entries { get; } = [];

        public int CallCount { get; private set; }

        public ValueTask<Either<EncinaError, Unit>> LogReadAsync(
            ReadAuditEntry entry,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            switch (mode)
            {
                case StoreMode.Throws:
                    throw new InvalidOperationException("store failure");
                case StoreMode.ReturnsFaultedTask:
                    return ValueTask.FromException<Either<EncinaError, Unit>>(
                        new InvalidOperationException("store failure"));
                case StoreMode.ReturnsLeft:
                    return ValueTask.FromResult<Either<EncinaError, Unit>>(
                        EncinaErrors.Create("test.store.failure", "store failure"));
                default:
                    Entries.Add(entry);
                    return ValueTask.FromResult<Either<EncinaError, Unit>>(Unit.Default);
            }
        }

        public ValueTask<Either<EncinaError, IReadOnlyList<ReadAuditEntry>>> GetAccessHistoryAsync(
            string entityType,
            string entityId,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public ValueTask<Either<EncinaError, IReadOnlyList<ReadAuditEntry>>> GetUserAccessHistoryAsync(
            string userId,
            DateTimeOffset fromUtc,
            DateTimeOffset toUtc,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public ValueTask<Either<EncinaError, AuditPagedResult>> QueryAsync(
            ReadAuditQuery query,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public ValueTask<Either<EncinaError, int>> PurgeEntriesAsync(
            DateTimeOffset olderThanUtc,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class AllSpec : Specification<AuditedEntity>
    {
        public override Expression<Func<AuditedEntity, bool>> ToExpression() => e => true;
    }

    private sealed class AuditedEntity : IEntity<Guid>, IReadAuditable
    {
        public Guid Id { get; set; }
    }

    #endregion
}
