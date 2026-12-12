using System.Text.Json.Nodes;
using ZeroCompany.Core.Model;

namespace ZeroCompany.Core.Views;

// Screen-shaped data. Every editable value is a FieldRef: the existing field id plus its current value and limits, so edits
// keep flowing through the one apply pipeline. Property names map 1:1 (snake_case) onto the keys the original editor's JSON
// used, which is what the parity tests compare.

public class FieldRef
{
    public string Id { get; init; } = "";
    public double Value { get; init; }
    public double Min { get; init; }
    public double Max { get; init; }
    public string Kind { get; init; } = "int";

    public static FieldRef? From(Field? f) =>
        f == null ? null : new FieldRef { Id = f.Id, Value = f.Value, Min = f.Min, Max = f.Max, Kind = f.Kind };
}

public sealed class ResourceView : FieldRef
{
    public string Key { get; init; } = "";
    public string Label { get; init; } = "";
    public string Description { get; init; } = "";
}

public sealed class LevelView : FieldRef
{
    public int Offset { get; init; }
}

public sealed class HeaderView
{
    public List<ResourceView> Resources { get; init; } = new();
    public LevelView? Level { get; init; }
    public FieldRef? Xp { get; init; }
    public FieldRef? Turn { get; init; }
}

public sealed class SaveInfoView
{
    public JsonNode? Title { get; init; }
    public JsonNode? World { get; init; }
    public JsonNode? Created { get; init; }
    public JsonNode? Mode { get; init; }
    public JsonNode? Type { get; init; }
    public JsonNode? Autosave { get; init; }
    public JsonNode? Difficulty { get; init; }
    public JsonNode? Permadeath { get; init; }
}

public sealed class CommandView
{
    public SaveInfoView Save { get; init; } = new();
    public Dictionary<string, FieldRef?> Progression { get; init; } = new();
}

public sealed class FocusView : FieldRef
{
    public long? Total { get; init; }
    public FieldRef? TotalRef { get; init; }
}

public sealed class AbilityView
{
    public string Tag { get; init; } = "";
    public string Name { get; init; } = "";
    public string Kind { get; init; } = "";
    public FieldRef? Level { get; init; }
    public FieldRef? Spent { get; init; }
    public int? CurrentLevel { get; init; }
    public int[]? Thresholds { get; init; }
}

public sealed class EffectView
{
    public string Asset { get; init; } = "";
    public string Title { get; init; } = "";
    public string Description { get; init; } = "";
    public FieldRef? Stacks { get; init; }
    public List<FieldRef?> Magnitudes { get; init; } = new();
}

public sealed class BondView
{
    public string Partner { get; init; } = "";
    public string PartnerName { get; init; } = "";
    public bool PartnerInRoster { get; init; }
    public FieldRef? Level { get; init; }
    public FieldRef? Progress { get; init; }
    public FieldRef? Cross { get; init; }
    public FieldRef? Highest { get; init; }
    public double GameLevel { get; init; }
}

public sealed class OperatorView
{
    public string Guid { get; init; } = "";
    public string Name { get; init; } = "";
    public string Role { get; init; } = "";
    public bool Dead { get; init; }
    /// <summary>Sent away by the story (StrategyData.AwayCharacters) and not on the roster.</summary>
    public bool Away { get; init; }
    public long Injuries { get; init; }
    public bool HasPortrait { get; init; }
    public FocusView? Focus { get; init; }
    public List<AbilityView> Abilities { get; init; } = new();
    public List<EffectView> Effects { get; init; } = new();
    public List<BondView> Bonds { get; init; } = new();
    public bool TreeIncomplete { get; set; }
}

public sealed class PersonnelView
{
    public List<OperatorView> Roster { get; init; } = new();
    public List<OperatorView> Memorial { get; init; } = new();
    /// <summary>Operators the story sent away and who are not on the roster (they can be brought back).</summary>
    public List<OperatorView> Away { get; init; } = new();
    public double CrossTrainingTotal { get; init; }
    public string[] BondWords { get; init; } = Array.Empty<string>();
}

