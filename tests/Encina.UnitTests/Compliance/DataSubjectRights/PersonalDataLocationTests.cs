using Encina.Compliance.DataSubjectRights;

using Shouldly;

namespace Encina.UnitTests.Compliance.DataSubjectRights;

public sealed class PersonalDataLocationTests
{
    [Fact]
    public void ToString_PrintsNeitherTheSubjectNorTheValueNorTheEntityId()
    {
        var location = new PersonalDataLocation
        {
            EntityType = typeof(PersonalDataLocationTests),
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

        text.ShouldContain("Email");
        text.ShouldContain(nameof(PersonalDataOrigin.ApplicationStore));
        text.ShouldNotContain("subject-91bc");
        text.ShouldNotContain("entity-7f3a");
        text.ShouldNotContain("value@example.com");
    }
}
