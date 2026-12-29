#region
using System.Text;
using Chaos.DarkAges.Definitions;
using Chaos.Models.Data;
using Chaos.Models.World;
using Chaos.Scripting.DialogScripts.MonkFormScripts;
using Chaos.Services.Factories.Abstractions;
using FluentAssertions;
#endregion

namespace Chaos.Quests.Tests;

/// <summary>
///     Learning and unlearning the forms of Monks from Berg
/// </summary>
[NotInParallel]
public sealed class MonkFormTests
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

    private static (Aisling Monk, Merchant Berg) Create()
    {
        var map = World.CreateMap();
        var monk = World.CreatePlayer(map, 30, BaseClass.Monk).Aisling;
        monk.UserStatSheet.AddBonus(new Attributes { Str = 50, Int = 50, Wis = 50, Con = 50, Dex = 50 });
        monk.TryGiveGold(1_000_000);

        return (monk, World.CreateNpc(map, "berg"));
    }

    private static void Show(Aisling monk, Merchant berg, string dialog)
        => World.Get<IDialogFactory>().Create(dialog, berg).Display(monk);

    private static MonkFormType FormOf(Aisling monk)
        => monk.Trackers.Enums.TryGetValue<MonkFormType>(out var form) ? form : MonkFormType.None;

    [Test]
    [Arguments("draco_form_learn_b", MonkFormType.Draco, "dracoStance", "dracoTailKick")]
    [Arguments("kelberoth_form_learn_b", MonkFormType.Kelberoth, "kelberothStance", "kelberothStrike")]
    [Arguments("white_bat_form_learn_b", MonkFormType.WhiteBat, "whiteBatStance", "darkSpear")]
    [Arguments("scorpion_form_learn_b", MonkFormType.Scorpion, "scorpionStance", "poisonPunch")]
    public void Form_ShouldBeRecorded_AndUnlearnedCompletely(
        string dialog,
        MonkFormType form,
        string stance,
        string skill)
    {
        (var monk, var berg) = Create();

        Show(monk, berg, dialog);
        FormOf(monk).Should().Be(form);
        monk.SpellBook.ContainsByTemplateKey(stance).Should().BeTrue();
        monk.SkillBook.ContainsByTemplateKey(skill).Should().BeTrue();

        Show(monk, berg, "unlearn_form_final");
        FormOf(monk).Should().Be(MonkFormType.None);
        monk.SpellBook.ContainsByTemplateKey(stance).Should().BeFalse();
        monk.SkillBook.ContainsByTemplateKey(skill).Should().BeFalse();
    }

    [Test]
    [Arguments(MonkFormType.Kelberoth)]
    [Arguments(MonkFormType.None)]
    public void Berg_ShouldCorrectAWronglyRecordedScorpionForm(MonkFormType recorded)
    {
        (var monk, var berg) = Create();
        Show(monk, berg, "scorpion_form_learn_b");
        monk.Trackers.Enums.Set(recorded);

        Show(monk, berg, "berg_initial");
        FormOf(monk).Should().Be(MonkFormType.Scorpion);
    }

    [Test]
    public void Berg_ShouldLeaveARealKelberothFormAlone()
    {
        (var monk, var berg) = Create();
        monk.SpellBook.TryAddToNextSlot(World.Get<ISpellFactory>().Create("scorpionStance"));
        Show(monk, berg, "kelberoth_form_learn_b");

        Show(monk, berg, "berg_initial");
        FormOf(monk).Should().Be(MonkFormType.Kelberoth);
    }
}
