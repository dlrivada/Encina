namespace Encina.GuardTests.Core;

/// <summary>
/// Guard tests for the <see cref="EncinaError"/> extension methods of <see cref="EncinaErrorExtensions"/>
/// (#4567): <see cref="EncinaError"/> is a reference type, so a null error is rejected.
/// </summary>
public class EncinaErrorExtensionsGuardTests
{
    [Fact]
    public void GetCode_NullError_Throws()
        => Should.Throw<ArgumentNullException>(() => _ = EncinaErrorExtensions.GetCode(null!)).ParamName.ShouldBe("error");

    [Fact]
    public void GetCategory_NullError_Throws()
        => Should.Throw<ArgumentNullException>(() => _ = EncinaErrorExtensions.GetCategory(null!)).ParamName.ShouldBe("error");

    [Fact]
    public void GetCause_NullError_Throws()
        => Should.Throw<ArgumentNullException>(() => _ = EncinaErrorExtensions.GetCause(null!)).ParamName.ShouldBe("error");

    [Fact]
    public void GetDetails_NullError_Throws()
        => Should.Throw<ArgumentNullException>(() => _ = EncinaErrorExtensions.GetDetails(null!)).ParamName.ShouldBe("error");

    [Fact]
    public void GetMetadata_NullError_Throws()
        => Should.Throw<ArgumentNullException>(() => _ = EncinaErrorExtensions.GetMetadata(null!)).ParamName.ShouldBe("error");

    [Fact]
    public void GetResponseHeaders_NullError_Throws()
        => Should.Throw<ArgumentNullException>(() => _ = ErrorCategoryHttp.GetResponseHeaders(null!, 200)).ParamName.ShouldBe("error");

    [Fact]
    public void GetStatusCode_NullError_Throws()
        => Should.Throw<ArgumentNullException>(() => _ = ErrorCategoryHttp.GetStatusCode(null!)).ParamName.ShouldBe("error");
}
