using BizNext.Contracts.Models;
using BizNext.Contracts.Navigation;
using BizNext.Contracts.Theming;
using BizNext.Contracts.Widgets;
using BizNext.DesignSystem.Components;
using BizNext.Infrastructure.Modules;
using BizNext.Shell.Theming;
using BizNext.Tests.TestSupport;

namespace BizNext.Tests.Modules;

public sealed class Step2ATests
{
    [Fact]
    public void NavigateSetsRequestAndRejectsInvalidId()
    {
        var catalog = new ModuleCatalog([new TestModule("notes")]);
        var navigation = new ModuleNavigationService(catalog);
        var request = new NavigationRequest("notes", "note/1",
            new Dictionary<string, string> { ["id"] = "1" });

        navigation.Navigate(request);

        Assert.Equal("notes", navigation.SelectedModuleId);
        Assert.Same(request, navigation.CurrentRequest);
        Assert.Throws<KeyNotFoundException>(() => navigation.Navigate(new NavigationRequest("missing")));
    }

    [Fact]
    public void ThemeServiceApplyUpdatesCurrentAndRaises()
    {
        var service = new ThemeService();
        ThemePreference? observed = null;
        service.ThemeChanged += preference => observed = preference;

        service.Apply(ThemePreference.Dark);
        Assert.Equal(ThemePreference.Dark, service.Current);
        Assert.Equal(ThemePreference.Dark, observed);

        service.Apply(ThemePreference.Light);
        Assert.Equal(ThemePreference.Light, service.Current);
    }

    [Fact]
    public void WidgetCardErrorTemplateResolvesSharedResources()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var resources = new System.Windows.ResourceDictionary
                {
                    Source = new Uri(
                        "pack://application:,,,/BizNext.DesignSystem;component/Themes/App.xaml")
                };

                var card = new WidgetCard
                {
                    State = WidgetCardState.Error,
                    Message = "boom",
                    Style = (System.Windows.Style)resources["WidgetCard"]
                };
                card.Resources.MergedDictionaries.Add(resources);

                card.Measure(new System.Windows.Size(240, 104));
                card.Arrange(new System.Windows.Rect(0, 0, 240, 104));
                card.UpdateLayout();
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
            throw new InvalidOperationException("WidgetCard template test failed.", error);
        }
    }

    [Fact]
    public void WidgetCardExposesStateAndRetry()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var card = new WidgetCard
                {
                    State = WidgetCardState.Error,
                    Message = "boom"
                };

                Assert.Equal(WidgetCardState.Error, card.State);
                Assert.Equal("boom", card.Message);
                Assert.Null(card.RetryCommand);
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
            throw new InvalidOperationException("WidgetCard test failed.", error);
        }
    }
}