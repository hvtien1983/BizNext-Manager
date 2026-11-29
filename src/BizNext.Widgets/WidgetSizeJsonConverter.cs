using System.Text.Json;
using System.Text.Json.Serialization;
using BizNext.Contracts.Widgets;

namespace BizNext.Widgets;

/// <summary>Đọc kích thước widget mới dạng object và tương thích layout v1 dạng enum.</summary>
public sealed class WidgetSizeJsonConverter : JsonConverter<WidgetSize>
{
    public override WidgetSize Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.StartObject)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            var root = document.RootElement;
            var columns = root.TryGetProperty("Columns", out var columnsValue)
                ? columnsValue.GetInt32()
                : root.TryGetProperty("columns", out var columnsLower)
                    ? columnsLower.GetInt32()
                    : throw new JsonException("Widget size is missing Columns.");
            var rows = root.TryGetProperty("Rows", out var rowsValue)
                ? rowsValue.GetInt32()
                : root.TryGetProperty("rows", out var rowsLower)
                    ? rowsLower.GetInt32()
                    : throw new JsonException("Widget size is missing Rows.");
            return new WidgetSize(columns, rows);
        }

        if (reader.TokenType == JsonTokenType.Number)
        {
            var value = reader.GetInt32();
            return value switch
            {
                0 => WidgetSize.Small,
                1 => WidgetSize.Wide,
                2 => WidgetSize.Tall,
                3 => WidgetSize.Large,
                _ => throw new JsonException($"Unknown legacy widget size {value}.")
            };
        }

        if (reader.TokenType == JsonTokenType.String)
        {
            var value = reader.GetString();
            return value switch
            {
                "Small" => WidgetSize.Small,
                "Wide" => WidgetSize.Wide,
                "Tall" => WidgetSize.Tall,
                "Large" => WidgetSize.Large,
                _ => throw new JsonException($"Unknown legacy widget size '{value}'.")
            };
        }

        throw new JsonException("Widget size must be an object, number or string.");
    }

    public override void Write(Utf8JsonWriter writer, WidgetSize value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteNumber("Columns", value.Columns);
        writer.WriteNumber("Rows", value.Rows);
        writer.WriteEndObject();
    }
}