namespace Endure.Application.Modules.Campaigns.Dtos;

public sealed record BossDto
{
    public required string RaceName { get; init; }
    public required decimal Hp { get; init; }
    public required int Height { get; init; }
    public required decimal LongRunTargetKm { get; init; }
    public required int ClimbTargetM { get; init; }
    public required BossLongestRunDto? LongestRun { get; init; }
    public required BossClimbDayDto? BiggestClimbDay { get; init; }
    public required decimal Distance { get; init; }
    public required decimal Climb { get; init; }
    public required decimal Consistency { get; init; }
    public required int Buff { get; init; }
    public required int Score { get; init; }
}
