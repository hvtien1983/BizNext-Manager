using System.IO;
using BizNext.Contracts.Widgets;
using BizNext.Infrastructure.Storage;

namespace BizNext.Infrastructure.Widgets;

/// <summary>
/// Đọc/ghi bố cục Dashboard ra JSON. Không lọc provider; việc bỏ qua widget
/// của module chưa sẵn sàng do tầng hiển thị (2C) xử lý.
/// </summary>
public sealed class DashboardLayoutStore
{
    private const int CurrentVersion = 1;

    public DashboardLayoutStore(JsonFileStorage storage, string layoutPath)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentException.ThrowIfNullOrWhiteSpace(layoutPath);
        Storage = storage;
        LayoutPath = layoutPath;
    }

    public JsonFileStorage Storage { get; }

    public string LayoutPath { get; }

    public async Task<DashboardLayout> LoadAsync(CancellationToken cancellationToken = default)
    {
        var layout = await Storage.ReadAsync(
                           LayoutPath,
                           DashboardLayout.Empty,
                           cancellationToken: cancellationToken)
                       ?? throw new InvalidDataException(
                           $"The dashboard layout is empty: {LayoutPath}");

        if (layout.Version > CurrentVersion)
        {
            throw new InvalidDataException(
                $"The dashboard layout version {layout.Version} is newer than the supported version {CurrentVersion}: {LayoutPath}");
        }

        return layout;
    }

    public Task SaveAsync(DashboardLayout layout, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return Storage.WriteAtomicallyAsync(LayoutPath, layout, cancellationToken: cancellationToken);
    }
}