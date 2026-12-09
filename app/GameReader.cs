using System;
using System.Collections.Generic;
using System.Text;

namespace Inspector
{
    /// <summary>
    /// Walks the live game from its root to the booth and copies out a Snapshot.
    ///
    ///   HostUnity.game -> Game
    ///     .bootstrap.storyState.facts      the save's story flags
    ///     .day                             rules, date, the scripted entrants
    ///     .gameScreen (DayScreen).booth
    ///        .engine.enginePapers          the papers handed over so far
    ///        .engine.env.traveler          the person in the booth
    ///        .engine.env.facts             every printed value, by "Paper/Field" path
    ///
    /// The game also keeps its own list of which facts are wrong (env.invalidFactPaths). The
    /// reader never touches it: the point of the app is to find discrepancies the way an
    /// inspector does, from the papers, not to read the answer.
    ///
    /// Three things an inspector judges by eye have no printed value to compare, only the
    /// game's own note of the outcome, and those notes are read: a photo or seal fact says
    /// VALID when it is the genuine one, and the entrant carries the number of the wanted
    /// photo their face is on.
    /// </summary>
    internal sealed class GameReader : IDisposable
    {
        private GameMemory memory;
        private DateTime nextAttach = DateTime.MinValue;
        private string lastWhy = "";

        public void Dispose()
        {
            if (memory != null) memory.Dispose();
            memory = null;
        }

        public Snapshot Read()
        {
            if (memory != null && !memory.Alive) { memory.Dispose(); memory = null; }
            if (memory == null)
            {
                // Attaching scans the game's memory once; not something to retry four times a second.
                if (DateTime.UtcNow >= nextAttach)
                {
                    nextAttach = DateTime.UtcNow.AddSeconds(3);
                    memory = GameMemory.Attach(out lastWhy);
                }
                if (memory == null)
                {
                    Snapshot none = new Snapshot();
                    none.Status = lastWhy.IndexOf("starting", StringComparison.Ordinal) >= 0 ? "starting" : "nogame";
                    none.Detail = lastWhy;
                    return none;
                }
            }

            try
            {
                return ReadOnce(memory);
            }
            catch (Exception e)
            {
                // The game was mid-update and something we followed moved. The next poll is clean.
                Snapshot torn = new Snapshot();
                torn.Status = "starting";
                torn.Detail = e.GetType().Name;
                return torn;
            }
        }

        private static Snapshot ReadOnce(GameMemory m)
        {
            Snapshot s = new Snapshot();
            ulong game = m.Ref(m.Host, "game");
            if (game == 0 || m.ClassNameOf(game) != "Game")
            {
                s.Status = "starting";
                return s;
            }

            ulong screen = m.Ref(game, "gameScreen");
            s.Screen = m.ClassNameOf(screen);
            s.Status = "menu";

            ulong bootstrap = m.Ref(game, "bootstrap");
            ulong storyState = m.Ref(bootstrap, "storyState");
            foreach (KeyValuePair<string, FactVal> f in ReadFacts(m, m.Ref(storyState, "facts")))
                s.Story[f.Key] = f.Value.Text ?? "";

            ulong day = m.Ref(game, "day");
            if (day == 0) return s;

            s.HasDay = true;
            s.DayId = m.Int(day, "id");
            s.DayDate = m.Dbl(day, "date");
            s.Endless = m.Ref(day, "endless") != 0;
            // The map is slot -> rule: "Rule0" -> "RuleNeedPassport". The slots are the
            // rulebook's lines, so their order is the order the rules are printed in.
            SortedDictionary<string, string> slots = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, ulong> slot in m.StringMap(m.Ref(day, "rules")))
            {
                string rule = slot.Value == 0 ? null : m.ManagedString(slot.Value);
                if (!String.IsNullOrEmpty(rule)) slots[slot.Key] = rule;
            }
            s.Rules = new List<string>(slots.Values);
            s.TravelerIds = m.StringArray(m.Ref(day, "travelerIds"));
            s.NumMade = m.Int(day, "numMadeTravelers");
            s.NumProcessed = m.Int(day, "numProcessedTravelersPaid") + m.Int(day, "numProcessedTravelersUnpaid");
            s.Citations = m.Array(m.Ref(day, "citations")).Count;
            s.Detains = m.Int(day, "numDetains");
            s.Attack = EnumName(m.ClassNameOf(m.Ref(day, "attack")));
            s.Confiscation = m.Str(day, "confiscationId") ?? "";

            if (s.Screen != "DayScreen") return s;
            ulong booth = m.Ref(screen, "booth");
            ulong engine = m.Ref(booth, "engine");
            ulong env = m.Ref(engine, "env");
            if (env == 0) return s;
            s.Status = "day";

            foreach (ulong paper in m.Array(m.Ref(engine, "enginePapers")))
            {
                string id = m.Str(paper, "idWithIndex");
                if (!String.IsNullOrEmpty(id)) s.Papers.Add(id);
            }
            s.Transcript = m.StringArray(m.Ref(env, "transcriptFactPaths"));
            s.Facts = ReadFacts(m, m.Ref(env, "facts"));

            ulong traveler = m.Ref(env, "traveler");
            if (traveler != 0)
            {
                s.HasTraveler = true;
                ulong name = m.Ref(traveler, "name");
                s.First = m.Str(name, "first") ?? "";
                s.Last = m.Str(name, "last") ?? "";
                s.SpecId = m.Str(traveler, "specId") ?? "";
                s.Special = m.Str(traveler, "special") ?? "";
                s.Nationality = m.Str(traveler, "nationality") ?? "";
                s.Male = m.Bool(traveler, "male");
                s.CriminalIndex = m.HasField(traveler, "criminalIndex") ? m.Int(traveler, "criminalIndex") : -1;
                ulong face = m.Ref(traveler, "face");
                ulong spec = face == 0 ? 0 : m.Ref(face, "spec");
                if (spec != 0 && m.HasField(spec, "male"))
                {
                    s.HasFace = true;
                    s.FaceMale = m.Bool(spec, "male");
                }
            }
            return s;
        }

        private static Dictionary<string, FactVal> ReadFacts(GameMemory m, ulong factSet)
        {
            Dictionary<string, FactVal> result = new Dictionary<string, FactVal>(StringComparer.Ordinal);
            if (factSet == 0) return result;
            foreach (KeyValuePair<string, ulong> entry in m.StringMap(m.Ref(factSet, "facts")))
            {
                ulong value = m.Ref(entry.Value, "value");
                FactVal v = new FactVal();
                if (value != 0)
                {
                    v.Text = m.Str(value, "text") ?? "";
                    string shown = m.Str(value, "localizedText");
                    if (!String.IsNullOrEmpty(shown) && shown != v.Text) v.Shown = shown;
                    double date = m.Dbl(value, "date");
                    if (date != 0 && !Double.IsNaN(date)) { v.HasDate = true; v.Date = date; }
                    ulong name = m.Ref(value, "name");
                    if (name != 0)
                    {
                        v.First = m.Str(name, "first") ?? "";
                        v.Last = m.Str(name, "last") ?? "";
                    }
                }
                result[entry.Key] = v;
            }
            return result;
        }

        /// <summary>"Attack_RUNNER" is how Haxe names an enum value's class.</summary>
        private static string EnumName(string className)
        {
            int cut = className.IndexOf('_');
            return cut >= 0 ? className.Substring(cut + 1) : className;
        }
    }
}
