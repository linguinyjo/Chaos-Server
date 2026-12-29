#region
using System.Text;
using Chaos.DarkAges.Definitions;
using Chaos.Services.Factories.Abstractions;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Choosing a class in the temple
/// </summary>
[NotInParallel]
public sealed class FirstClassTests
{
    private static QuestWorld World = null!;

    [Before(Class)]
    public static void CreateWorld()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        World = new QuestWorld();
    }

    [After(Class)]
    public static void DisposeWorld() => World.Dispose();

    [Test]
    [Arguments("neal", BaseClass.Warrior, Gender.Male, "leatherTunic")]
    [Arguments("neal", BaseClass.Warrior, Gender.Female, "leatherBliaut")]
    [Arguments("keefe", BaseClass.Rogue, Gender.Male, "scoutLeather")]
    [Arguments("keefe", BaseClass.Rogue, Gender.Female, "cotte")]
    [Arguments("logan", BaseClass.Wizard, Gender.Male, "gardcorp")]
    [Arguments("logan", BaseClass.Wizard, Gender.Female, "magiSkirt")]
    [Arguments("erin", BaseClass.Priest, Gender.Male, "cowl")]
    [Arguments("erin", BaseClass.Priest, Gender.Female, "gorgetGown")]
    [Arguments("donnan", BaseClass.Monk, Gender.Male, "dobok")]
    [Arguments("donnan", BaseClass.Monk, Gender.Female, "earthBodice")]
    public void ChoosingAClass_ShouldGiveItsFirstArmor_Once(
        string teacher,
        BaseClass baseClass,
        Gender gender,
        string armor)
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map, 5, BaseClass.Peasant);
        var aisling = player.Aisling;
        aisling.Gender = gender;
        aisling.UserStatSheet.SetMaxWeight(50);
        aisling.UserStatSheet.AddBonus(new Chaos.Models.Data.Attributes { MaximumHp = 100 });
        aisling.UserStatSheet.SetHp(100);
        var npc = World.CreateNpc(map, teacher);
        var dialogs = World.Get<IDialogFactory>();

        dialogs.Create($"{teacher}_class_change", npc).Display(aisling);
        aisling.UserStatSheet.BaseClass.Should().Be(baseClass);
        player.Count(armor).Should().Be(1);

        //it can be worn right away
        aisling.Inventory.First(item => item.Template.TemplateKey.Equals(armor, StringComparison.OrdinalIgnoreCase)).Script.OnUse(aisling);
        aisling.Equipment[(byte)EquipmentSlot.Armor]!.Template.TemplateKey.Should().BeEquivalentTo(armor);

        dialogs.Create($"{teacher}_class_change", npc).Display(aisling);
        player.Count(armor).Should().Be(0);
    }
}
