using System.Security.Cryptography;
using Endure.Application.Common.Contracts;

namespace Endure.Infrastructure.Randomness;

internal sealed class DiceRoller : IDiceRoller
{
    public int RollD20()
    {
        return RandomNumberGenerator.GetInt32(1, 21);
    }
}
