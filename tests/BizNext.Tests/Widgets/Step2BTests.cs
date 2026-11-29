using System.IO;
using System.Text.Json;
using BizNext.Contracts.Widgets;
using BizNext.Infrastructure.Storage;
using BizNext.Widgets;
using BizNext.Tests.TestSupport;

namespace BizNext.Tests.Widgets;

public sealed class Step2BTests
{
    private static WidgetDescriptor Descriptor(string id) =>
        new(id, id.ToUpperInvariant(), "status", "notes",
            WidgetSize.Small,
            [WidgetSize.Small, WidgetSize.Wide]);

    [Fact]
    public void RegistryRejectsDuplicateIdAndLooksUpWithoutCase()
    {
        var registry = new WidgetRegistry([Descriptor("weather"), Descriptor("calendar")]);

        Assert.Equal(2, registry.Descriptors.Count);
        Assert.True(registry.TryGet("WEATHER", out var found));
        Assert.Equal("weather", found.Id);
        Assert.Equal("weather", registry.GetRequired("Weather").Id);
        Assert.Throws<KeyNotFoundException>(() => registry.GetRequired("missing"));
        Assert.Throws<InvalidOperationException>(() => new WidgetRegistry([Descriptor("notes"), Descriptor("NOTES")]));
    }

    [Fact]
    public void DescriptorDefaultsToModuleOwner()
    {
        Assert.Equal(WidgetOwnerKind.Module, Descriptor("weather").Owner);
        Assert.Equal(WidgetSize.Small, Descriptor("weather").MinSize);
        Assert.Equal(WidgetSize.Large, Descriptor("weather").MaxSize);
        var standalone = new WidgetDescriptor(
            "clock", "Đồng hồ", "clock", string.Empty,
            WidgetSize.Small,
            [WidgetSize.Small],
            WidgetOwnerKind.Standalone);
        Assert.Equal(WidgetOwnerKind.Standalone, standalone.Owner);
    }

    [Fact]
    public async Task LayoutStoreDefaultsWhenMissingAndRoundTrips()
    {
        using var temp = new TemporaryDirectory();
        var path = Path.Combine(temp.Path, "dashboard-layout.json");
        var store = new DashboardLayoutStore(new JsonFileStorage(), path);

        var empty = await store.LoadAsync();
        Assert.Same(DashboardLayout.Empty, empty);

        var layout = new DashboardLayout(
            2,
            [new WidgetInstance("i-1", "weather", 0, 0, WidgetSize.Wide,
                new Dictionary<string, string> { ["city"] = "Hanoi" })]);

        await store.SaveAsync(layout);

        var loaded = await store.LoadAsync();
        Assert.Equal(2, loaded.Version);
        var instance = Assert.Single(loaded.Instances);
        Assert.Equal("weather", instance.WidgetId);
        Assert.Equal(WidgetSize.Wide, instance.Size);
        Assert.Equal("Hanoi", instance.Settings["city"]);
    }

    [Fact]
    public async Task LayoutStoreRejectsInvalidInstance()
    {
        using var temp = new TemporaryDirectory();
        var path = Path.Combine(temp.Path, "dashboard-layout.json");
        await File.WriteAllTextAsync(
            path,
            "{\"Version\":1,\"Instances\":[{\"InstanceId\":\"i\",\"WidgetId\":\"w\",\"Row\":-1,\"Column\":0,\"Size\":0,\"Settings\":{}}]}");
        var store = new DashboardLayoutStore(new JsonFileStorage(), path);

        var error = await Assert.ThrowsAsync<InvalidDataException>(() => store.LoadAsync());
        Assert.Contains("invalid", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LayoutStoreMigratesLegacyEnumSize()
    {
        using var temp = new TemporaryDirectory();
        var path = Path.Combine(temp.Path, "dashboard-layout.json");
        await File.WriteAllTextAsync(
            path,
            "{\"Version\":1,\"Instances\":[{\"InstanceId\":\"i\",\"WidgetId\":\"w\",\"Row\":0,\"Column\":0,\"Size\":1,\"Settings\":{}}]}");
        var store = new DashboardLayoutStore(new JsonFileStorage(), path);

        var loaded = await store.LoadAsync();

        Assert.Equal(WidgetSize.Wide, Assert.Single(loaded.Instances).Size);
    }

    [Fact]
    public async Task LayoutStoreRejectsNewerSchemaVersion()
    {
        using var temp = new TemporaryDirectory();
        var path = Path.Combine(temp.Path, "dashboard-layout.json");
        await File.WriteAllTextAsync(path, "{\"Version\":3,\"Instances\":[]}");
        var store = new DashboardLayoutStore(new JsonFileStorage(), path);

        var error = await Assert.ThrowsAsync<InvalidDataException>(() => store.LoadAsync());
        Assert.Contains("newer", error.Message, StringComparison.OrdinalIgnoreCase);
    }
}