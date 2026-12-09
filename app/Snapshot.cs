using System;
using System.Collections.Generic;

namespace Inspector
{
    /// <summary>One printed value: a field on a document, a line of the rulebook, a booth reading.</summary>
    internal sealed class FactVal
    {
        public string Text = "";
        /// <summary>The text as the page shows it, when that differs from the internal value.</summary>
        public string Shown;
        /// <summary>Set for dates: a Julian day, as the game keeps them (see World.DayNumber).</summary>
        public double Date;
        public bool HasDate;
        public string First;
        public string Last;

        public bool IsName { get { return First != null || Last != null; } }

        public string Display
        {
            get { return String.IsNullOrEmpty(Shown) ? (Text ?? "") : Shown; }
        }
    }

    /// <summary>
    /// What the game looked like at one moment: the day, the person in the booth, and every
    /// value on every paper. Built by GameReader from the live game, or loaded from a JSON
    /// fixture, so the rules and the window never know which.
    /// </summary>
    internal sealed class Snapshot
    {
        /// <summary>nogame, starting, menu, day.</summary>
        public string Status = "nogame";
        public string Detail = "";
        public string Screen = "";

        public bool HasDay;
        public int DayId;
        public double DayDate;
        public bool Endless;
        public List<string> Rules = new List<string>();
        /// <summary>The day's scripted entrants as the game holds them (see GameReader).</summary>
        public List<string> TravelerIds = new List<string>();
        public int NumMade;
        public int NumProcessed;
        public int Citations;
        public int Detains;
        public string Attack = "";
        public string Confiscation = "";

        public bool HasTraveler;
        public string First = "";
        public string Last = "";
        public string SpecId = "";
        public string Special = "";
        public string Nationality = "";
        /// <summary>The sex the entrant's papers should carry.</summary>
        public bool Male;
        /// <summary>
        /// The sex of the face drawn in the booth, when the game has one. It differs from Male
        /// for the entrants whose passport says one thing while they look like the other.
        /// </summary>
        public bool HasFace;
        public bool FaceMale;
        /// <summary>Which of the bulletin's wanted photos shows this face, or -1.</summary>
        public int CriminalIndex = -1;

        /// <summary>Every fact the game holds for this entrant, visible to the player or not.</summary>
        public Dictionary<string, FactVal> Facts = new Dictionary<string, FactVal>(StringComparer.Ordinal);
        /// <summary>Papers actually handed over or on the desk, e.g. "Passport", "Money5#1".</summary>
        public List<string> Papers = new List<string>();
        /// <summary>
        /// Paper kinds this entrant has put on the desk at any point, including ones since
        /// handed back. Filled in between polls by LineWatch; a lone snapshot has only Papers.
        /// </summary>
        public List<string> Seen = new List<string>();
        /// <summary>Fact paths the audio transcript has printed.</summary>
        public List<string> Transcript = new List<string>();
        /// <summary>Story state the save carries between days: "Game/Ezic" and the like.</summary>
        public Dictionary<string, string> Story = new Dictionary<string, string>(StringComparer.Ordinal);

        public string FullName
        {
            get { return (First + " " + Last).Trim(); }
        }

        /// <summary>Changes when a different person is in the booth.</summary>
        public string TravelerKey
        {
            get { return HasTraveler ? DayId + ":" + NumMade + ":" + First + ":" + Last : ""; }
        }

        public bool HasRule(string rule)
        {
            return Rules.Contains(rule);
        }

        /// <summary>"Money5#1" and "Passport" both name a paper kind; this strips the copy index.</summary>
        public static string PaperKind(string idWithIndex)
        {
            if (idWithIndex == null) return "";
            int end = 0;
            while (end < idWithIndex.Length && Char.IsLetterOrDigit(idWithIndex[end])) end++;
            return idWithIndex.Substring(0, end);
        }

        /// <summary>
        /// True when a paper of this kind is on the desk. Copies of a paper carry an index
        /// after the kind, so anything that follows the kind's name must not be a letter:
        /// "Passport#1" is a passport, "PassportCover" would not be.
        /// </summary>
        public bool HasPaper(string kind)
        {
            foreach (string p in Papers)
            {
                if (p == null || !p.StartsWith(kind, StringComparison.Ordinal)) continue;
                bool same = true;
                for (int i = kind.Length; i < p.Length; i++)
                    if (Char.IsLetter(p[i])) { same = false; break; }
                if (same) return true;
            }
            return false;
        }

        /// <summary>
        /// True when the paper is in front of the inspector. The game holds the values of a
        /// paper the entrant is keeping back until asked (its Visible fact says NO); those are
        /// not on the desk and must not be read.
        /// </summary>
        public bool OnDesk(string kind)
        {
            if (!HasPaper(kind)) return false;
            FactVal visible;
            return !(Facts.TryGetValue(kind + "/Visible", out visible) && visible.Text == "NO");
        }

        /// <summary>On the desk now, or shown earlier and handed back.</summary>
        public bool Held(string kind)
        {
            return OnDesk(kind) || Seen.Contains(kind);
        }

        // ---- JSON ----

