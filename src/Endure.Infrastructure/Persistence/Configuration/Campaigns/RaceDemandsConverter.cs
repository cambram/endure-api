using System.Text.Json;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Endure.Infrastructure.Persistence.Configuration.Campaigns;

public sealed class RaceDemandsConverter : ValueConverter<Dictionary<string, decimal>, string>
{
    public RaceDemandsConverter()
        : base(
            demands => JsonSerializer.Serialize(demands, JsonSerializerOptions.Web),
            json => JsonSerializer.Deserialize<Dictionary<string, decimal>>(json, JsonSerializerOptions.Web)!)
    {
    }
}
