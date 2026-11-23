namespace Cca.Domain.Rules;

// Created by Aden Hirdes on 2026-11-23

/// <summary>
/// The three answers a rule can give. Every leaf, group, and root returns exactly one.
/// </summary>

public enum Outcome
{
    /// <summary> The conditions holds for the group. </summary>
    Match,

    /// <summary> There was enough data, and the condition doesn't hold. </summary>
    NoMatch,

    /// <summary>
    /// Not enough data to say either way, like if a metric is undefined or
    /// a MinimumSample leaf is below its threshold. Does not count as a pass or a fail.
    /// </summary>
    InsufficientData
}