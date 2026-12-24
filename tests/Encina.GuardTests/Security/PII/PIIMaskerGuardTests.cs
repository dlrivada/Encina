#pragma warning disable CA1822 // Get-only DTO members must stay instance members: the serializer only sees instance properties

using System.Text.Json.Serialization;
using Encina.Security.PII;
using Encina.Security.PII.Abstractions;
using Encina.Security.PII.Attributes;

namespace Encina.GuardTests.Security.PII;

/// <summary>
/// Guard clause tests for <see cref="PIIMasker"/>.
/// Verifies null argument validation on constructor and public methods.
/// </summary>
public sealed class PIIMaskerGuardTests
{
    private static PIIMasker CreateSut() =>
        new(Options.Create(new PIIOptions()), Substitute.For<ILogger<PIIMasker>>(), new ServiceCollection().BuildServiceProvider());

    #region Constructor Guards

    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException()
    {
        // Arrange
        var logger = Substitute.For<ILogger<PIIMasker>>();
        var sp = new ServiceCollection().BuildServiceProvider();

        // Act & Assert
        var act = () => new PIIMasker(null!, logger, sp);
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("options");
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        // Arrange
        var options = Options.Create(new PIIOptions());
        var sp = new ServiceCollection().BuildServiceProvider();

        // Act & Assert
        var act = () => new PIIMasker(options, null!, sp);
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("logger");
    }

    [Fact]
    public void Constructor_NullServiceProvider_ThrowsArgumentNullException()
    {
        // Arrange
        var options = Options.Create(new PIIOptions());
        var logger = Substitute.For<ILogger<PIIMasker>>();

        // Act & Assert
        var act = () => new PIIMasker(options, logger, null!);
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("serviceProvider");
    }

    #endregion

    #region Mask(string, string pattern) Guards

    [Fact]
    public void Mask_NullPattern_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = CreateSut();

        // Act & Assert
        var act = () => sut.Mask("test-value", (string)null!);
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("pattern");
    }

    #endregion

    #region MaskObject<T> Guards

    [Fact]
    public void MaskObject_NullObject_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = CreateSut();

        // Act & Assert
        var act = () => sut.MaskObject<TestDto>(null!);
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("obj");
    }

    #endregion

    #region MaskForLog Guards

    [Fact]
    public void MaskForLog_NullObject_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = CreateSut();

        // Act & Assert
        var act = () => sut.MaskForLog<TestDto>(null!);
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("obj");
    }

    #endregion

    #region MaskForAudit Guards

    [Fact]
    public void MaskForAudit_Generic_NullRequest_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = CreateSut();

        // Act & Assert
        var act = () => sut.MaskForAudit<TestDto>(null!);
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("request");
    }

    [Fact]
    public void MaskForAudit_Object_NullRequest_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = CreateSut();

        // Act & Assert
        var act = () => sut.MaskForAudit((object)null!);
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("request");
    }

    #endregion

    #region Empty Input Guards

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Mask_ByType_NullOrEmptyValue_ReturnsTheInputUnchanged(string? value)
    {
        var sut = CreateSut();

        sut.Mask(value!, PIIType.Email).ShouldBe(value);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Mask_ByPattern_NullOrEmptyValue_ReturnsTheInputUnchanged(string? value)
    {
        var sut = CreateSut();

        sut.Mask(value!, "x").ShouldBe(value);
    }

    [Fact]
    public void Mask_ByPattern_MasksOnlyTheMatchingParts()
    {
        var sut = CreateSut();

        sut.Mask("abc123", @"\d+").ShouldBe("abc***");
    }

    [Fact]
    public void Mask_ByPattern_InvalidPattern_MasksTheWholeValueInsteadOfReturningIt()
    {
        var sut = CreateSut();

        sut.Mask("abc123", "[").ShouldBe("******");
    }

    [Fact]
    public void Mask_ByType_NonEmptyValue_IsNotReturnedInClear()
    {
        var sut = CreateSut();

        sut.Mask("john@example.com", PIIType.Email).ShouldNotBe("john@example.com");
    }

    #endregion

    #region Fail-Closed Verification (#1834)

    [Fact]
    public void MaskObject_PIIWithJsonPropertyName_MasksTheProperty()
    {
        var sut = CreateSut();

        sut.MaskObject(new RenamedDto()).Email.ShouldNotBe("user@example.com");
    }

    [Fact]
    public void MaskForAudit_Object_PIIWithJsonPropertyName_MasksTheProperty()
    {
        var sut = CreateSut();

        ((RenamedDto)sut.MaskForAudit((object)new RenamedDto())).Email.ShouldNotBe("user@example.com");
    }

    [Fact]
    public void MaskObject_GetOnlyMemberMatchingAPattern_FailsClosed()
    {
        var sut = CreateSut();

        Should.Throw<InvalidOperationException>(() => sut.MaskObject(new GetOnlyTokenDto()));
    }

    [Fact]
    public void MaskForAudit_Object_GetOnlyMemberMatchingAPattern_FailsClosed()
    {
        var sut = CreateSut();

        Should.Throw<InvalidOperationException>(() => sut.MaskForAudit((object)new GetOnlyTokenDto()));
    }

    [Fact]
    public void MaskForLog_UnlocatedDecoratedProperty_FailsClosed()
    {
        var sut = CreateSut();

        Should.Throw<InvalidOperationException>(() => sut.MaskForLog(new IgnoredComputedDto()));
    }

    #endregion

    #region Test Types

    private sealed class TestDto
    {
        public string Name { get; set; } = string.Empty;
    }

    private sealed class RenamedDto
    {
        [PII(PIIType.Email)]
        [JsonPropertyName("email_address")]
        public string Email { get; set; } = "user@example.com";
    }

    private sealed class GetOnlyTokenDto
    {
        public string ResetToken => "guard-sentinel";
    }

    private sealed class IgnoredComputedDto
    {
        [PII(PIIType.Custom)]
        [JsonIgnore]
        public string Computed => "guard-sentinel";
    }

    #endregion
}
