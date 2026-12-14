namespace Endure.Application.Modules.Xp;

public sealed record LevelProgress
{
    public required int Level { get; init; }
    public required int XpIntoLevel { get; init; }
    public required int XpForNextLevel { get; init; }
}
