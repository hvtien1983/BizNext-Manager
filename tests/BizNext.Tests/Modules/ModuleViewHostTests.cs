using System.Windows;
using System.Windows.Controls;
using Xunit;
using BizNext.Contracts;
using BizNext.Contracts.Models;
using BizNext.Contracts.Widgets;
using BizNext.Infrastructure.Modules;
using BizNext.Shell;

namespace BizNext.Tests.Modules;

[Trait("Category", "Desktop")]
public sealed class ModuleViewHostTests
{
    [Fact]
    public void HostCachesViewsReportsErrorsAndRunsLifecycle()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var good = new GoodModule();
                var bad = new BadModule();
                var catalog = new ModuleCatalog([good, bad]);
                using var host = new ModuleViewHost(catalog);

                Assert.True(host.TryGetView("good", out var first, out var firstError));
                Assert.Null(firstError);
                Assert.NotNull(first);

                Assert.True(host.TryGetView("good", out var second, out _));
                Assert.Same(first, second);
                Assert.Equal(1, good.ActivateCount);

                Assert.False(host.TryGetView("bad", out var badView, out var badError));
                Assert.Null(badView);
                Assert.NotNull(badError);

                // Lỗi không được cache: thử lại vẫn trả lỗi.
                Assert.False(host.TryGetView("bad", out _, out _));

                host.DeactivateCurrent();
                Assert.Equal(1, good.DeactivateCount);

                host.Dispose();
                Assert.Equal(1, good.DisposeCount);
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
            throw new InvalidOperationException("ModuleViewHost test failed.", error);
        }
    }

    private sealed class GoodModule : TestModuleBase, IBizNextModuleLifecycle
    {
        public int ActivateCount { get; private set; }
        public int DeactivateCount { get; private set; }
        public int DisposeCount { get; private set; }

        public GoodModule()
            : base(new BizNextModuleMetadata("good", "Good", "Good module", "Tests"))
        {
        }

        public override object CreateView() => new TextBlock { Text = "good" };

        public void Activate() => ActivateCount++;

        public void Deactivate() => DeactivateCount++;

        public void Dispose() => DisposeCount++;
    }

    private sealed class BadModule : TestModuleBase
    {
        public BadModule()
            : base(new BizNextModuleMetadata("bad", "Bad", "Bad module", "Tests"))
        {
        }

        public override object CreateView() =>
            throw new InvalidOperationException("boom");
    }

    private abstract class TestModuleBase(BizNextModuleMetadata metadata) : IBizNextModule
    {
        public BizNextModuleMetadata Metadata { get; } = metadata;

        public abstract object CreateView();

        public IReadOnlyList<WidgetDescriptor> WidgetDescriptors { get; } = [];

        public IWidgetProvider? CreateWidgetProvider(string widgetId) => null;
    }
}