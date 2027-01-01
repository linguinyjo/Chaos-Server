#region
using System.IO.Compression;
using System.Text;
using Chaos.Extensions;
using Chaos.Models.Panel;
using Chaos.Models.Templates;
using Chaos.Models.World;
using Chaos.Schemas.Aisling;
using Chaos.Scripting.ItemScripts.Enchantments.ArmorScripts;
using Chaos.Services.Factories.Abstractions;
using Chaos.Services.Storage.Abstractions;
using Chaos.Storage.Abstractions;
using Chaos.TypeMapper.Abstractions;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Has armor dyed by the tailors of the game
/// </summary>
[NotInParallel]
public sealed class ArmorDyeTests
{
    private const string NO_THANKS = "No thanks";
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

    private static (TestPlayer Player, Merchant Tailor) Visit(string tailorKey, string? armorKey, int gold = 100_000)
    {
        var map = World.CreateMap();
        var player = World.CreatePlayer(map);
        var tailor = World.CreateNpc(map, tailorKey);
        map.SimpleAdd(tailor);
        player.Aisling.Gold = gold;

        //new characters start with a shirt in the first slot
        player.Aisling.Inventory.Remove(1);

        if (armorKey is not null)
            player.Give(armorKey);

        return (player, tailor);
    }

    private static void Ask(TestPlayer player, Merchant tailor)
    {
        player.Click(tailor);
        player.Pick("Dye Armor");
    }

    private static string DyeOption(string town) => $"Dye it in the colors of {town}";
    private static Item Armor(TestPlayer player) => player.Aisling.Inventory[1]!;

    private static void ShouldLookLike(
        Item item,
        string name,
        int icon,
        int worn)
    {
        item.DisplayName.Should().Be(name);
        item.ItemSprite.PanelSprite.Should().Be((ushort)icon);
        item.ItemSprite.DisplaySprite.Should().Be((ushort)worn);
    }

    [Test]
    [Arguments("brody", "Mileth", 388, 59)]
    [Arguments("huberto", "Rucesion", 390, 61)]
    [Arguments("lowell", "Loures", 389, 60)]
    [Arguments("valdemar", "Suomi", 387, 62)]
    [Arguments("octavio", "Oren", 1606, 232)]
    public void EachTownShouldHaveItsOwnDye(string tailorKey, string town, int icon, int worn)
    {
        var (player, tailor) = Visit(tailorKey, "culotte");
        Ask(player, tailor);
        player.LastDialog.Should().Contain("Culotte").And.Contain("2,250 gold");
        player.Pick(DyeOption(town));

        ShouldLookLike(Armor(player), $"{town} Culotte", icon, worn);
        player.Aisling.Gold.Should().Be(100_000 - 2_250);

        //the same dye isn't sold twice
        Ask(player, tailor);
        player.LastDialog.Should().Contain("already has the colors").And.NotContain(DyeOption(town));
        player.Aisling.Gold.Should().Be(100_000 - 2_250);
    }

    [Test]
    [Arguments("kasmaniumArmor", "Kasmanium Armor", 147, 1621, 247)]
    [Arguments("kasmaniumHauberk", "Kasmanium Hauberk", 157, 1647, 248)]
    public void KasmaniumShouldBeSoldInPietAndDyedInOren(string armorKey, string name, int plainIcon, int icon, int worn)
    {
        var (player, octavio) = Visit("octavio", armorKey);
        var leo = World.CreateNpc(World.CreateMap(), "leo");

        bool Sells(Merchant merchant)
            => merchant.ItemsForSale.Any(item => item.Template.TemplateKey.Equals(armorKey, StringComparison.OrdinalIgnoreCase));

        Sells(leo).Should().BeTrue();
        Sells(octavio).Should().BeFalse();

        ShouldLookLike(Armor(player), name, plainIcon, 17);
        Ask(player, octavio);
        player.LastDialog.Should().Contain("37,500 gold");
        player.Pick(DyeOption("Oren"));
        ShouldLookLike(Armor(player), $"Oren {name}", icon, worn);
    }

    [Test]
    public void DyedArmorShouldBeDyedAgain()
    {
        var (player, brody) = Visit("brody", "culotte");
        Ask(player, brody);
        player.Pick(DyeOption("Mileth"));

        var huberto = World.CreateNpc(World.CreateMap(), "huberto");
        Ask(player, huberto);
        player.Pick(DyeOption("Rucesion"));
        ShouldLookLike(Armor(player), "Rucesion Culotte", 390, 61);

        Ask(player, brody);
        player.Pick(DyeOption("Mileth"));
        ShouldLookLike(Armor(player), "Mileth Culotte", 388, 59);
        player.Aisling.Gold.Should().Be(100_000 - 3 * 2_250);
    }

