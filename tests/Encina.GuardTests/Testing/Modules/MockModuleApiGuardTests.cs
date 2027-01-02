using Encina.Testing.Modules;

namespace Encina.GuardTests.Testing.Modules;

/// <summary>
/// Argument guards of <see cref="MockModuleApi{TModuleApi}"/>.
/// </summary>
public class MockModuleApiGuardTests
{
    public class SetupGuards
    {
        [Fact]
        public void NullMethodName_Throws()
        {
            var mock = new MockModuleApi<ITestApi>();

            Should.Throw<ArgumentNullException>(() =>
                mock.Setup(null!, new Func<string>(() => "ok")))
                .ParamName.ShouldBe("methodName");
        }

        [Fact]
        public void NullImplementation_Throws()
        {
            var mock = new MockModuleApi<ITestApi>();

            Should.Throw<ArgumentNullException>(() =>
                mock.Setup("GetData", null!))
                .ParamName.ShouldBe("implementation");
        }
    }

    public class SetupPropertyGuards
    {
        [Fact]
        public void NullPropertyName_Throws()
        {
            var mock = new MockModuleApi<ITestApi>();

            Should.Throw<ArgumentNullException>(() =>
                mock.SetupProperty(null!, "value"))
                .ParamName.ShouldBe("propertyName");
        }
    }

    public interface ITestApi
    {
        string GetData();
    }
}
