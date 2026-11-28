using BizNext.Contracts.Settings;

namespace BizNext.Infrastructure.Settings;

/// <summary>Danh mục trang cài đặt do các module đăng ký.</summary>
public sealed class ModuleSettingsRegistry
{
    private readonly Dictionary<string, IModuleSettingsProvider> _providers;

    public ModuleSettingsRegistry(IEnumerable<IModuleSettingsProvider> providers)
    {
        ArgumentNullException.ThrowIfNull(providers);

        _providers = new Dictionary<string, IModuleSettingsProvider>(StringComparer.OrdinalIgnoreCase);
        foreach (var provider in providers)
        {
            ArgumentNullException.ThrowIfNull(provider);
            ArgumentException.ThrowIfNullOrWhiteSpace(provider.ModuleId);
            if (!_providers.TryAdd(provider.ModuleId, provider))
            {
                throw new InvalidOperationException(
                    $"A settings provider for module '{provider.ModuleId}' is already registered.");
            }
        }

        Providers = _providers.Values.ToList().AsReadOnly();
    }

    public IReadOnlyList<IModuleSettingsProvider> Providers { get; }

    public bool TryGet(string moduleId, out IModuleSettingsProvider provider)
    {
        if (string.IsNullOrWhiteSpace(moduleId))
        {
            provider = null!;
            return false;
        }

        return _providers.TryGetValue(moduleId, out provider!);
    }
}