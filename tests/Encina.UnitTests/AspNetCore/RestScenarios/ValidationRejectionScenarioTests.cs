using System.ComponentModel.DataAnnotations;
using Encina.DataAnnotations;
using Encina.FluentValidation;
using Encina.MiniValidator;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Encina.UnitTests.AspNetCore.RestScenarios;

/// <summary>
/// A command rejected by each validation package answers 400 with the validation error code, through the
/// real provider, orchestrator and behavior (#5885).
/// </summary>
/// <remarks>Only the status and the error code are asserted: the message and field errors are #3415's.</remarks>
public sealed class ValidationRejectionScenarioTests
{
    public sealed record FluentRegisterCommand(string? Name) : ICommand<string>;

    public sealed class FluentRegisterCommandValidator : AbstractValidator<FluentRegisterCommand>
    {
        public FluentRegisterCommandValidator() => RuleFor(command => command.Name).NotEmpty();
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
        accepted.Status.ShouldBe(StatusCodes.Status200OK);
    }
}
