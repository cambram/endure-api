namespace Endure.Application.Modules.ContentPacks;

public sealed record TargetBracket
{
    public required decimal OverValue { get; init; }
    public required decimal TargetShare { get; init; }
}
