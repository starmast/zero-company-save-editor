using ZeroCompany.Core.Gvas;

namespace ZeroCompany.Core.Actions;

/// <summary>Everything a structural action deliberately changed, so the verifier can prove nothing else did.</summary>
public sealed class CutInfo
{
    /// <summary>Path prefixes (see PathKey) under which differences are expected (removed/added elements).</summary>
    public HashSet<string> Prefixes { get; } = new();
    public int OpaqueRemoved { get; set; }
    /// <summary>Expected FactTags after a Coil removal.</summary>
    public List<string>? FactTags { get; set; }
    /// <summary>GUIDs brought back from the fallen.</summary>
    public List<string> Revived { get; } = new();
    /// <summary>GUIDs brought back from AwayCharacters.</summary>
    public List<string> Returned { get; } = new();
    public List<(string Guid, Dictionary<string, List<byte[]>> Expected)> Focus { get; } = new();
    /// <summary>Abilities given to an operator: (operator guid, ability tag, the tier record copied in).</summary>
    public List<(string Guid, string Tag, byte[] Record)> Granted { get; } = new();
    /// <summary>Profile counters started: stat name -> the count it must have.</summary>
    public Dictionary<string, long> ProfileCounters { get; } = new();
    /// <summary>Galaxy zones whose claimed reward tiers changed: zone tag -> the tiers it must end up with, sorted.</summary>
    public Dictionary<string, List<int>> ZoneClaims { get; } = new();
    /// <summary>Bond traits given: (operator guid, trait effect asset).</summary>
    public List<(string Guid, string Asset)> TraitsGiven { get; } = new();
    /// <summary>Cross-training stats given: (operator guid, stat effect asset).</summary>
    public List<(string Guid, string Asset)> StatsGiven { get; } = new();
    /// <summary>Gear slots set for everyone: item type tag -> the slot count each operator must have at least.</summary>
    public Dictionary<string, int> GearSlots { get; } = new();
    /// <summary>Gear equipped: (operator guid, item type tag, slot index, item guid or null when emptied).</summary>
    public List<(string Operator, string Tag, int Index, string? Item)> Equipped { get; } = new();
    /// <summary>Weapons copied: operator guid -> the part names the weapon must have afterwards.</summary>
    public Dictionary<string, List<string>> WeaponCopies { get; } = new();
    /// <summary>Black Market quality tables: table tag -> how many items it must roll.</summary>
    public Dictionary<string, int> MarketTables { get; } = new();
    /// <summary>Campaign options changed: setting key -> (the tag the save had, the tag it must end up with).</summary>
    public Dictionary<string, (string From, string To)> CampaignOptions { get; } = new();
    /// <summary>Expected PermanentFactTags after a campaign option change.</summary>
    public List<string>? PermanentFactTags { get; set; }
    /// <summary>Expected roster order after a reorder.</summary>
    public List<string>? Roster { get; set; }
    /// <summary>Armory: items added as new inventory entries (item name, entry GUID).</summary>
    public List<(string Asset, string Guid)> AddedItems { get; } = new();
    /// <summary>Combat scenery: the state each changed prop (full object path) must end up in, "Pristine" or "Destroyed".</summary>
    public Dictionary<string, string> SceneryStates { get; } = new();
    /// <summary>Missions: expected enemy spawn set per available mission id (hex) after a change.</summary>
    public Dictionary<string, string> MissionSets { get; } = new();
    /// <summary>Operations: expected cycles on offer per operation id (hex) after a change.</summary>
    public Dictionary<string, int> OperationAges { get; } = new();
    /// <summary>Missions: expected TurnAdded and crisis effect per available mission id (hex) after a change.</summary>
    public Dictionary<string, int> MissionTurns { get; } = new();
    public Dictionary<string, string> MissionCrisis { get; } = new();
    /// <summary>Combat: expected dead flag per unit index after the edit.</summary>
    public Dictionary<int, bool> UnitDead { get; } = new();
    /// <summary>Combat: expected active-effect count per unit index after the edit.</summary>
    public Dictionary<int, int> EffectCounts { get; } = new();
    /// <summary>Combat: expected team tag and friendly flag per unit index after a team change.</summary>
    public Dictionary<int, (string Team, bool Friendly)> UnitTeams { get; } = new();
    /// <summary>
    /// The save's SaveGameSpawnedActors entry (loaded on demand). The game keeps a second copy of each spawned unit's actor
    /// properties there, so a team switch has to patch it too; <see cref="SpawnedActorTeams"/> lists the actors changed
    /// (actor name -> new team) and, when not empty, the entry is written back.
    /// </summary>
    public GvasFile? SpawnedActors { get; set; }
    public Dictionary<string, string> SpawnedActorTeams { get; } = new();
    /// <summary>Combat: expected spawn group per "kind/logic/index" after a group change.</summary>
    public Dictionary<string, string> SpawnGroups { get; } = new();
    /// <summary>Combat: expected active flag per reinforcement trigger (EncounterLogicActorWrappers index).</summary>
    public Dictionary<int, bool> TriggerActive { get; } = new();
    /// <summary>Combat: expected objective status per EncounterLogicActorWrappers index.</summary>
    public Dictionary<int, string> ObjectiveStatuses { get; } = new();
    /// <summary>Combat: expected enemy spawn set after a change.</summary>
    public string? EnemySpawnSet { get; set; }
    /// <summary>Combat: expected turn structure after a change.</summary>
    public string? TurnStructure { get; set; }
    /// <summary>Combat: expected round after a change.</summary>
    public int? CurrentRound { get; set; }
    /// <summary>Combat: roster operators (GUID hex) added to the mission squad, in order, and whether the mission's own squad list was added to as well.</summary>
    public List<string> SquadAdded { get; } = new();
    public bool MissionSquadTouched { get; set; }
}
