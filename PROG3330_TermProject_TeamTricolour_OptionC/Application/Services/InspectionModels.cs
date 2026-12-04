using Cca.Domain.Rules;

// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Application.Services;

public sealed record InspectedNode(int Depth, string Description, RuleResult Result);

public sealed class InspectionResult
{
    public RuleRoot? Root { get; }
    public string? GroupKey { get; }
    public IReadOnlyList<InspectedNode> Nodes { get; }
    public IReadOnlyList<long> SupportingRecordsIds { get; }
    public string? Message { get; }
    public IReadOnlyList<string> ValidChoices { get; }
    public bool Succeeded => Message is null;

    private InspectionResult(RuleRoot? root, string? groupKey, IReadOnlyList<InspectedNode> nodes, IReadOnlyList<long> supportingRecordIds, string? message, IReadOnlyList<string> validChoices)
    {
        Root = root;
        GroupKey = groupKey;
        Nodes = nodes;
        SupportingRecordsIds = supportingRecordIds;
        Message = message;
        ValidChoices = validChoices;
    }

    public static InspectionResult Ok(RuleRoot root, string groupKey, IReadOnlyList<InspectedNode> nodes, IReadOnlyList<long> supportingRecordIds) => new(root, groupKey, nodes, supportingRecordIds, null, []);

    public static InspectionResult Problem(string message, IReadOnlyList<string> validChoices) => new(null, null, [], [], message, validChoices);
}