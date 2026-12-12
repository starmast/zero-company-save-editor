using ZeroCompany.Core.Actions;
using ZeroCompany.Core.Gvas;
using ZeroCompany.Core.Save;
using static ZeroCompany.Tests.Synth;

namespace ZeroCompany.Tests;

/// <summary>
/// Operators the story sent away (StrategyData.AwayCharacters, issue #34: Luco stayed away after his return task finished). They
/// keep their record and recruited turn but are on no list the game shows; returning one moves them from AwayCharacters to the roster.
/// </summary>
public class AwayTests
{
    const string A = "0000000A0000000A0000000A0000000A", B = "0000000B0000000B0000000B0000000B";
    const string Luco = "688174CE32653988B826DB7963470756", Fallen = "0000000D0000000D0000000D0000000D";

    static byte[] G(string hex)
    {
        // GuidHex prints four little-endian uint32s; write them back the same way
        var b = new byte[16];
        for (int i = 0; i < 4; i++) BitConverter.GetBytes(Convert.ToUInt32(hex.Substring(8 * i, 8), 16)).CopyTo(b, 4 * i);
        return b;
    }

    static byte[] GuidArray(string name, params string[] guids) =>
        Prop(name, Tn("ArrayProperty", Tn("StructProperty", Tn("Guid"))), Cat(I32(guids.Length), Cat(guids.Select(G).ToArray())));

    static byte[] TurnMap(string name, params (string Guid, int Turn)[] entries) =>
        Prop(name, Tn("MapProperty", Tn("StructProperty", Tn("Guid")), Tn("IntProperty")),
            Cat(I32(0), I32(entries.Length), Cat(entries.Select(e => Cat(G(e.Guid), I32(e.Turn))).ToArray())));

    static byte[] FactTags(params string[] tags) =>
        Prop("FactTags", Tn("StructProperty", Tn("GameplayTagContainer", Tn("/Script/GameplayTags"))),
            Cat(I32(tags.Length), Cat(tags.Select(Fs).ToArray())));

    static readonly Dictionary<string, string> Classes = new()
    {
        [A] = "Char_Hero_LucoLookalike_Soldier_C", [B] = "Char_Hero_Trick_Soldier_C",
        [Luco] = "Char_Hero_LucoBronc_Sniper_C", [Fallen] = "Char_Clone_Assault_C",
    };

    /// <summary>The fact tags of the reporter's save around Luco's arc (Jae came back through the game: no away fact left).</summary>
    static readonly string[] ArcTags =
    {
        "Facts.States.InRoster.Luco", "BitReactor.Tutorials.Hub.Away.Jae", "Facts.States.InRoster.Jae",
        "Facts.States.Away.Luco", "BitReactor.Tutorials.Hub.Away.Luco", "Facts.Strategy.Operations.Failed.HM_Luco_010",
    };

    /// <summary>A save with roster A, B; Luco away (recruited turn 16); <paramref name="fallen"/> dead; character records for everyone.</summary>
    static GvasFile Save(bool withAwayList = true, bool lucoRecruited = true, bool lucoRecord = true, bool newlyDead = false,
        string[]? tags = null)
    {
        var recruited = new List<(string, int)> { (A, 1), (B, 2) };
        if (lucoRecruited) recruited.Add((Luco, 16));
        var strategy = StructProp("StrategyData", Cat(
            IntProp("StrategyTurn", 50),
            GuidArray("Roster", A, B),
            GuidArray("DeadCharacters", Fallen),
            newlyDead ? GuidArray("NewlyDeadCharacters", Fallen) : Array.Empty<byte>(),
            withAwayList ? GuidArray("AwayCharacters", Luco) : Array.Empty<byte>(),
            TurnMap("CharacterIDsToDiedTurns", (Fallen, 30)),
            TurnMap("CharacterIDsToRecruitedTurns", recruited.ToArray()),
            tags != null ? FactTags(tags) : Array.Empty<byte>()));
        var who = new List<string> { A, B, Fallen };
        if (lucoRecord) who.Add(Luco);
        var wrappers = who.Select((h, i) => Cat(IntProp("Index", i),
            NestedArchive("ArchiveBytes", StructProp("CharacterData", StrProp("CharacterClassName", Classes[h])))));
        var chars = StructProp("CharacterDataWrapper", NestedArchive("ArchiveBytes", Cat(
            GuidArray("CharacterGuids", who.ToArray()),
            StructArray("ObjectWrappers", wrappers))), "ObjectWrapper");
        var gi = StructProp("GameInstanceSaveGameWrapper", NestedArchive("ArchiveBytes", Cat(strategy, chars)), "ObjectWrapper");
        return new GvasFile(Gvas(gi));
    }

