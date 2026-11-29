using System.IO;
using BizNext.Contracts.Widgets;
using BizNext.Widgets;

namespace BizNext.Tests.Widgets;

public sealed class WidgetManifestTests
{
    [Fact]
    public void BuiltInManifestsDefineRequestedCellSizes()
    {
        Assert.Equal(new WidgetSize(3, 2), BuiltInWidgets.Clock.DefaultSize);
        Assert.Equal(new WidgetSize(3, 2), BuiltInWidgets.Greeting.DefaultSize);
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
            <widget id="widget.custom" title="Custom" kind="custom" ownerModuleId="custom.module" thumb="thumb.png">
              <default columns="3" rows="7" />
              <max columns="5" rows="9" />
              <resizable>true</resizable>
              <params>
                <param name="content" type="text" value="Hello" />
                <param name="body" type="textarea" value="Nhiều dòng" />
                <param name="mode" type="list" value="a|b" selected="b" />
                <param name="enabled" type="logical" value="0|1" selected="1" />
              </params>
            </widget>
            """;

        var descriptor = WidgetManifestReader.Read(new StringReader(xml));

        Assert.Equal(new WidgetSize(3, 7), descriptor.DefaultSize);
        Assert.Equal(new WidgetSize(3, 7), descriptor.MinSize);
        Assert.Equal(new WidgetSize(5, 9), descriptor.MaxSize);
        Assert.True(descriptor.Resizable);
        Assert.Equal("thumb.png", descriptor.Thumb);
        Assert.Equal("Hello", descriptor.Parameters[0].Value);
        Assert.Equal(WidgetParam.TextArea, descriptor.Parameters[1].Type);
        Assert.Equal("b", descriptor.Parameters[2].Selected);
        Assert.Equal(["0", "1"], descriptor.Parameters[3].Options);
    }

    [Fact]
    public void ReaderRejectsUnknownParameterType()
    {
        const string xml = """
            <widget id="widget.custom" title="Custom" kind="custom">
              <default columns="3" rows="7" />
              <max columns="5" rows="9" />
              <params>
                <param name="bad" type="date" value="2026-11-29" />
              </params>
            </widget>
            """;

        Assert.Throws<InvalidDataException>(() => WidgetManifestReader.Read(new StringReader(xml)));
    }
}