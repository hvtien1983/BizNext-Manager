using System.IO;
using BizNext.Contracts.Widgets;
using BizNext.Widgets;

namespace BizNext.Tests.Widgets;

public sealed class WidgetManifestTests
{
    [Fact]
    public void BuiltInManifestsDefineRequestedCellSizes()
    {
        Assert.Equal(new WidgetSize(3, 4), BuiltInWidgets.Clock.DefaultSize);
        Assert.Equal(new WidgetSize(4, 6), BuiltInWidgets.Greeting.DefaultSize);
        Assert.Equal(12, WidgetGridMetrics.GetColumnCount(BuiltInWidgets.Descriptors));
    }

    [Fact]
    public void ReaderRejectsInvalidManifest()
    {
        const string xml = """
            <widget id="" title="" kind="">
              <default columns="0" rows="0" />
              <max columns="0" rows="0" />
            </widget>
            """;

        Assert.Throws<InvalidDataException>(() => WidgetManifestReader.Read(new StringReader(xml)));
    }

    [Fact]
    public void ReaderLoadsCustomWidgetFromXml()
    {
        const string xml = """
            <widget id="widget.custom" title="Custom" kind="custom" ownerModuleId="custom.module">
              <default columns="3" rows="7" />
              <max columns="5" rows="9" />
              <resizable>true</resizable>
            </widget>
            """;

        var descriptor = WidgetManifestReader.Read(new StringReader(xml));

        Assert.Equal(new WidgetSize(3, 7), descriptor.DefaultSize);
        Assert.Equal(new WidgetSize(3, 7), descriptor.MinSize);
        Assert.Equal(new WidgetSize(5, 9), descriptor.MaxSize);
        Assert.True(descriptor.Resizable);
    }
}