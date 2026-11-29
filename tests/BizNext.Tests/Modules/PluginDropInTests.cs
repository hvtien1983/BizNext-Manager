using System.IO;
using System.Windows;
using System.Windows.Controls;
using BizNext.Infrastructure.Modules;
using BizNext.PluginSample;
using BizNext.Tests.TestSupport;

namespace BizNext.Tests.Modules;

public sealed class PluginDropInTests
{
    [Fact]
    public void ExternalAssemblyWithManifestLoadsWithoutShellOrDesignSystem()
    {
        using var temp = new TemporaryDirectory();
        var assemblyPath = Path.Combine(temp.Path, "BizNext.PluginSample.dll");
        File.Copy(typeof(SampleModule).Assembly.Location, assemblyPath, overwrite: true);
        File.WriteAllText(
            Path.Combine(temp.Path, "modules.json"),
            """
            [
              {
                "id": "plugin.sample",
                "type": "BizNext.PluginSample.SampleModule",
                "assembly": "BizNext.PluginSample.dll",
                "enabled": true
              }
            ]
            """);

        var result = PluginModuleLoader.Load(temp.Path);

        Assert.Empty(result.Errors);
        var module = Assert.Single(result.Modules);
        Assert.Equal("plugin.sample", module.Metadata.Id);
        Assert.Equal("Plugin Sample", module.Metadata.Name);
        Assert.Empty(module.WidgetDescriptors);
        Assert.Null(module.CreateWidgetProvider("missing"));

        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var view = module.CreateView();
                Assert.IsType<TextBlock>(view);
            }
            catch (Exception exception)
            {
                error = exception;
            }
        })
        {
            IsBackground = true
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (error is not null)
        {
            throw new InvalidOperationException("Plugin drop-in view failed.", error);
        }
    }
}