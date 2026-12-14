namespace Endure.Application.Modules.Campaigns.Dtos;

public sealed record TaperWeekDto
{
    public required decimal MaxLoadRatio { get; init; }
    public required int LimitSeconds { get; init; }
    public required int MinRestDays { get; init; }
    public required bool Kept { get; init; }
}
