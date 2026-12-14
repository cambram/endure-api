using Endure.Application.Common.Contracts;
using Endure.Application.Modules.Xp;
using Endure.Domain.Modules.Xp.Entities;
using Endure.Domain.Modules.Xp.Repositories;

namespace Endure.Tests;

public sealed class DiceTests
{
    private const long ActivityId = 123;

    private readonly FakeActivityGameDataRepository _activityGameDataRepository = new();

    [Fact]
    public async Task ActivityWithAStoredRollKeepsItOnTheNextPass()
    {
        var firstPass = await Dice.EnsureRollAsync(ActivityId, _activityGameDataRepository, new FixedDiceRoller(7), false, CancellationToken.None);
        var secondPass = await Dice.EnsureRollAsync(ActivityId, _activityGameDataRepository, new FixedDiceRoller(20), false, CancellationToken.None);

        Assert.Equal(7, firstPass);
        Assert.Equal(7, secondPass);
        Assert.Equal(7, _activityGameDataRepository.Rolls[ActivityId]);
    }

    [Fact]
    public async Task AdvantagedRollKeepsTheHigherOfTwoDice()
    {
        var roll = await Dice.EnsureRollAsync(ActivityId, _activityGameDataRepository, new FixedDiceRoller(4, 17), true, CancellationToken.None);

        Assert.Equal(17, roll);
        Assert.Equal(17, _activityGameDataRepository.Rolls[ActivityId]);
        Assert.Equal(4, _activityGameDataRepository.DroppedRolls[ActivityId]);
    }

    private sealed class FixedDiceRoller : IDiceRoller
    {
        private readonly Queue<int> _rolls;

        public FixedDiceRoller(params int[] rolls)
        {
            _rolls = new Queue<int>(rolls);
        }

        public int RollD20()
        {
            return _rolls.Dequeue();
        }
    }

    private sealed class FakeActivityGameDataRepository : IActivityGameDataRepository
    {
        public Dictionary<long, int> Rolls { get; } = new();
        public Dictionary<long, int?> DroppedRolls { get; } = new();

        public Task<int?> GetRollAsync(long activityId, CancellationToken cancellationToken)
        {
            if (Rolls.TryGetValue(activityId, out var roll))
            {
                return Task.FromResult<int?>(roll);
            }

            return Task.FromResult<int?>(null);
        }

        public Task<IReadOnlyDictionary<long, ActivityGameData>> GetRollsAsync(IReadOnlyCollection<long> activityIds, CancellationToken cancellationToken)
        {
            IReadOnlyDictionary<long, ActivityGameData> rolls = Rolls
                .Where(r => activityIds.Contains(r.Key))
                .ToDictionary(r => r.Key, r => new ActivityGameData { ActivityId = r.Key, D20Roll = r.Value });

            return Task.FromResult(rolls);
        }

        public Task<IReadOnlyDictionary<long, bool>> GetRecoveryOverridesAsync(IReadOnlyCollection<long> activityIds, CancellationToken cancellationToken)
        {
            IReadOnlyDictionary<long, bool> recoveryOverrides = new Dictionary<long, bool>();

            return Task.FromResult(recoveryOverrides);
        }

        public Task SetRecoveryOverrideAsync(long activityId, bool? recoveryOverride, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        public Task<int> SaveRollAsync(long activityId, int d20Roll, int? d20DroppedRoll, CancellationToken cancellationToken)
        {
            Rolls[activityId] = d20Roll;
            DroppedRolls[activityId] = d20DroppedRoll;

            return Task.FromResult(d20Roll);
        }
    }
}
