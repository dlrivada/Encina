using Encina.Security;

using FsCheck.Xunit;

using LanguageExt;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using static LanguageExt.Prelude;

namespace Encina.PropertyTests.Security;

/// <summary>
/// Property-based tests of the ownership check: a request is allowed only when the resolver returns an owner equal to the caller.
/// </summary>
public sealed class ResourceOwnershipProperties
{
    [RequireOwnership("ResourceId")]
    private sealed record OwnedRequest(string ResourceId, string Label) : ICommand<Unit>;

    [Property(MaxTest = 200)]
    public bool StoredOwnerDifferentFromTheCaller_IsAlwaysDenied(ushort caller, ushort stored, ushort resource)
    {
        if (caller == stored)
        {
            return true;
        }

        var result = Send($"user-{caller}", new StoredOwnerResolver(Some($"user-{stored}")),
            new OwnedRequest($"res-{resource}", "label"));

        return IsNotOwnerDenial(result);
    }

    [Property(MaxTest = 200)]
    public bool StoredOwnerEqualToTheCaller_IsAllowed(ushort caller, ushort resource)
    {
        var result = Send($"user-{caller}", new StoredOwnerResolver(Some($"user-{caller}")),
            new OwnedRequest($"res-{resource}", "someone-else"));

        return result.IsRight;
    }

    [Property(MaxTest = 200)]
    public bool NoStoredOwner_IsAlwaysDenied(ushort caller, ushort resource)
    {
        var result = Send($"user-{caller}", new StoredOwnerResolver(None),
            new OwnedRequest($"res-{resource}", "label"));

        return IsNotOwnerDenial(result);
    }

    private static bool IsNotOwnerDenial(Either<EncinaError, Unit> result) =>
        result.Match(
            Right: _ => false,
            Left: error => error.GetCode().IfNone(string.Empty) == EncinaErrorCodes.AuthorizationNotOwner);

    private static Either<EncinaError, Unit> Send(string callerId, IResourceOwnerResolver resolver, OwnedRequest request)
    {
        var context = Substitute.For<ISecurityContext>();
        context.IsAuthenticated.Returns(true);
        context.UserId.Returns(callerId);
        var accessor = Substitute.For<ISecurityContextAccessor>();
        accessor.SecurityContext.Returns(context);

        var behavior = new SecurityPipelineBehavior<OwnedRequest, Unit>(
            accessor,
            Substitute.For<IPermissionEvaluator>(),
            new DefaultResourceOwnershipEvaluator(),
            Options.Create(new SecurityOptions()),
            NullLogger<SecurityPipelineBehavior<OwnedRequest, Unit>>.Instance,
            resolver);

        return behavior
            .Handle(request, RequestContext.CreateForTest(), () => new ValueTask<Either<EncinaError, Unit>>(Unit.Default), CancellationToken.None)
            .AsTask()
            .GetAwaiter()
            .GetResult();
    }

    private sealed class StoredOwnerResolver(Option<string> owner) : IResourceOwnerResolver
    {
        public ValueTask<Either<EncinaError, Option<string>>> ResolveOwnerIdAsync(
            Type requestType, object resourceId, CancellationToken cancellationToken = default)
            => new(Right<EncinaError, Option<string>>(owner));
    }
}
