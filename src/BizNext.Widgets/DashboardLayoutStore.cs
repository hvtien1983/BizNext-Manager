using System.IO;
using System.Text.Json;
using BizNext.Contracts.Widgets;
using BizNext.Infrastructure.Storage;

namespace BizNext.Widgets;

/// <summary>
/// Đọc/ghi bố cục Dashboard ra JSON. Không lọc provider; việc bỏ qua widget
/// của module chưa sẵn sàng do tầng hiển thị (2C) xử lý.
/// </summary>
public sealed class DashboardLayoutStore
{
    private const int CurrentVersion = 2;

    private static readonly JsonSerializerOptions SerializerOptions = CreateSerializerOptions();

    public DashboardLayoutStore(JsonFileStorage storage, string layoutPath)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentException.ThrowIfNullOrWhiteSpace(layoutPath);
        Storage = storage;
        LayoutPath = layoutPath;
    }

    public JsonFileStorage Storage { get; }

    public string LayoutPath { get; }

    private static JsonSerializerOptions CreateSerializerOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };
        options.Converters.Add(new WidgetSizeJsonConverter());
        return options;
    }

    public async Task<DashboardLayout> LoadAsync(CancellationToken cancellationToken = default)
    {
        var layout = await Storage.ReadAsync(
                           LayoutPath,
                           DashboardLayout.Empty,
                           SerializerOptions,
                           cancellationToken)
                       ?? throw new InvalidDataException(
                           $"The dashboard layout is empty: {LayoutPath}");

        if (layout.Version > CurrentVersion)
        {
            throw new InvalidDataException(
                $"The dashboard layout version {layout.Version} is newer than the supported version {CurrentVersion}: {LayoutPath}");
        }

        foreach (var instance in layout.Instances)
        {
            if (string.IsNullOrWhiteSpace(instance.InstanceId) ||
                string.IsNullOrWhiteSpace(instance.WidgetId) ||
                instance.Size.Columns <= 0 ||
                instance.Size.Rows <= 0 ||
                instance.Row < 0 ||
                instance.Column < 0 ||
                instance.Column + instance.Size.Columns > WidgetGridMetrics.MaxColumns)
            {
                throw new InvalidDataException(
                    $"The dashboard layout contains an invalid widget instance: {LayoutPath}");
            }
        }

        return layout;
    }

    public Task SaveAsync(DashboardLayout layout, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return Storage.WriteAtomicallyAsync(LayoutPath, layout, SerializerOptions, cancellationToken);
    }
}