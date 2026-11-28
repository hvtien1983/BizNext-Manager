using BizNext.Contracts.Widgets;

namespace BizNext.Infrastructure.Widgets;

/// <summary>Tra cứu provider theo ID widget; chặn đăng ký trùng.</summary>
public sealed class WidgetProviderRegistry
{
    private readonly Dictionary<string, IWidgetProvider> _providers;

    public WidgetProviderRegistry(IEnumerable<IWidgetProvider> providers)
    {
        ArgumentNullException.ThrowIfNull(providers);

        _providers = new Dictionary<string, IWidgetProvider>(StringComparer.OrdinalIgnoreCase);
        foreach (var provider in providers)
        {
            ArgumentNullException.ThrowIfNull(provider);
            ArgumentException.ThrowIfNullOrWhiteSpace(provider.WidgetId);
            if (!_providers.TryAdd(provider.WidgetId, provider))
            {
                throw new InvalidOperationException(
                    $"A widget provider for '{provider.WidgetId}' is already registered.");
            }
        }

        Providers = _providers.Values.ToList().AsReadOnly();
    }

    public IReadOnlyList<IWidgetProvider> Providers { get; }

    public bool TryGet(string widgetId, out IWidgetProvider provider)
    {
        if (string.IsNullOrWhiteSpace(widgetId))
        {
            provider = null!;
            return false;
        }

        return _providers.TryGetValue(widgetId, out provider!);
    }

    public IWidgetProvider GetRequired(string widgetId) =>
        TryGet(widgetId, out var provider)
            ? provider
            : throw new KeyNotFoundException($"No widget provider is registered for '{widgetId}'.");
}