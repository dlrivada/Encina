using Encina.Compliance.DataSubjectRights;

using Shouldly;

namespace Encina.GuardTests.Compliance.DataSubjectRights;

[Trait("Category", "Guard")]
public sealed class PersonalDataLocationGuardTests
{
    [Fact]
    public void ToString_LeavesOutTheSubjectAndTheValue()
    {
        var location = new PersonalDataLocation
        {
            EntityType = typeof(object),
            EntityId = "entity-7f3a",
            SubjectId = "subject-91bc",
            Origin = PersonalDataOrigin.ApplicationStore,
            FieldName = "Email",
            Category = PersonalDataCategory.Contact,
            IsErasable = true,
            IsPortable = false,
            HasLegalRetention = false,
            CurrentValue = "value@example.com"
        };

        var text = location.ToString();

        text.ShouldNotContain("subject-91bc");
        text.ShouldNotContain("value@example.com");
    }
}
