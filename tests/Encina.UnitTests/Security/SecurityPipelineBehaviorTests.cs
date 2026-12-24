using System.Security.Claims;
using Encina;
using Encina.Security;
using LanguageExt;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Security;

/// <summary>
/// Unit tests for <see cref="SecurityPipelineBehavior{TRequest, TResponse}"/>.
/// </summary>
public class SecurityPipelineBehaviorTests
{
    private readonly ISecurityContextAccessor _accessor;
    private readonly IPermissionEvaluator _permissionEvaluator;
    private readonly IResourceOwnershipEvaluator _ownershipEvaluator;
    private readonly LogSink _logSink = new();
    private IResourceOwnerResolver? _ownerResolver;
    private readonly ILogger<SecurityPipelineBehavior<NoAttributeCommand, Unit>> _logger;

    public SecurityPipelineBehaviorTests()
    {
        _accessor = Substitute.For<ISecurityContextAccessor>();
        _permissionEvaluator = Substitute.For<IPermissionEvaluator>();
        _ownershipEvaluator = new DefaultResourceOwnershipEvaluator();
        _logger = Substitute.For<ILogger<SecurityPipelineBehavior<NoAttributeCommand, Unit>>>();
    }

    // -- No attributes --

    [Fact]
    public async Task Handle_NoAttributes_ShouldPassthrough()
    {
        // Arrange
        var behavior = CreateBehavior<NoAttributeCommand, Unit>();
        var request = new NoAttributeCommand();

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    // -- AllowAnonymous --

    [Fact]
    public async Task Handle_AllowAnonymous_ShouldBypassAllChecks()
    {
        // Arrange
        var behavior = CreateBehavior<AllowAnonymousCommand, Unit>();
        var request = new AllowAnonymousCommand();
        _accessor.SecurityContext.Returns((ISecurityContext?)null);

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    // -- DenyAnonymous --

    [Fact]
    public async Task Handle_DenyAnonymous_Authenticated_ShouldAllow()
    {
        // Arrange
        var behavior = CreateBehavior<DenyAnonymousCommand, Unit>();
        var request = new DenyAnonymousCommand();
        _accessor.SecurityContext.Returns(CreateAuthenticatedContext("user-1"));

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_DenyAnonymous_NotAuthenticated_ShouldReturnUnauthenticatedError()
    {
        // Arrange
        var behavior = CreateBehavior<DenyAnonymousCommand, Unit>();
        var request = new DenyAnonymousCommand();
        _accessor.SecurityContext.Returns(SecurityContext.Anonymous);

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = result.Match(_ => default, e => e);
        error.GetCode().IfNone("").ShouldBe(EncinaErrorCodes.AuthorizationUnauthenticated);
    }

    // -- RequireRole --

    [Fact]
    public async Task Handle_RequireRole_WithMatchingRole_ShouldAllow()
    {
        // Arrange
        var behavior = CreateBehavior<RequireRoleCommand, Unit>();
        var request = new RequireRoleCommand();
        _accessor.SecurityContext.Returns(CreateAuthenticatedContext("user-1", roles: ["Admin"]));

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_RequireRole_WithoutMatchingRole_ShouldReturnInsufficientRoles()
    {
        // Arrange
        var behavior = CreateBehavior<RequireRoleCommand, Unit>();
        var request = new RequireRoleCommand();
        _accessor.SecurityContext.Returns(CreateAuthenticatedContext("user-1", roles: ["Editor"]));

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = result.Match(_ => default, e => e);
        error.GetCode().IfNone("").ShouldBe(EncinaErrorCodes.AuthorizationInsufficientRoles);
    }

    [Fact]
    public async Task Handle_RequireRole_AnyMatching_ShouldAllow()
    {
        // Arrange — RequireRoleCommand requires "Admin" or "Manager"
        var behavior = CreateBehavior<RequireRoleCommand, Unit>();
        var request = new RequireRoleCommand();
        _accessor.SecurityContext.Returns(CreateAuthenticatedContext("user-1", roles: ["Manager"]));

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    // -- RequireAllRoles --

    [Fact]
    public async Task Handle_RequireAllRoles_WithAllRoles_ShouldAllow()
    {
        // Arrange
        var behavior = CreateBehavior<RequireAllRolesCommand, Unit>();
        var request = new RequireAllRolesCommand();
        _accessor.SecurityContext.Returns(CreateAuthenticatedContext("user-1", roles: ["Admin", "Manager"]));

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_RequireAllRoles_WithPartialRoles_ShouldReturnError()
    {
        // Arrange
        var behavior = CreateBehavior<RequireAllRolesCommand, Unit>();
        var request = new RequireAllRolesCommand();
        _accessor.SecurityContext.Returns(CreateAuthenticatedContext("user-1", roles: ["Admin"]));

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = result.Match(_ => default, e => e);
        error.GetCode().IfNone("").ShouldBe(EncinaErrorCodes.AuthorizationInsufficientRoles);
    }

    // -- RequirePermission --

    [Fact]
    public async Task Handle_RequirePermission_WithPermission_ShouldAllow()
    {
        // Arrange
        var behavior = CreateBehavior<RequirePermissionCommand, Unit>();
        var request = new RequirePermissionCommand();
        var ctx = CreateAuthenticatedContext("user-1");
        _accessor.SecurityContext.Returns(ctx);

#pragma warning disable CA2012
        _permissionEvaluator
            .HasAnyPermissionAsync(ctx, Arg.Any<string[]>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<bool>(true));
#pragma warning restore CA2012

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_RequirePermission_WithoutPermission_ShouldReturnError()
    {
        // Arrange
        var behavior = CreateBehavior<RequirePermissionCommand, Unit>();
        var request = new RequirePermissionCommand();
        var ctx = CreateAuthenticatedContext("user-1");
        _accessor.SecurityContext.Returns(ctx);

#pragma warning disable CA2012
        _permissionEvaluator
            .HasAnyPermissionAsync(ctx, Arg.Any<string[]>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<bool>(false));
#pragma warning restore CA2012

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = result.Match(_ => default, e => e);
        error.GetCode().IfNone("").ShouldBe(EncinaErrorCodes.AuthorizationPermissionDenied);
    }

    [Fact]
    public async Task Handle_RequirePermission_RequireAll_ShouldCallHasAllPermissions()
    {
        // Arrange
        var behavior = CreateBehavior<RequireAllPermissionsCommand, Unit>();
        var request = new RequireAllPermissionsCommand();
        var ctx = CreateAuthenticatedContext("user-1");
        _accessor.SecurityContext.Returns(ctx);

#pragma warning disable CA2012
        _permissionEvaluator
            .HasAllPermissionsAsync(ctx, Arg.Any<string[]>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<bool>(true));
#pragma warning restore CA2012

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
#pragma warning disable CA2012
        await _permissionEvaluator.Received(1)
            .HasAllPermissionsAsync(ctx, Arg.Any<string[]>(), Arg.Any<CancellationToken>());
#pragma warning restore CA2012
    }

    // -- RequireClaim --

    [Fact]
    public async Task Handle_RequireClaim_TypeOnly_WithClaimPresent_ShouldAllow()
    {
        // Arrange
        var behavior = CreateBehavior<RequireClaimTypeOnlyCommand, Unit>();
        var request = new RequireClaimTypeOnlyCommand();
        _accessor.SecurityContext.Returns(
            CreateAuthenticatedContext("user-1", claims: [("department", "engineering")]));

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_RequireClaim_TypeAndValue_WithExactMatch_ShouldAllow()
    {
        // Arrange
        var behavior = CreateBehavior<RequireClaimWithValueCommand, Unit>();
        var request = new RequireClaimWithValueCommand();
        _accessor.SecurityContext.Returns(
            CreateAuthenticatedContext("user-1", claims: [("department", "engineering")]));

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_RequireClaim_WithWrongValue_ShouldReturnError()
    {
        // Arrange
        var behavior = CreateBehavior<RequireClaimWithValueCommand, Unit>();
        var request = new RequireClaimWithValueCommand();
        _accessor.SecurityContext.Returns(
            CreateAuthenticatedContext("user-1", claims: [("department", "marketing")]));

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = result.Match(_ => default, e => e);
        error.GetCode().IfNone("").ShouldBe(EncinaErrorCodes.AuthorizationClaimMissing);
    }

    [Fact]
    public async Task Handle_RequireClaim_WithMissingClaim_ShouldReturnError()
    {
        // Arrange
        var behavior = CreateBehavior<RequireClaimTypeOnlyCommand, Unit>();
        var request = new RequireClaimTypeOnlyCommand();
        _accessor.SecurityContext.Returns(CreateAuthenticatedContext("user-1"));

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = result.Match(_ => default, e => e);
        error.GetCode().IfNone("").ShouldBe(EncinaErrorCodes.AuthorizationClaimMissing);
    }

    // -- RequireOwnership --

    [Fact]
    public async Task Handle_RequireOwnership_CorrectOwner_ShouldAllow()
    {
        // Arrange
        var request = new RequireOwnershipCommand { OrderId = "order-1" };
        SetResolver(Right<EncinaError, Option<string>>(Some("user-1")));

        // Act
        var result = await HandleOwnershipAsync(request, "user-1");

        // Assert
        result.IsRight.ShouldBeTrue();
        Calls.ShouldBe([(typeof(RequireOwnershipCommand), (object)"order-1")]);
    }

    [Fact]
    public async Task Handle_RequireOwnership_StoredOwnerDifferentFromCaller_ShouldDeny()
    {
        // Arrange — the stored owner of the resource is someone else
        var request = new RequireOwnershipCommand { OrderId = "order-1" };
        SetResolver(Right<EncinaError, Option<string>>(Some("other-user")));

        // Act
        var result = await HandleOwnershipAsync(request, "user-1");

        // Assert
        AssertConstantDenial(result);
    }

    [Fact]
    public async Task Handle_RequireOwnership_NoResolverRegistered_ShouldDeny()
    {
        _ownerResolver = null;
        var result = await HandleOwnershipAsync(new RequireOwnershipCommand { OrderId = "order-1" }, "user-1");
        AssertConstantDenial(result);
        _logSink.Reasons().ShouldContain("NoResolver");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_RequireOwnership_ResourceIdMissingOrEmpty_ShouldDeny(string? orderId)
    {
        SetResolver(Right<EncinaError, Option<string>>(Some("user-1")));
        var result = await HandleOwnershipAsync(new RequireOwnershipCommand { OrderId = orderId! }, "user-1");
        AssertConstantDenial(result);
        _logSink.Reasons().ShouldContain("ResourceIdMissing");
        Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_RequireOwnership_EmptyGuidResourceId_ShouldDeny()
    {
        SetResolver(Right<EncinaError, Option<string>>(Some("user-1")));
        var result = await HandleOwnershipAsync(new GuidResourceCommand { ResourceId = Guid.Empty }, "user-1");
        AssertConstantDenial(result);
    }

    [Fact]
    public async Task Handle_RequireOwnership_CollectionResourceId_ShouldReachTheResolverWholeEvenWhenEmpty()
    {
        SetResolver(Right<EncinaError, Option<string>>(Some("user-1")));
        var ids = System.Array.Empty<Guid>();

        var result = await HandleOwnershipAsync(new CollectionResourceCommand { Ids = ids }, "user-1");

        result.IsRight.ShouldBeTrue();
        Calls.Count.ShouldBe(1);
        Calls[0].RequestType.ShouldBe(typeof(CollectionResourceCommand));
        ReferenceEquals(Calls[0].ResourceId, ids).ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_RequireOwnership_ResourceIdMemberMissing_ShouldDeny()
    {
        SetResolver(Right<EncinaError, Option<string>>(Some("user-1")));
        var result = await HandleOwnershipAsync(new MissingMemberCommand(), "user-1");
        AssertConstantDenial(result);
        _logSink.Reasons().ShouldContain("ResourceIdMissing");
    }

    [Fact]
    public async Task Handle_RequireOwnership_GuidResourceId_ShouldPassTheValueToTheResolver()
    {
        var id = Guid.NewGuid();
        SetResolver(Right<EncinaError, Option<string>>(Some("user-1")));
        var result = await HandleOwnershipAsync(new GuidResourceCommand { ResourceId = id }, "user-1");
        result.IsRight.ShouldBeTrue();
        Calls.ShouldBe([(typeof(GuidResourceCommand), (object)id)]);
    }

    [Fact]
    public async Task Handle_RequireOwnership_ResolverReturnsLeft_ShouldDenyAndLogOnlyTheCode()
    {
        var failure = EncinaErrors.Create("store.failure", "secret detail that must not be logged");
        SetResolver(Left<EncinaError, Option<string>>(failure));

        var result = await HandleOwnershipAsync(new RequireOwnershipCommand { OrderId = "order-1" }, "user-1");

        AssertConstantDenial(result);
        _logSink.Reasons().ShouldContain("ResolverFailed");
        _logSink.Text().ShouldContain("store.failure");
        _logSink.Text().ShouldNotContain("secret detail");
    }

    [Fact]
    public async Task Handle_RequireOwnership_ResolverThrows_ShouldDenyAndNotLogTheMessage()
    {
        _ownerResolver = new ThrowingResolver(new InvalidOperationException("secret detail that must not be logged"));

        var result = await HandleOwnershipAsync(new RequireOwnershipCommand { OrderId = "order-1" }, "user-1");

        AssertConstantDenial(result);
        _logSink.Reasons().ShouldContain("ResolverThrew");
        _logSink.Text().ShouldNotContain("secret detail");
        _logSink.Exceptions().ShouldAllBe(e => !e.Message.Contains("secret detail", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Handle_RequireOwnership_ResolverReturnsNullOwner_ShouldDeny()
    {
        SetResolver(Right<EncinaError, Option<string>>(None));
        var result = await HandleOwnershipAsync(new RequireOwnershipCommand { OrderId = "order-1" }, "user-1");
        AssertConstantDenial(result);
        _logSink.Reasons().ShouldContain("OwnerMissing");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_RequireOwnership_BlankStoredOwner_ShouldDeny(string owner)
    {
        SetResolver(Right<EncinaError, Option<string>>(Some(owner)));
        var result = await HandleOwnershipAsync(new RequireOwnershipCommand { OrderId = "order-1" }, "user-1");
        AssertConstantDenial(result);
        _logSink.Reasons().ShouldContain("OwnerMissing");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_RequireOwnership_BlankUserId_ShouldDeny(string userId)
    {
        SetResolver(Right<EncinaError, Option<string>>(Some(userId)));
        var result = await HandleOwnershipAsync(new RequireOwnershipCommand { OrderId = "order-1" }, userId);
        AssertConstantDenial(result);
        _logSink.Reasons().ShouldContain("NoUser");
    }

    [Fact]
    public async Task Handle_RequireOwnership_ResourceIdGetterThrows_ShouldDenyAndNotLogTheMessage()
    {
        SetResolver(Right<EncinaError, Option<string>>(Some("user-1")));

        var result = await HandleOwnershipAsync(new ThrowingGetterCommand(), "user-1");

        AssertConstantDenial(result);
        _logSink.Reasons().ShouldContain("ResolverThrew");
        _logSink.Text().ShouldNotContain("secret detail");
        Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_RequireOwnership_AmbiguousResourceIdMember_ShouldDeny()
    {
        SetResolver(Right<EncinaError, Option<string>>(Some("user-1")));

        var result = await HandleOwnershipAsync(new AmbiguousMemberCommand(), "user-1");

        AssertConstantDenial(result);
        _logSink.Reasons().ShouldContain("ResolverThrew");
        Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_RequireOwnership_UnrecognisedRequestType_ShouldDeny()
    {
        // The resolver only knows another request type and answers "not found" for this one.
        _ownerResolver = new KnownTypeResolver(typeof(GuidResourceCommand), "user-1");

        var result = await HandleOwnershipAsync(new RequireOwnershipCommand { OrderId = "order-1" }, "user-1");

        AssertConstantDenial(result);
    }

    [Fact]
    public async Task Handle_RequireOwnership_NoUserId_ShouldDeny()
    {
        SetResolver(Right<EncinaError, Option<string>>(Some("user-1")));
        _accessor.SecurityContext.Returns(SecurityContext.Anonymous);

        var behavior = CreateBehavior<RequireOwnershipCommand, Unit>();
        var result = await behavior.Handle(
            new RequireOwnershipCommand { OrderId = "order-1" }, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        AssertConstantDenial(result);
    }

    [Fact]
    public async Task Handle_RequireOwnership_MemberNamedOwnerId_ShouldBeLookedUpAsAResourceId()
    {
        // The named member is always a resource id: the stored owner decides, not the member's value.
        _ownerResolver = new KnownTypeResolver(typeof(OwnerIdNamedCommand), "someone-else");

        var result = await HandleOwnershipAsync(new OwnerIdNamedCommand { OwnerId = "user-1" }, "user-1");

        AssertConstantDenial(result);
    }

    [Fact]
    public async Task Handle_RequireOwnership_CallerNotAuthenticated_ShouldDenyEvenWhenOwnerMatches()
    {
        SetResolver(Right<EncinaError, Option<string>>(Some("user-1")));
        var unauthenticated = Substitute.For<ISecurityContext>();
        unauthenticated.IsAuthenticated.Returns(false);
        unauthenticated.UserId.Returns("user-1");
        _accessor.SecurityContext.Returns(unauthenticated);

        var behavior = CreateBehavior<RequireOwnershipCommand, Unit>();
        var result = await behavior.Handle(
            new RequireOwnershipCommand { OrderId = "order-1" }, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        AssertConstantDenial(result);
        _logSink.Reasons().ShouldContain("NotAuthenticated");
        Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_RequireOwnership_TwoAttributes_ShouldDenyWhenEitherResourceIsNotOwned()
    {
        _ownerResolver = new FixedResolver(Right<EncinaError, Option<string>>(Some("user-1")));
        var allowed = await HandleOwnershipAsync(new TwoOwnershipCommand { OrderId = "a", SecondId = "b" }, "user-1");
        allowed.IsRight.ShouldBeTrue();
        Calls.Count.ShouldBe(2);

        var denied = await HandleOwnershipAsync(new TwoOwnershipCommand { OrderId = "a", SecondId = "" }, "user-1");
        AssertConstantDenial(denied);
    }

    [Fact]
    public async Task Handle_RequireOwnership_EveryDenialCase_ShouldReturnTheSameResponse()
    {
        var request = new RequireOwnershipCommand { OrderId = "order-1" };
        var errors = new List<EncinaError>();

        _ownerResolver = null;
        errors.Add(ErrorOf(await HandleOwnershipAsync(request, "user-1")));
        SetResolver(Right<EncinaError, Option<string>>(Some("other-user")));
        errors.Add(ErrorOf(await HandleOwnershipAsync(request, "user-1")));
        SetResolver(Right<EncinaError, Option<string>>(None));
        errors.Add(ErrorOf(await HandleOwnershipAsync(request, "user-1")));
        SetResolver(Left<EncinaError, Option<string>>(EncinaErrors.Create("a.b", "x")));
        errors.Add(ErrorOf(await HandleOwnershipAsync(request, "user-1")));
        errors.Add(ErrorOf(await HandleOwnershipAsync(new RequireOwnershipCommand { OrderId = "" }, "user-1")));

        var first = errors[0];
        foreach (var error in errors)
        {
            error.GetCode().IfNone("").ShouldBe(first.GetCode().IfNone(""));
            error.Message.ShouldBe(first.Message);
            error.GetDetails().Count.ShouldBe(first.GetDetails().Count);
            foreach (var (key, value) in first.GetDetails())
            {
                error.GetDetails()[key].ShouldBe(value);
            }
        }
    }

    [Fact]
    public async Task Handle_RequireOwnership_RequestCancelled_ShouldRethrow()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        _ownerResolver = new ThrowingResolver(new OperationCanceledException(cts.Token));
        _accessor.SecurityContext.Returns(CreateAuthenticatedContext("user-1"));

        var behavior = CreateBehavior<RequireOwnershipCommand, Unit>();
        Func<Task> act = async () => await behavior.Handle(
            new RequireOwnershipCommand { OrderId = "order-1" }, RequestContext.CreateForTest(), Next(Unit.Default), cts.Token);

        await Should.ThrowAsync<OperationCanceledException>(act);
    }

    [Fact]
    public async Task Handle_RequireOwnership_CancellationNotFromTheRequestToken_ShouldDeny()
    {
        // The resolver cancels with its own token while the request token is live: that denies.
        using var other = new CancellationTokenSource();
        await other.CancelAsync();
        _ownerResolver = new ThrowingResolver(new OperationCanceledException(other.Token));

        var result = await HandleOwnershipAsync(new RequireOwnershipCommand { OrderId = "order-1" }, "user-1");

        AssertConstantDenial(result);
    }

    [Fact]
    public async Task Handle_RequireOwnership_RequestTokenCancelledButExceptionCarriesAnotherToken_ShouldDeny()
    {
        using var requestCts = new CancellationTokenSource();
        await requestCts.CancelAsync();
        using var other = new CancellationTokenSource();
        await other.CancelAsync();
        _ownerResolver = new ThrowingResolver(new OperationCanceledException(other.Token));
        _accessor.SecurityContext.Returns(CreateAuthenticatedContext("user-1"));

        var behavior = CreateBehavior<RequireOwnershipCommand, Unit>();
        var result = await behavior.Handle(
            new RequireOwnershipCommand { OrderId = "order-1" }, RequestContext.CreateForTest(), Next(Unit.Default), requestCts.Token);

        AssertConstantDenial(result);
    }

    // -- RequireAuthenticatedByDefault --

    [Fact]
    public async Task Handle_RequireAuthByDefault_NoAttributes_Authenticated_ShouldAllow()
    {
        // Arrange
        var behavior = CreateBehavior<NoAttributeCommand, Unit>(requireAuthByDefault: true);
        var request = new NoAttributeCommand();
        _accessor.SecurityContext.Returns(CreateAuthenticatedContext("user-1"));

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_RequireAuthByDefault_NoAttributes_Anonymous_ShouldReturnError()
    {
        // Arrange
        var behavior = CreateBehavior<NoAttributeCommand, Unit>(requireAuthByDefault: true);
        var request = new NoAttributeCommand();
        _accessor.SecurityContext.Returns(SecurityContext.Anonymous);

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = result.Match(_ => default, e => e);
        error.GetCode().IfNone("").ShouldBe(EncinaErrorCodes.AuthorizationUnauthenticated);
    }

    // -- Missing security context --

    [Fact]
    public async Task Handle_NullContext_ThrowOnMissing_ShouldReturnMissingContextError()
    {
        // Arrange
        var options = new SecurityOptions { ThrowOnMissingSecurityContext = true };
        var behavior = CreateBehavior<DenyAnonymousCommand, Unit>(options);
        var request = new DenyAnonymousCommand();
        _accessor.SecurityContext.Returns((ISecurityContext?)null);

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = result.Match(_ => default, e => e);
        error.GetCode().IfNone("").ShouldBe(EncinaErrorCodes.AuthorizationUnauthenticated);
    }

    [Fact]
    public async Task Handle_NullContext_NoThrow_ShouldTreatAsAnonymous()
    {
        // Arrange — DenyAnonymous with anonymous context should fail with unauthenticated
        var options = new SecurityOptions { ThrowOnMissingSecurityContext = false };
        var behavior = CreateBehavior<DenyAnonymousCommand, Unit>(options);
        var request = new DenyAnonymousCommand();
        _accessor.SecurityContext.Returns((ISecurityContext?)null);

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = result.Match(_ => default, e => e);
        error.GetCode().IfNone("").ShouldBe(EncinaErrorCodes.AuthorizationUnauthenticated);
    }

    // -- Multiple attributes combined --

    [Fact]
    public async Task Handle_MultipleAttributes_ShouldShortCircuitOnFirstFailure()
    {
        // Arrange — DenyAnonymous + RequireRole, anonymous user should fail on DenyAnonymous
        var behavior = CreateBehavior<AuthAndRoleCommand, Unit>();
        var request = new AuthAndRoleCommand();
        _accessor.SecurityContext.Returns(SecurityContext.Anonymous);

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert — Should fail on DenyAnonymous, not RequireRole
        result.IsLeft.ShouldBeTrue();
        var error = result.Match(_ => default, e => e);
        error.GetCode().IfNone("").ShouldBe(EncinaErrorCodes.AuthorizationUnauthenticated);
    }

    [Fact]
    public async Task Handle_MultipleAttributes_AllPass_ShouldAllow()
    {
        // Arrange
        var behavior = CreateBehavior<AuthAndRoleCommand, Unit>();
        var request = new AuthAndRoleCommand();
        _accessor.SecurityContext.Returns(CreateAuthenticatedContext("user-1", roles: ["Admin"]));

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    // -- Evaluation order of attributes sharing the same Order --

    [Fact]
    public async Task Handle_SameOrder_PermissionIsEvaluatedBeforeClaimAndOwnership()
    {
        // Arrange — declared in reverse priority; the user is authenticated but lacks everything
        var behavior = CreateBehavior<ReversedOwnershipClaimPermissionCommand, Unit>();
        _accessor.SecurityContext.Returns(CreateAuthenticatedContext("user-1"));

        // Act
        var result = await behavior.Handle(
            new ReversedOwnershipClaimPermissionCommand(), RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = result.Match(_ => default, e => e);
        error.GetCode().IfNone("").ShouldBe(EncinaErrorCodes.AuthorizationPermissionDenied);
    }

    [Fact]
    public async Task Handle_SameOrder_ClaimIsEvaluatedBeforeOwnership()
    {
        // Arrange
        var behavior = CreateBehavior<ReversedOwnershipClaimCommand, Unit>();
        _accessor.SecurityContext.Returns(CreateAuthenticatedContext("user-1"));

        // Act
        var result = await behavior.Handle(
            new ReversedOwnershipClaimCommand(), RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = result.Match(_ => default, e => e);
        error.GetCode().IfNone("").ShouldBe(EncinaErrorCodes.AuthorizationClaimMissing);
    }

    [Fact]
    public async Task Handle_SameOrder_AllRolesIsEvaluatedBeforePermission()
    {
        // Arrange
        var behavior = CreateBehavior<ReversedPermissionAllRolesCommand, Unit>();
        _accessor.SecurityContext.Returns(CreateAuthenticatedContext("user-1"));

        // Act
        var result = await behavior.Handle(
            new ReversedPermissionAllRolesCommand(), RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = result.Match(_ => default, e => e);
        error.GetCode().IfNone("").ShouldBe(EncinaErrorCodes.AuthorizationInsufficientRoles);
    }

    [Fact]
    public async Task Handle_SameOrder_DenyAnonymousIsEvaluatedFirstAmongAllAttributeTypes()
    {
        // Arrange
        var behavior = CreateBehavior<AllAttributeTypesReversedCommand, Unit>();
        _accessor.SecurityContext.Returns(SecurityContext.Anonymous);

        // Act
        var result = await behavior.Handle(
            new AllAttributeTypesReversedCommand(), RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = result.Match(_ => default, e => e);
        error.GetCode().IfNone("").ShouldBe(EncinaErrorCodes.AuthorizationUnauthenticated);
    }

    // -- Error metadata --

    [Fact]
    public async Task Handle_DenyAnonymous_Error_ShouldContainRequestTypeMetadata()
    {
        // Arrange
        var behavior = CreateBehavior<DenyAnonymousCommand, Unit>();
        var request = new DenyAnonymousCommand();
        _accessor.SecurityContext.Returns(SecurityContext.Anonymous);

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = result.Match(_ => default, e => e);
        var details = error.GetDetails();
        details.ShouldContainKey("requestType");
        details["requestType"].ShouldBe(typeof(DenyAnonymousCommand).FullName);
    }

    // -- Null request guard --

    [Fact]
    public async Task Handle_NullRequest_ShouldThrowArgumentNullException()
    {
        // Arrange
        var behavior = CreateBehavior<NoAttributeCommand, Unit>();

        // Act
        Func<Task> act = async () => await behavior.Handle(
            null!, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        (await Should.ThrowAsync<ArgumentNullException>(act))
            .ParamName.ShouldBe("request");
    }

    #region Helpers

    private SecurityPipelineBehavior<TRequest, TResponse> CreateBehavior<TRequest, TResponse>(
        bool requireAuthByDefault = false)
        where TRequest : IRequest<TResponse>
    {
        var options = new SecurityOptions { RequireAuthenticatedByDefault = requireAuthByDefault };
        return CreateBehavior<TRequest, TResponse>(options);
    }

    private SecurityPipelineBehavior<TRequest, TResponse> CreateBehavior<TRequest, TResponse>(
        SecurityOptions options)
        where TRequest : IRequest<TResponse>
    {
        var logger = new CapturingLogger<SecurityPipelineBehavior<TRequest, TResponse>>(_logSink);
        return new SecurityPipelineBehavior<TRequest, TResponse>(
            _accessor,
            _permissionEvaluator,
            _ownershipEvaluator,
            Options.Create(options),
            logger,
            _ownerResolver);
    }

    private void SetResolver(Either<EncinaError, Option<string>> answer)
    {
        _ownerResolver = new FixedResolver(answer);
    }

    private List<(Type RequestType, object ResourceId)> Calls => ((FixedResolver)_ownerResolver!).Calls;

    private sealed class FixedResolver(Either<EncinaError, Option<string>> answer) : IResourceOwnerResolver
    {
        public List<(Type RequestType, object ResourceId)> Calls { get; } = [];

        public ValueTask<Either<EncinaError, Option<string>>> ResolveOwnerIdAsync(
            Type requestType, object resourceId, CancellationToken cancellationToken = default)
        {
            Calls.Add((requestType, resourceId));
            return new(answer);
        }
    }

    private sealed class ThrowingResolver(Exception exception) : IResourceOwnerResolver
    {
        public ValueTask<Either<EncinaError, Option<string>>> ResolveOwnerIdAsync(
            Type requestType, object resourceId, CancellationToken cancellationToken = default)
            => throw exception;
    }

    private async Task<Either<EncinaError, Unit>> HandleOwnershipAsync<TRequest>(TRequest request, string userId)
        where TRequest : IRequest<Unit>
    {
        _accessor.SecurityContext.Returns(CreateAuthenticatedContext(userId));
        var behavior = CreateBehavior<TRequest, Unit>();
        return await behavior.Handle(request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);
    }

    private static EncinaError ErrorOf(Either<EncinaError, Unit> result)
    {
        result.IsLeft.ShouldBeTrue();
        return result.Match(_ => default, e => e);
    }

    private static void AssertConstantDenial(Either<EncinaError, Unit> result)
    {
        var error = ErrorOf(result);
        error.GetCode().IfNone("").ShouldBe(EncinaErrorCodes.AuthorizationNotOwner);
        error.GetDetails()["userId"].ShouldBeNull();
    }

    private sealed class LogSink
    {
        private readonly List<(EventId Id, string Text, Exception? Exception)> _entries = [];

        public void Add(EventId id, string text, Exception? exception) => _entries.Add((id, text, exception));

        public string Text() => string.Join('\n', _entries.Select(e => e.Text));

        public IEnumerable<Exception> Exceptions() => _entries.Where(e => e.Exception is not null).Select(e => e.Exception!);

        public List<string> Reasons() => _entries
            .Where(e => e.Id.Id == 50608)
            .Select(e => e.Text.Split("Reason=")[1].Split(',')[0])
            .ToList();
    }

    private sealed class CapturingLogger<T>(LogSink sink) : ILogger<T>
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => sink.Add(eventId, formatter(state, exception), exception);
    }

    private sealed class KnownTypeResolver(Type knownType, string owner) : IResourceOwnerResolver
    {
        public ValueTask<Either<EncinaError, Option<string>>> ResolveOwnerIdAsync(
            Type requestType, object resourceId, CancellationToken cancellationToken = default)
            => new(requestType == knownType
                ? Right<EncinaError, Option<string>>(Some(owner))
                : Right<EncinaError, Option<string>>(None));
    }

    private static RequestHandlerCallback<TResponse> Next<TResponse>(TResponse value)
        => () => new ValueTask<Either<EncinaError, TResponse>>(value);

    private static SecurityContext CreateAuthenticatedContext(
        string userId,
        string[]? roles = null,
        string[]? permissions = null,
        (string Type, string Value)[]? claims = null)
    {
        var claimList = new List<Claim> { new("sub", userId) };

        if (roles is not null)
        {
            foreach (var role in roles)
                claimList.Add(new Claim("role", role));
        }

        if (permissions is not null)
        {
            foreach (var perm in permissions)
                claimList.Add(new Claim("permission", perm));
        }

        if (claims is not null)
        {
            foreach (var (type, value) in claims)
                claimList.Add(new Claim(type, value));
        }

        var identity = new ClaimsIdentity(claimList, "TestAuth");
        var principal = new ClaimsPrincipal(identity);
        return new SecurityContext(principal);
    }

    #endregion

    #region Test Request Types

    public sealed class NoAttributeCommand : ICommand<Unit> { }

    [AllowAnonymous]
    public sealed class AllowAnonymousCommand : ICommand<Unit> { }

    [DenyAnonymous]
    public sealed class DenyAnonymousCommand : ICommand<Unit> { }

    [RequireRole("Admin", "Manager")]
    public sealed class RequireRoleCommand : ICommand<Unit> { }

    [RequireAllRoles("Admin", "Manager")]
    public sealed class RequireAllRolesCommand : ICommand<Unit> { }

    [RequirePermission("orders:read")]
    public sealed class RequirePermissionCommand : ICommand<Unit> { }

    [RequirePermission("orders:read", "orders:write", RequireAll = true)]
    public sealed class RequireAllPermissionsCommand : ICommand<Unit> { }

    [RequireClaim("department")]
    public sealed class RequireClaimTypeOnlyCommand : ICommand<Unit> { }

    [RequireClaim("department", "engineering")]
    public sealed class RequireClaimWithValueCommand : ICommand<Unit> { }

    [RequireOwnership("OrderId")]
    public sealed class RequireOwnershipCommand : ICommand<Unit>
    {
        public string OrderId { get; init; } = string.Empty;
    }

    [RequireOwnership("OrderId")]
    [RequireOwnership("SecondId")]
    public sealed class TwoOwnershipCommand : ICommand<Unit>
    {
        public string OrderId { get; init; } = string.Empty;

        public string SecondId { get; init; } = string.Empty;
    }

    [RequireOwnership("ResourceId")]
    public sealed class GuidResourceCommand : ICommand<Unit>
    {
        public Guid ResourceId { get; init; }
    }

    [RequireOwnership("Missing")]
    public sealed class MissingMemberCommand : ICommand<Unit> { }

    [RequireOwnership("Ids")]
    public sealed class CollectionResourceCommand : ICommand<Unit>
    {
        public Guid[] Ids { get; init; } = [];
    }

    [RequireOwnership("ResourceId")]
    public sealed class ThrowingGetterCommand : ICommand<Unit>
    {
        private readonly string _detail = "secret detail that must not be logged";

        public string ResourceId => throw new InvalidOperationException(_detail);
    }

    public class AmbiguousBase
    {
        public string ResourceId { get; init; } = "base";
    }

    [RequireOwnership("ResourceId")]
    public sealed class AmbiguousMemberCommand : AmbiguousBase, ICommand<Unit>
    {
        public new int ResourceId { get; init; } = 1;
    }

    [RequireOwnership("OwnerId")]
    public sealed class OwnerIdNamedCommand : ICommand<Unit>
    {
        public string OwnerId { get; init; } = string.Empty;
    }

    [DenyAnonymous]
    [RequireRole("Admin")]
    public sealed class AuthAndRoleCommand : ICommand<Unit> { }

    [RequireOwnership("OwnerId")]
    [RequireClaim("department")]
    [RequirePermission("orders:read")]
    public sealed class ReversedOwnershipClaimPermissionCommand : ICommand<Unit>
    {
        public string OwnerId { get; init; } = string.Empty;
    }

    [RequireOwnership("OwnerId")]
    [RequireClaim("department")]
    public sealed class ReversedOwnershipClaimCommand : ICommand<Unit>
    {
        public string OwnerId { get; init; } = string.Empty;
    }

    [RequirePermission("orders:read")]
    [RequireAllRoles("Admin", "Manager")]
    public sealed class ReversedPermissionAllRolesCommand : ICommand<Unit> { }

    [RequireOwnership("OwnerId")]
    [RequireClaim("department")]
    [RequirePermission("orders:read")]
    [RequireAllRoles("Admin", "Manager")]
    [RequireRole("Admin")]
    [DenyAnonymous]
    public sealed class AllAttributeTypesReversedCommand : ICommand<Unit>
    {
        public string OwnerId { get; init; } = string.Empty;
    }

    #endregion
}
