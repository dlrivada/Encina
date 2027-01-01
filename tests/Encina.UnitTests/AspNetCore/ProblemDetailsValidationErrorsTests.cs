using System.Collections.Immutable;
using Encina.AspNetCore;
using Encina.Validation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Encina.UnitTests.AspNetCore;

/// <summary>
/// The <c>errors</c> member of the 400 Problem Details of a validation failure (#3415): generic texts by default,
/// the validator's messages only on opt-in, the <c>""</c> key, the fixed caps with their truncation marker and the
/// fail-closed answer for missing or malformed field errors.
/// </summary>
public sealed class ProblemDetailsValidationErrorsTests
{
    private const string Secret = "submitted-value-4711";

    private static DefaultHttpContext CreateContext(Action<EncinaAspNetCoreOptions>? configure = null)
    {
        var services = new ServiceCollection().Configure<EncinaAspNetCoreOptions>(o => configure?.Invoke(o));
        return new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
    }

    private static EncinaError ValidationFailure(params ValidationError[] fieldErrors) =>
        ValidationFailureWithEntry(ImmutableArray.Create(fieldErrors));

    private static EncinaError ValidationFailureWithEntry(object? entry) =>
        EncinaErrors.Validation(
            $"Validation failed: {Secret}",
            ImmutableDictionary<string, object?>.Empty.Add(EncinaErrorMetadataKeys.ValidationErrors, entry));

    private static ProblemDetails Details(EncinaError error, Action<EncinaAspNetCoreOptions>? configure = null) =>
        error.ToProblemDetails(CreateContext(configure))
            .ShouldBeOfType<ProblemDetailsExtensions.ProblemResult>().Inner.ProblemDetails;

    private static IDictionary<string, string[]> Errors(ProblemDetails details) =>
        details.ShouldBeOfType<ValidationProblemDetails>().Errors;

    [Fact]
    public void Default_ListsEachFieldWithTheGenericText_AndNeverTheMessage()
    {
        var details = Details(ValidationFailure(
            new ValidationError("Name", $"'Name' must not be {Secret}."),
            new ValidationError("Address.City", "'City' must not be empty."),
            new ValidationError("Name", "'Name' is too short.")));

        details.Status.ShouldBe(StatusCodes.Status400BadRequest);
        details.Title.ShouldBe("Bad Request");
        details.Extensions["errorCode"].ShouldBe(EncinaErrorCodes.ValidationFailed);
        var errors = Errors(details);
        errors.Keys.ShouldBe(["Name", "Address.City"]);
        errors["Name"].ShouldBe([ValidationProblemErrors.GenericMessage, ValidationProblemErrors.GenericMessage]);
        errors["Address.City"].ShouldBe([ValidationProblemErrors.GenericMessage]);
        details.Extensions.ShouldNotContainKey(ValidationProblemErrors.TruncatedExtension);
        details.Detail.ShouldBeNull();
    }

    [Fact]
    public void GenericText_IsTheDocumentedOne()
    {
        ValidationProblemErrors.GenericMessage.ShouldBe("The value is not valid.");
    }

    [Fact]
    public void MessagesOn_ListsTheValidatorMessages()
    {
        var details = Details(
            ValidationFailure(
                new ValidationError("Name", "'Name' must not be empty."),
                new ValidationError("Age", "'Age' must be greater than '17'.")),
            o => o.IncludeValidationMessagesInProblemDetails = true);

        var errors = Errors(details);
        errors["Name"].ShouldBe(["'Name' must not be empty."]);
        errors["Age"].ShouldBe(["'Age' must be greater than '17'."]);
    }

    [Fact]
    public void MessagesOn_AnEmptyMessage_FallsBackToTheGenericText()
    {
        var details = Details(
            ValidationFailure(new ValidationError("Name", string.Empty)),
            o => o.IncludeValidationMessagesInProblemDetails = true);

        Errors(details)["Name"].ShouldBe([ValidationProblemErrors.GenericMessage]);
    }

    [Fact]
    public void ErrorsOff_AnswersThe400WithNoErrorsMember()
    {
        var details = Details(
            ValidationFailure(new ValidationError("Name", "'Name' must not be empty.")),
            o =>
            {
                o.IncludeValidationErrorsInProblemDetails = false;
                o.IncludeValidationMessagesInProblemDetails = true;
            });

        details.ShouldNotBeOfType<ValidationProblemDetails>();
        details.Status.ShouldBe(StatusCodes.Status400BadRequest);
        details.Extensions["errorCode"].ShouldBe(EncinaErrorCodes.ValidationFailed);
    }

