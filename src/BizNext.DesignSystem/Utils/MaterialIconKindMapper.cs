using Material.Icons;

namespace BizNext.DesignSystem.Utils;

public static class MaterialIconKindMapper
{
    public static MaterialIconKind ToKind(string? name) =>
        Enum.TryParse<MaterialIconKind>(name, ignoreCase: true, out var kind)
            ? kind
            : MaterialIconKind.ViewDashboardOutline;
}