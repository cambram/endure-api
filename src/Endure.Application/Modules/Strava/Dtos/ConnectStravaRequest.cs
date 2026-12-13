namespace Endure.Application.Modules.Strava.Dtos;

public sealed record ConnectStravaRequest(string? Code, string? State, string? Scope);
