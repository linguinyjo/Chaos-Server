#region
using Chaos.Models.World;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Plays the whole quest, taking every side path along the way. The same playthrough was recorded with the original
///     scripted version of this quest, see generalsOfDarkness.*.txt
/// </summary>
public static class GeneralsPlaythrough
{
    public static TestPlayer Run(QuestWorld world)
    {
        var map = world.CreateMap();
        var player = world.CreatePlayer(map);
        var thibault = world.CreateNpc(map, "thibault");
        var edric = world.CreateNpc(map, "edric");
        var start = player.Aisling.UserStatSheet.TotalExp;

        //before the quest
        player.Click(edric);
        player.Kill("ew6GoblinSoldier");

        //decline, then accept
        Talk(player, thibault, "Generals of Darkness");
        player.Next(2);
        player.Pick("This sounds far too dangerous");
        player.Next();
        Talk(player, thibault, "Generals of Darkness");
        player.Next(2);
        player.Pick("Certainly");
        player.Next();
        player.Click(thibault);

        //not ready, then ready
        player.Kill("ew6GoblinSoldier");
        player.Click(edric);
        player.Next(2);
        player.Pick("I need more time to prepare");
        player.Next();
        player.Click(edric);
        player.Next(2);
        player.Pick("I am ready");
        player.Next();

        //not enough armor, then enough
        player.Click(edric);
        player.Next();
        player.Kill("ew6GoblinSoldier", 20);
        player.Kill("ew13GoblinGuard", 29);
        player.Events.Add($"goblin armor: {player.Count("goblinArmor")}");
        player.Click(edric);
        player.Next();
        player.Kill("ew10GoblinWarrior", 3);
        player.Events.Add($"goblin armor: {player.Count("goblinArmor")}");
        player.WalkOn("pravatHearth", 17, 10);
        player.Click(edric);
        player.Next(3);
        player.Events.Add($"goblin armor: {player.Count("goblinArmor")}");

        //scouting
        player.Click(edric);
        player.Next();
        player.Click(thibault);
        player.WalkOn("pravatHearth", 13, 10);
        player.WalkOn("pravatHearth", 17, 10);
        player.WalkOn("pravatHearth", 18, 10);
        player.Click(edric);
        player.Next(3);
        player.Click(edric);
        player.Next();

        //the generals
        player.Kill("ew13GoblinChief");
        Talk(player, thibault, "Generals of Darkness");
        player.Next(3);
        Talk(player, thibault, "Generals of Darkness");
        player.Next();
        player.Click(edric);
        player.Kill("ew13GoblinChief", 2);
        Talk(player, thibault, "Generals of Darkness");
        player.Next();
        player.Kill("hearthGrimlockQueen", 2);
        player.Events.Add($"hearts: {player.Count("goblinChiefHeart")}, {player.Count("grimlockQueenHeart")}");
        Talk(player, thibault, "Generals of Darkness");
        player.Next(2);

        //afterwards
        player.Click(thibault);
        player.Click(edric);
        player.Kill("ew6GoblinSoldier");
        player.Events.Add($"hearts: {player.Count("goblinChiefHeart")}, {player.Count("grimlockQueenHeart")}");
        player.Events.Add($"goblin armor: {player.Count("goblinArmor")}");
        player.Events.Add($"earned experience: {player.Aisling.UserStatSheet.TotalExp - start}");

        foreach (var item in player.Aisling.Inventory.Concat(player.Aisling.Bank))
            player.Events.Add($"item: {item.Count} {item.DisplayName}");

        foreach (var mark in player.Aisling.Legend)
            player.Events.Add($"legend mark: {mark.Text}, {mark.Key}, {mark.Icon}, {mark.Color}, {mark.Count}");

        return player;
    }

    private static void Talk(TestPlayer player, Merchant npc, string option)
    {
        player.Click(npc);
        player.Pick(option);
    }
}