public sealed class InjuredView
{
    public string Guid { get; init; } = "";
    public string Name { get; init; } = "";
    public long Injuries { get; init; }
    public bool HasPortrait { get; init; }
}

public sealed class TreatingView
{
    public string Slot { get; init; } = "";
    /// <summary>The missions that give this item and the choice behind it, e.g. "Jedi Meditation I: Meditate on the Past." (empty when unknown or never a reward).</summary>
    public string Source { get; init; } = "";
    /// <summary>True when at least one source is a choice: picking another option meant never getting this item.</summary>
    public bool FromChoice { get; init; }
    public List<string> Operators { get; init; } = new();
    public long? Started { get; init; }
}

public sealed class MedbayCostView
{
    public int Bed { get; init; }
    public int Tank { get; init; }
    public int BedDouble { get; init; }
    public int TankDouble { get; init; }
}

public sealed class MedbayView
{
    public int Beds { get; init; }
    public int Tanks { get; init; }
    public MedbayCostView Cost { get; init; } = new();
    public List<InjuredView> Injured { get; init; } = new();
    public List<TreatingView> Treating { get; init; } = new();
}

public sealed class ArmoryItemView
{
    public string Asset { get; init; } = "";
    public string Name { get; set; } = "";
    public string Kind { get; init; } = "";
    public int? Tier { get; init; }
    public string Rarity { get; init; } = "";
    public string Description { get; init; } = "";
    public FieldRef? Count { get; init; }
}

/// <summary>An item the game defines that can be added to the inventory.</summary>
public sealed class ArmoryAddView
{
    public string Asset { get; init; } = "";
    public string Name { get; init; } = "";
    /// <summary>"Utility" or "Modification".</summary>
    public string Kind { get; init; } = "";
    public int? Tier { get; init; }
    public string Rarity { get; init; } = "";
    public string Description { get; init; } = "";
    /// <summary>How many entries of it the save already has.</summary>
    public int Owned { get; init; }
    /// <summary>The weapon-mod slot (Scope, Barrel, Stabilizer, Cells ...), or "" for utility items.</summary>
    public string Slot { get; init; } = "";
    /// <summary>The missions that give this item and the choice behind it, e.g. "Jedi Meditation I: Meditate on the Past." (empty when unknown or never a reward).</summary>
    public string Source { get; init; } = "";
    /// <summary>True when at least one source is a choice: picking another option meant never getting this item.</summary>
    public bool FromChoice { get; init; }
}

public sealed class ArmoryView
{
    public List<ArmoryItemView> Items { get; init; } = new();
    /// <summary>Every utility item and weapon mod the game defines (empty without extracted game data).</summary>
    public List<ArmoryAddView> Addable { get; init; } = new();
}

public sealed class RegionView
{
    public string Tag { get; init; } = "";
    public string Name { get; init; } = "";
    public FieldRef? Influence { get; init; }
    public FieldRef? Contacts { get; init; }
    public FieldRef? Reward { get; init; }
    /// <summary>The reward tiers claimed in this zone (0-based); null when the save does not show them in the expected layout.</summary>
    public List<int>? Claimed { get; init; }
    /// <summary>The zone's reward tiers from the game data: influence needed and reward name (empty without extracted data).</summary>
    public List<(int Influence, string Reward, string Description)> Tiers { get; init; } = new();

    /// <summary>"tier 3 (Hutt Roulette Prize)", or just "tier 3" when the game data does not name it.</summary>
    public string TierLabel(int tier) =>
        $"tier {tier + 1}" + (tier < Tiers.Count && Tiers[tier].Reward.Length > 0 ? $" ({Tiers[tier].Reward})" : "");
}

