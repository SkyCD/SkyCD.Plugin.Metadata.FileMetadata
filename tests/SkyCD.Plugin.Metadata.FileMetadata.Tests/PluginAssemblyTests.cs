using System.Reflection;
using SkyCD.Testing;
using Xunit;

namespace SkyCD.Plugin.Metadata.FileMetadata.Tests;

public sealed class PluginAssemblyTests
{
    [Fact]
    public void AssemblyExposesPluginCapabilities()
    {
        var metadata = PluginAssemblyMetadata.Inspect(Assembly.Load("SkyCD.Plugin.Metadata.FileMetadata"));

        Assert.NotEmpty(metadata.CapabilityTypes);
    }
}
