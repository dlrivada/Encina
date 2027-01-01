# Encina.DataAnnotations

[![NuGet](https://img.shields.io/nuget/v/Encina.DataAnnotations.svg)](https://www.nuget.org/packages/Encina.DataAnnotations)
[![License](https://img.shields.io/github/license/dlrivada/Encina)](https://github.com/dlrivada/Encina/blob/main/LICENSE)

Data Annotations validation for Encina with Railway Oriented Programming (ROP) support. **Zero external dependencies** - uses built-in .NET validation.

## Features

- 🚦 **Automatic Request Validation** - Validates requests before handler execution
- 🛤️ **ROP Integration** - Returns validation failures as `Left<EncinaError>` for functional error handling
- 📦 **Zero Dependencies** - Uses System.ComponentModel.DataAnnotations (built-in .NET)
- 🎯 **Zero Boilerplate** - No need to manually call validators in handlers
- 🔄 **Context Enrichment** - Passes correlation ID, user ID, and tenant ID to validators
- 🧪 **Fully Tested** - Comprehensive test coverage

## Installation

```bash
dotnet add package Encina.DataAnnotations
```

**No additional dependencies required** - uses built-in .NET validation.

## Quick Start

### 1. Decorate Your Requests with Validation Attributes

```csharp
using System.ComponentModel.DataAnnotations;

public record CreateUser : ICommand<UserId>
{
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Name is required")]
    [MinLength(3, ErrorMessage = "Name must be at least 3 characters")]
    [MaxLength(100, ErrorMessage = "Name too long")]
    public string Name { get; init; } = string.Empty;

    [Range(18, 120, ErrorMessage = "Age must be between 18 and 120")]
    public int Age { get; init; }
}
```

### 2. Register Data Annotations Validation

```csharp
using Encina.DataAnnotations;

var services = new ServiceCollection();

// Register Encina
services.AddEncina(cfg =>
{
    // Configuration if needed
}, typeof(CreateUser).Assembly);

// Register Data Annotations validation
services.AddDataAnnotationsValidation();
```

### 3. Write Your Handler (Validation is Automatic!)

```csharp
public sealed class CreateUserHandler : ICommandHandler<CreateUser, UserId>
{
    private readonly IUserRepository _users;

    public CreateUserHandler(IUserRepository users) => _users = users;

    public async Task<Either<EncinaError, UserId>> Handle(
        CreateUser request,
        CancellationToken ct)
    {
        // request is GUARANTEED to be valid here!
        // No need to manually validate - the behavior did it for you

        var user = new User(request.Email, request.Name, request.Age);
        await _users.Save(user, ct);
        return Right<EncinaError, UserId>(user.Id);
    }
}
```

### 4. Handle Validation Errors Functionally

```csharp
using Encina;
using Encina.Validation;

var result = await Encina.Send(new CreateUser
{
    Email = "invalid-email",
    Name = "",
    Age = 15
});

result.Match(
    Right: userId => Console.WriteLine($"User created: {userId}"),
    Left: error =>
    {
        // "Validation failed for CreateUser with 3 error(s)"
        Console.WriteLine(error.Message);

        // Field names only: the validator texts may quote submitted values
        foreach (var fieldError in error.GetValidationErrors())
        {
            Console.WriteLine($"  - {fieldError.PropertyName}");
        }
    }
);
```

## Supported Validation Attributes

All built-in .NET validation attributes are supported:

### Basic Validation

- `[Required]` - Property must have a value
- `[StringLength]` - String length constraints (min/max)
- `[MinLength]` / `[MaxLength]` - Length constraints
- `[Range]` - Numeric range validation

### Format Validation

- `[EmailAddress]` - Valid email format
- `[Phone]` - Valid phone number format
- `[Url]` - Valid URL format
- `[CreditCard]` - Valid credit card number
- `[RegularExpression]` - Pattern matching

### Comparison Validation

- `[Compare]` - Compare with another property (e.g., password confirmation)

### Custom Validation

- Custom `ValidationAttribute` implementations

## Advanced Usage

### Custom Validation Attributes

Create your own validation attributes:

```csharp
public class StartsWithAttribute : ValidationAttribute
{
    private readonly string _prefix;

    public StartsWithAttribute(string prefix)
    {
        _prefix = prefix;
    }

    protected override ValidationResult? IsValid(
        object? value,
        ValidationContext validationContext)
    {
        if (value is string str &&
            str.StartsWith(_prefix, StringComparison.OrdinalIgnoreCase))
        {
            return ValidationResult.Success;
        }

        return new ValidationResult(
            ErrorMessage ?? $"Value must start with '{_prefix}'");
    }
}

// Use it
public record CreateProject : ICommand<ProjectId>
{
    [StartsWith("PRJ-")]
    public string ProjectCode { get; init; } = string.Empty;
}
```

### Context-Aware Validation

Access request context metadata inside custom validators:

```csharp
public class UniqueEmailAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(
        object? value,
        ValidationContext validationContext)
    {
        // Access Encina context metadata
        var correlationId = validationContext.Items["CorrelationId"] as string;
        var userId = validationContext.Items["UserId"] as string;
        var tenantId = validationContext.Items["TenantId"] as string;

        // Use for tenant-specific validation
        if (tenantId is not null && value is string email)
        {
            // Check uniqueness within tenant
            // (In real code, inject IUserRepository via service provider)
        }

        return ValidationResult.Success;
    }
}
```

### Combining with Other Validation Libraries

You can combine Data Annotations with other validation libraries:

```csharp
// Register both Data Annotations and FluentValidation
services.AddDataAnnotationsValidation();
services.AddEncinaFluentValidation(typeof(CreateUser).Assembly);

// Data Annotations runs first (pipeline order)
// Then FluentValidation runs
// Both must pass for handler to execute
```

## Validation Failure Structure

When validation fails, the `EncinaError` holds:

| Part | Value |
| --- | --- |
| `Message` | `Validation failed for CreateUser with 3 error(s)` (no field texts) |
| Code | `encina.validation.failed` |
| Category | `Validation` (HTTP 400) |
| Details, `encina.validation_errors` | one `ValidationError` (`PropertyName`, `ErrorMessage`) per failure |

No validation exception is attached (`error.GetCause()` is `None`; do not rely on `error.Exception`). Read the field errors with `error.GetValidationErrors()`. Their texts may quote submitted values, so do not log them or return them to clients as they are.

A failure replayed from the inbox or the distributed idempotency cache keeps the `Validation` category (HTTP 400) but not the field errors, so `GetValidationErrors()` returns an empty list. Distributed idempotency also keeps the error code; the inbox reports `inbox.cached_error`.

## How It Works

The centralized `Encina.Validation.ValidationPipelineBehavior<TRequest, TResponse>` intercepts all requests:

1. **Validate**: `DataAnnotationsValidationProvider` validates the whole request graph (see below), calling `Validator.TryValidateObject` with `validateAllProperties: true` on each object it inspects. When a constructor-parameter rule of an object fails, its property and type rules are checked individually instead, so `TryValidateObject` (and with it `IValidatableObject.Validate`) is not called for that object
2. **Enrich Context**: Passes correlation ID, user ID, tenant ID to every validation context
3. **Aggregate Failures**: Collects all validation errors
4. **Short-Circuit**: If validation fails, returns `Left<EncinaError>` with the `EncinaErrorCodes.ValidationFailed` code
5. **Continue**: If validation passes, calls the next pipeline step (handler)

> **Note**: Data Annotations uses the shared `ValidationPipelineBehavior` from `Encina.Validation` through the Orchestrator pattern. The `DataAnnotationsValidationProvider` implements `IValidationProvider` to integrate Data Annotations with the centralized behavior.

### What Is Validated

- **The whole graph**: nested objects, collection elements and dictionary values are validated, and `IValidatableObject` runs on nested objects too. Public readable instance properties of the type and of its base types are validated, including a property hidden by a `new` property of the same name (its own rules run and its value is validated); indexers are skipped. Complex dictionary keys are not validated, only values (LanguageExt `Map` and `HashMap` are the exception, see **Tuples**).
- **Wrapped values**: a `KeyValuePair` or `DictionaryEntry` (its value), a LanguageExt `Option`, `Either` or `Validation` (both `Validation<TFail, TSuccess>` and `Validation<MonoidFail, TFail, TSuccess>`; the value it holds) and a `Lazy<T>` that was already created are validated through their content and add no path segment. A `Lazy<T>` not yet created is not evaluated. `Task<T>` results are not read, and neither are the contents of LanguageExt `OptionAsync` and `EitherAsync`.
- **Memory blocks**: `Memory<T>` and `ReadOnlyMemory<T>` are validated element by element, unless the elements are simple values.
- **Collections of simple values**: a collection whose element type cannot carry rules (strings, enums, primitives and other .NET value types except tuples, key/value pairs, memory blocks and value types that are themselves collections, as in `byte[]`) is not enumerated.
- **Tuples**: the items of a `Tuple` or `ValueTuple` are validated like collection elements, with the item position in the member path (`Value[1].Quantity`). LanguageExt `Map` and `HashMap` enumerate their entries as tuples, so a value has a path such as `Value[0][1].Quantity`.
- **LanguageExt and Newtonsoft collections**: below the request, a collection such as `Seq<T>` is validated through its elements only; its own properties are not inspected.
- **`IValidatableObject` order**: `Validate` runs only when the object's property, type and constructor-parameter rules all pass.
- **Positional records**: attributes on constructor parameters apply to the property of the same name. They are read from the instance constructors of the type and of its base types, whatever their visibility (for example `abstract record Person([Required] string Email)`). A rule on a constructor parameter applies to every property of that name between the type that declares the constructor and the validated type, whatever the property type; when the declaring type does not declare such a property itself, the one it inherits is included. It is not applied only when no public readable property has that name.

  ```csharp
  public record CreateUser([Required][EmailAddress] string Email) : ICommand<UserId>;
  ```

  When a base type has a property that matches a parameter of its constructor only ignoring case, while another property matches it exactly further down (base `Value`, derived `value`, parameter `value` with a validation attribute), validation fails with an error instead of leaving the base property without the rule. The intermediate-type case is not detected: when `Value` is on an intermediate type, `value` on the leaf type and neither on the type that declares the rule, the rule applies only to the exact match. A rule that cannot be evaluated on a value (for example one made for another type) is reported as a validation error for any property or type rule. An exception thrown by `IValidatableObject.Validate` still propagates.

- **Error member paths**: nested failures are reported as `Lines[1].Quantity`. A dictionary value is identified by its position (`Map[0].Quantity`), not by its key.
- **Reference cycles**: an object reached twice is validated once.
- **Depth limit**: fixed at 32 levels (the request is level 0; each property value, element or wrapped value adds one). A deeper graph fails validation. There is no option to change it. Once the limit is reported the walk stops, so no further objects are visited and their errors are not listed. A getter that returns a new instance of its own type on every read (a computed property such as `Money Negated`) makes the chain endless, so such a request is rejected with the depth error.
- **Error limit**: listing stops after 100 errors, with one more entry saying that the limit was reached; the walk then ends.
- **Unreadable members**: a getter or enumerator that throws produces a validation error naming the member, without the exception message. When a getter throws, the attributes and `IValidatableObject` of the object that has it are not run.
- **Framework types**: types in the `System.*` and `Microsoft.*` namespaces below the request are not inspected as objects; wrapped values are still followed and collections are still enumerated, except collections of simple values.

## Performance

- **Zero External Dependencies** - no additional NuGet packages required
- **Graph walk allocates** - also when validation passes; the cost grows with the graph, and a large collection is walked element by element, unless it is a collection of simple values
- **Reflection-based** - slower than FluentValidation's compiled expressions; the property list of each type is cached
- **Transient Lifetime** - behavior instance created per request (stateless)

## Integration with ASP.NET Core

Example of using the field errors in minimal APIs:

```csharp
using Encina;
using Encina.Validation;

app.MapPost("/users", async (CreateUser request, IEncina Encina) =>
{
    var result = await Encina.Send(request);

    return result.Match(
        Right: userId => Results.Created($"/users/{userId}", userId),
        Left: error =>
        {
            var fieldErrors = error.GetValidationErrors();

            // Replayed failures and other errors carry no field errors
            if (fieldErrors.Count == 0)
            {
                return Results.Problem(statusCode: error.GetStatusCode());
            }

            // A generic text per field: ErrorMessage may quote what the user submitted
            return Results.ValidationProblem(fieldErrors
                .Select(e => e.PropertyName ?? string.Empty)
                .Distinct()
                .ToDictionary(field => field, _ => new[] { "The value is not valid." }));
        }
    );
});
```

## When to Use Data Annotations

### ✅ Use Data Annotations When

- **Simple validation rules** - Required fields, email format, ranges
- **Zero dependencies required** - You want built-in .NET validation
- **Attribute-based validation** - You prefer declarative validation on models
- **Legacy code** - Your models already have Data Annotations
- **Quick prototyping** - Fast setup with minimal code

### ❌ Consider FluentValidation When

- **Complex validation logic** - Multi-field validation, business rules
- **Async validation** - Database checks, external API calls
- **Separation of concerns** - You want validators separate from models
- **Composable rules** - Building complex validators from smaller ones
- **Better testing** - Validators as independent, testable units

## Comparison: Data Annotations vs FluentValidation

| Feature | Data Annotations | FluentValidation |
|---------|------------------|------------------|
| **Setup** | ✅ Zero dependencies | Requires NuGet package |
| **Syntax** | Attributes on properties | Fluent API in separate class |
| **Async Validation** | ⚠️ Limited support | ✅ Full async support |
| **Complex Rules** | ❌ Difficult | ✅ Easy |
| **Testing** | ⚠️ Harder (attributes) | ✅ Easy (separate classes) |
| **Separation** | ❌ Coupled to model | ✅ Separate validators |
| **Performance** | ⚠️ Reflection-based | ✅ Compiled expressions |
| **Best For** | Simple CRUD, prototypes | Enterprise apps, CQRS/DDD |

## Best Practices

### ✅ DO

- **Use for simple validation** - Required fields, formats, ranges
- **Combine with FluentValidation** - Use both for layered validation
- **Set clear error messages** - Always provide `ErrorMessage` parameter
- **Use built-in attributes** - Leverage `[EmailAddress]`, `[Range]`, etc.
- **Keep it simple** - Don't put business logic in validation attributes

### ❌ DON'T

- **Don't use for complex validation** - Multi-field rules, business logic
- **Don't do async validation** - Data Annotations doesn't handle it well
- **Don't validate inside handlers** - Let the behavior do it
- **Don't create overly complex custom attributes** - Use FluentValidation instead

## Testing

Testing handlers is simpler because validation is already done:

```csharp
[Fact]
public async Task CreateUserHandler_CreatesUser_WhenRequestIsValid()
{
    // Arrange
    var repository = new InMemoryUserRepository();
    var handler = new CreateUserHandler(repository);
    var request = new CreateUser
    {
        Email = "john@example.com",
        Name = "John Doe",
        Age = 25
    };

    // Act - no need to worry about validation in handler tests!
    var result = await handler.Handle(request, CancellationToken.None);

    // Assert
    result.IsRight.ShouldBeTrue();
    repository.Users.ShouldHaveSingleItem();
}
```

Test validation separately using `Validator.TryValidateObject`:

```csharp
[Fact]
public void CreateUser_Validation_Fails_WhenEmailIsInvalid()
{
    // Arrange
    var request = new CreateUser
    {
        Email = "invalid-email",
        Name = "John",
        Age = 25
    };
    var context = new ValidationContext(request);
    var results = new List<ValidationResult>();

    // Act
    var isValid = Validator.TryValidateObject(
        request,
        context,
        results,
        validateAllProperties: true);

    // Assert
    isValid.ShouldBeFalse();
    results.ShouldContain(r => r.MemberNames.Contains("Email"));
}
```

## Migration from Manual Validation

**Before** (manual validation in handler):

```csharp
public sealed class CreateUserHandler : ICommandHandler<CreateUser, UserId>
{
    public async Task<Either<EncinaError, UserId>> Handle(
        CreateUser request,
        CancellationToken ct)
    {
        // ❌ Manual validation boilerplate
        var context = new ValidationContext(request);
        var results = new List<ValidationResult>();
        if (!Validator.TryValidateObject(request, context, results, true))
        {
            var errors = string.Join(", ", results.Select(r => r.ErrorMessage));
            return EncinaError.New($"Validation failed: {errors}");
        }

        var user = new User(request.Email, request.Name, request.Age);
        await _users.Save(user, ct);
        return user.Id;
    }
}
```

**After** (automatic validation):

```csharp
public sealed class CreateUserHandler : ICommandHandler<CreateUser, UserId>
{
    public async Task<Either<EncinaError, UserId>> Handle(
        CreateUser request,
        CancellationToken ct)
    {
        // ✅ No validation code needed - automatically validated!
        var user = new User(request.Email, request.Name, request.Age);
        await _users.Save(user, ct);
        return user.Id;
    }
}
```

## Contributing

Contributions are welcome! Please read the [contributing guidelines](https://github.com/dlrivada/Encina/blob/main/CONTRIBUTING.md) first.

## License

This project is licensed under the MIT License - see the [LICENSE](https://github.com/dlrivada/Encina/blob/main/LICENSE) file for details.

## Related Packages

- **Encina** - Core Encina library
- **Encina.FluentValidation** - FluentValidation integration (for complex validation)
- **Encina.MiniValidator** - Lightweight validation for Minimal APIs
- **Encina.AspNetCore** - ASP.NET Core integration

## Support

- 📖 [Documentation](https://github.com/dlrivada/Encina)
- 🐛 [Issue Tracker](https://github.com/dlrivada/Encina/issues)
- 💬 [Discussions](https://github.com/dlrivada/Encina/discussions)
