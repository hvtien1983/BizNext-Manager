using System.IO;
using BizNext.Infrastructure.Modules;
using BizNext.Tests.TestSupport;

namespace BizNext.Tests.Modules;

public sealed class ModuleManifestTests
{
    [Fact]
    public void CatalogReadsEnabledManifests()
    {
        using var temp = new TemporaryDirectory();
        File.WriteAllText(
            Path.Combine(temp.Path, "modules.json"),
            """
            [
              { "id": "demo", "type": "Demo.Module", "assembly": "Demo.dll", "enabled": true },
              { "id": "off", "type": "Off.Module", "assembly": "Off.dll", "enabled": false }
            ]
            """);

        var manifests = ModuleManifestCatalog.Load(temp.Path);

        var manifest = Assert.Single(manifests);
        Assert.Equal("demo", manifest.Id);
        Assert.Equal("Demo.Module", manifest.Type);
    }

    [Fact]
    public void CatalogReturnsEmptyWhenDirectoryOrManifestMissing()
    {
        using var temp = new TemporaryDirectory();

        Assert.Empty(ModuleManifestCatalog.Load(Path.Combine(temp.Path, "missing")));
        Assert.Empty(ModuleManifestCatalog.Load(temp.Path));
    }
}