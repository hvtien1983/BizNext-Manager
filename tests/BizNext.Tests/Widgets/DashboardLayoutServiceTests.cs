using BizNext.Contracts.Widgets;
using BizNext.Infrastructure.Widgets;

namespace BizNext.Tests.Widgets;

public sealed class DashboardLayoutServiceTests
{
    private static WidgetDescriptor Descriptor(string id, params WidgetSize[] sizes) =>
        new(id, id, "test", "module", sizes);

    private static WidgetRegistry Registry(params WidgetDescriptor[] descriptors) =>
        new(descriptors);

    [Fact]
    public void AddUsesFirstFreeSlotWithoutOverlap()
    {
        var service = new DashboardLayoutService(
            Registry(Descriptor("a", WidgetSize.Small), Descriptor("b", WidgetSize.Wide)));

        var first = service.Add("a", WidgetSize.Small);
        var second = service.Add("b", WidgetSize.Wide);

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
        var service = new DashboardLayoutService(Registry(Descriptor("a", WidgetSize.Small)));

        Assert.False(service.Add("missing", WidgetSize.Small).Success);
        Assert.False(service.Add("a", WidgetSize.Wide).Success);
        Assert.Empty(service.Instances);
    }

    [Fact]
    public void ResizeAndMoveRejectOverlapAndBounds()
    {
        var service = new DashboardLayoutService(
            Registry(Descriptor("a", WidgetSize.Small, WidgetSize.Wide), Descriptor("b", WidgetSize.Small)));
        service.Add("a", WidgetSize.Small);
        service.Add("b", WidgetSize.Small);
        var first = service.Instances[0];
        var second = service.Instances[1];

        Assert.False(service.Resize(first.InstanceId, WidgetSize.Wide).Success);
        Assert.False(service.Move(second.InstanceId, 0, 0).Success);
        Assert.False(service.Move(second.InstanceId, 0, 4).Success);
        Assert.True(service.Move(second.InstanceId, 0, 1).Success);
        Assert.Equal(1, service.Instances[1].Column);
    }

    [Fact]
    public void RemoveAndResetWork()
    {
        var service = new DashboardLayoutService(Registry(Descriptor("a", WidgetSize.Small)));
        var added = service.Add("a", WidgetSize.Small);

        Assert.True(service.Remove(added.Instance!.InstanceId).Success);
        Assert.Empty(service.Instances);

        service.Add("a", WidgetSize.Small);
        service.Reset();
        Assert.Empty(service.Instances);
    }

    [Fact]
    public void SizeMustStayWithinDescriptorBounds()
    {
        var descriptor = new WidgetDescriptor(
            "a", "A", "test", "module",
            [WidgetSize.Small, WidgetSize.Wide],
            WidgetOwnerKind.Module,
            WidgetSize.Small,
            WidgetSize.Wide);
        var service = new DashboardLayoutService(Registry(descriptor));
        var added = service.Add("a", WidgetSize.Small);

        Assert.True(added.Success);
        Assert.False(service.Resize(added.Instance!.InstanceId, WidgetSize.Large).Success);
        Assert.Equal(WidgetSize.Small, service.Instances[0].Size);
    }

    [Fact]
    public void ReplaceKeepsUnknownProviders()
    {
        var service = new DashboardLayoutService(Registry(Descriptor("a", WidgetSize.Small)));
        var unknown = new WidgetInstance("u-1", "widget.unknown", 0, 0, WidgetSize.Small,
            new Dictionary<string, string>());

        service.Replace(new DashboardLayout(1, [unknown]));

        Assert.Single(service.Instances);
        Assert.Equal("widget.unknown", service.Instances[0].WidgetId);
    }
}