/// <summary>A mission the Den offers, with the enemy faction and threat tier it will spawn.</summary>
public sealed class MissionView
{
    public string Id { get; init; } = "";
    public string Title { get; init; } = "";
    public string Kind { get; init; } = "";
    public string Status { get; init; } = "";
    public long TurnAdded { get; init; }
    public string Current { get; init; } = "";
    /// <summary>"Brentaal IV, Core East" (empty when the game data has no place for it).</summary>
    public string Place { get; init; } = "";
    /// <summary>The cycle it was added on, the save's current cycle, and how many cycles it lasts (0 when unknown).</summary>
    public int TurnNow { get; init; }
    /// <summary>The crisis effect (a Coil upgrade) a crisis mission is about, or "" for other missions.</summary>
    public string CrisisEffect { get; init; } = "";
    public List<(string Value, string Label)> CrisisChoices { get; init; } = new();
    public string Difficulty { get; init; } = "";
    /// <summary>The faction the mission normally fights (before any change here).</summary>
    public string UsualFaction { get; init; } = "";
    public int Lifespan { get; init; }
    public bool CanEdit { get; init; }
    public List<(string Value, string Label)> Choices { get; init; } = new();
}

/// <summary>A Holotable operation with how long it has left on offer.</summary>
public sealed class OperationView
{
    public string Id { get; init; } = "";
    public string Title { get; init; } = "";
    public string Detail { get; init; } = "";
    /// <summary>Cycles it has been on offer, as saved.</summary>
    public int Age { get; init; }
    /// <summary>Cycles it lasts in all (0 when the game data does not say, so nothing can be worked out).</summary>
    public int Expiration { get; init; }
    public bool CanEdit { get; init; }
}

public sealed class GalaxyView
{
    public List<OperationView> Operations { get; init; } = new();
    public List<RegionView> Regions { get; init; } = new();
    public List<MissionView> Missions { get; init; } = new();
}

