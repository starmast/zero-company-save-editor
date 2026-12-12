using System.Text;
using System.Text.RegularExpressions;
using ZeroCompany.Core.Gvas;

namespace ZeroCompany.Core.Actions;

/// <summary>
/// Story facts: the on/off flags in StrategyData.FactTags (<c>Facts.States.InRoster.Luco</c>, <c>Facts.Strategy.Operations.Completed.OT_Luco_005</c>,
/// tutorials read, Coil crisis states, ...). The game checks them to decide what the story does next, so editing them is a repair
/// tool: removing the wrong one can make the game replay or skip part of the story.
/// </summary>
public static class FactTagOps
{
    /// <summary>Dot-separated words, at least two (every tag the game writes looks like this).</summary>
    public static readonly Regex TagRx = new(@"^[A-Za-z0-9_]+(\.[A-Za-z0-9_\-]+)+$", RegexOptions.Compiled);

    /// <summary>The save's story facts in their saved order, or null when the save has none or they are not in the expected layout.</summary>
    public static List<string>? Read(GvasFile g)
    {
        var node = CoilOps.FactTagsNode(g);
        if (node == null) return null;
        try { return CoilOps.ReadTags(g, node); }
        catch (GvasException) { return null; }
    }

    /// <summary>
    /// Add and remove story facts. A fact to remove that is not set, or one to add that already is, is no change (another edit in
    /// the same write, such as Return to roster, may already have done it). Added facts go at the end, as the game appends them.
    /// </summary>
    public static GvasFile Edit(GvasFile g, IReadOnlyCollection<string> add, IReadOnlyCollection<string> remove, CutInfo cut, ISet<string> touched)
    {
        var bad = add.Concat(remove).FirstOrDefault(t => !TagRx.IsMatch(t ?? ""));
        if (bad != null || add.Concat(remove).Any(t => t == null)) throw new GvasException($"'{bad}' is not a fact name");
        if (add.Intersect(remove, StringComparer.Ordinal).Any()) throw new GvasException("a fact is both added and removed");
        var node = CoilOps.FactTagsNode(g) ?? throw new GvasException("this save has no story facts");
        var old = CoilOps.ReadTags(g, node);
        var drop = new HashSet<string>(remove, StringComparer.Ordinal);
        var neu = old.Where(t => !drop.Contains(t)).ToList();
        foreach (var t in add.Distinct(StringComparer.Ordinal)) if (!neu.Contains(t)) neu.Add(t);
        if (neu.SequenceEqual(old)) return g;
        touched.Add(PathKey.Of(GvasFile.PathOf(node)));
        cut.FactTags = neu;
        return g.ReplaceValue(node, CoilOps.EncodeTags(neu));
    }

    /// <summary>
    /// Whether the save names <paramref name="tag"/> anywhere besides its list of set facts (in a requirement, a reward, a
    /// conversation, ...). A fact named nowhere may still be one the game sets in code (<c>Facts.States.Away.Luco</c> is), so this is
    /// a hint for typos, never a rule.
    /// </summary>
    public static bool NamedElsewhere(GvasFile g, string tag)
    {
        var needle = Encoding.ASCII.GetBytes(tag + "\0");
        var node = CoilOps.FactTagsNode(g);
        var d = g.Data.AsSpan();
        int pos = 0;
        while (pos < d.Length)
        {
            int i = d[pos..].IndexOf(needle);
            if (i < 0) return false;
            int at = pos + i;
            bool inList = node != null && at >= node.ValueOffset && at < node.End;
            bool whole = at == 0 || !IsTagChar(d[at - 1]);
            if (!inList && whole) return true;
            pos = at + 1;
        }
        return false;
    }

    static bool IsTagChar(byte b) => b == '.' || b == '_' || b == '-' || char.IsAsciiLetterOrDigit((char)b);

    /// <summary>
    /// Away facts (<c>Facts.States.Away.&lt;name&gt;</c>) of heroes who are back on the roster. The game clears the fact when it
    /// brings a hero back; Return to roster in 1.5.2 did not, which keeps the datapad about the hero leaving up. Fact -> operator GUID.
    /// </summary>
    public static Dictionary<string, string> LeftoverAway(GvasFile g, IReadOnlyList<string> tags)
    {
        var @out = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!tags.Any(t => t.StartsWith(ReviveOps.AwayFactPrefix, StringComparison.Ordinal))) return @out;
        List<string> roster, away;
        try { roster = ReviveOps.RosterOrder(g); away = ReviveOps.AwayGuids(g); }
        catch (GvasException) { return @out; }
        // a fact that also fits someone still away is theirs, not a leftover
        var stillAway = away.Select(x => ReviveOps.AwayFact(g, x, tags)).Where(t => t != null).ToHashSet(StringComparer.Ordinal);
        foreach (var guid in roster.Where(x => !away.Contains(x)))
            if (ReviveOps.AwayFact(g, guid, tags) is { } tag && !stillAway.Contains(tag)) @out.TryAdd(tag, guid);
        return @out;
    }

    /// <summary>The group a fact is listed under: its first two words (<c>Facts.States</c>, <c>BitReactor.Tutorials</c>).</summary>
    public static string GroupOf(string tag)
    {
        int a = tag.IndexOf('.');
        int b = a < 0 ? -1 : tag.IndexOf('.', a + 1);
        return b < 0 ? tag : tag[..b];
    }
}