    static List<string> Away(GvasFile g) => ReviveOps.AwayGuids(g);

    [Fact]
    public void An_away_operator_returns_to_the_end_of_the_roster()
    {
        var g = Save();
        Assert.Equal(new[] { Luco }, Away(g));
        var cut = new CutInfo();
        var g2 = new GvasFile(ReviveOps.ReturnAway(g, Luco.ToLowerInvariant(), 25, cut).Data);    // reparse what would be written

        Assert.Empty(Away(g2));
        Assert.Equal(new[] { A, B, Luco }, ReviveOps.RosterOrder(g2));
        Assert.Equal(16, ReviveOps.RecruitedMap(g2)[Luco]);                     // the original recruited turn is kept
        Assert.Equal(3, ReviveOps.RecruitedMap(g2).Count);
        Assert.Equal(new[] { Fallen }, ReviveOps.DeadGuids(g2));                 // the fallen are not touched
        Assert.Equal(new[] { Luco }, cut.Returned);
    }

    [Fact]
    public void Returning_clears_only_that_operators_away_fact()
    {
        // the game drops Facts.States.Away.<name> when a hero comes back; left in place, the datapad about their leaving stays up
        var cut = new CutInfo();
        var g2 = new GvasFile(ReviveOps.ReturnAway(Save(tags: ArcTags), Luco, null, cut).Data);
        var want = ArcTags.Where(t => t != "Facts.States.Away.Luco").ToList();
        Assert.Equal(want, CoilOps.Tags(g2));                                   // order kept; the tutorial tag (already read) stays
        Assert.Equal(want, cut.FactTags);
        Assert.Equal(new[] { A, B, Luco }, ReviveOps.RosterOrder(g2));
    }

    [Fact]
    public void An_away_fact_is_matched_by_the_heros_first_name_only()
    {
        var g = Save();
        Assert.Equal("Facts.States.Away.Luco", ReviveOps.AwayFact(g, Luco, ArcTags));
        Assert.Null(ReviveOps.AwayFact(g, Luco, new[] { "Facts.States.Away.Lu", "Facts.States.Away.Jae" }));   // "Lu" is not a word of LucoBronc
        Assert.Null(ReviveOps.AwayFact(g, Luco, new[] { "Facts.States.Away.LucoB" }));
        Assert.Equal("Facts.States.Away.LucoBronc", ReviveOps.AwayFact(g, Luco, new[] { "Facts.States.Away.LucoBronc" }));
        Assert.Null(ReviveOps.AwayFact(g, B, ArcTags));                                     // Trick is not away
        Assert.Null(ReviveOps.AwayFact(g, Fallen, new[] { "Facts.States.Away.Clone" }));     // not a hero
        Assert.Null(ReviveOps.AwayFact(g, Luco, new[] { "Facts.States.Away.Luco", "Facts.States.Away.LucoBronc" }));   // ambiguous
    }

    [Fact]
    public void Returning_without_fact_tags_or_an_away_fact_changes_no_tags()
    {
        var cut = new CutInfo();
        var g2 = new GvasFile(ReviveOps.ReturnAway(Save(), Luco, null, cut).Data);
        Assert.Null(cut.FactTags);
        Assert.Empty(CoilOps.Tags(g2));

        var tags = new[] { "Facts.States.InRoster.Luco" };
        cut = new CutInfo();
        g2 = new GvasFile(ReviveOps.ReturnAway(Save(tags: tags), Luco, null, cut).Data);
        Assert.Null(cut.FactTags);
        Assert.Equal(tags, CoilOps.Tags(g2));
    }

    [Fact]
    public void Story_facts_are_cleared_and_appended_in_one_edit()
    {
        var cut = new CutInfo(); var touched = new HashSet<string>();
        var g2 = new GvasFile(FactTagOps.Edit(Save(tags: ArcTags), new[] { "Facts.Test.New" }, new[] { "Facts.States.InRoster.Jae" }, cut, touched).Data);
        var want = ArcTags.Where(t => t != "Facts.States.InRoster.Jae").Append("Facts.Test.New").ToList();
        Assert.Equal(want, FactTagOps.Read(g2));
        Assert.Equal(want, cut.FactTags);
        Assert.Single(touched);
    }

