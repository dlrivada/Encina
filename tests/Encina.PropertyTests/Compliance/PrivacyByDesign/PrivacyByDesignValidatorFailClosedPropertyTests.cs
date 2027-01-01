using Encina.Compliance.PrivacyByDesign;
using Encina.Compliance.PrivacyByDesign.Model;

using FsCheck.Xunit;

using LanguageExt;

using Microsoft.Extensions.Logging.Abstractions;

using static LanguageExt.Prelude;

namespace Encina.PropertyTests.Compliance.PrivacyByDesign;

/// <summary>
/// Property-based tests for <c>DefaultPrivacyByDesignValidator</c>: a validation in which any check
/// could not run is never reported as a result.
/// </summary>
public class PrivacyByDesignValidatorFailClosedPropertyTests
{
    /// <summary>
    /// Invariant: ValidateAsync returns Right if and only if the minimization analysis, the purpose
    /// registry lookup and the defaults inspection all succeed.
    /// </summary>
    [Property(MaxTest = 20)]
    public bool Validate_IsRight_IffEveryCheckRuns(string? productId) =>
        // Each random request is tried against all eight combinations of failing checks.
        Enumerable.Range(0, 8).All(mask =>
        {
            var analysisFails = (mask & 1) != 0;
            var lookupFails = (mask & 2) != 0;
            var defaultsFail = (mask & 4) != 0;

            var sut = new DefaultPrivacyByDesignValidator(
                new StubAnalyzer(analysisFails, defaultsFail),
                new StubRegistry(lookupFails),
                TimeProvider.System,
                NullLogger<DefaultPrivacyByDesignValidator>.Instance);

            var result = sut.ValidateAsync(new OrderRequest(productId)).AsTask().GetAwaiter().GetResult();

            return result.IsRight == (mask == 0);
        });

    /// <summary>
    /// Invariant: a declared purpose that is not in the registry is never reported as a result,
    /// whatever the request carries.
    /// </summary>
    [Property(MaxTest = 20)]
    public bool Validate_UnregisteredPurpose_IsAlwaysLeft(string? productId)
    {
        var sut = new DefaultPrivacyByDesignValidator(
            new StubAnalyzer(analysisFails: false, defaultsFail: false),
            new EmptyRegistry(),
            TimeProvider.System,
            NullLogger<DefaultPrivacyByDesignValidator>.Instance);

        var result = sut.ValidateAsync(new OrderRequest(productId)).AsTask().GetAwaiter().GetResult();

        return result.IsLeft
            && ((EncinaError)result).GetCode().IfNone(string.Empty) == PrivacyByDesignErrors.PurposeNotRegisteredCode;
    }

    private sealed class EmptyRegistry : IPurposeRegistry
    {
        public ValueTask<Either<EncinaError, Option<PurposeDefinition>>> GetPurposeAsync(
            string purposeName, string? moduleId = null, CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(Right<EncinaError, Option<PurposeDefinition>>(Option<PurposeDefinition>.None));

        public ValueTask<Either<EncinaError, IReadOnlyList<PurposeDefinition>>> GetAllPurposesAsync(
            string? moduleId = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public ValueTask<Either<EncinaError, Unit>> RegisterPurposeAsync(
            PurposeDefinition purpose, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public ValueTask<Either<EncinaError, Unit>> RemovePurposeAsync(
            string purposeId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    [EnforceDataMinimization(Purpose = "Order Processing")]
    private sealed record OrderRequest(string? ProductId);

    private static EncinaError Failure() => EncinaErrors.Create("test.check_failed", "check failed");

    private sealed class StubAnalyzer(bool analysisFails, bool defaultsFail) : IDataMinimizationAnalyzer
    {
        public ValueTask<Either<EncinaError, MinimizationReport>> AnalyzeAsync<TRequest>(
            TRequest request, CancellationToken cancellationToken = default)
            where TRequest : notnull =>
            ValueTask.FromResult(analysisFails
                ? Left<EncinaError, MinimizationReport>(Failure())
                : Right<EncinaError, MinimizationReport>(new MinimizationReport
                {
                    RequestTypeName = typeof(TRequest).Name,
                    NecessaryFields = [],
                    UnnecessaryFields = [],
                    MinimizationScore = 1.0,
                    Recommendations = [],
                    AnalyzedAtUtc = TimeProvider.System.GetUtcNow(),
                }));

        public ValueTask<Either<EncinaError, IReadOnlyList<DefaultPrivacyFieldInfo>>> InspectDefaultsAsync<TRequest>(
            TRequest request, CancellationToken cancellationToken = default)
            where TRequest : notnull =>
            ValueTask.FromResult(defaultsFail
                ? Left<EncinaError, IReadOnlyList<DefaultPrivacyFieldInfo>>(Failure())
                : Right<EncinaError, IReadOnlyList<DefaultPrivacyFieldInfo>>([]));
    }

    private sealed class StubRegistry(bool lookupFails) : IPurposeRegistry
    {
        public ValueTask<Either<EncinaError, Option<PurposeDefinition>>> GetPurposeAsync(
            string purposeName, string? moduleId = null, CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(lookupFails
                ? Left<EncinaError, Option<PurposeDefinition>>(Failure())
                : Right<EncinaError, Option<PurposeDefinition>>(Some(new PurposeDefinition
                {
                    PurposeId = "p-1",
                    Name = purposeName,
                    Description = "Test",
                    LegalBasis = "Contract",
                    AllowedFields = ["ProductId"],
                    CreatedAtUtc = TimeProvider.System.GetUtcNow(),
                })));

        public ValueTask<Either<EncinaError, IReadOnlyList<PurposeDefinition>>> GetAllPurposesAsync(
            string? moduleId = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public ValueTask<Either<EncinaError, Unit>> RegisterPurposeAsync(
            PurposeDefinition purpose, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public ValueTask<Either<EncinaError, Unit>> RemovePurposeAsync(
            string purposeId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
