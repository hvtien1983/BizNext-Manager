namespace BizNext.Modules.Notes.Core;

public sealed record Note
{
    public Guid Id { get; init; }
    public Guid? NotebookId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Body { get; init; } = string.Empty;
    public string[] Tags { get; init; } = Array.Empty<string>();
    public bool IsPinned { get; init; }
    public DateTimeOffset CreatedAtUtc { get; init; }
    public DateTimeOffset UpdatedAtUtc { get; init; }
    public DateTimeOffset? DeletedAtUtc { get; init; }

    public bool InTrash => DeletedAtUtc is not null;
}
