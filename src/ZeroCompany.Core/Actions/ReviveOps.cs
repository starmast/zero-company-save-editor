using System.Text.RegularExpressions;
using ZeroCompany.Core.Gvas;

namespace ZeroCompany.Core.Actions;

/// <summary>
/// Bringing a fallen operator back to the roster. A dead operator differs from a living one in a handful of places:
/// <list type="bullet">
/// <item>StrategyData.DeadCharacters lists them and StrategyData.CharacterIDsToDiedTurns has their death turn;</item>
/// <item>they are absent from StrategyData.Roster;</item>
/// <item>their saved effects contain <c>GE_ApplyDead</c> (and usually <c>GE_Injured</c>); a record with no saved effects at all has
/// no effect list (the game leaves empty arrays out);</item>
/// <item>StrategyData.NewlyDeadCharacters may still list them (deaths the game has not yet shown).</item>
/// </list>
/// Reviving reverses those. An operator recruited during the campaign keeps their StrategyData.CharacterIDsToRecruitedTurns entry
/// when they die, and it is left as it is; one without an entry (the tutorial operator) gets the current turn.
/// Everything else (bonds, focus, equipment, memorial statistics) is left alone.
/// </summary>
public static class ReviveOps
{
    public static readonly string[] DeadEffects = { "GE_ApplyDead", "GE_Injured" };

    static GvasNode Node(GvasFile g, string name)
    {
        var sd = g.StrategyDataOrNull() ?? throw new GvasException("strategy data not found");
        return g.Child(sd, name) ?? throw new GvasException($"{name} not found");
    }

    public static List<string> DeadGuids(GvasFile g) =>
        (Node(g, "DeadCharacters").Children ?? new List<GvasNode>()).Select(e => g.GuidHex(e)).ToList();

    /// <summary>StrategyData.NewlyDeadCharacters, or empty when the save leaves it out.</summary>
    public static List<string> NewlyDeadGuids(GvasFile g) => OptionalList(g, "NewlyDeadCharacters");

    static List<string> OptionalList(GvasFile g, string name)
    {
        var sd = g.StrategyDataOrNull();
        var arr = sd == null ? null : g.Child(sd, name);
        return (arr?.Children ?? new List<GvasNode>()).Select(e => g.GuidHex(e)).ToList();
    }

    public static Dictionary<string, int> DiedMap(GvasFile g) => TurnMap(g, "CharacterIDsToDiedTurns");
    public static Dictionary<string, int> RecruitedMap(GvasFile g) => TurnMap(g, "CharacterIDsToRecruitedTurns");

    static Dictionary<string, int> TurnMap(GvasFile g, string name)
    {
        var @out = new Dictionary<string, int>();
        foreach (var e in Node(g, name).Children ?? new List<GvasNode>())
            @out[g.GuidHex(e.Children![0])] = (int)g.GetInt(e.Children[1]);
        return @out;
    }

    public static List<string> RosterOrder(GvasFile g) =>
        (Node(g, "Roster").Children ?? new List<GvasNode>()).Select(e => g.GuidHex(e)).ToList();

    static string RosterFull(int cap) =>
        $"the roster is full ({cap}); raise Roster capacity (Command screen, or progression.roster_cap) and save, then try again";

    public static int StrategyTurn(GvasFile g) => (int)g.GetInt(Node(g, "StrategyTurn"));

    /// <summary>
    /// Operators the story has sent away (StrategyData.AwayCharacters), such as Luco during his arc. An away operator keeps
    /// their character record, recruited turn, focus and bonds but is left out of the roster, so the game shows them nowhere
    /// until a story task brings them back. Older saves have no such list: empty.
    /// </summary>
    public static List<string> AwayGuids(GvasFile g) => OptionalList(g, "AwayCharacters");

    /// <summary>The fact tag the game holds while a hero is away, e.g. <c>Facts.States.Away.Luco</c>.</summary>
    public const string AwayFactPrefix = "Facts.States.Away.";
    static readonly Regex HeroBody = new(@"^Char_Hero_([A-Za-z0-9]+)_", RegexOptions.Compiled);
    static readonly Regex FirstWord = new(@"^(?:[A-Z]+(?![a-z])|[A-Z][a-z0-9]*)", RegexOptions.Compiled);

