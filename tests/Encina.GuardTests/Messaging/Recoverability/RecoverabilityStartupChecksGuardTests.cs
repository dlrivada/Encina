using Encina.Messaging.Recoverability;

namespace Encina.GuardTests.Messaging.Recoverability;

/// <summary>
/// Guard clause tests for the internal startup checks of Recoverability (ADR-050):
/// <see cref="DelayedRetryStartupCheck"/>, <see cref="RecoverabilityRegistrationCheck"/> and
/// <see cref="RecoverabilityDescriptorSnapshot"/>.
/// </summary>
public sealed class RecoverabilityStartupChecksGuardTests
{
    #region DelayedRetryStartupCheck

    private static DelayedRetryStartupCheck NewDelayedRetryCheck(RecoverabilityOptions? options = null)
        => new(
            Options.Create(options ?? new RecoverabilityOptions()),
            Substitute.For<IServiceProviderIsService>(),
            NullLogger<DelayedRetryStartupCheck>.Instance);

    [Fact]
    public void DelayedRetryStartupCheck_NullOptions_Throws()
    {
        var act = () => new DelayedRetryStartupCheck(
            null!, Substitute.For<IServiceProviderIsService>(), NullLogger<DelayedRetryStartupCheck>.Instance);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void DelayedRetryStartupCheck_NullServiceProviderIsService_Throws()
    {
        var act = () => new DelayedRetryStartupCheck(
            Options.Create(new RecoverabilityOptions()), null!, NullLogger<DelayedRetryStartupCheck>.Instance);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("serviceProviderIsService");
    }

    [Fact]
    public void DelayedRetryStartupCheck_NullLogger_Throws()
    {
        var act = () => new DelayedRetryStartupCheck(
            Options.Create(new RecoverabilityOptions()), Substitute.For<IServiceProviderIsService>(), null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    [Fact]
    public async Task DelayedRetryStartupCheck_DelayedRetriesOff_StartsAndStopsWithoutAsking()
    {
        var check = NewDelayedRetryCheck(new RecoverabilityOptions { EnableDelayedRetries = false });

        await check.StartAsync(CancellationToken.None);
        await check.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task DelayedRetryStartupCheck_DelayedRetriesOnWithoutTheStore_FailsTheStart()
    {
        var check = NewDelayedRetryCheck(new RecoverabilityOptions { EnableDelayedRetries = true });

        var thrown = await Should.ThrowAsync<InvalidOperationException>(() => check.StartAsync(CancellationToken.None));

        thrown.Message.ShouldContain(nameof(IDelayedRetryStore));
    }

    [Fact]
    public void DelayedRetryStartupCheck_DescribeMissing_NamesEveryMissingService()
    {
        DelayedRetryStartupCheck.DescribeMissing(true, true, true).ShouldBeNull();
        DelayedRetryStartupCheck.DescribeMissing(false, false, false)
            .ShouldBe($"{nameof(IDelayedRetryStore)} and {nameof(IDelayedRetryMessageFactory)} and {nameof(IEncina)}");
    }

    [Fact]
    public void DelayedRetryStartupCheck_BuildMessage_HintsAtIEncinaOnlyWhenItIsMissing()
    {
        DelayedRetryStartupCheck.BuildMessage(nameof(IEncina)).ShouldContain("AddEncina()");
        DelayedRetryStartupCheck.BuildMessage(nameof(IDelayedRetryStore)).ShouldNotContain("AddEncina()");
    }

    #endregion

    #region RecoverabilityRegistrationCheck and snapshot

    [Fact]
    public void RecoverabilityRegistrationCheck_NullSnapshot_Throws()
    {
        var act = () => new RecoverabilityRegistrationCheck(null!, NullLogger<RecoverabilityRegistrationCheck>.Instance);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("snapshot");
    }

    [Fact]
    public void RecoverabilityRegistrationCheck_NullLogger_Throws()
    {
        var act = () => new RecoverabilityRegistrationCheck(new RecoverabilityDescriptorSnapshot(new ServiceCollection()), null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    [Fact]
    public async Task RecoverabilityRegistrationCheck_CleanCollection_StartsAndStops()
    {
        var check = new RecoverabilityRegistrationCheck(
            new RecoverabilityDescriptorSnapshot(new ServiceCollection()),
            NullLogger<RecoverabilityRegistrationCheck>.Instance);

        await check.StartAsync(CancellationToken.None);
        await check.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task RecoverabilityRegistrationCheck_OptionsInstanceInTheCollection_FailsTheStart()
    {
        var services = new ServiceCollection();
        services.AddSingleton(new RecoverabilityOptions());
        var check = new RecoverabilityRegistrationCheck(
            new RecoverabilityDescriptorSnapshot(services),
            NullLogger<RecoverabilityRegistrationCheck>.Instance);

        var thrown = await Should.ThrowAsync<InvalidOperationException>(() => check.StartAsync(CancellationToken.None));

        thrown.Message.ShouldContain("RecoverabilityOptions");
    }

    [Fact]
    public void RecoverabilityDescriptorSnapshot_DescribeDuplicate_ReadsTheLiveCollection()
    {
        var services = new ServiceCollection();
        var snapshot = new RecoverabilityDescriptorSnapshot(services);

        snapshot.DescribeDuplicate().ShouldBeNull();

        services.AddSingleton(new RecoverabilityOptions());

        snapshot.DescribeDuplicate().ShouldNotBeNull();
    }

    [Fact]
    public void RecoverabilityRegistrationCheck_DescribeDuplicate_NullServices_Throws()
    {
        var act = () => RecoverabilityRegistrationCheck.DescribeDuplicate(null!, pending: 0);

        Should.Throw<ArgumentNullException>(act);
    }

    [Fact]
    public void RecoverabilityRegistrationCheck_ThrowIfAlreadyRegistered_EmptyCollection_DoesNotThrow()
    {
        Should.NotThrow(() => RecoverabilityRegistrationCheck.ThrowIfAlreadyRegistered(new ServiceCollection()));
    }

    [Fact]
    public void RecoverabilityRegistrationCheck_ThrowIfAlreadyRegistered_NullServices_Throws()
    {
        var act = () => RecoverabilityRegistrationCheck.ThrowIfAlreadyRegistered(null!);

        Should.Throw<ArgumentNullException>(act);
    }

    #endregion
}
