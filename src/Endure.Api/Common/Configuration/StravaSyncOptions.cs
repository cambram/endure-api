using System.ComponentModel.DataAnnotations;

namespace Endure.Api.Common.Configuration;

internal sealed class StravaSyncOptions
{
    public const string SectionName = "StravaSync";

    [Range(1, 1440)]
    public int IntervalMinutes { get; set; } = 60;
}
