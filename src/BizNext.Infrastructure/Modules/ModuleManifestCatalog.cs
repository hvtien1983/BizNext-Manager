using System.IO;
using System.Text.Json;
using BizNext.Contracts;

namespace BizNext.Infrastructure.Modules;

public static class ModuleManifestCatalog
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static IReadOnlyList<ModuleManifest> Load(string pluginsDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pluginsDirectory);
        if (!Directory.Exists(pluginsDirectory))
        {
            return [];
        }

        var manifestPath = Path.Combine(pluginsDirectory, "modules.json");
        if (!File.Exists(manifestPath))
        {
            return [];
        }

        var manifests = JsonSerializer.Deserialize<List<ModuleManifest>>(File.ReadAllText(manifestPath), SerializerOptions)
                        ?? [];
        return manifests
            .Where(manifest => manifest.Enabled &&
                               !string.IsNullOrWhiteSpace(manifest.Id) &&
                               !string.IsNullOrWhiteSpace(manifest.Type) &&
                               !string.IsNullOrWhiteSpace(manifest.Assembly))
            .ToList();
    }
}