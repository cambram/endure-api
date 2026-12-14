using Endure.Application.Modules.Xp;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Xp.Entities;
using Endure.Infrastructure.Persistence.Configuration.Xp;

namespace Endure.Tests;

public sealed class ActivityClassifierTests
{
    private readonly XpConfig _xpConfig = XpConfigConfiguration.CreateDefault();

    [Fact]
    public void TrailRunFeedsEnduranceAndVertical()
    {
        var classification = Classify("Morning Trail Run", "TrailRun");

        Assert.False(classification.IsRecovery);
        Assert.True(classification.FeedsEnd);
        Assert.True(classification.FeedsVrt);
        Assert.False(classification.FeedsStr);
        Assert.True(classification.IsSession);
    }

    [Fact]
    public void WeightTrainingFeedsStrength()
    {
        var classification = Classify("Leg day", "WeightTraining");

        Assert.False(classification.IsRecovery);
        Assert.False(classification.FeedsEnd);
        Assert.False(classification.FeedsVrt);
        Assert.True(classification.FeedsStr);
        Assert.True(classification.IsSession);
    }

    [Fact]
    public void YogaFeedsNothing()
    {
        var classification = Classify("Evening Yoga", "Yoga");

        Assert.False(classification.IsRecovery);
        Assert.False(classification.FeedsEnd);
        Assert.False(classification.FeedsVrt);
        Assert.False(classification.FeedsStr);
        Assert.False(classification.IsSession);
    }

    [Fact]
    public void RunNamedWithARecoveryKeywordIsARecoverySession()
    {
        var classification = Classify("Run to the SAUNA", "Run");

        Assert.True(classification.IsRecovery);
        Assert.False(classification.FeedsEnd);
        Assert.False(classification.FeedsVrt);
        Assert.False(classification.FeedsStr);
        Assert.False(classification.IsSession);
    }

    private ActivityClassification Classify(string name, string sportType)
    {
        var activity = new StravaActivity
        {
            Name = name,
            SportType = sportType
        };

        return ActivityClassifier.Classify(activity, _xpConfig);
    }
}
