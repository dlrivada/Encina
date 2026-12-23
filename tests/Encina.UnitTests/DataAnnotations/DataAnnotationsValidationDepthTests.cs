using System.ComponentModel.DataAnnotations;
using Encina.DataAnnotations;
using Encina.MiniValidator;
using Encina.TestInfrastructure.PropertyTests;
using Encina.Validation;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using ValidationResult = Encina.Validation.ValidationResult;

namespace Encina.UnitTests.DataAnnotations;

/// <summary>
/// Tests of what the registered Data Annotations provider validates below the top-level
/// properties of a request: nested objects, collections and constructor parameters.
/// </summary>
public sealed class DataAnnotationsValidationDepthTests
{
    private sealed record Line
    {
        [Range(1, 100, ErrorMessage = "Quantity must be between 1 and 100.")]
        public int Quantity { get; init; }
    }

    private sealed record NestedRequest : ICommand<string>
    {
        public Line? Line { get; init; }
    }

    [Fact]
    public async Task ValidateAsync_WithInvalidNestedObject_ShouldReturnFailure()
    {
        var result = await ValidateWithRegisteredProviderAsync(
            new NestedRequest { Line = new Line { Quantity = 0 } });

        result.IsValid.ShouldBeFalse("the nested Line.Quantity violates [Range]");
    }

    private sealed record CollectionRequest : ICommand<string>
    {
        public IReadOnlyList<Line> Lines { get; init; } = [];
    }

    [Fact]
    public async Task ValidateAsync_WithOneInvalidElementInCollection_ShouldReturnFailure()
    {
        var result = await ValidateWithRegisteredProviderAsync(
            new CollectionRequest { Lines = [new Line { Quantity = 1 }, new Line { Quantity = 0 }] });

        result.IsValid.ShouldBeFalse("the second element of Lines violates [Range]");
    }

    // Declared as the sample of AddDataAnnotationsValidation declares it: the attributes
    // are written on the constructor parameters of a positional record.
    private sealed record CreateUser(
        [Required]
        [EmailAddress]
        string? Email,

        [Required]
        [MinLength(8)]
        [RegularExpression(@"^(?=.*[A-Z])(?=.*\d).+$", ErrorMessage = "Password must contain uppercase and number")]
        string Password
    ) : ICommand<string>;

    // Control: the same attributes written with the property: target.
    private sealed record CreateUserOnProperties(
        [property: Required]
        [property: EmailAddress]
        string? Email
    ) : ICommand<string>;

    [Theory]
    [InlineData(null, "Passw0rdOk")]
    [InlineData("not-an-email", "Passw0rdOk")]
    [InlineData("user@example.com", "short")]
    public async Task ValidateAsync_WithInvalidPositionalRecordAsInSample_ShouldReturnFailure(
        string? email,
        string password)
    {
        var result = await ValidateWithRegisteredProviderAsync(new CreateUser(email, password));

        result.IsValid.ShouldBeFalse("a constructor parameter attribute is violated");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-an-email")]
    public async Task ValidateAsync_WithInvalidPositionalRecordOnProperties_ShouldReturnFailure(string? email)
    {
        var result = await ValidateWithRegisteredProviderAsync(new CreateUserOnProperties(email));

        result.IsValid.ShouldBeFalse("a property attribute is violated");
    }

    [Theory]
    [InlineData(null, "Passw0rdOk")]
    [InlineData("not-an-email", "Passw0rdOk")]
    [InlineData("user@example.com", "short")]
    public async Task MiniValidator_WithInvalidPositionalRecordAsInSample_ShouldReturnFailure(
        string? email,
        string password)
    {
        var provider = new MiniValidationProvider();

        var result = await provider.ValidateAsync(
            new CreateUser(email, password), new TestRequestContext(), CancellationToken.None);

        result.IsValid.ShouldBeFalse("a constructor parameter attribute is violated");
    }

    private sealed class Node
    {
        [Required]
        public string Name { get; init; } = "node";

        public Node? Next { get; set; }
    }

    private sealed record CycleRequest : ICommand<string>
    {
        public Node? Root { get; init; }
    }

    // Passes before any recursion exists; it guards cycle handling once the provider recurses.
    [Fact]
    public async Task ValidateAsync_WithCyclicObjectGraph_ShouldCompleteWithSuccess()
    {
        var first = new Node();
        var second = new Node { Next = first };
        first.Next = second;

        var result = await ValidateWithRegisteredProviderAsync(new CycleRequest { Root = first });

        result.IsValid.ShouldBeTrue();
    }

    private static async Task<ValidationResult> ValidateWithRegisteredProviderAsync<TRequest>(
        TRequest request)
    {
        var services = new ServiceCollection();
        services.AddDataAnnotationsValidation();
        await using var serviceProvider = services.BuildServiceProvider();

        var provider = serviceProvider.GetRequiredService<IValidationProvider>();
        provider.ShouldBeOfType<DataAnnotationsValidationProvider>();

        return await provider.ValidateAsync(request, new TestRequestContext(), CancellationToken.None);
    }
}
