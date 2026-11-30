using System.Windows;
using System.Windows.Controls;
using Xunit;
using BizNext.Contracts.Widgets;
using BizNext.Widgets;

namespace BizNext.Tests.Widgets;

[Trait("Category", "Desktop")]
public sealed class WidgetHostTests
{
    private static WidgetDescriptor Descriptor(string id) =>
        new(id, id, "test", "module",
            WidgetSize.Small,
            [WidgetSize.Small, WidgetSize.Wide],
            minSize: WidgetSize.Small,
            maxSize: WidgetSize.Wide);

    private static WidgetInstance Instance(string id, string widgetId) =>
        new(id, widgetId, 0, 0, WidgetSize.Small, new Dictionary<string, string>());

    [Fact]
    public void ModuleWidgetIsLockedWhenModuleUnavailable()
    {
        var state = default(WidgetCardState);
        RunSta(() =>
        {
            var widget = new FakeWidget(Descriptor("a"));
            var providers = new WidgetProviderRegistry([new FakeProvider("a", () => widget)]);
            var registry = new WidgetRegistry([Descriptor("a")]);
            var host = new WidgetHost(providers, registry, _ => false);
            host.Render([Instance("i-1", "a")]);
            state = host.GetState("i-1");
        });

        Assert.Equal(WidgetCardState.Locked, state);
    }

    private static void RunSta(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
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
            throw new InvalidOperationException("WidgetHost test failed.", error);
        }
    }

    [Fact]
    public void RenderCreatesTileAndActivateShowsContent()
    {
        RunSta(() =>
        {
            var widget = new FakeWidget(Descriptor("a"));
            var host = CreateHost([new FakeProvider("a", () => widget)], Descriptor("a"));
            var grid = host.Render([Instance("i-1", "a")]);

            Assert.Single(((Grid)grid).Children);
            Assert.Equal(WidgetCardState.Loading, host.GetState("i-1"));

            host.ActivateAll();

            Assert.Equal(WidgetCardState.Content, host.GetState("i-1"));
            Assert.Equal(1, widget.ActivateCount);
        });
    }

    [Fact]
    public void ErrorIsIsolatedAndRetryRecovers()
    {
        RunSta(() =>
        {
            var bad = new FakeWidget(Descriptor("bad")) { ThrowOnActivate = true };
            var good = new FakeWidget(Descriptor("good"));
            var host = CreateHost(
                [new FakeProvider("bad", () => bad), new FakeProvider("good", () => good)],
                Descriptor("bad"),
                Descriptor("good"));
            host.Render([Instance("i-1", "bad"), Instance("i-2", "good")]);

            host.ActivateAll();

            Assert.Equal(WidgetCardState.Error, host.GetState("i-1"));
            Assert.Equal(WidgetCardState.Content, host.GetState("i-2"));

            bad.ThrowOnActivate = false;
            host.ActivateAll();

            Assert.Equal(WidgetCardState.Content, host.GetState("i-1"));
        });
    }

    [Fact]
    public void RenderTwiceReusesTileWithoutReparentingError()
    {
        RunSta(() =>
        {
            var widget = new FakeWidget(Descriptor("a"));
            var host = CreateHost([new FakeProvider("a", () => widget)], Descriptor("a"));
            var instance = Instance("i-1", "a");

            host.Render([instance]);
            var grid = (Grid)host.Render([instance]);

            Assert.Single(grid.Children);
            Assert.Equal(1, host.TileCount);
        });
    }

    [Fact]
    public void NonWpfViewIsRejectedWithError()
    {
        RunSta(() =>
        {
            var widget = new FakeWidget(Descriptor("a")) { View = new object() };
            var host = CreateHost([new FakeProvider("a", () => widget)], Descriptor("a"));
            host.Render([Instance("i-1", "a")]);

            var state = host.GetState("i-1");
            Assert.True(state == WidgetCardState.Error, $"Expected Error, actual {state}.");
        });
    }

    [Fact]
    public void MissingProviderShowsLocked()
    {
        RunSta(() =>
        {
            var host = CreateHost([], Descriptor("a"));
            host.Render([Instance("i-1", "a")]);

            Assert.Equal(WidgetCardState.Locked, host.GetState("i-1"));
            Assert.Null(host.GetWidget("i-1"));
        });
    }

    [Fact]
    public void DeactivateAndDisposeStopWidget()
    {
        RunSta(() =>
        {
            var widget = new FakeWidget(Descriptor("a"));
            var host = CreateHost([new FakeProvider("a", () => widget)], Descriptor("a"));
            host.Render([Instance("i-1", "a")]);
            host.ActivateAll();

            host.DeactivateAll();
            Assert.True(widget.Deactivated);

            host.Dispose();
            Assert.True(widget.Disposed);
        });
    }

    private static WidgetHost CreateHost(
        IEnumerable<IWidgetProvider> providers,
        params WidgetDescriptor[] descriptors)
    {
        var registry = new WidgetRegistry(descriptors);
        var providerRegistry = new WidgetProviderRegistry(providers);
        return new WidgetHost(providerRegistry, registry);
    }

    private sealed class FakeProvider(string widgetId, Func<IWidget> create) : IWidgetProvider
    {
        public string WidgetId { get; } = widgetId;

        public IWidget Create(WidgetInstance instance) => create();
    }

    private sealed class FakeWidget(WidgetDescriptor descriptor) : IWidget
    {
        public WidgetDescriptor Descriptor { get; } = descriptor;

        public object View { get; set; } = new TextBlock();

        public bool ThrowOnActivate { get; set; }

        public int ActivateCount { get; private set; }

        public bool Deactivated { get; private set; }

        public bool Disposed { get; private set; }

        public Task ActivateAsync(CancellationToken cancellationToken = default)
        {
            ActivateCount++;
            if (ThrowOnActivate)
            {
                throw new InvalidOperationException("boom");
            }

            return Task.CompletedTask;
        }

        public Task RefreshAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public void Deactivate() => Deactivated = true;

        public void Dispose() => Disposed = true;
    }
}