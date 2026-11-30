using System.Text.Json;
using System.Text.Json.Serialization;
using BizNext.Contracts;
using BizNext.Infrastructure.Storage;

namespace BizNext.Infrastructure.Settings;

public sealed class ShellSettingsStore(IAppPaths appPaths, JsonFileStorage storage)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public Task<ShellSettings> LoadAsync(CancellationToken cancellationToken = default) =>
        storage.ReadAsync(appPaths.ShellSettingsFile, new ShellSettings(), JsonOptions, cancellationToken);

    public Task SaveAsync(ShellSettings settings, CancellationToken cancellationToken = default) =>
        storage.WriteAtomicallyAsync(appPaths.ShellSettingsFile, settings, JsonOptions, cancellationToken);
}