namespace Endure.Application.Modules.ContentPacks;

public static class SportTypes
{
    public static IReadOnlyList<string> Rides { get; } = ["Ride", "MountainBikeRide", "GravelRide", "VirtualRide", "Handcycle", "Velomobile"];

    public static IReadOnlyList<string> Runs { get; } = ["Run", "TrailRun", "VirtualRun"];
}