    [Fact]
    public void A_story_fact_edit_that_is_already_done_changes_nothing()
    {
        // Return to roster in the same write may already have cleared the fact
        var g = Save(tags: ArcTags);
        var cut = new CutInfo();
        var g2 = FactTagOps.Edit(g, new[] { "Facts.States.InRoster.Luco" }, new[] { "Facts.Not.Set" }, cut, new HashSet<string>());
        Assert.Same(g, g2);
        Assert.Null(cut.FactTags);
    }

    [Fact]
    public void Story_fact_edits_refuse_bad_names_and_contradictions()
    {
        var g = Save(tags: ArcTags);
        Assert.Throws<GvasException>(() => FactTagOps.Edit(g, new[] { "no dots" }, Array.Empty<string>(), new CutInfo(), new HashSet<string>()));
        Assert.Throws<GvasException>(() => FactTagOps.Edit(g, new[] { "Single" }, Array.Empty<string>(), new CutInfo(), new HashSet<string>()));
        Assert.Throws<GvasException>(() => FactTagOps.Edit(g, new[] { "A.B" }, new[] { "A.B" }, new CutInfo(), new HashSet<string>()));
        Assert.Contains("no story facts", Assert.Throws<GvasException>(() =>
            FactTagOps.Edit(Save(), new[] { "A.B" }, Array.Empty<string>(), new CutInfo(), new HashSet<string>())).Message);
    }

    [Fact]
    public void A_leftover_away_fact_is_one_of_a_hero_back_on_the_roster()
    {
        // B (Trick) is on the roster with an away fact left over; Luco is still away, so his is not a leftover (even though A, on
        // the roster, is also a "Luco")
        var tags = new[] { "Facts.States.Away.Trick", "Facts.States.Away.Luco" };
        var g = Save(tags: tags);
        Assert.Equal(new Dictionary<string, string> { ["Facts.States.Away.Trick"] = B }, FactTagOps.LeftoverAway(g, tags));
        var g2 = new GvasFile(ReviveOps.ReturnAway(g, Luco, null, new CutInfo()).Data);
        Assert.Equal(new[] { "Facts.States.Away.Trick" }, FactTagOps.Read(g2));            // returning Luco clears his own fact only
        Assert.Single(FactTagOps.LeftoverAway(g2, FactTagOps.Read(g2)!));
    }

    [Fact]
    public void A_fact_named_only_in_the_fact_list_is_named_nowhere_else()
    {
        var g = Save(tags: ArcTags);
        Assert.False(FactTagOps.NamedElsewhere(g, "Facts.States.Away.Luco"));
        Assert.False(FactTagOps.NamedElsewhere(g, "States.Away.Luco"));                  // part of a longer name is not a mention
        Assert.True(FactTagOps.NamedElsewhere(g, "Char_Hero_Trick_Soldier_C"));           // any string property counts
        Assert.Equal("Facts.States", FactTagOps.GroupOf("Facts.States.Away.Luco"));
        Assert.Equal("Facts", FactTagOps.GroupOf("Facts"));
    }

