using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Encina.AspNetCore;
using Encina.DataAnnotations;
using Encina.FluentValidation;
using Encina.MiniValidator;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Encina.UnitTests.AspNetCore.RestScenarios;

/// <summary>
/// A command rejected by each validation package answers 400 with the validation error code and the field errors,
/// through the real provider, orchestrator and behavior (#5885, #3415).
/// </summary>
public sealed class ValidationRejectionScenarioTests
{
    // An explicit message: the default FluentValidation text follows the culture of the test run.
    private const string NameRequired = "Name is required.";

    public sealed record FluentRegisterCommand(string? Name) : ICommand<string>;

    public sealed class FluentRegisterCommandValidator : AbstractValidator<FluentRegisterCommand>
    {
        public FluentRegisterCommandValidator() => RuleFor(command => command.Name).NotEmpty().WithMessage(NameRequired);
    }

    public sealed record AnnotatedRegisterCommand([property: Required] string? Name) : ICommand<string>;

    public sealed record MiniRegisterCommand([property: Required] string? Name) : ICommand<string>;

    public sealed class FluentRegisterHandler : IRequestHandler<FluentRegisterCommand, string>
    {
        public Task<Either<EncinaError, string>> Handle(FluentRegisterCommand request, CancellationToken cancellationToken) =>
            Task.FromResult<Either<EncinaError, string>>(request.Name!);
    }

    public sealed class AnnotatedRegisterHandler : IRequestHandler<AnnotatedRegisterCommand, string>
    {
        public Task<Either<EncinaError, string>> Handle(AnnotatedRegisterCommand request, CancellationToken cancellationToken) =>
            Task.FromResult<Either<EncinaError, string>>(request.Name!);
    }

    public sealed class MiniRegisterHandler : IRequestHandler<MiniRegisterCommand, string>
    {
        public Task<Either<EncinaError, string>> Handle(MiniRegisterCommand request, CancellationToken cancellationToken) =>
            Task.FromResult<Either<EncinaError, string>>(request.Name!);
    }

    [Fact]
    public async Task ACommandRejectedByFluentValidation_Answers400WithTheValidationCode()
    {
        await using var app = await RestScenarioHost.StartAsync(
            services =>
            {
                services.AddEncinaFluentValidation(typeof(FluentRegisterCommandValidator).Assembly);
                services.AddScoped<IRequestHandler<FluentRegisterCommand, string>, FluentRegisterHandler>();
            },
            Map<FluentRegisterCommand>);

        await AssertRejectsOnlyTheInvalidCommandAsync(app);
    }

    [Fact]
    public async Task ACommandRejectedByDataAnnotations_Answers400WithTheValidationCode()
    {
        await using var app = await RestScenarioHost.StartAsync(
            services =>
            {
                services.AddDataAnnotationsValidation();
                services.AddScoped<IRequestHandler<AnnotatedRegisterCommand, string>, AnnotatedRegisterHandler>();
            },
            Map<AnnotatedRegisterCommand>);

        await AssertRejectsOnlyTheInvalidCommandAsync(app);
    }

    [Fact]
    public async Task ACommandRejectedByMiniValidator_Answers400WithTheValidationCode()
    {
        await using var app = await RestScenarioHost.StartAsync(
            services =>
            {
                services.AddMiniValidation();
                services.AddScoped<IRequestHandler<MiniRegisterCommand, string>, MiniRegisterHandler>();
            },
            Map<MiniRegisterCommand>);

        await AssertRejectsOnlyTheInvalidCommandAsync(app);
    }

    [Fact]
    public async Task ACommandRejectedWithMessagesOn_ListsTheValidatorMessage()
    {
        await using var app = await RestScenarioHost.StartAsync(
            services =>
            {
                services.Configure<EncinaAspNetCoreOptions>(o => o.IncludeValidationMessagesInProblemDetails = true);
                services.AddEncinaFluentValidation(typeof(FluentRegisterCommandValidator).Assembly);
                services.AddScoped<IRequestHandler<FluentRegisterCommand, string>, FluentRegisterHandler>();
            },
            Map<FluentRegisterCommand>);

        var rejected = await app.PostAsync("/register", new { name = "" });

        rejected.Status.ShouldBe(StatusCodes.Status400BadRequest);
        ReadErrors(rejected.Body)["Name"].ShouldBe([NameRequired]);
    }

    [Fact]
    public async Task ACommandRejectedWithErrorsOff_Answers400WithNoErrorsMember()
    {
        await using var app = await RestScenarioHost.StartAsync(
            services =>
            {
                services.Configure<EncinaAspNetCoreOptions>(o => o.IncludeValidationErrorsInProblemDetails = false);
                services.AddEncinaFluentValidation(typeof(FluentRegisterCommandValidator).Assembly);
                services.AddScoped<IRequestHandler<FluentRegisterCommand, string>, FluentRegisterHandler>();
            },
            Map<FluentRegisterCommand>);

        var rejected = await app.PostAsync("/register", new { name = "" });

        rejected.Status.ShouldBe(StatusCodes.Status400BadRequest);
        rejected.ErrorCode.ShouldBe(EncinaErrorCodes.ValidationFailed);
        using var document = JsonDocument.Parse(rejected.Body);
        document.RootElement.TryGetProperty("errors", out _).ShouldBeFalse();
    }

    private static Dictionary<string, string[]> ReadErrors(string body)
    {
        using var document = JsonDocument.Parse(body);
        document.RootElement.TryGetProperty("errorsTruncated", out _).ShouldBeFalse();
        return document.RootElement.GetProperty("errors")
            .Deserialize<Dictionary<string, string[]>>()
            .ShouldNotBeNull();
    }

    private static void Map<TCommand>(WebApplication app)
        where TCommand : ICommand<string> =>
        app.MapPost("/register", async (TCommand command, IEncina encina, HttpContext httpContext) =>
            (await encina.Send(command, httpContext.RequestAborted)).ToRestResult(httpContext));

    private static async Task AssertRejectsOnlyTheInvalidCommandAsync(WebApplication app)
    {
        var rejected = await app.PostAsync("/register", new { name = "" });
        // The control proves the 400 comes from the rule, not from a host that rejects everything.
        var accepted = await app.PostAsync("/register", new { name = "alice" });

        rejected.Status.ShouldBe(StatusCodes.Status400BadRequest);
        rejected.ErrorCode.ShouldBe(EncinaErrorCodes.ValidationFailed);
        // The field errors carry the property path the provider reports and, by default, the generic text (#3415).
        var errors = ReadErrors(rejected.Body);
        errors.Keys.ShouldBe(["Name"]);
        errors["Name"].ShouldBe(["The value is not valid."]);
        accepted.Status.ShouldBe(StatusCodes.Status200OK);
    }
}