    /// <summary>
    /// The <c>Facts.States.Away.&lt;name&gt;</c> tag among <paramref name="tags"/> that belongs to <paramref name="guid"/>, or null.
    /// The game names a hero by the first word of their class (<c>Luco</c> for <c>Char_Hero_LucoBronc_Sniper_C</c>, <c>HAWKS</c> for
    /// <c>Char_Hero_HAWKS_Control_C</c>); the whole name (<c>LucoBronc</c>) is accepted too. Null unless exactly one tag fits.
    /// </summary>
    public static string? AwayFact(GvasFile g, string guid, IEnumerable<string> tags)
    {
        if (!MedbayOps.Characters(g).TryGetValue(guid.ToUpperInvariant(), out var wrapper)) return null;
        var inner = g.Child(wrapper, "ArchiveBytes");
        var cd = inner == null ? null : g.Child(inner, "CharacterData");
        var cls = cd == null ? null : g.Child(cd, "CharacterClassName");
        var m = cls == null ? null : HeroBody.Match(g.GetStr(cls));
        if (m == null || !m.Success) return null;
        var body = m.Groups[1].Value;
        var first = FirstWord.Match(body).Value;
        var fits = tags.Where(t => t.StartsWith(AwayFactPrefix, StringComparison.Ordinal)).Where(t =>
        {
            var name = t[AwayFactPrefix.Length..];
            return name.Length > 0 && (name.Equals(first, StringComparison.OrdinalIgnoreCase) || name.Equals(body, StringComparison.OrdinalIgnoreCase));
        }).Distinct().ToList();
        return fits.Count == 1 ? fits[0] : null;
    }

    /// <summary>
    /// Bring an away operator back to the roster: drop them from AwayCharacters and append them to Roster (and to
    /// CharacterIDsToRecruitedTurns if they are somehow missing there), and clear their <c>Facts.States.Away.&lt;name&gt;</c> fact
    /// tag, as the game does when a hero comes back (without it the datapad about their leaving stays up). Other story facts of
    /// the arc that sent them away, and the tutorial tag that marks it as read, are left as they are.
    /// </summary>
    public static GvasFile ReturnAway(GvasFile g, string guid, int? maxRoster, CutInfo cut)
    {
        guid = guid.ToUpperInvariant();
        var away = AwayGuids(g);
        if (!away.Contains(guid)) throw new GvasException("operator is not away");
        if (RosterOrder(g).Contains(guid)) throw new GvasException("operator is already on the roster");
        if (DeadGuids(g).Contains(guid)) throw new GvasException("operator is among the fallen");
        if (maxRoster != null && RosterOrder(g).Count >= maxRoster) throw new GvasException(RosterFull(maxRoster.Value));
        if (!MedbayOps.Characters(g).ContainsKey(guid)) throw new GvasException("no saved character data for this operator");
        int turn = StrategyTurn(g);

        var arr = Node(g, "AwayCharacters");
        int idx = away.IndexOf(guid);
        var raw = g.Slice(arr.Children![idx].Start, arr.Children[idx].End);
        cut.Prefixes.Add(PathKey.Of(GvasFile.PathOf(arr)));
        g = g.ArrayRemoveElement(arr, idx);

        arr = Node(g, "Roster");
        cut.Prefixes.Add(PathKey.Of(GvasFile.PathOf(arr)));
        g = g.ArrayAppendRaw(arr, raw);
        if (!RecruitedMap(g).ContainsKey(guid))
        {
            var mp = Node(g, "CharacterIDsToRecruitedTurns");
            cut.Prefixes.Add(PathKey.Of(GvasFile.PathOf(mp)));
            g = g.MapAppendRaw(mp, raw.Concat(BitConverter.GetBytes(turn)).ToArray());
        }
        g = ClearAwayFact(g, guid, cut);
        cut.Returned.Add(guid);
        return g;
    }

