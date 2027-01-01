using Encina.Testing.Mutations;

namespace Encina.GuardTests.Testing.Mutations;

/// <summary>
/// Guard tests for <see cref="NeedsMutationCoverageAttribute"/> and <see cref="MutationKillerAttribute"/>:
/// null, empty and whitespace arguments are rejected.
/// </summary>
public class MutationAttributesGuardTests
{
    public class NeedsMutationCoverageGuards
    {
        [Fact]
        public void NullReason_Throws()
        {
            Should.Throw<ArgumentNullException>(() =>
                new NeedsMutationCoverageAttribute(null!)).ParamName.ShouldBe("reason");
        }

        [Fact]
        public void EmptyReason_Throws()
        {
            Should.Throw<ArgumentException>(() =>
                new NeedsMutationCoverageAttribute(string.Empty)).ParamName.ShouldBe("reason");
        }

        [Fact]
        public void WhitespaceReason_Throws()
        {
            Should.Throw<ArgumentException>(() =>
                new NeedsMutationCoverageAttribute("   ")).ParamName.ShouldBe("reason");
        }

        [Theory]
        [InlineData("\t")]
        [InlineData("\n")]
        [InlineData("\r\n")]
        [InlineData("  \t  ")]
        public void VariousWhitespaceReason_Throws(string whitespace)
        {
            Should.Throw<ArgumentException>(() =>
                new NeedsMutationCoverageAttribute(whitespace)).ParamName.ShouldBe("reason");
        }
    }

    public class MutationKillerGuards
    {
        [Fact]
        public void NullMutationType_Throws()
        {
            Should.Throw<ArgumentNullException>(() =>
                new MutationKillerAttribute(null!)).ParamName.ShouldBe("mutationType");
        }

        [Fact]
        public void EmptyMutationType_Throws()
        {
            Should.Throw<ArgumentException>(() =>
                new MutationKillerAttribute(string.Empty)).ParamName.ShouldBe("mutationType");
        }

        [Fact]
        public void WhitespaceMutationType_Throws()
        {
            Should.Throw<ArgumentException>(() =>
                new MutationKillerAttribute("   ")).ParamName.ShouldBe("mutationType");
        }

        [Theory]
        [InlineData("\t")]
        [InlineData("\n")]
        [InlineData("\r\n")]
        [InlineData("  \t  ")]
        public void VariousWhitespaceMutationType_Throws(string whitespace)
        {
            Should.Throw<ArgumentException>(() =>
                new MutationKillerAttribute(whitespace)).ParamName.ShouldBe("mutationType");
        }
    }
}
