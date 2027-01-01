using Encina.Caching;
using Encina.Compliance.GDPR;
using Encina.Compliance.LawfulBasis.Abstractions;
using Encina.Compliance.LawfulBasis.Aggregates;
using Encina.Compliance.LawfulBasis.Errors;
using Encina.Compliance.LawfulBasis.Events;
using Encina.Compliance.LawfulBasis.ReadModels;
using Encina.Compliance.LawfulBasis.Services;
using Encina.Marten;
using Encina.Marten.Projections;

using LanguageExt;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using static LanguageExt.Prelude;

using GDPRLawfulBasis = Encina.Compliance.GDPR.LawfulBasis;

namespace Encina.ContractTests.Compliance.LawfulBasis;

/// <summary>
/// Contract tests of <see cref="ILawfulBasisService"/>: every member of the real
/// <see cref="DefaultLawfulBasisService"/> runs against NSubstitute substitutes of the aggregate
/// repositories, the read model repositories and the cache.
/// </summary>
[Trait("Category", "Contract")]
public class ILawfulBasisServiceContractTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 3, 15, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

    private sealed record Command(bool IsLia, bool LoadsAggregate, Func<Rig, Task<Either<EncinaError, Unit>>> Run);

    private static readonly Dictionary<string, Command> Commands = new()
    {
        [nameof(ILawfulBasisService.RegisterAsync)] = new(false, false, async r =>
            (await r.Sut.RegisterAsync(r.NewId, "App.NewRequest", GDPRLawfulBasis.Contract,
                "Orders", null, null, "contract-1")).Map(_ => Unit.Default)),
        [nameof(ILawfulBasisService.ChangeBasisAsync)] = new(false, true, r =>
            r.Sut.ChangeBasisAsync(r.Registration.Id, GDPRLawfulBasis.Consent, null, null, null, null).AsTask()),
        [nameof(ILawfulBasisService.RevokeAsync)] = new(false, true, r =>
            r.Sut.RevokeAsync(r.Registration.Id, "no longer needed").AsTask()),
        [nameof(ILawfulBasisService.CreateLIAAsync)] = new(true, false, async r =>
            (await r.Sut.CreateLIAAsync(
                r.NewId, "LIA-NEW", "Fraud", "Purpose", "Interest", "Benefits", "Consequences", "Necessary",
                ["none"], "Minimal", "Contact data", "Expected", "Low", ["encryption"], "dpo@example.com", true))
                .Map(_ => Unit.Default)),
        [nameof(ILawfulBasisService.ApproveLIAAsync)] = new(true, true, r =>
            r.Sut.ApproveLIAAsync(r.Lia.Id, "Interest prevails", "dpo@example.com").AsTask()),
        [nameof(ILawfulBasisService.RejectLIAAsync)] = new(true, true, r =>
            r.Sut.RejectLIAAsync(r.Lia.Id, "Rights prevail", "dpo@example.com").AsTask()),
        [nameof(ILawfulBasisService.ScheduleLIAReviewAsync)] = new(true, true, r =>
        {
            r.Lia.Approve("Interest prevails", "dpo@example.com", FixedNow);
            return r.Sut.ScheduleLIAReviewAsync(r.Lia.Id, FixedNow.AddDays(30), "dpo@example.com").AsTask();
        }),
    };

    public static IEnumerable<object[]> AllCommands => Commands.Keys.Select(k => new object[] { k });

    public static IEnumerable<object[]> LoadingCommands =>
        Commands.Where(c => c.Value.LoadsAggregate).Select(c => new object[] { c.Key });

    // ------------------------------------------------------------------
    // Commands
    // ------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(AllCommands))]
    public async Task Command_Succeeds_PersistsAggregateOnce(string name)
    {
        var rig = new Rig();
        var command = Commands[name];

        var result = await command.Run(rig);

        result.IsRight.ShouldBeTrue();
        var saved = command.LoadsAggregate ? 1 : 0;
        var created = command.LoadsAggregate ? 0 : 1;
        if (command.IsLia)
        {
            await rig.Lias.Received(created).CreateAsync(Arg.Any<LIAAggregate>(), Arg.Any<CancellationToken>());
            await rig.Lias.Received(saved).SaveAsync(Arg.Any<LIAAggregate>(), Arg.Any<CancellationToken>());
            await rig.Registrations.DidNotReceiveWithAnyArgs().SaveAsync(default!, default);
        }
        else
        {
            await rig.Registrations.Received(created).CreateAsync(Arg.Any<LawfulBasisAggregate>(), Arg.Any<CancellationToken>());
            await rig.Registrations.Received(saved).SaveAsync(Arg.Any<LawfulBasisAggregate>(), Arg.Any<CancellationToken>());
            await rig.Lias.DidNotReceiveWithAnyArgs().SaveAsync(default!, default);
        }
    }

    [Theory]
    [MemberData(nameof(AllCommands))]
    public async Task Command_Succeeds_InvalidatesCachedEntries(string name)
    {
        var rig = new Rig();
        var command = Commands[name];

        (await command.Run(rig)).IsRight.ShouldBeTrue();

        var keys = rig.ExpectedCacheKeys(command);
        await rig.Cache.ReceivedWithAnyArgs(keys.Length).RemoveAsync(default!, default);
        foreach (var key in keys)
        {
            await rig.Cache.Received(1).RemoveAsync(key, Arg.Any<CancellationToken>());
        }
    }

    [Theory]
    [MemberData(nameof(LoadingCommands))]
    public async Task Command_SaveThrows_ReturnsStoreError(string name)
    {
        var rig = new Rig();
        rig.ThrowOnSave();

        var result = await Commands[name].Run(rig);

        ShouldFailWith(result, LawfulBasisErrors.StoreErrorCode);
    }

    [Theory]
    [MemberData(nameof(AllCommands))]
    public async Task Command_RepositoryReturnsLeft_ReachesCaller(string name)
    {
        var rig = new Rig();
        var failure = EncinaError.New("write failed");
        rig.FailWrites(failure);

        var result = await Commands[name].Run(rig);

        ShouldFailWith(result, failure.GetCode().IfNone(string.Empty));
        ((EncinaError)result).Message.ShouldBe(failure.Message);
        await rig.Cache.DidNotReceiveWithAnyArgs().RemoveAsync(default!, default);
    }

    [Theory]
    [MemberData(nameof(LoadingCommands))]
    public async Task Command_AggregateMissing_ReturnsNotFoundAndSavesNothing(string name)
    {
        var rig = new Rig();
        rig.FailLoads(AggregateNotFound());
        var command = Commands[name];

        var result = await command.Run(rig);

        ShouldFailWith(result, command.IsLia ? LawfulBasisErrors.LIANotFoundCode : LawfulBasisErrors.RegistrationNotFoundCode);
        await rig.Registrations.DidNotReceiveWithAnyArgs().SaveAsync(default!, default);
        await rig.Lias.DidNotReceiveWithAnyArgs().SaveAsync(default!, default);
    }

    [Theory]
    [MemberData(nameof(AllCommands))]
    public async Task Command_StoreThrows_ReturnsStoreError(string name)
    {
        var rig = new Rig();
        rig.ThrowOnStore();

        var result = await Commands[name].Run(rig);

        ShouldFailWith(result, LawfulBasisErrors.StoreErrorCode);
    }

    [Fact]
    public async Task Register_Succeeds_ReturnsRegistrationIdAndStampsClockTime()
    {
        var rig = new Rig();
        var id = Guid.NewGuid();
        LawfulBasisAggregate? created = null;
        rig.Registrations.CreateAsync(Arg.Do<LawfulBasisAggregate>(a => created = a), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        var result = await rig.Sut.RegisterAsync(id, "App.CreateOrder", GDPRLawfulBasis.Contract, null, null, null, "c-1");

        ((Guid)result).ShouldBe(id);
        created.ShouldNotBeNull();
        created.Id.ShouldBe(id);
        created.RequestTypeName.ShouldBe("App.CreateOrder");
        created.Basis.ShouldBe(GDPRLawfulBasis.Contract);
        created.ContractReference.ShouldBe("c-1");
        created.UncommittedEvents.OfType<LawfulBasisRegistered>().ShouldHaveSingleItem().RegisteredAtUtc.ShouldBe(FixedNow);
    }

    [Fact]
    public async Task Register_BlankRequestType_ReturnsInvalidParameterWithoutStoring()
    {
        var rig = new Rig();

        var result = await rig.Sut.RegisterAsync(Guid.NewGuid(), " ", GDPRLawfulBasis.Contract, null, null, null, null);

        ShouldFailWith(result, LawfulBasisErrors.InvalidParameterCode);
        await rig.Registrations.DidNotReceiveWithAnyArgs().CreateAsync(default!, default);
    }

    [Fact]
    public async Task ChangeBasis_Succeeds_ChangesTheLoadedAggregate()
    {
        var rig = new Rig();

        await rig.Sut.ChangeBasisAsync(rig.Registration.Id, GDPRLawfulBasis.Consent, "New purpose", null, null, null);

        rig.Registration.Basis.ShouldBe(GDPRLawfulBasis.Consent);
        rig.Registration.Purpose.ShouldBe("New purpose");
        await rig.Registrations.Received(1).SaveAsync(rig.Registration, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Revoke_Succeeds_RevokesTheLoadedAggregate()
    {
        var rig = new Rig();

        await rig.Sut.RevokeAsync(rig.Registration.Id, "no longer needed");

        rig.Registration.IsRevoked.ShouldBeTrue();
        rig.Registration.RevocationReason.ShouldBe("no longer needed");
    }

    [Fact]
    public async Task ChangeBasisAndRevoke_RevokedRegistration_ReturnAlreadyRevoked()
    {
        var rig = new Rig();
        rig.Registration.Revoke("done", FixedNow);

        var change = await rig.Sut.ChangeBasisAsync(rig.Registration.Id, GDPRLawfulBasis.Consent, null, null, null, null);
        var revoke = await rig.Sut.RevokeAsync(rig.Registration.Id, "again");

        ShouldFailWith(change, LawfulBasisErrors.RegistrationAlreadyRevokedCode);
        ShouldFailWith(revoke, LawfulBasisErrors.RegistrationAlreadyRevokedCode);
        await rig.Registrations.DidNotReceiveWithAnyArgs().SaveAsync(default!, default);
    }

    [Fact]
    public async Task Revoke_BlankReason_ReturnsInvalidParameterWithoutSaving()
    {
        var rig = new Rig();

        var result = await rig.Sut.RevokeAsync(rig.Registration.Id, " ");

        ShouldFailWith(result, LawfulBasisErrors.InvalidParameterCode);
        await rig.Registrations.DidNotReceiveWithAnyArgs().SaveAsync(default!, default);
    }

    [Fact]
    public async Task CreateLIA_BlankReference_ReturnsInvalidParameterWithoutStoring()
    {
        var rig = new Rig();

        var result = await rig.Sut.CreateLIAAsync(
            Guid.NewGuid(), " ", "Fraud", "Purpose", "Interest", "Benefits", "Consequences", "Necessary",
            [], "Minimal", "Contact data", "Expected", "Low", [], "dpo@example.com", false);

        ShouldFailWith(result, LawfulBasisErrors.InvalidParameterCode);
        await rig.Lias.DidNotReceiveWithAnyArgs().CreateAsync(default!, default);
    }

    [Fact]
    public async Task ApproveLIA_Succeeds_ApprovesTheLoadedAssessment()
    {
        var rig = new Rig();

        await rig.Sut.ApproveLIAAsync(rig.Lia.Id, "Interest prevails", "dpo@example.com");

        rig.Lia.Outcome.ShouldBe(LIAOutcome.Approved);
        rig.Lia.Conclusion.ShouldBe("Interest prevails");
    }

    [Fact]
    public async Task RejectLIA_Succeeds_RejectsTheLoadedAssessment()
    {
        var rig = new Rig();

        await rig.Sut.RejectLIAAsync(rig.Lia.Id, "Rights prevail", "dpo@example.com");

        rig.Lia.Outcome.ShouldBe(LIAOutcome.Rejected);
    }

    [Fact]
    public async Task ScheduleLIAReview_Succeeds_SetsTheNextReviewDate()
    {
        var rig = new Rig();
        rig.Lia.Approve("Done", "dpo@example.com", FixedNow);
        var next = FixedNow.AddDays(30);

        await rig.Sut.ScheduleLIAReviewAsync(rig.Lia.Id, next, "dpo@example.com");

        rig.Lia.NextReviewAtUtc.ShouldBe(next);
    }

    [Fact]
    public async Task LIADecisions_AlreadyDecided_ReturnAlreadyDecided()
    {
        var rig = new Rig();
        rig.Lia.Approve("Done", "dpo@example.com", FixedNow);

        var approve = await rig.Sut.ApproveLIAAsync(rig.Lia.Id, "again", "dpo@example.com");
        var reject = await rig.Sut.RejectLIAAsync(rig.Lia.Id, "again", "dpo@example.com");

        ShouldFailWith(approve, LawfulBasisErrors.LIAAlreadyDecidedCode);
        ShouldFailWith(reject, LawfulBasisErrors.LIAAlreadyDecidedCode);
        await rig.Lias.DidNotReceiveWithAnyArgs().SaveAsync(default!, default);
    }

    [Fact]
    public async Task LIACommands_BlankConclusion_ReturnInvalidParameter()
    {
        var rig = new Rig();

        var approve = await rig.Sut.ApproveLIAAsync(rig.Lia.Id, " ", "dpo@example.com");
        var reject = await rig.Sut.RejectLIAAsync(rig.Lia.Id, " ", "dpo@example.com");
        rig.Lia.Approve("Done", "dpo@example.com", FixedNow);
        var schedule = await rig.Sut.ScheduleLIAReviewAsync(rig.Lia.Id, FixedNow.AddDays(1), " ");

        ShouldFailWith(approve, LawfulBasisErrors.InvalidParameterCode);
        ShouldFailWith(reject, LawfulBasisErrors.InvalidParameterCode);
        ShouldFailWith(schedule, LawfulBasisErrors.InvalidParameterCode);
    }

    [Fact]
    public async Task ScheduleLIAReview_AssessmentNotApproved_ReturnsInvalidStateTransition()
    {
        var rig = new Rig();

        var result = await rig.Sut.ScheduleLIAReviewAsync(rig.Lia.Id, FixedNow.AddDays(1), "dpo@example.com");

        ShouldFailWith(result, LawfulBasisErrors.InvalidStateTransitionCode);
    }

    // ------------------------------------------------------------------
    // Queries: registrations
    // ------------------------------------------------------------------

    [Fact]
    public async Task GetRegistration_CacheHit_ReturnsCachedModelWithoutStore()
    {
        var rig = new Rig();
        var model = new LawfulBasisReadModel { Id = Guid.NewGuid() };
        rig.Cache.GetAsync<LawfulBasisReadModel>($"lb:reg:{model.Id}", Arg.Any<CancellationToken>()).Returns(model);

        var result = await rig.Sut.GetRegistrationAsync(model.Id);

        ((LawfulBasisReadModel)result).ShouldBeSameAs(model);
        await rig.RegistrationModels.DidNotReceiveWithAnyArgs().GetByIdAsync(default, default);
    }

    [Fact]
    public async Task GetRegistration_CacheMiss_ReadsStoreAndCachesModel()
    {
        var rig = new Rig();
        var model = new LawfulBasisReadModel { Id = Guid.NewGuid() };
        rig.RegistrationModels.GetByIdAsync(model.Id, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, LawfulBasisReadModel>(model));

        var result = await rig.Sut.GetRegistrationAsync(model.Id);

        ((LawfulBasisReadModel)result).ShouldBeSameAs(model);
        await rig.Cache.Received(1).SetAsync($"lb:reg:{model.Id}", model, CacheTtl, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetRegistration_Missing_ReturnsNotFound()
    {
        var rig = new Rig();
        rig.RegistrationModels.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, LawfulBasisReadModel>(ReadModelNotFound()));

        var result = await rig.Sut.GetRegistrationAsync(Guid.NewGuid());

        ShouldFailWith(result, LawfulBasisErrors.RegistrationNotFoundCode);
    }

    [Fact]
    public async Task GetRegistration_StoreThrows_ReturnsStoreError()
    {
        var rig = new Rig();
        rig.Cache.GetAsync<LawfulBasisReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns<LawfulBasisReadModel?>(_ => throw new TimeoutException("cache"));

        ShouldFailWith(await rig.Sut.GetRegistrationAsync(Guid.NewGuid()), LawfulBasisErrors.StoreErrorCode);
    }

    [Fact]
    public async Task GetRegistrationByRequestType_CacheHit_ReturnsSome()
    {
        var rig = new Rig();
        var model = new LawfulBasisReadModel { RequestTypeName = "App.T" };
        rig.Cache.GetAsync<LawfulBasisReadModel>("lb:reg:type:App.T", Arg.Any<CancellationToken>()).Returns(model);

        var result = await rig.Sut.GetRegistrationByRequestTypeAsync("App.T");

        ShouldBeSome(result).ShouldBeSameAs(model);
        await rig.RegistrationModels.DidNotReceiveWithAnyArgs().QueryAsync(default!, default);
    }

    [Fact]
    public async Task GetRegistrationByRequestType_StoreHit_ReturnsFirstMatchAndCachesIt()
    {
        var rig = new Rig();
        var model = new LawfulBasisReadModel { RequestTypeName = "App.T" };
        rig.GivenRegistrationQuery(
        [
            new LawfulBasisReadModel { RequestTypeName = "App.T", IsRevoked = true },
            new LawfulBasisReadModel { RequestTypeName = "App.Other" },
            model,
        ]);

        var result = await rig.Sut.GetRegistrationByRequestTypeAsync("App.T");

        ShouldBeSome(result).ShouldBeSameAs(model);
        await rig.Cache.Received(1).SetAsync("lb:reg:type:App.T", model, CacheTtl, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetRegistrationByRequestType_Miss_ReturnsNone()
    {
        var rig = new Rig();
        rig.GivenRegistrationQuery(
        [
            new LawfulBasisReadModel { RequestTypeName = "App.T", IsRevoked = true },
            new LawfulBasisReadModel { RequestTypeName = "App.Other" },
        ]);

        var result = await rig.Sut.GetRegistrationByRequestTypeAsync("App.T");

        result.IsRight.ShouldBeTrue();
        ((Option<LawfulBasisReadModel>)result).IsNone.ShouldBeTrue();
    }

    [Fact]
    public async Task GetRegistrationQueries_StoreReturnsLeft_ReachCaller()
    {
        var rig = new Rig();
        var failure = EncinaError.New("query failed");
        rig.RegistrationModels.QueryAsync(Arg.Any<Func<IQueryable<LawfulBasisReadModel>, IQueryable<LawfulBasisReadModel>>>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, IReadOnlyList<LawfulBasisReadModel>>(failure));

        var byType = await rig.Sut.GetRegistrationByRequestTypeAsync("App.T");
        var all = await rig.Sut.GetAllRegistrationsAsync();

        ((EncinaError)byType).Message.ShouldBe(failure.Message);
        ((EncinaError)all).Message.ShouldBe(failure.Message);
    }

    [Fact]
    public async Task GetAllRegistrations_StoreAnswers_ReturnsTheList()
    {
        var rig = new Rig();
        var model = new LawfulBasisReadModel { Id = Guid.NewGuid() };
        rig.GivenRegistrationQuery([new LawfulBasisReadModel { IsRevoked = true }, model]);

        var result = await rig.Sut.GetAllRegistrationsAsync();

        ValueOf(result).ShouldHaveSingleItem().ShouldBeSameAs(model);
    }

    [Fact]
    public async Task RegistrationQueries_StoreThrows_ReturnStoreError()
    {
        var rig = new Rig();
        rig.RegistrationModels.QueryAsync(Arg.Any<Func<IQueryable<LawfulBasisReadModel>, IQueryable<LawfulBasisReadModel>>>(), Arg.Any<CancellationToken>())
            .Returns<Either<EncinaError, IReadOnlyList<LawfulBasisReadModel>>>(_ => throw new TimeoutException("db"));

        ShouldFailWith(await rig.Sut.GetRegistrationByRequestTypeAsync("App.T"), LawfulBasisErrors.StoreErrorCode);
        ShouldFailWith(await rig.Sut.GetAllRegistrationsAsync(), LawfulBasisErrors.StoreErrorCode);
    }

    // ------------------------------------------------------------------
    // Queries: legitimate interest assessments
    // ------------------------------------------------------------------

    [Fact]
    public async Task GetLIA_CacheHit_ReturnsCachedModelWithoutStore()
    {
        var rig = new Rig();
        var model = new LIAReadModel { Id = Guid.NewGuid() };
        rig.Cache.GetAsync<LIAReadModel>($"lb:lia:{model.Id}", Arg.Any<CancellationToken>()).Returns(model);

        var result = await rig.Sut.GetLIAAsync(model.Id);

        ((LIAReadModel)result).ShouldBeSameAs(model);
        await rig.LiaModels.DidNotReceiveWithAnyArgs().GetByIdAsync(default, default);
    }

    [Fact]
    public async Task GetLIA_CacheMiss_ReadsStoreAndCachesModel()
    {
        var rig = new Rig();
        var model = new LIAReadModel { Id = Guid.NewGuid() };
        rig.LiaModels.GetByIdAsync(model.Id, Arg.Any<CancellationToken>()).Returns(Right<EncinaError, LIAReadModel>(model));

        var result = await rig.Sut.GetLIAAsync(model.Id);

        ((LIAReadModel)result).ShouldBeSameAs(model);
        await rig.Cache.Received(1).SetAsync($"lb:lia:{model.Id}", model, CacheTtl, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetLIA_Missing_ReturnsNotFound()
    {
        var rig = new Rig();
        rig.LiaModels.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, LIAReadModel>(ReadModelNotFound()));

        ShouldFailWith(await rig.Sut.GetLIAAsync(Guid.NewGuid()), LawfulBasisErrors.LIANotFoundCode);
    }

    [Fact]
    public async Task GetLIA_StoreThrows_ReturnsStoreError()
    {
        var rig = new Rig();
        rig.Cache.GetAsync<LIAReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns<LIAReadModel?>(_ => throw new TimeoutException("cache"));

        ShouldFailWith(await rig.Sut.GetLIAAsync(Guid.NewGuid()), LawfulBasisErrors.StoreErrorCode);
    }

    [Fact]
    public async Task GetLIAByReference_CacheHit_ReturnsSome()
    {
        var rig = new Rig();
        var model = new LIAReadModel { Reference = "LIA-1" };
        rig.Cache.GetAsync<LIAReadModel>("lb:lia:ref:LIA-1", Arg.Any<CancellationToken>()).Returns(model);

        var result = await rig.Sut.GetLIAByReferenceAsync("LIA-1");

        ShouldBeSome(result).ShouldBeSameAs(model);
        await rig.LiaModels.DidNotReceiveWithAnyArgs().QueryAsync(default!, default);
    }

    [Fact]
    public async Task GetLIAByReference_StoreHit_ReturnsFirstMatchAndCachesIt()
    {
        var rig = new Rig();
        var model = new LIAReadModel { Reference = "LIA-1" };
        rig.GivenLiaQuery([new LIAReadModel { Reference = "LIA-2" }, model]);

        var result = await rig.Sut.GetLIAByReferenceAsync("LIA-1");

        ShouldBeSome(result).ShouldBeSameAs(model);
        await rig.Cache.Received(1).SetAsync("lb:lia:ref:LIA-1", model, CacheTtl, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetLIAByReference_Miss_ReturnsNone()
    {
        var rig = new Rig();
        rig.GivenLiaQuery([new LIAReadModel { Reference = "LIA-2" }]);

        var result = await rig.Sut.GetLIAByReferenceAsync("LIA-1");

        result.IsRight.ShouldBeTrue();
        ((Option<LIAReadModel>)result).IsNone.ShouldBeTrue();
    }

    [Fact]
    public async Task GetPendingLIAReviews_StoreAnswers_ReturnsTheList()
    {
        var rig = new Rig();
        var model = new LIAReadModel { Outcome = LIAOutcome.RequiresReview };
        rig.GivenLiaQuery([new LIAReadModel { Outcome = LIAOutcome.Approved }, model]);

        var result = await rig.Sut.GetPendingLIAReviewsAsync();

        ValueOf(result).ShouldHaveSingleItem().ShouldBeSameAs(model);
    }

    [Fact]
    public async Task LIAListQueries_StoreReturnsLeft_ReachCaller()
    {
        var rig = new Rig();
        var failure = EncinaError.New("query failed");
        rig.LiaModels.QueryAsync(Arg.Any<Func<IQueryable<LIAReadModel>, IQueryable<LIAReadModel>>>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, IReadOnlyList<LIAReadModel>>(failure));

        var byReference = await rig.Sut.GetLIAByReferenceAsync("LIA-1");
        var pending = await rig.Sut.GetPendingLIAReviewsAsync();

        ((EncinaError)byReference).Message.ShouldBe(failure.Message);
        ((EncinaError)pending).Message.ShouldBe(failure.Message);
    }

    [Fact]
    public async Task LIAListQueries_StoreThrows_ReturnStoreError()
    {
        var rig = new Rig();
        rig.LiaModels.QueryAsync(Arg.Any<Func<IQueryable<LIAReadModel>, IQueryable<LIAReadModel>>>(), Arg.Any<CancellationToken>())
            .Returns<Either<EncinaError, IReadOnlyList<LIAReadModel>>>(_ => throw new TimeoutException("db"));

        ShouldFailWith(await rig.Sut.GetLIAByReferenceAsync("LIA-1"), LawfulBasisErrors.StoreErrorCode);
        ShouldFailWith(await rig.Sut.GetPendingLIAReviewsAsync(), LawfulBasisErrors.StoreErrorCode);
    }

    // ------------------------------------------------------------------
    // HasApprovedLIAAsync: a gate that fails closed
    // ------------------------------------------------------------------

    [Fact]
    public async Task HasApprovedLIA_ApprovedAssessment_ReturnsTrue()
    {
        var rig = new Rig();
        rig.GivenLiaQuery(
        [
            new LIAReadModel { Reference = "LIA-2", Outcome = LIAOutcome.Rejected },
            new LIAReadModel { Reference = "LIA-1", Outcome = LIAOutcome.Approved },
        ]);

        ((bool)await rig.Sut.HasApprovedLIAAsync("LIA-1")).ShouldBeTrue();
    }

    [Fact]
    public async Task HasApprovedLIA_ApprovedAssessmentInCache_ReturnsTrue()
    {
        var rig = new Rig();
        rig.Cache.GetAsync<LIAReadModel>("lb:lia:ref:LIA-1", Arg.Any<CancellationToken>())
            .Returns(new LIAReadModel { Reference = "LIA-1", Outcome = LIAOutcome.Approved });

        ((bool)await rig.Sut.HasApprovedLIAAsync("LIA-1")).ShouldBeTrue();
    }

    [Theory]
    [InlineData(LIAOutcome.Rejected)]
    [InlineData(LIAOutcome.RequiresReview)]
    public async Task HasApprovedLIA_AssessmentNotApproved_ReturnsFalse(LIAOutcome outcome)
    {
        var rig = new Rig();
        rig.GivenLiaQuery(
        [
            new LIAReadModel { Reference = "LIA-2", Outcome = LIAOutcome.Approved },
            new LIAReadModel { Reference = "LIA-1", Outcome = outcome },
        ]);

        ((bool)await rig.Sut.HasApprovedLIAAsync("LIA-1")).ShouldBeFalse();
    }

    [Fact]
    public async Task HasApprovedLIA_UnknownReference_ReturnsFalse()
    {
        var rig = new Rig();
        rig.GivenLiaQuery([new LIAReadModel { Reference = "LIA-2", Outcome = LIAOutcome.Approved }]);

        ((bool)await rig.Sut.HasApprovedLIAAsync("LIA-unknown")).ShouldBeFalse();
    }

    [Fact]
    public async Task HasApprovedLIA_LookupReturnsLeft_NeverAnswersTrue()
    {
        var rig = new Rig();
        var failure = EncinaError.New("lookup failed");
        rig.LiaModels.QueryAsync(Arg.Any<Func<IQueryable<LIAReadModel>, IQueryable<LIAReadModel>>>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, IReadOnlyList<LIAReadModel>>(failure));

        var result = await rig.Sut.HasApprovedLIAAsync("LIA-1");

        result.IsLeft.ShouldBeTrue();
        ((EncinaError)result).Message.ShouldBe(failure.Message);
    }

    [Fact]
    public async Task HasApprovedLIA_LookupThrows_NeverAnswersTrue()
    {
        var rig = new Rig();
        rig.LiaModels.QueryAsync(Arg.Any<Func<IQueryable<LIAReadModel>, IQueryable<LIAReadModel>>>(), Arg.Any<CancellationToken>())
            .Returns<Either<EncinaError, IReadOnlyList<LIAReadModel>>>(_ => throw new TimeoutException("db"));

        ShouldFailWith(await rig.Sut.HasApprovedLIAAsync("LIA-1"), LawfulBasisErrors.StoreErrorCode);
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    // The errors the real Marten repositories return for a missing aggregate and a missing read model.
    private static EncinaError AggregateNotFound() =>
        EncinaErrors.Create(MartenErrorCodes.AggregateNotFound, ErrorCategory.NotFound, "Aggregate was not found.");

    private static EncinaError ReadModelNotFound() =>
        EncinaErrors.Create(ProjectionErrorCodes.ReadModelNotFound, ErrorCategory.NotFound, "Read model was not found.");

    private static void ShouldFailWith<T>(Either<EncinaError, T> result, string code)
    {
        result.IsLeft.ShouldBeTrue();
        ((EncinaError)result).GetCode().IfNone(string.Empty).ShouldBe(code);
    }

    private static T ValueOf<T>(Either<EncinaError, T> result)
    {
        result.IsRight.ShouldBeTrue();
        return result.Match(Right: value => value, Left: _ => throw new InvalidOperationException("Expected Right"));
    }

    private static T ShouldBeSome<T>(Either<EncinaError, Option<T>> result)
        where T : class
    {
        result.IsRight.ShouldBeTrue();
        var option = (Option<T>)result;
        option.IsSome.ShouldBeTrue();
        return option.IfNone(() => throw new InvalidOperationException("Expected Some"));
    }

    private sealed class Rig
    {
        public Rig()
        {
            Registration = LawfulBasisAggregate.Register(
                Guid.NewGuid(), "App.CreateOrder", GDPRLawfulBasis.Contract, null, null, null, "c-1", FixedNow);
            Lia = LIAAggregate.Create(
                Guid.NewGuid(), "LIA-1", "Fraud", "Purpose", "Interest", "Benefits", "Consequences", "Necessary",
                [], "Minimal", "Contact data", "Expected", "Low", [], "dpo@example.com", false, FixedNow);

            Registrations.LoadAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
                .Returns(Right<EncinaError, LawfulBasisAggregate>(Registration));
            Lias.LoadAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
                .Returns(Right<EncinaError, LIAAggregate>(Lia));
            Registrations.CreateAsync(Arg.Any<LawfulBasisAggregate>(), Arg.Any<CancellationToken>())
                .Returns(Right<EncinaError, Unit>(Unit.Default));
            Registrations.SaveAsync(Arg.Any<LawfulBasisAggregate>(), Arg.Any<CancellationToken>())
                .Returns(Right<EncinaError, Unit>(Unit.Default));
            Lias.CreateAsync(Arg.Any<LIAAggregate>(), Arg.Any<CancellationToken>())
                .Returns(Right<EncinaError, Unit>(Unit.Default));
            Lias.SaveAsync(Arg.Any<LIAAggregate>(), Arg.Any<CancellationToken>())
                .Returns(Right<EncinaError, Unit>(Unit.Default));

            Sut = new DefaultLawfulBasisService(
                Registrations, Lias, RegistrationModels, LiaModels, Cache,
                new FakeTimeProvider(FixedNow), NullLogger<DefaultLawfulBasisService>.Instance);
        }

        public IAggregateRepository<LawfulBasisAggregate> Registrations { get; } = Substitute.For<IAggregateRepository<LawfulBasisAggregate>>();

        public IAggregateRepository<LIAAggregate> Lias { get; } = Substitute.For<IAggregateRepository<LIAAggregate>>();

        public IReadModelRepository<LawfulBasisReadModel> RegistrationModels { get; } = Substitute.For<IReadModelRepository<LawfulBasisReadModel>>();

        public IReadModelRepository<LIAReadModel> LiaModels { get; } = Substitute.For<IReadModelRepository<LIAReadModel>>();

        public ICacheProvider Cache { get; } = Substitute.For<ICacheProvider>();

        public LawfulBasisAggregate Registration { get; }

        public LIAAggregate Lia { get; }

        public DefaultLawfulBasisService Sut { get; }

        public Guid NewId { get; } = Guid.NewGuid();

        public string[] ExpectedCacheKeys(Command command)
        {
            if (command.IsLia)
            {
                var (id, reference) = command.LoadsAggregate ? (Lia.Id, "LIA-1") : (NewId, "LIA-NEW");
                return [$"lb:lia:{id}", $"lb:lia:ref:{reference}"];
            }

            var (registrationId, requestType) = command.LoadsAggregate
                ? (Registration.Id, "App.CreateOrder")
                : (NewId, "App.NewRequest");
            return [$"lb:reg:{registrationId}", $"lb:reg:type:{requestType}"];
        }

        public void ThrowOnSave()
        {
            Registrations.SaveAsync(Arg.Any<LawfulBasisAggregate>(), Arg.Any<CancellationToken>())
                .Returns<Either<EncinaError, Unit>>(_ => throw new TimeoutException("db"));
            Lias.SaveAsync(Arg.Any<LIAAggregate>(), Arg.Any<CancellationToken>())
                .Returns<Either<EncinaError, Unit>>(_ => throw new TimeoutException("db"));
        }

        public void FailWrites(EncinaError error)
        {
            Registrations.CreateAsync(Arg.Any<LawfulBasisAggregate>(), Arg.Any<CancellationToken>())
                .Returns(Left<EncinaError, Unit>(error));
            Registrations.SaveAsync(Arg.Any<LawfulBasisAggregate>(), Arg.Any<CancellationToken>())
                .Returns(Left<EncinaError, Unit>(error));
            Lias.CreateAsync(Arg.Any<LIAAggregate>(), Arg.Any<CancellationToken>())
                .Returns(Left<EncinaError, Unit>(error));
            Lias.SaveAsync(Arg.Any<LIAAggregate>(), Arg.Any<CancellationToken>())
                .Returns(Left<EncinaError, Unit>(error));
        }

        public void FailLoads(EncinaError error)
        {
            Registrations.LoadAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
                .Returns(Left<EncinaError, LawfulBasisAggregate>(error));
            Lias.LoadAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
                .Returns(Left<EncinaError, LIAAggregate>(error));
        }

        public void ThrowOnStore()
        {
            Registrations.LoadAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
                .Returns<Either<EncinaError, LawfulBasisAggregate>>(_ => throw new TimeoutException("db"));
            Lias.LoadAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
                .Returns<Either<EncinaError, LIAAggregate>>(_ => throw new TimeoutException("db"));
            Registrations.CreateAsync(Arg.Any<LawfulBasisAggregate>(), Arg.Any<CancellationToken>())
                .Returns<Either<EncinaError, Unit>>(_ => throw new TimeoutException("db"));
            Lias.CreateAsync(Arg.Any<LIAAggregate>(), Arg.Any<CancellationToken>())
                .Returns<Either<EncinaError, Unit>>(_ => throw new TimeoutException("db"));
        }

        public void GivenRegistrationQuery(IReadOnlyList<LawfulBasisReadModel> models) =>
            RegistrationModels.QueryAsync(
                    Arg.Any<Func<IQueryable<LawfulBasisReadModel>, IQueryable<LawfulBasisReadModel>>>(),
                    Arg.Any<CancellationToken>())
                .Returns(call => Right<EncinaError, IReadOnlyList<LawfulBasisReadModel>>(
                    call.Arg<Func<IQueryable<LawfulBasisReadModel>, IQueryable<LawfulBasisReadModel>>>()(models.AsQueryable()).ToList()));

        public void GivenLiaQuery(IReadOnlyList<LIAReadModel> models) =>
            LiaModels.QueryAsync(
                    Arg.Any<Func<IQueryable<LIAReadModel>, IQueryable<LIAReadModel>>>(),
                    Arg.Any<CancellationToken>())
                .Returns(call => Right<EncinaError, IReadOnlyList<LIAReadModel>>(
                    call.Arg<Func<IQueryable<LIAReadModel>, IQueryable<LIAReadModel>>>()(models.AsQueryable()).ToList()));
    }
}
