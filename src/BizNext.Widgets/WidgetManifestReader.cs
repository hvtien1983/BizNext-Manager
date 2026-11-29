using System.IO;
using System.Reflection;
using System.Xml.Serialization;
using BizNext.Contracts.Widgets;

namespace BizNext.Widgets;

[XmlRoot("widget")]
public sealed class WidgetManifest
{
    [XmlAttribute("id")]
    public string Id { get; set; } = string.Empty;

    [XmlAttribute("title")]
    public string Title { get; set; } = string.Empty;

    [XmlAttribute("kind")]
    public string Kind { get; set; } = string.Empty;

    [XmlAttribute("ownerModuleId")]
    public string OwnerModuleId { get; set; } = string.Empty;

    [XmlAttribute("owner")]
    public string Owner { get; set; } = nameof(WidgetOwnerKind.Module);

    [XmlAttribute("thumb")]
    public string Thumb { get; set; } = string.Empty;

    [XmlElement("default")]
    public WidgetSizeXml Default { get; set; } = new();

    [XmlElement("max")]
    public WidgetSizeXml Max { get; set; } = new();

    [XmlElement("resizable")]
    public bool Resizable { get; set; } = true;

    [XmlArray("params")]
    [XmlArrayItem("param")]
    public List<WidgetParamXml> Params { get; set; } = [];
}

public sealed class WidgetParamXml
{
    [XmlAttribute("name")]
    public string Name { get; set; } = string.Empty;

    [XmlAttribute("type")]
    public string Type { get; set; } = string.Empty;

    [XmlAttribute("value")]
    public string Value { get; set; } = string.Empty;

    [XmlAttribute("selected")]
    public string Selected { get; set; } = string.Empty;
}

public sealed class WidgetSizeXml
{
    [XmlAttribute("columns")]
    public int Columns { get; set; }

    [XmlAttribute("rows")]
    public int Rows { get; set; }

    public WidgetSize ToWidgetSize() => new(Columns, Rows);
}

/// <summary>Đọc và validate manifest widget do nhà phát triển widget cung cấp.</summary>
public static class WidgetManifestReader
{
    public static WidgetDescriptor Read(TextReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        var serializer = new XmlSerializer(typeof(WidgetManifest));
        var manifest = (WidgetManifest?)serializer.Deserialize(reader)
                       ?? throw new InvalidDataException("Widget manifest is empty.");

        return ToDescriptor(manifest);
    }

    public static WidgetDescriptor ReadFile(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        using var reader = new StreamReader(path);
        return ResolveThumb(Read(reader), path);
    }

    public static WidgetDescriptor ReadEmbedded(Assembly assembly, string resourceName)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentException.ThrowIfNullOrWhiteSpace(resourceName);

        var stream = assembly.GetManifestResourceStream(resourceName)
                     ?? throw new InvalidDataException($"Widget manifest resource '{resourceName}' was not found.");
        using var reader = new StreamReader(stream);
        return Read(reader);
    }

    private static WidgetDescriptor ToDescriptor(WidgetManifest manifest)
    {
        if (string.IsNullOrWhiteSpace(manifest.Id) ||
            string.IsNullOrWhiteSpace(manifest.Title) ||
            string.IsNullOrWhiteSpace(manifest.Kind))
        {
            throw new InvalidDataException("Widget manifest must declare id, title and kind.");
        }

        var defaultSize = ReadSize(manifest.Default, "default");
        var maxSize = ReadSize(manifest.Max, "max");
        if (defaultSize.Columns > maxSize.Columns || defaultSize.Rows > maxSize.Rows)
        {
            throw new InvalidDataException(
                $"Widget '{manifest.Id}' default size {defaultSize} exceeds max {maxSize}.");
        }

        if (maxSize.Columns > WidgetGridMetrics.MaxColumns)
        {
            throw new InvalidDataException(
                $"Widget '{manifest.Id}' max width {maxSize.Columns} exceeds grid limit {WidgetGridMetrics.MaxColumns}.");
        }

        var owner = Enum.TryParse<WidgetOwnerKind>(manifest.Owner, out var parsedOwner)
            ? parsedOwner
            : WidgetOwnerKind.Module;

        var parameters = ReadParameters(manifest.Params);

        return new WidgetDescriptor(
            manifest.Id,
            manifest.Title,
            manifest.Kind,
            manifest.OwnerModuleId,
            defaultSize,
            [defaultSize, maxSize],
            owner,
            defaultSize,
            maxSize,
            manifest.Resizable,
            parameters,
            string.IsNullOrWhiteSpace(manifest.Thumb) ? null : manifest.Thumb.Trim());
    }

    private static IReadOnlyList<WidgetParam> ReadParameters(List<WidgetParamXml> xmlParameters)
    {
        var parameters = new List<WidgetParam>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var xml in xmlParameters)
        {
            if (string.IsNullOrWhiteSpace(xml.Name) ||
                !names.Add(xml.Name.Trim()))
            {
                throw new InvalidDataException(
                    "Widget manifest parameters must have a unique, non-empty name.");
            }

            var type = xml.Type.Trim().ToLowerInvariant();
            if (type is not (WidgetParam.Text or WidgetParam.TextArea or WidgetParam.Num or
                             WidgetParam.List or WidgetParam.Logical))
            {
                throw new InvalidDataException(
                    $"Widget parameter '{xml.Name}' has unsupported type '{xml.Type}'.");
            }

            var value = xml.Value.Trim();
            var selected = string.IsNullOrWhiteSpace(xml.Selected) ? null : xml.Selected.Trim();
            if (type is WidgetParam.List or WidgetParam.Logical)
            {
                var options = value.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (options.Length == 0)
                {
                    throw new InvalidDataException(
                        $"Widget parameter '{xml.Name}' of type '{type}' must declare options in value.");
                }

                if (selected is not null && !options.Contains(selected, StringComparer.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException(
                        $"Widget parameter '{xml.Name}' selected value '{selected}' is not one of its options.");
                }
            }

            parameters.Add(new WidgetParam(xml.Name.Trim(), type, value, selected));
        }

        return parameters;
    }

    private static WidgetDescriptor ResolveThumb(WidgetDescriptor descriptor, string manifestPath)
    {
        if (string.IsNullOrWhiteSpace(descriptor.Thumb) ||
            Uri.TryCreate(descriptor.Thumb, UriKind.Absolute, out _))
        {
            return descriptor;
        }

        var directory = Path.GetDirectoryName(Path.GetFullPath(manifestPath));
        return string.IsNullOrEmpty(directory)
            ? descriptor
            : descriptor with { Thumb = Path.GetFullPath(Path.Combine(directory, descriptor.Thumb)) };
    }

    private static WidgetSize ReadSize(WidgetSizeXml size, string name)
    {
        if (size.Columns <= 0 || size.Rows <= 0)
        {
            throw new InvalidDataException($"Widget manifest '{name}' size must be positive.");
        }

        return size.ToWidgetSize();
    }
}

/// <summary>Tải manifest widget từ các thư mục widget riêng.</summary>
public static class WidgetManifestCatalog
{
    public static IReadOnlyList<WidgetDescriptor> LoadFromDirectory(string directory)
    {
        if (!Directory.Exists(directory))
        {
            return [];
        }

        var descriptors = new List<WidgetDescriptor>();
        foreach (var file in Directory.EnumerateFiles(directory, "widget.xml", SearchOption.AllDirectories))
        {
            descriptors.Add(WidgetManifestReader.ReadFile(file));
        }

        return descriptors;
    }
}