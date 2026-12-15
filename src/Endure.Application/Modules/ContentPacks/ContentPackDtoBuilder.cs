using Endure.Application.Modules.ContentPacks.Dtos;

namespace Endure.Application.Modules.ContentPacks;

internal static class ContentPackDtoBuilder
{
    internal static ContentPackDto Build(ContentPack contentPack)
    {
        var stats = new List<ContentPackStatDto>();

        foreach (var stat in CoreStats.DisplayOrder(contentPack))
        {
            var statDto = new ContentPackStatDto
            {
                Key = stat.Key,
                Abbreviation = stat.Abbreviation,
                Name = stat.Name,
                Description = stat.Description
            };

            stats.Add(statDto);
        }

        var classes = new List<ContentPackClassDto>();

        foreach (var characterClass in contentPack.Classes)
        {
            var classDto = new ContentPackClassDto
            {
                Key = characterClass.Key,
                Name = characterClass.Name,
                SuitedTo = characterClass.SuitedTo,
                BonusStat = characterClass.BonusStat,
                Bonus = contentPack.ClassBonus
            };

            classes.Add(classDto);
        }

        var demands = new List<ContentPackDemandDto>();

        foreach (var demand in contentPack.RaceDemands)
        {
            var demandDto = new ContentPackDemandDto
            {
                Key = demand.Key,
                Label = demand.Label,
                Unit = demand.Unit,
                Min = demand.Min,
                Max = demand.Max,
                Decimals = demand.Decimals,
                IsRequired = demand.IsRequired,
                Default = demand.Default,
                RequiredWhenKey = demand.RequiredWhenKey,
                RequiredWhenAbove = demand.RequiredWhenAbove,
                IsPrediction = demand.IsPrediction
            };

            demands.Add(demandDto);
        }

        var targetBrackets = new List<ContentPackTargetBracketTableDto>();

        foreach (var table in contentPack.TargetBrackets)
        {
            var brackets = new List<ContentPackTargetBracketDto>();

            foreach (var bracket in table.Brackets)
            {
                var bracketDto = new ContentPackTargetBracketDto
                {
                    OverValue = bracket.OverValue,
                    TargetShare = bracket.TargetShare
                };

                brackets.Add(bracketDto);
            }

            var tableDto = new ContentPackTargetBracketTableDto
            {
                Demand = table.Demand,
                AppliesTo = table.AppliesTo,
                Brackets = brackets
            };

            targetBrackets.Add(tableDto);
        }

        var readinessParts = new List<ContentPackReadinessPartDto>();

        foreach (var part in contentPack.ReadinessParts)
        {
            var partDto = new ContentPackReadinessPartDto
            {
                Key = part.Key,
                Label = part.Label,
                Kind = part.Kind.ToString(),
                TargetSource = part.TargetSource,
                TargetMultiplier = part.TargetMultiplier
            };

            readinessParts.Add(partDto);
        }

        var contentPackDto = new ContentPackDto
        {
            Id = contentPack.Id,
            Name = contentPack.Name,
            Description = contentPack.Description,
            Stats = stats,
            Classes = classes,
            Demands = demands,
            TargetBrackets = targetBrackets,
            ReadinessParts = readinessParts
        };

        return contentPackDto;
    }
}