    [Fact]
    public void AnErrorWithNoProperty_IsListedUnderTheEmptyKey()
    {
        var details = Details(ValidationFailure(
            new ValidationError(null, "The request is invalid."),
            new ValidationError("Name", "'Name' must not be empty.")));

        var errors = Errors(details);
        errors[string.Empty].ShouldBe([ValidationProblemErrors.GenericMessage]);
        errors["Name"].ShouldBe([ValidationProblemErrors.GenericMessage]);
    }

    [Fact]
    public void FieldNames_AreKeptAsTheProviderReportsThem()
    {
        var details = Details(ValidationFailure(
            new ValidationError("Items[0].Sku", "x"),
            new ValidationError("items[0].sku", "y")));

        Errors(details).Keys.ShouldBe(["Items[0].Sku", "items[0].sku"]);
    }

    [Fact]
    public void MoreFieldsThanTheCap_KeepsTheFirstOnes_AndMarksTheTruncation()
    {
        var fieldErrors = Enumerable.Range(0, ValidationProblemErrors.MaxFields + 1)
            .Select(i => new ValidationError($"Field{i}", "m"))
            .ToArray();

        var details = Details(ValidationFailure(fieldErrors));

        var errors = Errors(details);
        errors.Count.ShouldBe(100);
        errors.ShouldContainKey("Field99");
        errors.ShouldNotContainKey("Field100");
        details.Extensions[ValidationProblemErrors.TruncatedExtension].ShouldBe(true);
    }

    [Fact]
    public void ExactlyTheFieldCap_IsNotMarkedAsTruncated()
    {
        var fieldErrors = Enumerable.Range(0, ValidationProblemErrors.MaxFields)
            .Select(i => new ValidationError($"Field{i}", "m"))
            .ToArray();

        var details = Details(ValidationFailure(fieldErrors));

        Errors(details).Count.ShouldBe(100);
        details.Extensions.ShouldNotContainKey(ValidationProblemErrors.TruncatedExtension);
    }

    [Fact]
    public void MoreEntriesThanTheCap_KeepsTheFirstOnesOfTheField_AndMarksTheTruncation()
    {
        var fieldErrors = Enumerable.Range(0, ValidationProblemErrors.MaxEntriesPerField + 1)
            .Select(i => new ValidationError("Name", $"message {i}"))
            .ToArray();

        var details = Details(ValidationFailure(fieldErrors), o => o.IncludeValidationMessagesInProblemDetails = true);

        var entries = Errors(details)["Name"];
        entries.Length.ShouldBe(10);
        entries[^1].ShouldBe("message 9");
        details.Extensions[ValidationProblemErrors.TruncatedExtension].ShouldBe(true);
    }

    [Fact]
    public void ExactlyTheEntryCap_IsNotMarkedAsTruncated()
    {
        var fieldErrors = Enumerable.Range(0, ValidationProblemErrors.MaxEntriesPerField)
            .Select(_ => new ValidationError("Name", "m"))
            .ToArray();

        var details = Details(ValidationFailure(fieldErrors));

        Errors(details)["Name"].Length.ShouldBe(10);
        details.Extensions.ShouldNotContainKey(ValidationProblemErrors.TruncatedExtension);
    }

    [Fact]
    public void ALongFieldName_IsCut_AndMarksTheTruncation()
    {
        var name = new string('a', ValidationProblemErrors.MaxFieldNameLength + 10);

        var details = Details(ValidationFailure(new ValidationError(name, "m")));

        Errors(details).Keys.ShouldHaveSingleItem().ShouldBe(new string('a', 256));
        details.Extensions[ValidationProblemErrors.TruncatedExtension].ShouldBe(true);
    }

    [Fact]
    public void AFieldNameOfTheCapLength_IsNotCut()
    {
        var name = new string('a', ValidationProblemErrors.MaxFieldNameLength);

        var details = Details(ValidationFailure(new ValidationError(name, "m")));

        Errors(details).ShouldContainKey(name);
        details.Extensions.ShouldNotContainKey(ValidationProblemErrors.TruncatedExtension);
    }

    [Fact]
    public void MessagesOn_ALongMessage_IsCut_AndMarksTheTruncation()
    {
        var message = new string('m', ValidationProblemErrors.MaxMessageLength + 1);

        var details = Details(
            ValidationFailure(new ValidationError("Name", message)),
            o => o.IncludeValidationMessagesInProblemDetails = true);

        Errors(details)["Name"].ShouldHaveSingleItem().ShouldBe(new string('m', 512));
        details.Extensions[ValidationProblemErrors.TruncatedExtension].ShouldBe(true);
    }

