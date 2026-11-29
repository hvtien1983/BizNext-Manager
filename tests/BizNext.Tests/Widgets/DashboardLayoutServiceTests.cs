using BizNext.Contracts.Widgets;
using BizNext.Widgets;

namespace BizNext.Tests.Widgets;

public sealed class DashboardLayoutServiceTests
{
    private static WidgetSize Size(int columns, int rows) => new(columns, rows);

    private static WidgetDescriptor Descriptor(
        string id,
        WidgetSize defaultSize,
        WidgetSize minSize,
        WidgetSize maxSize,
        params WidgetSize[] supportedSizes) =>
        new(id, id, "test", "module", defaultSize, supportedSizes,
            minSize: minSize, maxSize: maxSize);

    private static WidgetRegistry Registry(params WidgetDescriptor[] descriptors) =>
        new(descriptors);

    [Fact]
    public void AddUsesFirstFreeSlotWithoutOverlap()
    {
        var service = new DashboardLayoutService(
            Registry(
                Descriptor("a", Size(1, 1), Size(1, 1), Size(1, 1), Size(1, 1)),
                Descriptor("b", Size(2, 1), Size(1, 1), Size(2, 1), Size(2, 1))));

        var first = service.Add("a", Size(1, 1));
        var second = service.Add("b", Size(2, 1));

        Assert.True(first.Success);
        Assert.True(second.Success);
        Assert.Equal(2, service.Instances.Count);
        Assert.False(service.CanPlace(0, 0, 1, 1));
        Assert.False(service.CanPlace(0, 1, 2, 1));
        Assert.True(service.CanPlace(1, 0, 2, 1));
    }

    [Fact]
    public void AddRejectsUnknownWidgetAndUnsupportedSize()
    {
        var service = new DashboardLayoutService(
            Registry(Descriptor("a", Size(1, 1), Size(1, 1), Size(1, 1), Size(1, 1))));

        Assert.False(service.Add("missing", Size(1, 1)).Success);
        Assert.False(service.Add("a", Size(2, 1)).Success);
        Assert.Empty(service.Instances);
    }

    [Fact]
    public void ResizeAndMoveRejectOverlapAndBounds()
    {
        var service = new DashboardLayoutService(
            Registry(
                Descriptor("a", Size(1, 1), Size(1, 1), Size(2, 1), Size(1, 1), Size(2, 1)),
                Descriptor("b", Size(1, 1), Size(1, 1), Size(1, 1), Size(1, 1))));
        service.Add("a", Size(1, 1));
        service.Add("b", Size(1, 1));
        var first = service.Instances[0];
        var second = service.Instances[1];

        Assert.False(service.Resize(first.InstanceId, Size(2, 1)).Success);
        Assert.False(service.Move(second.InstanceId, 0, 0).Success);
        Assert.False(service.Move(second.InstanceId, 0, 12).Success);
        Assert.True(service.Move(second.InstanceId, 0, 1).Success);
        Assert.Equal(1, service.Instances[1].Column);
    }

    [Fact]
    public void RemoveAndResetWork()
    {
        var service = new DashboardLayoutService(
            Registry(Descriptor("a", Size(1, 1), Size(1, 1), Size(1, 1), Size(1, 1))));
        var added = service.Add("a", Size(1, 1));

        Assert.True(service.Remove(added.Instance!.InstanceId).Success);
        Assert.Empty(service.Instances);

        service.Add("a", Size(1, 1));
        service.Reset();
        Assert.Empty(service.Instances);
    }

    [Fact]
    public void SizeMustStayWithinDescriptorBounds()
    {
        var descriptor = Descriptor(
            "a",
            Size(1, 1),
            Size(1, 1),
            Size(2, 1),
            Size(1, 1),
            Size(2, 1));
        var service = new DashboardLayoutService(Registry(descriptor));
        var added = service.Add("a", Size(1, 1));

        Assert.True(added.Success);
        Assert.False(service.Resize(added.Instance!.InstanceId, Size(2, 2)).Success);
        Assert.Equal(Size(1, 1), service.Instances[0].Size);
    }

    [Fact]
    public void SupportsArbitraryCellSizesAndDynamicColumns()
    {
        var service = new DashboardLayoutService(
            Registry(
                Descriptor("clock", Size(4, 5), Size(2, 2), Size(6, 8), Size(4, 5)),
                Descriptor("greeting", Size(5, 6), Size(3, 4), Size(6, 8), Size(5, 6))));

        Assert.Equal(12, service.ColumnCount);
        var clock = service.Add("clock", Size(4, 5));
        var greeting = service.Add("greeting", Size(5, 6));

        Assert.True(clock.Success);
        Assert.True(greeting.Success);
        Assert.Equal(Size(4, 5), clock.Instance!.Size);
        Assert.Equal(Size(5, 6), greeting.Instance!.Size);
        Assert.Equal(0, greeting.Instance.Row);
    }

    [Fact]
    public void UpdateSettingsReplacesSettingsAndRejectsUnknownInstance()
    {
        var service = new DashboardLayoutService(
            Registry(Descriptor("a", Size(1, 1), Size(1, 1), Size(1, 1), Size(1, 1))));
        var added = service.Add("a", Size(1, 1));
        var settings = new Dictionary<string, string> { ["content"] = "Xin chào" };

        var updated = service.UpdateSettings(added.Instance!.InstanceId, settings);

        Assert.True(updated.Success);
        Assert.Equal("Xin chào", service.Instances[0].Settings["content"]);
        Assert.False(service.UpdateSettings("missing", settings).Success);
    }

    [Fact]
    public void ReplaceKeepsUnknownProviders()
    {
        var service = new DashboardLayoutService(
            Registry(Descriptor("a", Size(1, 1), Size(1, 1), Size(1, 1), Size(1, 1))));
        var unknown = new WidgetInstance(
            "u-1",
            "widget.unknown",
            0,
            0,
            Size(1, 1),
            new Dictionary<string, string>());

        service.Replace(new DashboardLayout(2, [unknown]));

        Assert.Single(service.Instances);
        Assert.Equal("widget.unknown", service.Instances[0].WidgetId);
    }
}