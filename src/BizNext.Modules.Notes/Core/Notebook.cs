namespace BizNext.Modules.Notes.Core;

public sealed record Notebook
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; init; }
    public int SortOrder { get; init; }
}