    [Fact]
    public void Queued_story_facts_become_one_action_after_the_others()
    {
        var p = new PendingChanges();
        p.SetFact("Facts.B", false);
        p.SetFact("Facts.A", true);
        p.ToggleReturn("L");
        Assert.Equal(3, p.ActionCount);
        var actions = p.BuildActions(new UpgradeList());
        var ft = Assert.IsType<SaveAction.EditFactTags>(actions.Last());
        Assert.Equal(new[] { "Facts.A" }, ft.Add);
        Assert.Equal(new[] { "Facts.B" }, ft.Remove);
        p.SetFact("Facts.A", null); p.SetFact("Facts.B", null);
        Assert.DoesNotContain(p.BuildActions(new UpgradeList()), a => a is SaveAction.EditFactTags);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Bring_back_needs_no_effect_list_and_clears_a_death_not_yet_shown(bool newlyDead)
    {
        // these character records have no GameplayEffectsToPersist at all, as the game writes a record with no effects
        var g = Save(newlyDead: newlyDead);
        Assert.Null(MedbayOps.EffectsNode(g, Fallen));
        var cut = new CutInfo();
        var g2 = new GvasFile(ReviveOps.Revive(g, Fallen, null, cut, new HashSet<string>()).Data);
        Assert.Empty(ReviveOps.DeadGuids(g2));
        Assert.Empty(ReviveOps.NewlyDeadGuids(g2));
        Assert.False(ReviveOps.DiedMap(g2).ContainsKey(Fallen));
        Assert.Equal(new[] { A, B, Fallen }, ReviveOps.RosterOrder(g2));
        Assert.Equal(50, ReviveOps.RecruitedMap(g2)[Fallen]);
        Assert.Equal(new[] { Luco }, ReviveOps.AwayGuids(g2));
    }

    [Fact]
    public void A_missing_recruited_turn_is_recorded_as_the_current_turn()
    {
        var g2 = new GvasFile(ReviveOps.ReturnAway(Save(lucoRecruited: false), Luco, null, new CutInfo()).Data);
        Assert.Equal(50, ReviveOps.RecruitedMap(g2)[Luco]);
    }

    [Fact]
    public void Returning_is_refused_when_it_cannot_be_done_cleanly()
    {
        var g = Save();
        Assert.Contains("not away", Assert.Throws<GvasException>(() => ReviveOps.ReturnAway(g, A, null, new CutInfo())).Message);
        Assert.Contains("not away", Assert.Throws<GvasException>(() => ReviveOps.ReturnAway(g, Fallen, null, new CutInfo())).Message);
        var full = Assert.Throws<GvasException>(() => ReviveOps.ReturnAway(g, Luco, 2, new CutInfo())).Message;
        Assert.Contains("roster is full (2)", full);
        Assert.Contains("Roster capacity", full);
        Assert.Contains("no saved character data",
            Assert.Throws<GvasException>(() => ReviveOps.ReturnAway(Save(lucoRecord: false), Luco, null, new CutInfo())).Message);
    }

    [Fact]
    public void A_save_without_an_away_list_has_nobody_away()
    {
        var g = Save(withAwayList: false);
        Assert.Empty(Away(g));
        Assert.Throws<GvasException>(() => ReviveOps.ReturnAway(g, Luco, null, new CutInfo()));
    }

    [Fact]
    public void A_queued_return_joins_the_roster_order_after_queued_revives()
    {
        var p = new PendingChanges();
        p.ToggleReturn("L");
        p.ToggleRevive("D");
        var actions = p.BuildActions(new UpgradeList());
        Assert.Equal(2, p.ActionCount);
        Assert.IsType<SaveAction.ReviveOperator>(actions[0]);
        Assert.Equal(new SaveAction.ReturnOperator("L"), actions[1]);
        p.ToggleReturn("L");
        Assert.Equal(1, p.ActionCount);
    }
}

public class RosterCapacityTests
{
    static ZeroCompany.Core.Views.FieldRef Cap(double v = 25) => new() { Id = "cap", Value = v, Min = 1, Max = 1000, Kind = "int" };

    [Fact]
    public void Bringing_someone_back_to_a_full_roster_raises_the_capacity_and_unqueuing_lowers_it_again()
    {
        var p = new PendingChanges(); var cap = Cap();
        p.UseRoster(cap, 25);
        p.ToggleReturn("L");
        Assert.Equal(26, p.GetValue(cap));
        p.ToggleRevive("D");
        Assert.Equal(27, p.GetValue(cap));
        p.ToggleRevive("D");
        Assert.Equal(26, p.GetValue(cap));
        p.ToggleReturn("L");
        Assert.False(p.IsChanged(cap));                     // back at the saved value: no pending edit left
    }

    [Fact]
    public void Room_to_spare_leaves_the_capacity_alone()
    {
        var p = new PendingChanges(); var cap = Cap(21);
        p.UseRoster(cap, 18);
        p.ToggleRevive("D"); p.ToggleReturn("L");
        Assert.False(p.IsChanged(cap));
    }

    [Fact]
    public void A_capacity_set_by_hand_is_not_lowered_and_the_raise_can_be_turned_off()
    {
        var p = new PendingChanges(); var cap = Cap();
        p.UseRoster(cap, 25);
        p.ToggleReturn("L");
        p.SetEdit(cap, 30);
        p.ToggleReturn("L");
        Assert.Equal(30, p.GetValue(cap));

        var q = new PendingChanges { AutoRosterCap = false }; var cap2 = Cap();
        q.UseRoster(cap2, 25);
        q.ToggleReturn("L");
        Assert.False(q.IsChanged(cap2));
    }
}
