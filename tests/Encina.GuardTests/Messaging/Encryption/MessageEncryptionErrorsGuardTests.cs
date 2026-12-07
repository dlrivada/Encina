using Encina.Messaging.Encryption;
using Shouldly;

namespace Encina.GuardTests.Messaging.Encryption;

/// <summary>
/// The factories of <see cref="MessageEncryptionErrors"/> check no argument: their optional parameters accept null
/// and still produce a categorized error.
/// </summary>
public class MessageEncryptionErrorsGuardTests
{
    [Fact]
    public void FactoriesWithOptionalArguments_NullArguments_ReturnCategorizedErrors()
    {
        var errors = new (EncinaError Error, string Code)[]
        {
            (MessageEncryptionErrors.EncryptionFailed(null, null), MessageEncryptionErrors.EncryptionFailedCode),
            (MessageEncryptionErrors.DecryptionFailed("key-1", null, null), MessageEncryptionErrors.DecryptionFailedCode),
            (MessageEncryptionErrors.InvalidPayload(null), MessageEncryptionErrors.InvalidPayloadCode),
            (MessageEncryptionErrors.SerializationFailed(null, null), MessageEncryptionErrors.SerializationFailedCode),
            (MessageEncryptionErrors.DeserializationFailed(null, null), MessageEncryptionErrors.DeserializationFailedCode),
            (MessageEncryptionErrors.ProviderUnavailable(null, null), MessageEncryptionErrors.ProviderUnavailableCode)
        };

        foreach (var (error, code) in errors)
        {
            error.GetCode().IfNone("<none>").ShouldBe(code);
            error.GetCategory().ShouldBe(ErrorCategory.Internal);
        }
    }

    [Fact]
    public void TenantKeyResolutionFailed_NullException_ReturnsCategorizedError()
    {
        var error = MessageEncryptionErrors.TenantKeyResolutionFailed("tenant-1", null);

        error.GetCode().IfNone("<none>").ShouldBe(MessageEncryptionErrors.TenantKeyResolutionFailedCode);
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
    }
}
