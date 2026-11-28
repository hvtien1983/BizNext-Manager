namespace BizNext.Infrastructure.Widgets;

/// <summary>
/// Danh mục các loại widget mà các module đã đăng ký.
/// </summary>
public sealed class WidgetRegistry
{
    private readonly Dictionary<string, Contracts.Widgets.WidgetDescriptor> _descriptors;

    public WidgetRegistry(IEnumerable<Contracts.Widgets.WidgetDescriptor> descriptors)
    {
        ArgumentNullException.ThrowIfNull(descriptors);

        _descriptors = new Dictionary<string, Contracts.Widgets.WidgetDescriptor>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var descriptor in descriptors)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(descriptor.Id);
            if (!Add(descriptor))
            {
                throw new InvalidOperationException(
                    $"Widget id '{descriptor.Id}' is already registered.");
            }
        }

        Descriptors = _descriptors.Values.ToList().AsReadOnly();
    }

    public IReadOnlyList<Contracts.Widgets.WidgetDescriptor> Descriptors { get; }

    public bool TryGet(string id, out Contracts.Widgets.WidgetDescriptor descriptor)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            descriptor = null!;
            return false;
        }

        return _descriptors.TryGetValue(id, out descriptor!);
    }

    public Contracts.Widgets.WidgetDescriptor GetRequired(string id)
    {
        if (!TryGet(id, out var descriptor))
        {
            throw new KeyNotFoundException($"Widget '{id}' is not registered.");
        }

        return descriptor;
    }

    private bool Add(Contracts.Widgets.WidgetDescriptor descriptor)
    {
        if (_descriptors.ContainsKey(descriptor.Id))
        {
            return false;
        }

        _descriptors.Add(descriptor.Id, descriptor);
        return true;
    }
}