using System.Windows;
using System.Windows.Controls;
using BizNext.Contracts.Settings;
using BizNext.Infrastructure.Settings;

namespace BizNext.Tests.Settings;

public sealed class ModuleSettingsRegistryTests
{
    [Fact]
    public void RegistryLooksUpProvidersAndRejectsDuplicates()
    {
        var registry = new ModuleSettingsRegistry([new FakeProvider("a"), new FakeProvider("b")]);

        Assert.Equal(2, registry.Providers.Count);
        Assert.True(registry.TryGet("A", out var provider));
        Assert.Equal("a", provider.ModuleId);
        Assert.Throws<InvalidOperationException>(() =>
            new ModuleSettingsRegistry([new FakeProvider("a"), new FakeProvider("A")]));
    }

    private sealed class FakeProvider : IModuleSettingsProvider
    {
        public FakeProvider(string moduleId) => ModuleId = moduleId;

        public string ModuleId { get; }

        public string Title => ModuleId;

        public FrameworkElement CreateView() => new Border();

        public Task SaveAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}