using Encina.AspNetCore;
using Encina.AwsLambda;
using Encina.AzureFunctions;

namespace Encina.GuardTests.Core;

/// <summary>
/// Guard tests for the host extensions that take a <see cref="EncinaError"/> receiver (#4567): the error is a
/// reference type, so a null error is rejected before anything else is read.
/// </summary>
public class EncinaErrorHostExtensionsGuardTests
{
    [Fact]
    public void ToProblemDetails_NullError_Throws()
        => Should.Throw<ArgumentNullException>(() => ProblemDetailsExtensions.ToProblemDetails(null!, null!, 400))
            .ParamName.ShouldBe("error");

    [Fact]
    public void ToActionResult_NullError_Throws()
        => Should.Throw<ArgumentNullException>(() => ProblemDetailsExtensions.ToActionResult(null!, null!, 400))
            .ParamName.ShouldBe("error");

    [Fact]
    public void ToProblemDetailsResponse_AwsLambda_NullError_Throws()
        => Should.Throw<ArgumentNullException>(() => ApiGatewayResponseExtensions.ToProblemDetailsResponse(null!, 400))
            .ParamName.ShouldBe("error");

    [Fact]
    public async Task ToProblemDetailsResponse_AzureFunctions_NullError_Throws()
    {
        var ex = await Should.ThrowAsync<ArgumentNullException>(
            async () => await HttpResponseDataExtensions.ToProblemDetailsResponse(null!, null!, 400));
        ex.ParamName.ShouldBe("error");
    }
}
