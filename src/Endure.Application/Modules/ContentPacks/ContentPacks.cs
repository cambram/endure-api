using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.ContentPacks.Packs;

namespace Endure.Application.Modules.ContentPacks;

public static class ContentPacks
{
    public static IReadOnlyList<ContentPack> All { get; } = [TrailRunningPack.Pack, RoadRunningPack.Pack, MountainBikingPack.Pack, TriathlonPack.Pack];

    public static ContentPack Get(string id)
    {
        var contentPack = All.FirstOrDefault(p => p.Id == id);

        if (contentPack is null)
        {
            throw new ValidationException("The content pack does not exist.");
        }

        return contentPack;
    }
}
