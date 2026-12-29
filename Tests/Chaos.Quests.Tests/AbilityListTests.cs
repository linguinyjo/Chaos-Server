#region
using System.Text;
using Chaos.Models.Templates;
using Chaos.Models.Templates.Abstractions;
using Chaos.Storage.Abstractions;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     The list of abilities players see in their profile. It shows everything that has learning requirements
/// </summary>
[NotInParallel]
public sealed class AbilityListTests
{
    [Test]
    public void GmAbilities_ShouldNotBeListed()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        using var world = new QuestWorld();
        var skills = world.Get<ISimpleCache<SkillTemplate>>();
        var spells = world.Get<ISimpleCache<SpellTemplate>>();
        skills.ForceLoad();
        spells.ForceLoad();

        spells.Should().Contain(spell => spell.TemplateKey == "gm_speed");

        spells.Where(spell => IsForGms(spell) && spell.LearningRequirements is not null).Select(spell => spell.Name).Should().BeEmpty();
        skills.Where(skill => IsForGms(skill) && skill.LearningRequirements is not null).Select(skill => skill.Name).Should().BeEmpty();

        return;

        static bool IsForGms(PanelEntityTemplateBase template)
            => template.TemplateKey.StartsWith("gm", StringComparison.OrdinalIgnoreCase)
               || (template.Description?.Contains("GM only", StringComparison.OrdinalIgnoreCase) == true);
    }
}
