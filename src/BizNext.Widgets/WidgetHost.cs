using System.Windows;
using System.Windows.Controls;
using BizNext.Contracts.Widgets;
using BizNext.DesignSystem.Components;
using BizNext.Widgets;

namespace BizNext.Widgets;

/// <summary>
/// Tạo lại lưới Dashboard và quản lý vòng đời từng widget. Mỗi thẻ được cô lập
/// lỗi: một widget lỗi không ảnh hưởng widget khác; retry chạy lại activate.
/// </summary>
public sealed class WidgetHost : IDisposable
{
    private readonly WidgetProviderRegistry _providers;
    private readonly WidgetRegistry _registry;
    private readonly Func<string, bool>? _isModuleAvailable;
    private readonly Dictionary<string, Entry> _entries =
        new(StringComparer.OrdinalIgnoreCase);
    private bool _disposed;

    public WidgetHost(
        WidgetProviderRegistry providers,
        WidgetRegistry registry,
        Func<string, bool>? isModuleAvailable = null)
    {
        ArgumentNullException.ThrowIfNull(providers);
        ArgumentNullException.ThrowIfNull(registry);
        _providers = providers;
        _registry = registry;
        _isModuleAvailable = isModuleAvailable;
    }

    internal int TileCount => _entries.Count;

    internal event Action<WidgetTile>? TileCreated;

    internal WidgetCardState GetState(string instanceId) =>
        _entries.TryGetValue(instanceId, out var entry)
            ? entry.Tile.State
            : WidgetCardState.Locked;

    internal IWidget? GetWidget(string instanceId) =>
        _entries.TryGetValue(instanceId, out var entry) ? entry.Widget : null;

    public FrameworkElement Render(IReadOnlyList<WidgetInstance> instances)
    {
        ArgumentNullException.ThrowIfNull(instances);
        ThrowIfDisposed();

        var keep = new HashSet<string>(instances.Select(item => item.InstanceId), StringComparer.OrdinalIgnoreCase);
        foreach (var key in _entries.Keys.Where(key => !keep.Contains(key)).ToList())
        {
            RemoveEntry(key);
        }

        var grid = new Grid();
        var columnCount = WidgetGridMetrics.GetColumnCount(_registry.Descriptors);
        for (var column = 0; column < columnCount; column++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition
            {
                Width = new GridLength(1, GridUnitType.Star)
            });
        }

        var rowCount = Math.Max(1, WidgetGridMetrics.GetRowCount(instances));
        for (var row = 0; row < rowCount; row++)
        {
            grid.RowDefinitions.Add(new RowDefinition
            {
                Height = new GridLength(WidgetGridMetrics.CellHeight)
            });
        }

        foreach (var instance in instances)
        {
            var entry = GetOrCreateEntry(instance);
            entry.Instance = instance;
            entry.Tile.UpdateInstance(instance);
            Grid.SetRow(entry.Tile, instance.Row);
            Grid.SetColumn(entry.Tile, instance.Column);
            Grid.SetRowSpan(entry.Tile, instance.Size.Rows);
            Grid.SetColumnSpan(entry.Tile, instance.Size.Columns);
            entry.Tile.Margin = new Thickness(0, 0, 12, 12);

            // Tile được tái sử dụng; gỡ khỏi lưới cũ trước khi thêm vào lưới mới.
            if (entry.Tile.Parent is Panel previousParent)
            {
                previousParent.Children.Remove(entry.Tile);
            }

            grid.Children.Add(entry.Tile);
        }

