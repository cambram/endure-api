using Endure.Domain.Modules.Xp.Entities;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Endure.Infrastructure.Persistence.Configuration.Xp;

public sealed class StatKeyConverter : ValueConverter<StatKey, string>
{
    public StatKeyConverter()
        : base(
            statKey => statKey.Value,
            value => new StatKey(value))
    {
    }
}