    /// <summary>Drop the operator's away fact tag, if the save has fact tags in the expected layout and one fits.</summary>
    static GvasFile ClearAwayFact(GvasFile g, string guid, CutInfo cut)
    {
        var node = CoilOps.FactTagsNode(g);
        if (node == null) return g;
        List<string> tags;
        try { tags = CoilOps.ReadTags(g, node); }
        catch (GvasException) { return g; }                    // an unexpected layout: leave the tags alone
        var tag = AwayFact(g, guid, tags);
        if (tag == null) return g;
        var neu = tags.Where(t => t != tag).ToList();
        cut.Prefixes.Add(PathKey.Of(GvasFile.PathOf(node)));
        cut.FactTags = neu;
        return g.ReplaceValue(node, CoilOps.EncodeTags(neu));
    }

    /// <summary>Bring <paramref name="guid"/> back from the fallen.</summary>
    public static GvasFile Revive(GvasFile g, string guid, int? maxRoster, CutInfo cut, ISet<string> touched)
    {
        guid = guid.ToUpperInvariant();
        var dead = DeadGuids(g);
        if (!dead.Contains(guid)) throw new GvasException("operator is not among the fallen");
        if (RosterOrder(g).Contains(guid)) throw new GvasException("operator is already on the roster");
        if (maxRoster != null && RosterOrder(g).Count >= maxRoster) throw new GvasException(RosterFull(maxRoster.Value));
        if (!MedbayOps.Characters(g).ContainsKey(guid)) throw new GvasException("no saved character data for this operator");
        int turn = StrategyTurn(g);

        // 1. DeadCharacters
        var arr = Node(g, "DeadCharacters");
        int idx = dead.IndexOf(guid);
        var raw = g.Slice(arr.Children![idx].Start, arr.Children[idx].End);
        cut.Prefixes.Add(PathKey.Of(GvasFile.PathOf(arr)));
        g = g.ArrayRemoveElement(arr, idx);

        // 1b. NewlyDeadCharacters (when the game has not yet shown the death)
        int nd = NewlyDeadGuids(g).IndexOf(guid);
        if (nd >= 0)
        {
            var nda = Node(g, "NewlyDeadCharacters");
            cut.Prefixes.Add(PathKey.Of(GvasFile.PathOf(nda)));
            g = g.ArrayRemoveElement(nda, nd);
        }

        // 2. CharacterIDsToDiedTurns
        var mp = Node(g, "CharacterIDsToDiedTurns");
        cut.Prefixes.Add(PathKey.Of(GvasFile.PathOf(mp)));
        var kids = mp.Children ?? new List<GvasNode>();
        int hit = kids.FindIndex(e => g.GuidHex(e.Children![0]) == guid);
        if (hit >= 0) g = g.MapRemoveEntry(mp, hit);

        // 3. Roster (append) and 4. CharacterIDsToRecruitedTurns (append guid + turn)
        arr = Node(g, "Roster");
        cut.Prefixes.Add(PathKey.Of(GvasFile.PathOf(arr)));
        g = g.ArrayAppendRaw(arr, raw);
        mp = Node(g, "CharacterIDsToRecruitedTurns");
        cut.Prefixes.Add(PathKey.Of(GvasFile.PathOf(mp)));
        if (!RecruitedMap(g).ContainsKey(guid))
            g = g.MapAppendRaw(mp, raw.Concat(BitConverter.GetBytes(turn)).ToArray());

        // 5. death / injury effects (a record with no effect list has none to remove)
        while (true)
        {
            var eff = MedbayOps.EffectsNode(g, guid);
            if (eff == null) break;
            var keys = MedbayOps.EffectKeys(g, eff);
            var ek = eff.Children ?? new List<GvasNode>();
            int i = ek.FindIndex(el => DeadEffects.Any(d => MedbayOps.EffectName(g, el).StartsWith(d, StringComparison.Ordinal)));
            if (i < 0) break;
            cut.OpaqueRemoved += g.Walk(new[] { ek[i] }).Count(n => n.Opaque);
            var baseKey = GvasFile.PathOf(eff);
            cut.Prefixes.Add(PathKey.Of(baseKey, keys[i]));
            touched.Add(PathKey.Of(baseKey, "#count"));
            g = g.ArrayRemoveElement(eff, i);
        }
        cut.Revived.Add(guid);
        return g;
    }
}
