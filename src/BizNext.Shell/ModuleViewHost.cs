using System.Windows;
using BizNext.Contracts;
using BizNext.Infrastructure.Modules;

namespace BizNext.Shell;

/// <summary>
/// Tạo, cache và quản lý vòng đời view module. Một module lỗi khi tạo view
/// không làm sập Shell: trả lỗi để host hiển thị và cho phép thử lại.
/// </summary>
public sealed class ModuleViewHost : IDisposable
{
    private readonly ModuleCatalog _catalog;
    private readonly Dictionary<string, FrameworkElement> _cache =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _activated = new(StringComparer.OrdinalIgnoreCase);
    private string? _activeId;
    private bool _disposed;

    public ModuleViewHost(ModuleCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        _catalog = catalog;
    }

    public bool TryGetView(string moduleId, out FrameworkElement? view, out Exception? error)
    {
        view = null;
        error = null;

        if (_disposed)
        {
            error = new ObjectDisposedException(nameof(ModuleViewHost));
            return false;
        }

        if (!_catalog.TryGetModule(moduleId, out var module))
        {
            error = new KeyNotFoundException($"No BizNext module is registered with ID '{moduleId}'.");
            return false;
        }

        if (_cache.TryGetValue(moduleId, out view))
        {
            Activate(moduleId, module!);
            return true;
        }

        try
        {
            var created = module!.CreateView()
                ?? throw new InvalidOperationException($"Module '{moduleId}' returned no view.");
            if (created is not FrameworkElement element)
            {
                throw new InvalidOperationException(
                    $"Module '{moduleId}' returned '{created.GetType().FullName}', not a WPF view.");
            }

            _cache[moduleId] = element;
            view = element;
            Activate(moduleId, module!);
            return true;
        }
        catch (Exception exception)
        {
            error = exception;
            return false;
        }
    }

    /// <summary>Gọi Deactivate cho module đang active (nếu hỗ trợ lifecycle).</summary>
    public void DeactivateCurrent()
    {
        if (_activeId is not null &&
            _catalog.TryGetModule(_activeId, out var previous) &&
            previous is IBizNextModuleLifecycle lifecycle)
        {
            lifecycle.Deactivate();
        }

        _activeId = null;
    }

    private void Activate(string moduleId, IBizNextModule module)
    {
        if (string.Equals(_activeId, moduleId, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        DeactivateCurrent();
        _activeId = moduleId;

        if (_activated.Add(moduleId) && module is IBizNextModuleLifecycle lifecycle)
        {
            lifecycle.Activate();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        DeactivateCurrent();

        foreach (var moduleId in _activated)
        {
            if (_catalog.TryGetModule(moduleId, out var module) &&
                module is IBizNextModuleLifecycle lifecycle)
            {
                lifecycle.Dispose();
            }
        }

        foreach (var view in _cache.Values)
        {
            if (view is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }

        _cache.Clear();
        _activated.Clear();
    }
}