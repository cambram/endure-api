using Endure.Application.Common.Contracts;
using Endure.Domain.Modules.Xp.Entities;
using Endure.Domain.Modules.Xp.Repositories;

namespace Endure.Application.Modules.Xp;

internal static class Dice
{
    internal static async Task<int> EnsureRollAsync(
        long activityId,
        IActivityGameDataRepository activityGameDataRepository,
        IDiceRoller diceRoller,
        bool withAdvantage,
        CancellationToken cancellationToken)
    {
        var storedRoll = await activityGameDataRepository.GetRollAsync(activityId, cancellationToken);

        if (storedRoll is not null)
        {
            return storedRoll.Value;
        }

        var roll = diceRoller.RollD20();

        if (!withAdvantage)
        {
            return await activityGameDataRepository.SaveRollAsync(activityId, roll, null, cancellationToken);
        }

        var secondRoll = diceRoller.RollD20();
        var keptRoll = Math.Max(roll, secondRoll);
        var droppedRoll = Math.Min(roll, secondRoll);

        return await activityGameDataRepository.SaveRollAsync(activityId, keptRoll, droppedRoll, cancellationToken);
    }

    internal static decimal MultiplierFor(int d20Roll, XpConfig xpConfig)
    {
        switch (d20Roll)
        {
            case 20:
                return xpConfig.CritHitMultiplier;
            case 1:
                return xpConfig.CritFailMultiplier;
            default:
                return 1.00m;
        }
    }
}
