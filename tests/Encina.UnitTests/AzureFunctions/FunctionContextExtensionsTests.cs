using System.Security.Claims;
using Encina.AzureFunctions;
using LanguageExt;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging.Abstractions;
using EncinaExtensions = Encina.AzureFunctions.FunctionContextExtensions;

namespace Encina.UnitTests.AzureFunctions;

public class FunctionContextExtensionsTests
{
    private const string NoTenant = "<none>";

    private readonly FunctionContext _context;
    private readonly Dictionary<object, object> _items;

    public FunctionContextExtensionsTests()
    {
        _context = Substitute.For<FunctionContext>();
        _items = new Dictionary<object, object>();
        _context.Items.Returns(_items);
    }

    [Fact]
    public void GetCorrelationId_WithNullContext_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            EncinaExtensions.GetCorrelationId(null!));
    }

    [Fact]
    public void GetCorrelationId_WhenSet_ReturnsValue()
    {
        // Arrange
        var correlationId = "test-correlation-id";
        _items[EncinaFunctionMiddleware.CorrelationIdKey] = correlationId;

        // Act
        var result = _context.GetCorrelationId();

        // Assert
        result.ShouldBe(correlationId);
    }

    [Fact]
    public void GetCorrelationId_WhenNotSet_ReturnsNull()
    {
        // Act
        var result = _context.GetCorrelationId();

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public void GetCorrelationId_WhenSetWithNonStringValue_ReturnsNull()
    {
        // Arrange
        _items[EncinaFunctionMiddleware.CorrelationIdKey] = 12345;

        // Act
        var result = _context.GetCorrelationId();

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public void GetUserId_WithNullContext_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            EncinaExtensions.GetUserId(null!));
    }

    [Fact]
    public void GetUserId_WhenSet_ReturnsValue()
    {
        // Arrange
        var userId = "user-456";
        _items[EncinaFunctionMiddleware.UserIdKey] = userId;

        // Act
        var result = _context.GetUserId();

        // Assert
        result.ShouldBe(userId);
    }

    [Fact]
    public void GetUserId_WhenNotSet_ReturnsNull()
    {
        // Act
        var result = _context.GetUserId();

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public void GetUserId_WhenSetWithNonStringValue_ReturnsNull()
    {
        // Arrange
        _items[EncinaFunctionMiddleware.UserIdKey] = 12345;

        // Act
        var result = _context.GetUserId();

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public void GetInvocationId_WithNullContext_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            EncinaExtensions.GetInvocationId(null!));
    }

    [Fact]
    public void GetInvocationId_ReturnsContextInvocationId()
    {
        // Arrange
        var invocationId = "inv-789";
        _context.InvocationId.Returns(invocationId);

        // Act
        var result = _context.GetInvocationId();

        // Assert
        result.ShouldBe(invocationId);
    }

    [Fact]
    public void GetCorrelationId_WithHttpRequest_NullContext_ThrowsArgumentNullException()
    {
        // Arrange
        var httpRequest = Substitute.For<HttpRequestData>(_context);

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            EncinaExtensions.GetCorrelationId(null!, httpRequest));
    }

    [Fact]
    public void GetCorrelationId_WithHttpRequest_NullRequest_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            _context.GetCorrelationId(null!));
    }

    [Fact]
    public void GetCorrelationId_WithHttpRequest_FromHeader_ReturnsValue()
    {
        // Arrange
        var correlationId = "header-correlation-id";
        var httpRequest = Substitute.For<HttpRequestData>(_context);
        var headers = new HttpHeadersCollection();
        headers.Add("X-Correlation-ID", correlationId);
        httpRequest.Headers.Returns(headers);

        // Act
        var result = _context.GetCorrelationId(httpRequest);

        // Assert
        result.ShouldBe(correlationId);
    }

    [Fact]
    public void GetCorrelationId_WithHttpRequest_FromCustomHeader_ReturnsValue()
    {
        // Arrange
        var correlationId = "custom-correlation-id";
        var options = new EncinaAzureFunctionsOptions { CorrelationIdHeader = "X-Custom-Correlation" };
        var httpRequest = Substitute.For<HttpRequestData>(_context);
        var headers = new HttpHeadersCollection();
        headers.Add("X-Custom-Correlation", correlationId);
        httpRequest.Headers.Returns(headers);

        // Act
        var result = _context.GetCorrelationId(httpRequest, options);

        // Assert
        result.ShouldBe(correlationId);
    }

    [Fact]
    public void GetCorrelationId_WithHttpRequest_FallsBackToContext()
    {
        // Arrange
        var correlationId = "context-correlation-id";
        _items[EncinaFunctionMiddleware.CorrelationIdKey] = correlationId;
        var httpRequest = Substitute.For<HttpRequestData>(_context);
        httpRequest.Headers.Returns(new HttpHeadersCollection());

        // Act
        var result = _context.GetCorrelationId(httpRequest);

        // Assert
        result.ShouldBe(correlationId);
    }

    [Fact]
    public void GetUserId_WithHttpRequest_NullContext_ThrowsArgumentNullException()
    {
        // Arrange
        var httpRequest = Substitute.For<HttpRequestData>(_context);

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            EncinaExtensions.GetUserId(null!, httpRequest));
    }

    [Fact]
    public void GetUserId_WithHttpRequest_NullRequest_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            _context.GetUserId(null!));
    }

    [Fact]
    public void GetUserId_WithHttpRequest_FromClaim_ReturnsValue()
    {
        // Arrange
        var userId = "claim-user-id";
        var httpRequest = Substitute.For<HttpRequestData>(_context);
        httpRequest.Headers.Returns(new HttpHeadersCollection());
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId)], "test");
        httpRequest.Identities.Returns([identity]);

        // Act
        var result = _context.GetUserId(httpRequest);

        // Assert
        result.ShouldBe(userId);
    }

    [Fact]
    public void GetUserId_WithHttpRequest_FromCustomClaim_ReturnsValue()
    {
        // Arrange
        var userId = "custom-claim-user-id";
        var options = new EncinaAzureFunctionsOptions { UserIdClaimType = "sub" };
        var httpRequest = Substitute.For<HttpRequestData>(_context);
        httpRequest.Headers.Returns(new HttpHeadersCollection());
        var identity = new ClaimsIdentity([new Claim("sub", userId)], "test");
        httpRequest.Identities.Returns([identity]);

        // Act
        var result = _context.GetUserId(httpRequest, options);

        // Assert
        result.ShouldBe(userId);
    }

    [Fact]
    public void GetUserId_WithHttpRequest_FallsBackToContext()
    {
        // Arrange
        var userId = "context-user-id";
        _items[EncinaFunctionMiddleware.UserIdKey] = userId;
        var httpRequest = Substitute.For<HttpRequestData>(_context);
        httpRequest.Headers.Returns(new HttpHeadersCollection());
        httpRequest.Identities.Returns([]);

        // Act
        var result = _context.GetUserId(httpRequest);

        // Assert
        result.ShouldBe(userId);
    }

    [Fact]
    public void ResolveTenantId_ClaimOnlyOnUnauthenticatedIdentity_ReturnsNone()
    {
        // Arrange
        var httpRequest = RequestWith(
            new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "user-1")], "test"),
            new ClaimsIdentity([new Claim("tenant_id", "t2")]));

        // Act
        var result = _context.ResolveTenantId(httpRequest, new EncinaAzureFunctionsOptions(), NullLogger.Instance);

        // Assert
        TenantOf(result).ShouldBe(NoTenant);
    }

    [Theory]
    [InlineData(true, "t-header")]
    [InlineData(false, NoTenant)]
    public void ResolveTenantId_ClaimOnlyOnUnauthenticatedIdentityWithHeader_AppliesTheNoClaimHeaderRule(
        bool trustHeader,
        string expected)
    {
        // Arrange
        var httpRequest = RequestWith(new ClaimsIdentity([new Claim("tenant_id", "t2")]));
        httpRequest.Headers.Returns(new HttpHeadersCollection { { "X-Tenant-ID", "t-header" } });
        var options = new EncinaAzureFunctionsOptions { TrustTenantIdHeader = trustHeader };

        // Act
        var result = _context.ResolveTenantId(httpRequest, options, NullLogger.Instance);

        // Assert
        TenantOf(result).ShouldBe(expected);
    }

    [Fact]
    public void GetUserId_ClaimOnlyOnUnauthenticatedIdentity_ReturnsNull()
    {
        // Arrange
        var httpRequest = RequestWith(
            new ClaimsIdentity([new Claim("tenant_id", "t1")], "test"),
            new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "intruder")]));

        // Act
        var result = _context.GetUserId(httpRequest);

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public void ResolveTenantIdAndGetUserId_AuthenticatedIdentityWithClaims_ReturnsThem()
    {
        // Arrange
        var httpRequest = RequestWith(
            new ClaimsIdentity([new Claim("tenant_id", "t2"), new Claim(ClaimTypes.NameIdentifier, "intruder")]),
            new ClaimsIdentity([new Claim("tenant_id", "t1"), new Claim(ClaimTypes.NameIdentifier, "user-1")], "test"));

        // Act
        var tenant = _context.ResolveTenantId(httpRequest, new EncinaAzureFunctionsOptions(), NullLogger.Instance);
        var userId = _context.GetUserId(httpRequest);

        // Assert
        TenantOf(tenant).ShouldBe("t1");
        userId.ShouldBe("user-1");
    }

    private static string TenantOf(Either<EncinaError, Option<string>> result) =>
        result.Match(Right: tenant => tenant.IfNone(NoTenant), Left: _ => "<left>");

    private HttpRequestData RequestWith(params ClaimsIdentity[] identities)
    {
        var httpRequest = Substitute.For<HttpRequestData>(_context);
        httpRequest.Headers.Returns(new HttpHeadersCollection());
        httpRequest.Identities.Returns(identities);
        return httpRequest;
    }
}
