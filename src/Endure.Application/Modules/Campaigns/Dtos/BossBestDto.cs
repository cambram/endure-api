namespace Endure.Application.Modules.Campaigns.Dtos;

public sealed record BossBestDto
{
    public required DateOnly Date { get; init; }
    public required long ActivityId { get; init; }
    public required string ActivityName { get; init; }
    public required decimal ActivityValue { get; init; }
}