public sealed class CoilRowView
{
    public string Id { get; init; } = "";
    public string Tier { get; init; } = "";
    public string Unit { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
}

public sealed class CoilView
{
    public List<CoilRowView> Active { get; init; } = new();
}

/// <summary>One story fact (a flag in StrategyData.FactTags) that is set.</summary>
public sealed class FactRowView
{
    public string Tag { get; init; } = "";
    /// <summary>Its first two words, e.g. Facts.States.</summary>
    public string Group { get; init; } = "";
    /// <summary>Why it may be worth removing, or "".</summary>
    public string Note { get; init; } = "";
    /// <summary>A known leftover (an away fact of a hero back on the roster).</summary>
    public bool Leftover { get; init; }
}

public sealed class FactsView
{
    /// <summary>False when the save has no story facts or they are not in the layout the editor knows (nothing can be edited).</summary>
    public bool Readable { get; init; }
    public List<FactRowView> Set { get; init; } = new();
}

public sealed class UpgradeNodeView
{
    public string Name { get; init; } = "";
    public string? Id { get; init; }
    public string Title { get; init; } = "";
    public string Description { get; init; } = "";
    public string Status { get; init; } = "";
    public int? Den { get; init; }
    public bool DenMet { get; init; }
    public bool Major { get; init; }
    public int? Duration { get; init; }
    public IReadOnlyDictionary<string, int> Cost { get; init; } = new Dictionary<string, int>();
    public bool CanStart { get; init; }
    public bool CanExpedite { get; init; }
    public string Reason { get; init; } = "";
    public long Started { get; init; }
    public long Progress { get; init; }
    public long? Remaining { get; init; }
}

public sealed class UpgradeRowView
{
    public string Key { get; init; } = "";
    public string Label { get; init; } = "";
    public List<UpgradeNodeView> Nodes { get; init; } = new();
}

public sealed class UpgradeTabView
{
    public string Key { get; init; } = "";
    public List<UpgradeRowView> Rows { get; init; } = new();
}

public sealed class UpgradesView
{
    public long Turn { get; init; }
    public int InProgress { get; init; }
    public long Level { get; init; }
    public bool Gamedata { get; init; }
    public List<UpgradeTabView> Tabs { get; init; } = new();
    public List<UpgradeNodeView> Slots { get; init; } = new();
}

/// <summary>Everything the screens show for one open save.</summary>
/// <summary>The profile file: achievement counters with their targets, the best reward tier per zone, and the profile's unlocks.</summary>
public sealed class ProfileView
{
    public List<AchievementView> Achievements { get; init; } = new();
    public List<(string Name, FieldRef Best)> Zones { get; init; } = new();
    public List<string> Unlocks { get; init; } = new();
}

/// <summary>One counter of the profile and, when it is an achievement's, the achievement and the count that unlocks it.</summary>
public sealed class AchievementView
{
    public string Stat { get; init; } = "";
    public string Name { get; init; } = "";
    public int? Target { get; init; }
    /// <summary>Its count, or null when the profile has no counter for it yet (the game adds one the first time it counts).</summary>
    public FieldRef? Count { get; init; }
}

/// <summary>One weapon part: its slot ("Barrel"), the part's asset name, and whether it still carries its mesh and variant data.</summary>
public sealed class WeaponPartView
{
    public string Slot { get; init; } = "";
    public string Name { get; init; } = "";
    public bool HasData { get; init; }
}

/// <summary>An operator's weapon, and for a damaged one the operators whose vanilla weapon could be copied to it.</summary>
public sealed class WeaponRowView
{
    public string Guid { get; init; } = "";
    public string Name { get; init; } = "";
    /// <summary>The weapon class the operator's specialization uses, e.g. "Blaster Rifle" ("" when the save does not say).</summary>
    public string Class { get; init; } = "";
    public string Type { get; init; } = "";
    public bool Damaged { get; init; }
    public List<WeaponPartView> Parts { get; init; } = new();
    public List<OperatorChoiceView> Donors { get; init; } = new();
}

public sealed class OperatorChoiceView
{
    public string Guid { get; init; } = "";
    public string Name { get; init; } = "";
}

public sealed class WeaponsView
{
    public List<WeaponRowView> Rows { get; init; } = new();
    public int DamagedCount => Rows.Count(r => r.Damaged);
}

/// <summary>An owned item that fits a gear slot, and who holds it now ("" when nobody).</summary>
public sealed class GearItemView
{
    public string Guid { get; init; } = "";
    public string Name { get; init; } = "";
    /// <summary>"utility" or "mod".</summary>
    public string Type { get; init; } = "";
    public string HeldBy { get; init; } = "";
    public string HeldByName { get; init; } = "";
}

/// <summary>One gear slot of an operator and the item in it ("" when empty).</summary>
public sealed class GearSlotView
{
    public string Type { get; init; } = "";
    public int Index { get; init; }
    public string Item { get; init; } = "";
    public string ItemName { get; init; } = "";
}

/// <summary>Gear per operator: the slots they have, and the items the squad owns that could go in them.</summary>
public sealed class LoadoutView
{
    public Dictionary<string, List<GearSlotView>> Slots { get; init; } = new();
    public List<GearItemView> Items { get; init; } = new();
}

public sealed class SaveView
{
    public HeaderView Header { get; init; } = new();
    public CommandView Command { get; init; } = new();
    public PersonnelView Personnel { get; init; } = new();
    public ArmoryView Armory { get; init; } = new();
    public WeaponsView Weapons { get; init; } = new();
    public LoadoutView Loadout { get; init; } = new();
    public MedbayView Medbay { get; init; } = new();
    public GalaxyView Galaxy { get; init; } = new();
    public CoilView Coil { get; init; } = new();
    public FactsView Facts { get; init; } = new();
    public UpgradesView? Upgrades { get; init; }
}
