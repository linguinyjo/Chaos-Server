#region
using System.Text;
using Chaos.Formulae.Regen;
using Chaos.Models.Data;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Recovers HP and MP over time
/// </summary>
[NotInParallel]
public sealed class RegenTests
{
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld()
    {
        //the server does this when it starts
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        World = new QuestWorld();
    }

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    [Test]
    public void ConAndWisFromGear_ShouldRaiseRecovery()
    {
        var aisling = World.CreatePlayer(World.CreateMap()).Aisling;
        var sheet = aisling.UserStatSheet;
        var formula = new DefaultRegenFormula();
        sheet.AddBonus(new Attributes { MaximumHp = 10_000, MaximumMp = 10_000 });
        sheet.SetHp(1);
        sheet.SetMp(1);
        var hp = formula.CalculateHealthRegen(aisling);
        var mp = formula.CalculateManaRegen(aisling);

        //gear gives its stats as a bonus
        sheet.AddBonus(new Attributes { Con = 110, Wis = 110 });

        formula.CalculateHealthRegen(aisling).Should().BeGreaterThan(hp).And.BeCloseTo((int)sheet.EffectiveMaximumHp / 5, 1);
        formula.CalculateManaRegen(aisling).Should().BeGreaterThan(mp).And.BeCloseTo((int)sheet.EffectiveMaximumMp / 5, 1);
    }
}