    [Test]
    public void DyedArmorShouldSurviveSavingAndKeepItsStats()
    {
        var mapper = World.Get<ITypeMapper>();
        var (player, tailor) = Visit("brody", "earthGarb");
        var plain = mapper.Map<ItemSchema>(Armor(player));
        plain.Dye.Should().BeNull();

        var ac = Armor(player).Modifiers.Ac;
        Ask(player, tailor);
        player.Pick(DyeOption("Mileth"));

        var saved = mapper.Map<ItemSchema>(Armor(player));
        saved.Dye.Should().Be("Mileth");
        saved.PanelSprite.Should().BeNull("the sprites of a dye come from the item file");
        saved.DisplaySprite.Should().BeNull();

        var loaded = mapper.Map<Item>(saved);
        ShouldLookLike(loaded, "Mileth Earth Garb", 384, 100);
        loaded.Modifiers.Ac.Should().Be(ac);

        //characters can still be loaded when a dye was taken out of the game
        saved.Dye = "Atlantis";
        ShouldLookLike(mapper.Map<Item>(saved), "Earth Garb", 103, 8);
    }

    [Test]
    public void EnchantedArmorShouldKeepItsEnchantment()
    {
        var (player, tailor) = Visit("brody", "culotte");
        Armor(player).AddScript<EnchantArmor1Script>();
        Armor(player).DisplayName.Should().Be("+1 Culotte");
        var ac = Armor(player).Modifiers.Ac;

        Ask(player, tailor);
        player.Pick(DyeOption("Mileth"));
        ShouldLookLike(Armor(player), "+1 Mileth Culotte", 388, 59);
        Armor(player).Modifiers.Ac.Should().Be(ac);
    }

    [Test]
    public void NothingShouldHappenWithoutEnoughGold()
    {
        var (player, tailor) = Visit("brody", "culotte", 2_249);
        Ask(player, tailor);
        player.Pick(DyeOption("Mileth"));

        player.LastDialog.Should().Contain("enough gold");
        player.Aisling.Gold.Should().Be(2_249);
        ShouldLookLike(Armor(player), "Culotte", 108, 13);
    }

    [Test]
    public void NothingShouldHappenWhenRefused()
    {
        var (player, tailor) = Visit("brody", "culotte");
        Ask(player, tailor);
        player.Pick(NO_THANKS);

        player.LastDialog.Should().Be("[closed]");
        player.Aisling.Gold.Should().Be(100_000);
        Armor(player).Dye.Should().BeNull();
    }

    [Test]
    public void SwappingTheArmorShouldNotGiveACheaperDye()
    {
        var (player, tailor) = Visit("brody", "dobok");
        player.Give("earthGarb");
        Ask(player, tailor);
        player.Aisling.Inventory.TrySwap(1, 2).Should().BeTrue();
        player.Pick(DyeOption("Mileth"));

        player.LastDialog.Should().Contain("isn't the armor");
        player.Aisling.Gold.Should().Be(100_000);
        player.Aisling.Inventory.Should().OnlyContain(item => item.Dye == null);
    }

    [Test]
    [Arguments(null, "first inventory slot")]
    [Arguments("stick", "no Mileth dye")]
    [Arguments("quilas", "no Mileth dye")]
    [Arguments("kasmaniumArmor", "no Mileth dye")]
    public void TailorsShouldExplainWhatTheyCantDye(string? itemKey, string answer)
    {
        var (player, tailor) = Visit("brody", itemKey);
        Ask(player, tailor);
        player.LastDialog.Should().Contain(answer);
    }

    [Test]
    public void EveryDyeShouldHaveATailorAndItsOwnSprites()
    {
        var cache = World.Get<ISimpleCache<ItemTemplate>>();
        cache.ForceLoad();

        var dyeable = cache.Where(template => template.Dyes.Count > 0)
                           .ToList();
        dyeable.Should().HaveCount(34);

        foreach (var template in dyeable)
        {
            template.Dyes.Keys.Should().BeSubsetOf(["Mileth", "Rucesion", "Loures", "Suomi", "Oren"], template.Name);

            var sprites = template.Dyes
                                  .Values
                                  .Append(template.ItemSprite)
                                  .ToList();
            sprites.Select(sprite => sprite.PanelSprite).Should().OnlyHaveUniqueItems(template.Name);
            sprites.Select(sprite => sprite.DisplaySprite).Should().OnlyHaveUniqueItems(template.Name);
        }
    }

    [Test]
    public void DyedArmorShouldHaveDetailsToShowInTheGame()
    {
        var details = new StringBuilder();

        foreach (var file in World.Get<IMetaDataStore>()
                                  .Where(file => file.Name.StartsWith("ItemInfo", StringComparison.OrdinalIgnoreCase)))
        {
            using var stream = new ZLibStream(new MemoryStream(file.Data), CompressionMode.Decompress);
            using var reader = new StreamReader(stream, Encoding.Latin1);
            details.Append(reader.ReadToEnd());
        }

        details.ToString().Should().Contain("Mileth Culotte").And.Contain("Oren Stoller").And.NotContain("Oren Jupe");
    }
}
