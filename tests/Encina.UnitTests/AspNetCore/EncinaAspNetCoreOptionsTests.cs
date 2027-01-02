using Encina.AspNetCore;

namespace Encina.UnitTests.AspNetCore;

public sealed class EncinaAspNetCoreOptionsTests
{
    [Fact]
    public void DefaultValues_AreCorrect()
    {
        var options = new EncinaAspNetCoreOptions();

        options.CorrelationIdHeader.ShouldBe("X-Correlation-ID");
        options.TenantIdHeader.ShouldBe("X-Tenant-ID");
        options.IdempotencyKeyHeader.ShouldBe("X-Idempotency-Key");
        options.DataRegionHeaderName.ShouldBe("X-Data-Region");
        options.IncludeRequestPathInProblemDetails.ShouldBeFalse();
        options.IncludeErrorMessageInProblemDetails.ShouldBeFalse();
        options.IncludeValidationErrorsInProblemDetails.ShouldBeTrue();
        options.IncludeValidationMessagesInProblemDetails.ShouldBeFalse();
        options.TrustTenantIdHeader.ShouldBeFalse();
    }

    [Fact]
    public void TrustTenantIdHeader_CanBeEnabled()
    {
        var options = new EncinaAspNetCoreOptions { TrustTenantIdHeader = true };

        options.TrustTenantIdHeader.ShouldBeTrue();
    }

    [Fact]
    public void Properties_CanBeSet()
    {
        var options = new EncinaAspNetCoreOptions
        {
            CorrelationIdHeader = "X-Custom-Correlation",
            TenantIdHeader = "X-Custom-Tenant",
            IdempotencyKeyHeader = "X-Custom-Idempotency",
            DataRegionHeaderName = "X-Custom-Region",
            IncludeRequestPathInProblemDetails = true,
            IncludeErrorMessageInProblemDetails = true,
            IncludeValidationErrorsInProblemDetails = false,
            IncludeValidationMessagesInProblemDetails = true
        };

        options.CorrelationIdHeader.ShouldBe("X-Custom-Correlation");
        options.TenantIdHeader.ShouldBe("X-Custom-Tenant");
        options.IdempotencyKeyHeader.ShouldBe("X-Custom-Idempotency");
        options.DataRegionHeaderName.ShouldBe("X-Custom-Region");
        options.IncludeRequestPathInProblemDetails.ShouldBeTrue();
        options.IncludeErrorMessageInProblemDetails.ShouldBeTrue();
        options.IncludeValidationErrorsInProblemDetails.ShouldBeFalse();
        options.IncludeValidationMessagesInProblemDetails.ShouldBeTrue();
    }
}
