using System.Diagnostics;
using System.IO;
using System.Reflection;
using BizNext.Contracts;

namespace BizNext.Infrastructure.Modules;

public sealed record PluginLoadResult(
    IReadOnlyList<IBizNextModule> Modules,
    IReadOnlyList<string> Errors)
{
    public static PluginLoadResult Empty { get; } = new([], []);
}

public static class PluginModuleLoader
{
    public static PluginLoadResult Load(string pluginsDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pluginsDirectory);
        var modules = new List<IBizNextModule>();
        var errors = new List<string>();
        foreach (var manifest in ModuleManifestCatalog.Load(pluginsDirectory))
        {
            try
            {
                var assemblyPath = Path.GetFullPath(Path.Combine(pluginsDirectory, manifest.Assembly));
                var assembly = Assembly.LoadFrom(assemblyPath);
                var type = assembly.GetType(manifest.Type, throwOnError: true);
                if (!typeof(IBizNextModule).IsAssignableFrom(type))
                {
                    throw new InvalidOperationException(
                        $"Type '{manifest.Type}' does not implement IBizNextModule.");
                }

                modules.Add((IBizNextModule)Activator.CreateInstance(type)!);
            }
            catch (Exception exception) when (
                exception is IOException or InvalidOperationException or ArgumentException or
                    NotSupportedException or TypeLoadException or MissingMethodException)
            {
                errors.Add($"Không tải được module '{manifest.Id}': {exception.Message}");
                Trace.TraceWarning("Plugin module load failed for {0}: {1}", manifest.Id, exception);
            }
        }

        return new PluginLoadResult(modules, errors);
    }
}