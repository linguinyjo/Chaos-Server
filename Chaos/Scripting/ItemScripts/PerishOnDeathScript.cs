#region
using Chaos.Models.Panel;
using Chaos.Scripting.ItemScripts.Abstractions;
#endregion

namespace Chaos.Scripting.ItemScripts;

/// <summary>
///     Marks an item that is destroyed when its owner dies, instead of being dropped. See
///     <see cref="Chaos.Scripting.EffectScripts.SkulledEffect" />
/// </summary>
public class PerishOnDeathScript(Item subject) : ItemScriptBase(subject);
