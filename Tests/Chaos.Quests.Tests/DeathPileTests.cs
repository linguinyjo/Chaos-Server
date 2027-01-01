#region
using System.Text;
using Chaos.DarkAges.Definitions;
using Chaos.Models.Data;
using Chaos.Models.World;
using Chaos.Models.World.Abstractions;
using Chaos.Services.Factories.Abstractions;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     What a player drops when they die belongs to them alone for an hour
/// </summary>
[NotInParallel]
public sealed class DeathPileTests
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
    public void ThePile_ShouldBeLockedToItsOwner_ForAnHour()
    {
        var map = World.CreateMap();
        var owner = World.CreatePlayer(map, 99).Aisling;
        var other = World.CreatePlayer(map, 99).Aisling;
        var items = World.Get<IItemFactory>();

        foreach (var player in new[] { owner, other })
        {
            player.UserStatSheet.AddBonus(new Attributes { Str = 100, Con = 100, MaximumHp = 1000 });
            player.UserStatSheet.SetHp(1000);
            player.UserStatSheet.SetMaxWeight(200);
        }

        owner.Equipment.TryEquip(EquipmentType.Weapon, items.Create("hatchet"), out _).Should().BeTrue();
        owner.Inventory.TryAddToNextSlot(items.Create("apple")).Should().BeTrue();
        owner.TryGiveGold(500).Should().BeTrue();

        owner.UserStatSheet.SetHp(0);
        owner.Effects.Apply(owner, World.Get<IEffectFactory>().Create("skulled"));
        owner.Effects.Terminate("Skulled");

        owner.Equipment.Should().BeEmpty();
        owner.Inventory.Should().BeEmpty();

        owner.Gold.Should().Be(0);

        var pile = map.GetEntities<GroundEntity>().ToList();
        pile.Select(entity => entity.Name).Should().BeEquivalentTo("Hatchet", "Apple", "Gold");
        pile.OfType<Money>().Single().Amount.Should().Be(500);

        foreach (var entity in pile)
        {
            entity.CanBePickedUp(owner).Should().BeTrue(entity.Name);
            entity.CanBePickedUp(other).Should().BeFalse(entity.Name);
        }

        //once revived, the owner can take it back
        owner.IsDead = false;
        owner.UserStatSheet.SetHp(1000);
        owner.TryPickupItem(pile.OfType<GroundItem>().Single(item => item.Name == "Apple"), 1).Should().BeTrue();
        pile.RemoveAll(entity => entity.Name == "Apple");

        var gold = pile.OfType<Money>().Single();
        other.TryPickupMoney(gold);
        other.Gold.Should().Be(0);
        owner.TryPickupMoney(gold);
        owner.Gold.Should().Be(500);
        pile.Remove(gold);

        var weapon = pile.OfType<GroundItem>().Single(item => item.Name == "Hatchet");
        other.TryPickupItem(weapon, 1).Should().BeFalse();

        foreach (var entity in pile)
        {
            entity.Update(TimeSpan.FromMinutes(59));
            entity.CanBePickedUp(other).Should().BeFalse(entity.Name);
            entity.Update(TimeSpan.FromMinutes(2));
            entity.CanBePickedUp(other).Should().BeTrue(entity.Name);
        }

        other.TryPickupItem(weapon, 1).Should().BeTrue();
    }
}