        return grid;
    }

    public void ActivateAll()
    {
        ThrowIfDisposed();
        foreach (var entry in _entries.Values)
        {
            if (entry.Widget is not null &&
                (!entry.Activated || entry.Tile.State == WidgetCardState.Error))
            {
                StartActivation(entry);
            }
        }
    }

    public void DeactivateAll()
    {
        foreach (var entry in _entries.Values)
        {
            entry.Cts?.Cancel();
            entry.Widget?.Deactivate();
            entry.Activated = false;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        DeactivateAll();
        foreach (var entry in _entries.Values)
        {
            entry.Widget?.Dispose();
        }

        _entries.Clear();
    }

    private Entry GetOrCreateEntry(WidgetInstance instance)
    {
        if (_entries.TryGetValue(instance.InstanceId, out var existing))
        {
            if (!string.Equals(existing.Widget?.Descriptor.Id, instance.WidgetId,
                    StringComparison.OrdinalIgnoreCase) ||
                !SettingsEqual(existing.Instance.Settings, instance.Settings))
            {
                RemoveEntry(instance.InstanceId);
            }
            else
            {
                return existing;
            }
        }

        var tile = new WidgetTile(instance, DescriptorFor(instance));
        var entry = new Entry(instance, tile);
        _entries[instance.InstanceId] = entry;
        TileCreated?.Invoke(tile);

        var descriptor = DescriptorFor(instance);
        if (descriptor.Owner == WidgetOwnerKind.Module &&
            !string.IsNullOrWhiteSpace(descriptor.OwnerModuleId) &&
            _isModuleAvailable is not null &&
            !_isModuleAvailable(descriptor.OwnerModuleId))
        {
            tile.SetState(WidgetCardState.Locked, "Module chưa sẵn sàng.");
            return entry;
        }

        if (!_providers.TryGet(instance.WidgetId, out var provider))
        {
            tile.SetState(WidgetCardState.Locked, "Widget không khả dụng.");
            return entry;
        }

        try
        {
            entry.Widget = provider.Create(instance);
            if (entry.Widget.View is not FrameworkElement view)
            {
                tile.SetState(
                    WidgetCardState.Error,
                    $"Widget '{instance.WidgetId}' không trả view WPF hợp lệ.");
                return entry;
            }

            tile.SetContent(view);
            tile.SetRetry(new RelayCommand(() => StartActivation(entry)));
            tile.SetState(WidgetCardState.Loading);
        }
        catch (Exception exception)
        {
            tile.SetState(WidgetCardState.Error, exception.Message);
        }

        return entry;
    }

    private WidgetDescriptor DescriptorFor(WidgetInstance instance)
    {
        if (_registry.TryGet(instance.WidgetId, out var descriptor))
        {
            return descriptor;
        }

        return new WidgetDescriptor(
            instance.WidgetId,
            instance.WidgetId,
            instance.WidgetId,
            string.Empty,
            instance.Size,
            [instance.Size],
            minSize: instance.Size,
            maxSize: instance.Size,
            resizable: false);
    }

    private void StartActivation(Entry entry)
    {
        if (entry.Widget is null)
        {
            return;
        }

        entry.Cts?.Cancel();
        entry.Cts = new CancellationTokenSource();
        entry.Activated = true;
        entry.Tile.SetState(WidgetCardState.Loading);
        _ = ActivateCoreAsync(entry, entry.Cts.Token);
    }

    private async Task ActivateCoreAsync(Entry entry, CancellationToken cancellationToken)
    {
        try
        {
            await entry.Widget!.ActivateAsync(cancellationToken);
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            entry.Tile.SetState(WidgetCardState.Content);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            entry.Tile.SetState(WidgetCardState.Error, exception.Message);
        }
    }

    private void RemoveEntry(string instanceId)
    {
        if (!_entries.TryGetValue(instanceId, out var entry))
        {
            return;
        }

        entry.Cts?.Cancel();
        entry.Widget?.Deactivate();
        entry.Widget?.Dispose();
        _entries.Remove(instanceId);
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(WidgetHost));
        }
    }

    private static bool SettingsEqual(
        IReadOnlyDictionary<string, string>? left,
        IReadOnlyDictionary<string, string>? right)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        if (left is null || right is null || left.Count != right.Count)
        {
            return false;
        }

        foreach (var (key, value) in left)
        {
            if (!right.TryGetValue(key, out var other) ||
                !string.Equals(value, other, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private sealed class Entry(WidgetInstance instance, WidgetTile tile)
    {
        public WidgetInstance Instance { get; set; } = instance;

        public WidgetTile Tile { get; } = tile;

        public IWidget? Widget { get; set; }

        public bool Activated { get; set; }

        public CancellationTokenSource? Cts { get; set; }
    }
}