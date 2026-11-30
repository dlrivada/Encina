namespace Encina.GuardTests.Infrastructure.Caching;

/// <summary>
/// Guard tests for <see cref="CacheConfiguration{TRequest}"/> and <see cref="CacheKeyRedactor"/> (#4607): both
/// accept a null or empty reference argument by design, so the tests assert the valid result instead of an exception.
/// </summary>
public sealed class CacheKeyGenerationGuardTests
{
    private sealed record Query(string Value);

    [Fact]
    public void GenerateKey_NullRequest_ReturnsAKeyWithTheZeroHash()
    {
        var context = Substitute.For<IRequestContext>();
        var sut = new CacheConfiguration<Query> { VaryByTenant = false };

        var key = sut.GenerateKey(null!, context);

        key.ShouldBe("Query:00000000");
    }

    [Fact]
    public void GenerateKey_CustomGenerator_ReceivesTheRequestAndContext()
    {
        var context = Substitute.For<IRequestContext>();
        var request = new Query("a");
        var sut = new CacheConfiguration<Query> { KeyGenerator = (r, _) => $"custom:{r.Value}" };

        sut.GenerateKey(request, context).ShouldBe("custom:a");
    }

    [Fact]
    public void GenerateKey_WithTenant_PrefixesTheEscapedTenantSegment()
    {
        var context = Substitute.For<IRequestContext>();
        context.TenantId.Returns("a:b");
        var sut = new CacheConfiguration<Query>();

        sut.GenerateKey(new Query("a"), context).ShouldStartWith("t:a%3Ab:Query:");
    }

    [Fact]
    public void Redact_NullOrEmptyKey_ReturnsAnEmptyString()
    {
        CacheKeyRedactor.Redact(null).ShouldBeEmpty();
        CacheKeyRedactor.Redact(string.Empty, "tenant", "user").ShouldBeEmpty();
    }

    [Fact]
    public void Redact_KeyWithIdentifyingSegments_MasksTenantAndUser()
    {
        CacheKeyRedactor.Redact("encina:t:acme:u:bob:Query:3F2A", "acme", "bob")
            .ShouldBe("encina:t:***:u:***:Query:3F2A");
        CacheKeyRedactor.Redact("encina:t:acme:Query:3F2A").ShouldBe("encina:t:***:Query:3F2A");
    }
}
