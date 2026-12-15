using Endure.Domain.Common.Entities;

namespace Endure.Domain.Modules.Xp.Entities;

public class XpConfig : BaseEntity
{
    public int Id { get; set; }

    public decimal LevelCostBase { get; set; }
    public decimal LevelCostGrowth { get; set; }
    public decimal LevelCostExponent { get; set; }
    public int LevelSoftCap { get; set; }
    public decimal SoftCapMultiplier { get; set; }

    public decimal StrXpPerMinute { get; set; }

    public decimal CritHitMultiplier { get; set; }
    public decimal CritFailMultiplier { get; set; }

    public int ConXpPerWeek { get; set; }
    public int ConStreakCap { get; set; }
    public int SessionsPerQualifyingWeek { get; set; }

    public int WisXpPerRestDay { get; set; }
    public int WisRestDaysPerWeek { get; set; }
    public int WisXpPerRecoveryDay { get; set; }
    public int WisXpPerTaperWeek { get; set; }

    public decimal CorruptionFreeLoadRatio { get; set; }
    public decimal CorruptionPerRatio { get; set; }
    public int CorruptionMinAverageMinutes { get; set; }
    public int CorruptedThreshold { get; set; }
    public decimal CorruptedXpMultiplier { get; set; }
    public int CorruptionRemovedPerRestDay { get; set; }
    public int CorruptionRemovedPerRecovery { get; set; }

    public int RecoverySessionsPerDay { get; set; }
    public string[] RecoveryKeywords { get; set; } = [];

    public int TaperWeeks { get; set; }
    public decimal TaperMaxLoadRatio { get; set; }
    public int TaperMinRestDays { get; set; }
    public int BattleReadyBuff { get; set; }
}
