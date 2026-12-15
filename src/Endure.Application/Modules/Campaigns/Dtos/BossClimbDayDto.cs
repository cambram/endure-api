namespace Endure.Application.Modules.Campaigns.Dtos;

public sealed record BossClimbDayDto
{
    public required DateOnly Date { get; init; }
    public required decimal ClimbM { get; init; }
    public required long ActivityId { get; init; }
    public required string ActivityName { get; init; }
    public required decimal ActivityClimbM { get; init; }
}