    [Fact]
    public void MessagesOff_ALongMessage_IsNeitherSentNorMarked()
    {
        var message = new string('m', ValidationProblemErrors.MaxMessageLength + 1);

        var details = Details(ValidationFailure(new ValidationError("Name", message)));

        Errors(details)["Name"].ShouldBe([ValidationProblemErrors.GenericMessage]);
        details.Extensions.ShouldNotContainKey(ValidationProblemErrors.TruncatedExtension);
    }

    [Fact]
    public void Truncate_NeverSplitsASurrogatePair()
    {
        // 'a' followed by U+1F600 (two UTF-16 units); a cut at 2 would keep only the high surrogate.
        var value = "a\U0001F600b";

        var cut = ValidationProblemErrors.Truncate(value, 2, out var truncated);

        cut.ShouldBe("a");
        truncated.ShouldBeTrue();
    }

    [Fact]
    public void AMissingEntry_AnswersThe400WithNoErrorsMember()
    {
        var details = Details(EncinaErrors.Validation("Validation failed."));

        details.ShouldNotBeOfType<ValidationProblemDetails>();
        details.Status.ShouldBe(StatusCodes.Status400BadRequest);
    }

    [Theory]
    [InlineData("not a list")]
    [InlineData(42)]
    [InlineData(null)]
    public void AMalformedEntry_AnswersThe400WithNoErrorsMember(object? entry)
    {
        var details = Details(ValidationFailureWithEntry(entry));

        details.ShouldNotBeOfType<ValidationProblemDetails>();
        details.Status.ShouldBe(StatusCodes.Status400BadRequest);
    }

    [Fact]
    public void ADefaultImmutableArrayEntry_AnswersThe400WithNoErrorsMember()
    {
        var details = Details(ValidationFailureWithEntry(default(ImmutableArray<ValidationError>)));

        details.ShouldNotBeOfType<ValidationProblemDetails>();
        details.Status.ShouldBe(StatusCodes.Status400BadRequest);
    }

    [Fact]
    public void AnEmptyList_AnswersThe400WithNoErrorsMember()
    {
        var details = Details(ValidationFailure());

        details.ShouldNotBeOfType<ValidationProblemDetails>();
    }

    [Fact]
    public void NullEntriesOfTheList_AreSkipped()
    {
        var details = Details(ValidationFailureWithEntry(
            new List<ValidationError> { null!, new("Name", "m"), null! }));

        Errors(details).Keys.ShouldBe(["Name"]);
    }

    [Fact]
    public void OnlyNullEntries_AnswersThe400WithNoErrorsMember()
    {
        var details = Details(ValidationFailureWithEntry(new List<ValidationError> { null! }));

        details.ShouldNotBeOfType<ValidationProblemDetails>();
        details.Status.ShouldBe(StatusCodes.Status400BadRequest);
    }

    [Fact]
    public void ANonValidationError_IsUnchanged_EvenWhenItCarriesTheEntry()
    {
        var error = EncinaErrors.Create(
            "order.not_found",
            ErrorCategory.NotFound,
            "Not found.",
            details: ImmutableDictionary<string, object?>.Empty.Add(
                EncinaErrorMetadataKeys.ValidationErrors,
                ImmutableArray.Create(new ValidationError("Id", "m"))));

        var details = Details(error);

        details.ShouldNotBeOfType<ValidationProblemDetails>();
        details.Status.ShouldBe(StatusCodes.Status404NotFound);
        details.Extensions.ShouldNotContainKey(ValidationProblemErrors.TruncatedExtension);
    }

    [Fact]
    public void WithoutRegisteredOptions_TheDefaultsApply()
    {
        var context = new DefaultHttpContext { RequestServices = new ServiceCollection().BuildServiceProvider() };

        var details = ValidationFailure(new ValidationError("Name", Secret)).ToProblemDetails(context)
            .ShouldBeOfType<ProblemDetailsExtensions.ProblemResult>().Inner.ProblemDetails;

        Errors(details)["Name"].ShouldBe([ValidationProblemErrors.GenericMessage]);
    }

    [Fact]
    public async Task TheWrittenBody_HasTheErrorsMember_AndNeverTheSubmittedValue()
    {
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider()
        };
        context.Response.Body = new MemoryStream();

        await ValidationFailure(new ValidationError("Name", $"'Name' must not be {Secret}."))
            .ToProblemDetails(context)
            .ExecuteAsync(context);

        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        context.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        body.ShouldContain("\"errors\":{\"Name\":[\"The value is not valid.\"]}");
        body.ShouldNotContain(Secret);
        body.ShouldNotContain(ValidationProblemErrors.TruncatedExtension);
    }
}
