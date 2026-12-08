using System.Reflection;

namespace Tetris.Core.Tests;

[TestClass]
public sealed class ArchitectureTests
{
    [TestMethod]
    public void CoreDoesNotDependOnOuterLayers()
    {
        Assembly core = typeof(AssemblyMarker).Assembly;
        string[] references = core.GetReferencedAssemblies()
            .Select(name => name.Name ?? string.Empty)
            .ToArray();

        CollectionAssert.DoesNotContain(references, "Tetris.Application");
        CollectionAssert.DoesNotContain(references, "Tetris.Infrastructure");
        CollectionAssert.DoesNotContain(references, "Tetris.Wpf");
        Assert.IsFalse(references.Any(name => name.StartsWith("Presentation", StringComparison.Ordinal)));
    }
}
