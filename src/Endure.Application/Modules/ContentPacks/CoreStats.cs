namespace Endure.Application.Modules.ContentPacks;

public static class CoreStats
{
    // ASSUMPTION(M8-4): the STR cap (60 minutes, 25% tail) is a core constant, not an XP_CONFIG column, so no schema change. Review: SPEC.md section 12 lists it as configurable; say if it should move to XP_CONFIG.
    public static ActivityCap StrActivityCap { get; } = new ActivityCap { Fixed = 60m, TailShare = 0.25m };

    public static IReadOnlyList<StatDefinition> All { get; } =
    [
        new StatDefinition
        {
            Key = "End",
            Abbreviation = "END",
            Name = "Endurance",
            Description = "Aerobic training volume and time spent training."
        },
        new StatDefinition
        {
            Key = "Str",
            Abbreviation = "STR",
            Name = "Strength",
            Description = "Strength development through dedicated strength-training activities."
        },
        new StatDefinition
        {
            Key = "Con",
            Abbreviation = "CON",
            Name = "Constitution",
            Description = "Consistency. Weeks in a row with three or more sessions."
        },
        new StatDefinition
        {
            Key = "Wis",
            Abbreviation = "WIS",
            Name = "Wisdom",
            Description = "Recovery. Rest days, recovery sessions and sticking to the taper."
        }
    ];

    public static IReadOnlyList<StatDefinition> DisplayOrder(ContentPack contentPack)
    {
        var stats = new List<StatDefinition>(All);
        stats.AddRange(contentPack.PackStats);

        return stats;
    }
}