        public Dictionary<string, object> ToJson()
        {
            Dictionary<string, object> o = new Dictionary<string, object>();
            o["status"] = Status;
            o["screen"] = Screen;
            if (HasDay)
            {
                Dictionary<string, object> d = new Dictionary<string, object>();
                d["id"] = DayId;
                d["date"] = DayDate;
                d["endless"] = Endless;
                d["rules"] = new List<object>(Rules.ToArray());
                d["travelerIds"] = new List<object>(TravelerIds.ToArray());
                d["numMade"] = NumMade;
                d["numProcessed"] = NumProcessed;
                d["citations"] = Citations;
                d["detains"] = Detains;
                d["attack"] = Attack;
                d["confiscation"] = Confiscation;
                o["day"] = d;
            }
            if (HasTraveler)
            {
                Dictionary<string, object> t = new Dictionary<string, object>();
                t["first"] = First;
                t["last"] = Last;
                t["specId"] = SpecId;
                t["special"] = Special;
                t["nationality"] = Nationality;
                t["male"] = Male;
                if (HasFace) t["looksMale"] = FaceMale;
                t["criminalIndex"] = CriminalIndex;
                o["traveler"] = t;
            }
            Dictionary<string, object> facts = new Dictionary<string, object>();
            List<string> paths = new List<string>(Facts.Keys);
            paths.Sort(StringComparer.Ordinal);
            foreach (string path in paths)
            {
                FactVal v = Facts[path];
                Dictionary<string, object> f = new Dictionary<string, object>();
                f["text"] = v.Text ?? "";
                if (!String.IsNullOrEmpty(v.Shown) && v.Shown != v.Text) f["shown"] = v.Shown;
                if (v.HasDate) f["date"] = v.Date;
                if (v.IsName) { f["first"] = v.First ?? ""; f["last"] = v.Last ?? ""; }
                facts[path] = f;
            }
            o["facts"] = facts;
            o["papers"] = new List<object>(Papers.ToArray());
            if (Seen.Count > 0) o["seen"] = new List<object>(Seen.ToArray());
            o["transcript"] = new List<object>(Transcript.ToArray());
            Dictionary<string, object> story = new Dictionary<string, object>();
            foreach (KeyValuePair<string, string> kv in Story) story[kv.Key] = kv.Value;
            o["story"] = story;
            return o;
        }

        public static Snapshot FromJson(object node)
        {
            Snapshot s = new Snapshot();
            s.Status = Json.Str(node, "status") ?? "day";
            s.Screen = Json.Str(node, "screen") ?? "";
            object d = Json.Get(node, "day");
            if (d != null)
            {
                s.HasDay = true;
                s.DayId = Json.Int(d, "id", 0);
                s.DayDate = Json.Num(d, "date", 0);
                s.Endless = Json.Bool(d, "endless");
                s.Rules = Json.Strings(d, "rules");
                s.TravelerIds = Json.Strings(d, "travelerIds");
                s.NumMade = Json.Int(d, "numMade", 0);
                s.NumProcessed = Json.Int(d, "numProcessed", 0);
                s.Citations = Json.Int(d, "citations", 0);
                s.Detains = Json.Int(d, "detains", 0);
                s.Attack = Json.Str(d, "attack") ?? "";
                s.Confiscation = Json.Str(d, "confiscation") ?? "";
            }
            object t = Json.Get(node, "traveler");
            if (t != null)
            {
                s.HasTraveler = true;
                s.First = Json.Str(t, "first") ?? "";
                s.Last = Json.Str(t, "last") ?? "";
                s.SpecId = Json.Str(t, "specId") ?? "";
                s.Special = Json.Str(t, "special") ?? "";
                s.Nationality = Json.Str(t, "nationality") ?? "";
                s.Male = Json.Bool(t, "male");
                s.HasFace = Json.Get(t, "looksMale") != null;
                s.FaceMale = Json.Bool(t, "looksMale");
                s.CriminalIndex = Json.Int(t, "criminalIndex", -1);
            }
            Dictionary<string, object> facts = Json.Get(node, "facts") as Dictionary<string, object>;
            if (facts != null)
            {
                foreach (KeyValuePair<string, object> kv in facts)
                {
                    FactVal v = new FactVal();
                    if (kv.Value is string) v.Text = (string)kv.Value;
                    else
                    {
                        v.Text = Json.Str(kv.Value, "text") ?? "";
                        v.Shown = Json.Str(kv.Value, "shown");
                        if (Json.Get(kv.Value, "date") is double) { v.HasDate = true; v.Date = Json.Num(kv.Value, "date", 0); }
                        v.First = Json.Str(kv.Value, "first");
                        v.Last = Json.Str(kv.Value, "last");
                    }
                    s.Facts[kv.Key] = v;
                }
            }
            s.Papers = Json.Strings(node, "papers");
            s.Seen = Json.Strings(node, "seen");
            s.Transcript = Json.Strings(node, "transcript");
            Dictionary<string, object> story = Json.Get(node, "story") as Dictionary<string, object>;
            if (story != null)
                foreach (KeyValuePair<string, object> kv in story)
                    s.Story[kv.Key] = kv.Value as string ?? "";
            return s;
        }
    }
}
