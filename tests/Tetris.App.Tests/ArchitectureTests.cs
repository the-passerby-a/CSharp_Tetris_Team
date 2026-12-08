using System.Reflection;

namespace Tetris.App.Tests;

[TestClass]
public sealed class ArchitectureTests
{
    [TestMethod]
    public void ApplicationDoesNotDependOnInfrastructureOrWpf()
    {
        Assembly application = typeof(Tetris.Application.AssemblyMarker).Assembly;
        string[] references = application.GetReferencedAssemblies()
            .Select(name => name.Name ?? string.Empty)
            .ToArray();

        CollectionAssert.DoesNotContain(references, "Tetris.Infrastructure");
        CollectionAssert.DoesNotContain(references, "Tetris.Wpf");
    }

    [TestMethod]
    public void InfrastructureDoesNotDependOnWpf()
    {
        Assembly infrastructure = typeof(Tetris.Infrastructure.AssemblyMarker).Assembly;
        string[] references = infrastructure.GetReferencedAssemblies()
            .Select(name => name.Name ?? string.Empty)
            .ToArray();

        CollectionAssert.DoesNotContain(references, "Tetris.Wpf");
    }
}
