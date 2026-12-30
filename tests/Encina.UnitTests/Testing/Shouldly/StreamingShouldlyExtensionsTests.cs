using System.Runtime.CompilerServices;
using Encina.Testing.Shouldly;
using Encina.Validation;
using LanguageExt;
using Shouldly;

namespace Encina.UnitTests.Testing.Shouldly;

/// <summary>
/// Unit tests for <see cref="StreamingShouldlyExtensions"/>.
/// </summary>
public sealed class StreamingShouldlyExtensionsTests
{
    #region ShouldContainSuccessStreamingAsync Tests

    [Fact]
    public async Task ShouldContainSuccessStreamingAsync_WhenFirstItemIsSuccess_ReturnsImmediately()
    {
        // Arrange
        var stream = CreateStream(
            Either<string, int>.Right(42));

        // Act
        var result = await stream.ShouldContainSuccessStreamingAsync();

        // Assert
        result.ShouldBe(42);
    }

    [Fact]
    public async Task ShouldContainSuccessStreamingAsync_WhenSuccessAfterErrors_ReturnsFirstSuccess()
    {
        // Arrange
        var stream = CreateStream(
            Either<string, int>.Left("err1"),
            Either<string, int>.Left("err2"),
            Either<string, int>.Right(99),
            Either<string, int>.Right(100));

        // Act
        var result = await stream.ShouldContainSuccessStreamingAsync();

        // Assert
        result.ShouldBe(99);
    }

    [Fact]
    public async Task ShouldContainSuccessStreamingAsync_WhenNoSuccess_Throws()
    {
        // Arrange
        var stream = CreateStream(
            Either<string, int>.Left("err1"),
            Either<string, int>.Left("err2"));

        // Act & Assert
        await Assert.ThrowsAsync<ShouldAssertException>(
            async () => await stream.ShouldContainSuccessStreamingAsync());
    }

    [Fact]
    public async Task ShouldContainSuccessStreamingAsync_WhenEmptyStream_Throws()
    {
        // Arrange
        var stream = CreateStream<string, int>();

        // Act & Assert
        await Assert.ThrowsAsync<ShouldAssertException>(
            async () => await stream.ShouldContainSuccessStreamingAsync());
    }

    [Fact]
    public async Task ShouldContainSuccessStreamingAsync_WithCustomMessage_UsesMessage()
    {
        // Arrange
        var stream = CreateStream(Either<string, int>.Left("err"));

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ShouldAssertException>(
            async () => await stream.ShouldContainSuccessStreamingAsync("custom message"));
        ex.Message.ShouldContain("custom message");
    }

    [Fact]
    public async Task ShouldContainSuccessStreamingAsync_WithInfiniteStream_StopsAtFirstSuccess()
    {
        // Arrange - infinite stream that yields errors then one success
        var itemsConsumed = 0;
        var stream = InfiniteStreamWithSuccessAtPosition<string, int>(
            successPosition: 5,
            successValue: 42,
            errorFactory: i => $"error-{i}",
            onConsume: () => itemsConsumed++);

        // Act
        var result = await stream.ShouldContainSuccessStreamingAsync();

        // Assert
        result.ShouldBe(42);
        itemsConsumed.ShouldBe(6); // 5 errors + 1 success
    }

    [Fact]
    public async Task ShouldContainSuccessStreamingAsync_WithCancellation_Cancels()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        var stream = InfiniteErrorStream<string, int>(i => $"error-{i}");

