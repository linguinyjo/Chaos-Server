using Chaos.Models.Data;
using Chaos.Models.Templates.Abstractions;

namespace Chaos.Models.Templates;

public sealed record SkillTemplate : PanelEntityTemplateBase
{
    public required bool IsAssail { get; init; }
    public required LearningRequirements? LearningRequirements { get; init; }
    public required bool LevelsUp { get; init; }
    public required byte MaxLevel { get; init; }

    /// <summary>
    ///     The template key of the skill that this one takes the place of, if any
    /// </summary>
    public string? Replaces { get; init; }
}