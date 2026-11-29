namespace BizNext.Contracts;

public sealed record ModuleManifest(
    string Id,
    string Type,
    string Assembly,
    bool Enabled = true);