        // Cancel after short delay
        cts.CancelAfter(TimeSpan.FromMilliseconds(50));

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(
            async () => await stream.ShouldContainSuccessStreamingAsync(cancellationToken: cts.Token));
    }

    #endregion

    #region ShouldContainErrorStreamingAsync Tests

    [Fact]
    public async Task ShouldContainErrorStreamingAsync_WhenFirstItemIsError_ReturnsImmediately()
    {
        // Arrange
        var stream = CreateStream(
            Either<string, int>.Left("fail"));

        // Act
        var result = await stream.ShouldContainErrorStreamingAsync();

        // Assert
        result.ShouldBe("fail");
    }

    [Fact]
    public async Task ShouldContainErrorStreamingAsync_WhenErrorAfterSuccesses_ReturnsFirstError()
    {
        // Arrange
        var stream = CreateStream(
            Either<string, int>.Right(1),
            Either<string, int>.Right(2),
            Either<string, int>.Left("found-it"),
            Either<string, int>.Left("not-this"));

        // Act
        var result = await stream.ShouldContainErrorStreamingAsync();

        // Assert
        result.ShouldBe("found-it");
    }

    [Fact]
    public async Task ShouldContainErrorStreamingAsync_WhenNoError_Throws()
    {
        // Arrange
        var stream = CreateStream(
            Either<string, int>.Right(1),
            Either<string, int>.Right(2));

        // Act & Assert
        await Assert.ThrowsAsync<ShouldAssertException>(
            async () => await stream.ShouldContainErrorStreamingAsync());
    }

    [Fact]
    public async Task ShouldContainErrorStreamingAsync_WhenEmptyStream_Throws()
    {
        // Arrange
        var stream = CreateStream<string, int>();

        // Act & Assert
        await Assert.ThrowsAsync<ShouldAssertException>(
            async () => await stream.ShouldContainErrorStreamingAsync());
    }

    [Fact]
    public async Task ShouldContainErrorStreamingAsync_WithCustomMessage_UsesMessage()
    {
        // Arrange
        var stream = CreateStream(Either<string, int>.Right(1));

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ShouldAssertException>(
            async () => await stream.ShouldContainErrorStreamingAsync("custom error msg"));
        ex.Message.ShouldContain("custom error msg");
    }

    [Fact]
    public async Task ShouldContainErrorStreamingAsync_WithInfiniteStream_StopsAtFirstError()
    {
        // Arrange
        var itemsConsumed = 0;
        var stream = InfiniteStreamWithErrorAtPosition<string, int>(
            errorPosition: 3,
            errorValue: "found",
            successFactory: i => i * 10,
            onConsume: () => itemsConsumed++);

        // Act
        var result = await stream.ShouldContainErrorStreamingAsync();

        // Assert
        result.ShouldBe("found");
        itemsConsumed.ShouldBe(4); // 3 successes + 1 error
    }

    [Fact]
    public async Task ShouldContainErrorStreamingAsync_WithCancellation_Cancels()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        var stream = InfiniteSuccessStream<string, int>(i => i);

        cts.CancelAfter(TimeSpan.FromMilliseconds(50));

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(
            async () => await stream.ShouldContainErrorStreamingAsync(cancellationToken: cts.Token));
    }

    #endregion

    #region FirstOrDefaultSuccessAsync Tests

    [Fact]
    public async Task FirstOrDefaultSuccessAsync_WhenSuccessExists_ReturnsIt()
    {
        // Arrange
        var stream = CreateStream(
            Either<string, int>.Left("err"),
            Either<string, int>.Right(77));

        // Act
        var result = await stream.FirstOrDefaultSuccessAsync();

        // Assert
        result.ShouldBe(77);
    }

    [Fact]
    public async Task FirstOrDefaultSuccessAsync_WhenNoSuccess_ReturnsDefault()
    {
        // Arrange
        var stream = CreateStream(
            Either<string, int>.Left("err1"),
            Either<string, int>.Left("err2"));

        // Act
        var result = await stream.FirstOrDefaultSuccessAsync();

        // Assert
        result.ShouldBe(default);
    }

    [Fact]
    public async Task FirstOrDefaultSuccessAsync_WhenEmpty_ReturnsDefault()
    {
        // Arrange
        var stream = CreateStream<string, int>();

        // Act
        var result = await stream.FirstOrDefaultSuccessAsync();

        // Assert
        result.ShouldBe(default);
    }

    [Fact]
    public async Task FirstOrDefaultSuccessAsync_WithReferenceType_ReturnsNull()
    {
        // Arrange
        var stream = CreateStream(
            Either<string, string>.Left("err"));

        // Act
        var result = await stream.FirstOrDefaultSuccessAsync();

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public async Task FirstOrDefaultSuccessAsync_WithInfiniteStream_StopsAtFirstSuccess()
    {
        // Arrange
        var itemsConsumed = 0;
        var stream = InfiniteStreamWithSuccessAtPosition<string, int>(
            successPosition: 10,
            successValue: 999,
            errorFactory: i => $"error-{i}",
            onConsume: () => itemsConsumed++);

        // Act
        var result = await stream.FirstOrDefaultSuccessAsync();

        // Assert
        result.ShouldBe(999);
        itemsConsumed.ShouldBe(11); // 10 errors + 1 success
    }

    [Fact]
    public async Task FirstOrDefaultSuccessAsync_WithCancellation_Cancels()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        var stream = InfiniteErrorStream<string, int>(i => $"error-{i}");

        cts.CancelAfter(TimeSpan.FromMilliseconds(50));

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(
            async () => await stream.FirstOrDefaultSuccessAsync(cts.Token));
    }

    #endregion

    #region ShouldContainValidationErrorForAsync Tests

    [Fact]
    public async Task ShouldContainValidationErrorForAsync_WhenValidationCategoryWithPackageSpecificCode_ReturnsError()
    {
        // Arrange
        var validation = EncinaErrors.Create("consent.invalid_purpose", ErrorCategory.Validation, "Email is invalid");
        var stream = CreateStream(
            Either<EncinaError, int>.Left(EncinaErrors.Create("orders.not_found", ErrorCategory.NotFound, "Email missing")),
            Either<EncinaError, int>.Left(validation));

        // Act
        var error = await stream.ShouldContainValidationErrorForAsync("Email");

        // Assert
        error.ShouldBe(validation);
    }

    [Fact]
    public async Task ShouldContainValidationErrorForAsync_WhenOnlyOtherCategoryMentionsProperty_Throws()
    {
        // Arrange
        var stream = CreateStream(
            Either<EncinaError, int>.Left(EncinaErrors.Create("orders.not_found", ErrorCategory.NotFound, "Email missing")));

        // Act & Assert
        await Assert.ThrowsAsync<ShouldAssertException>(
            async () => await stream.ShouldContainValidationErrorForAsync("Email"));
    }

    #endregion

    #region Authorization Error Tests

    private static EncinaError AuthError(string message = "denied") =>
        EncinaErrors.Create("encina.authorization.denied", message);

    private static EncinaError OtherError(string message = "other") =>
        EncinaErrors.Create("orders.failed", message);

    [Fact]
    public async Task ShouldNotContainAuthorizationErrorsAsync_WhenNoAuthorizationErrors_Completes()
    {
        var stream = CreateStream(
            Either<EncinaError, int>.Right(1),
            Either<EncinaError, int>.Left(OtherError()));

        await stream.ShouldNotContainAuthorizationErrorsAsync();
    }

    [Fact]
    public async Task ShouldNotContainAuthorizationErrorsAsync_WhenAuthorizationError_ThrowsWithDetails()
    {
        var stream = CreateStream(
            Either<EncinaError, int>.Left(AuthError("no access")));

        var ex = await Assert.ThrowsAsync<ShouldAssertException>(
            async () => await stream.ShouldNotContainAuthorizationErrorsAsync());

        ex.Message.ShouldContain("Expected no authorization errors but found 1");
        ex.Message.ShouldContain("no access");
    }

    [Fact]
    public async Task ShouldNotContainAuthorizationErrorsAsync_WithCustomMessage_UsesMessage()
    {
        var stream = CreateStream(Either<EncinaError, int>.Left(AuthError()));

        var ex = await Assert.ThrowsAsync<ShouldAssertException>(
            async () => await stream.ShouldNotContainAuthorizationErrorsAsync("custom auth"));

        ex.Message.ShouldContain("custom auth");
    }

    [Fact]
    public async Task ShouldContainAuthorizationErrorAsync_WhenPresent_ReturnsFirst()
    {
        var auth = AuthError("first");
        var stream = CreateStream(
            Either<EncinaError, int>.Left(OtherError()),
            Either<EncinaError, int>.Left(auth),
            Either<EncinaError, int>.Left(AuthError("second")));

        var error = await stream.ShouldContainAuthorizationErrorAsync();

        error.ShouldBe(auth);
    }

    [Fact]
    public async Task ShouldContainAuthorizationErrorAsync_WhenAbsent_Throws()
    {
        var stream = CreateStream(Either<EncinaError, int>.Left(OtherError()));

        var ex = await Assert.ThrowsAsync<ShouldAssertException>(
            async () => await stream.ShouldContainAuthorizationErrorAsync());

        ex.Message.ShouldContain("Expected to find an authorization error but none was found");
    }

    [Fact]
    public async Task ShouldContainAuthorizationErrorAsync_WithCustomMessage_UsesMessage()
    {
        var stream = CreateStream(Either<EncinaError, int>.Right(1));

        var ex = await Assert.ThrowsAsync<ShouldAssertException>(
            async () => await stream.ShouldContainAuthorizationErrorAsync("custom"));

        ex.Message.ShouldContain("custom");
    }

    #endregion

    #region ShouldContainValidationErrorForAsync Extra Tests

    [Fact]
    public async Task ShouldContainValidationErrorForAsync_WhenMetadataHasPropertyName_ReturnsError()
    {
        var error = EncinaErrors.Create(
            "validation.failed",
            ErrorCategory.Validation,
            "Something is wrong",
            details: new Dictionary<string, object?> { ["PropertyName"] = "Email" });
        var stream = CreateStream(Either<EncinaError, int>.Left(error));

        var found = await stream.ShouldContainValidationErrorForAsync("email");

        found.ShouldBe(error);
    }

    [Fact]
    public async Task ShouldContainValidationErrorForAsync_WhenNoMatch_ThrowsWithPropertyName()
    {
        var stream = CreateStream(Either<EncinaError, int>.Right(1));

        var ex = await Assert.ThrowsAsync<ShouldAssertException>(
            async () => await stream.ShouldContainValidationErrorForAsync("Email"));

        ex.Message.ShouldContain("validation error for property 'Email'");
    }

    [Fact]
    public async Task ShouldContainValidationErrorForAsync_WhenPropertyIsOnlyInTheValidationErrorList_ReturnsError()
    {
        var error = ValidationFailureFor("Email");
        var stream = CreateStream(Either<EncinaError, int>.Left(error));

        var found = await stream.ShouldContainValidationErrorForAsync("email");

        found.ShouldBe(error);
    }

    [Theory]
    [InlineData("Name")]
    [InlineData("EmailAddress")]
    [InlineData(null)]
    public async Task ShouldContainValidationErrorForAsync_WhenPropertyIsAbsentFromTheValidationErrorList_Throws(
        string? listedProperty)
    {
        var stream = CreateStream(Either<EncinaError, int>.Left(ValidationFailureFor(listedProperty)));

        await Assert.ThrowsAsync<ShouldAssertException>(
            async () => await stream.ShouldContainValidationErrorForAsync("Email"));
    }

    private static EncinaError ValidationFailureFor(string? propertyName) =>
        EncinaErrors.Validation(
            "Something is wrong",
            new Dictionary<string, object?>
            {
                [EncinaErrorMetadataKeys.ValidationErrors] =
                    new[] { new ValidationError(propertyName, "The value is not valid.") }
            });

    #endregion

    #region ShouldAllHaveErrorCodeAsync Tests

    [Fact]
    public async Task ShouldAllHaveErrorCodeAsync_WhenAllMatch_ReturnsErrors()
    {
        var stream = CreateStream(
            Either<EncinaError, int>.Left(OtherError("a")),
            Either<EncinaError, int>.Left(OtherError("b")));

        var errors = await stream.ShouldAllHaveErrorCodeAsync("orders.failed");

        errors.Count.ShouldBe(2);
    }

    [Fact]
    public async Task ShouldAllHaveErrorCodeAsync_WhenCodeDiffers_Throws()
    {
        var stream = CreateStream(
            Either<EncinaError, int>.Left(OtherError()),
            Either<EncinaError, int>.Left(AuthError()));

        var ex = await Assert.ThrowsAsync<ShouldAssertException>(
            async () => await stream.ShouldAllHaveErrorCodeAsync("orders.failed"));

        ex.Message.ShouldContain("Expected error code 'orders.failed' but got 'encina.authorization.denied'");
    }

    [Fact]
    public async Task ShouldAllHaveErrorCodeAsync_WhenNotAllErrors_Throws()
    {
        var stream = CreateStream(Either<EncinaError, int>.Right(1));

        var ex = await Assert.ThrowsAsync<ShouldAssertException>(
            async () => await stream.ShouldAllHaveErrorCodeAsync("orders.failed"));

        ex.Message.ShouldContain("Expected all results to be errors but 1 of 1 were successes");
    }

    #endregion

    #region First Item Tests

    [Fact]
    public async Task FirstShouldBeSuccessAsync_WhenFirstIsSuccess_ReturnsValue()
    {
        var stream = CreateStream(Either<string, int>.Right(5), Either<string, int>.Left("x"));

        (await stream.FirstShouldBeSuccessAsync()).ShouldBe(5);
    }

    [Fact]
    public async Task FirstShouldBeSuccessAsync_WhenFirstIsError_Throws()
    {
        var stream = CreateStream(Either<string, int>.Left("x"), Either<string, int>.Right(5));

        await Assert.ThrowsAsync<ShouldAssertException>(
            async () => await stream.FirstShouldBeSuccessAsync());
    }

    [Fact]
    public async Task FirstShouldBeSuccessAsync_WhenEmpty_Throws()
    {
        var stream = CreateStream<string, int>();

        var ex = await Assert.ThrowsAsync<ShouldAssertException>(
            async () => await stream.FirstShouldBeSuccessAsync());

        ex.Message.ShouldContain("the stream was empty");
    }

    [Fact]
    public async Task FirstShouldBeErrorAsync_WhenFirstIsError_ReturnsError()
    {
        var stream = CreateStream(Either<string, int>.Left("boom"), Either<string, int>.Right(1));

        (await stream.FirstShouldBeErrorAsync()).ShouldBe("boom");
    }

    [Fact]
    public async Task FirstShouldBeErrorAsync_WhenFirstIsSuccess_Throws()
    {
        var stream = CreateStream(Either<string, int>.Right(1));

        await Assert.ThrowsAsync<ShouldAssertException>(
            async () => await stream.FirstShouldBeErrorAsync());
    }

    [Fact]
    public async Task FirstShouldBeErrorAsync_WhenEmpty_ThrowsWithCustomMessage()
    {
        var stream = CreateStream<string, int>();

        var ex = await Assert.ThrowsAsync<ShouldAssertException>(
            async () => await stream.FirstShouldBeErrorAsync("custom empty"));

        ex.Message.ShouldContain("custom empty");
    }

    #endregion

    #region Empty Tests

    [Fact]
    public async Task ShouldBeEmptyAsync_WhenEmpty_Completes()
    {
        await CreateStream<string, int>().ShouldBeEmptyAsync();
    }

    [Fact]
    public async Task ShouldBeEmptyAsync_WhenItems_ThrowsWithCount()
    {
        var stream = CreateStream(Either<string, int>.Right(1), Either<string, int>.Right(2));

        var ex = await Assert.ThrowsAsync<ShouldAssertException>(
            async () => await stream.ShouldBeEmptyAsync());

        ex.Message.ShouldContain("Expected empty stream but found 2 items");
    }

    [Fact]
    public async Task ShouldNotBeEmptyAsync_WhenItems_ReturnsThem()
    {
        var stream = CreateStream(Either<string, int>.Right(1));

        (await stream.ShouldNotBeEmptyAsync()).Count.ShouldBe(1);
    }

    [Fact]
    public async Task ShouldNotBeEmptyAsync_WhenEmpty_Throws()
    {
        var ex = await Assert.ThrowsAsync<ShouldAssertException>(
            async () => await CreateStream<string, int>().ShouldNotBeEmptyAsync());

        ex.Message.ShouldContain("Expected non-empty stream but it was empty");
    }

    [Fact]
    public async Task ShouldNotBeEmptyAsync_WhenEmptyWithCustomMessage_UsesMessage()
    {
        var ex = await Assert.ThrowsAsync<ShouldAssertException>(
            async () => await CreateStream<string, int>().ShouldNotBeEmptyAsync("custom"));

        ex.Message.ShouldContain("custom");
    }

    #endregion

    #region Helpers

    private static async IAsyncEnumerable<Either<TLeft, TRight>> CreateStream<TLeft, TRight>(
        params Either<TLeft, TRight>[] items)
    {
        foreach (var item in items)
        {
            yield return item;
            await Task.Yield();
        }
    }

    private static async IAsyncEnumerable<Either<TLeft, TRight>> InfiniteStreamWithSuccessAtPosition<TLeft, TRight>(
        int successPosition,
        TRight successValue,
        Func<int, TLeft> errorFactory,
        Action? onConsume = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        for (var i = 0; ; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            onConsume?.Invoke();

            if (i == successPosition)
            {
                yield return Either<TLeft, TRight>.Right(successValue);
                yield break;
            }

            yield return Either<TLeft, TRight>.Left(errorFactory(i));
            await Task.Yield();
        }
    }

    private static async IAsyncEnumerable<Either<TLeft, TRight>> InfiniteStreamWithErrorAtPosition<TLeft, TRight>(
        int errorPosition,
        TLeft errorValue,
        Func<int, TRight> successFactory,
        Action? onConsume = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        for (var i = 0; ; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            onConsume?.Invoke();

            if (i == errorPosition)
            {
                yield return Either<TLeft, TRight>.Left(errorValue);
                yield break;
            }

            yield return Either<TLeft, TRight>.Right(successFactory(i));
            await Task.Yield();
        }
    }

    private static async IAsyncEnumerable<Either<TLeft, TRight>> InfiniteErrorStream<TLeft, TRight>(
        Func<int, TLeft> errorFactory,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        for (var i = 0; ; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return Either<TLeft, TRight>.Left(errorFactory(i));
            await Task.Yield();
        }
    }

    private static async IAsyncEnumerable<Either<TLeft, TRight>> InfiniteSuccessStream<TLeft, TRight>(
        Func<int, TRight> successFactory,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        for (var i = 0; ; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return Either<TLeft, TRight>.Right(successFactory(i));
            await Task.Yield();
        }
    }

    #endregion
}
