namespace Endure.Application.Modules.ContentPacks;

public sealed record ContentPack
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required decimal EndXpPerMinute { get; init; }
    public ActivityCap? EndActivityCap { get; init; }
    public IReadOnlyList<string> DistanceDemandKeys { get; init; } = ["DistanceKm"];
    public IReadOnlyList<DerivedRaceMeasure> DerivedMeasures { get; init; } = [];
    public required IReadOnlyList<StatDefinition> PackStats { get; init; }
    public required IReadOnlyDictionary<string, decimal> LevelWeights { get; init; }
    public required IReadOnlyList<XpRule> XpRules { get; init; }
    public required IReadOnlyList<ClassDefinition> Classes { get; init; }
    public required decimal ClassBonus { get; init; }
    public ClassSuggestionRule? ClassSuggestion { get; init; }
    public required IReadOnlyList<RaceDemandDefinition> RaceDemands { get; init; }
    public required IReadOnlyList<TargetBracketTable> TargetBrackets { get; init; }
    public required IReadOnlyList<ReadinessPart> ReadinessParts { get; init; }
    public required IReadOnlyList<WeeklyIndicator> WeeklyIndicators { get; init; }
    public required IReadOnlyList<CorruptionRule> CorruptionRules { get; init; }
}
