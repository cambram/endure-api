using System.Text.Json;
using Endure.Domain.Modules.Xp.Entities;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Endure.Infrastructure.Persistence.Configuration.Xp;

public sealed class ReadinessBracketsConverter : ValueConverter<List<ReadinessBracket>, string>
{
    public ReadinessBracketsConverter()
        : base(
            brackets => JsonSerializer.Serialize(brackets, JsonSerializerOptions.Web),
            json => JsonSerializer.Deserialize<List<ReadinessBracket>>(json, JsonSerializerOptions.Web)!)
    {
    }
}
