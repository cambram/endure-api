using Endure.Application.Common.Contracts;
using Endure.Application.Modules.Xp;
using Endure.Domain.Modules.Xp.Repositories;

namespace Endure.Tests;

public sealed class DiceTests
{
    private const long ActivityId = 123;

    private readonly FakeActivityGameDataRepository _activityGameDataRepository = new();

    [Fact]
    public async Task ActivityWithAStoredRollKeepsItOnTheNextPass()
    {
        var firstPass = await Dice.EnsureRollAsync(ActivityId, _activityGameDataRepository, new FixedDiceRoller(7), CancellationToken.None);
        var secondPass = await Dice.EnsureRollAsync(ActivityId, _activityGameDataRepository, new FixedDiceRoller(20), CancellationToken.None);

        Assert.Equal(7, firstPass);
        Assert.Equal(7, secondPass);
        Assert.Equal(7, _activityGameDataRepository.Rolls[ActivityId]);
    }

    private sealed class FixedDiceRoller : IDiceRoller
    {
        private readonly int _roll;

        public FixedDiceRoller(int roll)
        {
            _roll = roll;
        }

        public int RollD20()
        {
            return _roll;
        }
    }

    private sealed class FakeActivityGameDataRepository : IActivityGameDataRepository
    {
        public Dictionary<long, int> Rolls { get; } = new();

        public Task<int?> GetRollAsync(long activityId, CancellationToken cancellationToken)
        {
            if (Rolls.TryGetValue(activityId, out var roll))
            {
                return Task.FromResult<int?>(roll);
            }

            return Task.FromResult<int?>(null);
        }

        public Task<IReadOnlyDictionary<long, int>> GetRollsAsync(IReadOnlyCollection<long> activityIds, CancellationToken cancellationToken)
        {
            IReadOnlyDictionary<long, int> rolls = Rolls
                .Where(r => activityIds.Contains(r.Key))
                .ToDictionary(r => r.Key, r => r.Value);

            return Task.FromResult(rolls);
        }

        public Task<int> SaveRollAsync(long activityId, int d20Roll, bool rolledWithAdvantage, CancellationToken cancellationToken)
        {
            Rolls[activityId] = d20Roll;

            return Task.FromResult(d20Roll);
        }
    }
}
