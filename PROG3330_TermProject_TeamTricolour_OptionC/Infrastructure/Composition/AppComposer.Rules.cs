using Cca.Domain.Rules.Creation;

// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Infrastructure.Composition;

public static partial class AppComposer
{
    public static RuleTreeBuilder CreateRuleTreeBuilder() => new([
        new MinimumSampleRuleCreator(),
        new ViewGrowthRuleCreator(),
        new EngagementDeclineRuleCreator(),
        new LowEngagementRuleCreator(),
        new LowRetentionRuleCreator(),
        new RetentionDeclineRuleCreator(),
        new MinimumAffectedVolumeRuleCreator(),
    ]);
}