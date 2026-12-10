using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Inspector
{
    /// <summary>
    /// The "Glory to Arstotzka" voice (L toggles it). The commentary is rewritten as the
    /// ministry of a watchful state would write it: short declarative sentences, no articles,
    /// duty and loyalty, instruments that are never wrong. Headers, titles,
    /// quoted values and printed values are left as they are. The lines are written for this
    /// app and are not taken from the game.
    /// </summary>
    internal static class Voice
    {
        /// <summary>On when the ministry speaks.</summary>
        public static bool Arstotzka;

        /// <summary>Whole lines the ministry says its own way.</summary>
        private static readonly Dictionary<string, string> Lines = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "Findings appear when someone steps into the booth.", "Booth is empty. Await entrant. Ministry is watching." },
            { "Nothing has been handed over yet.", "Entrant withholds papers. Wait. Patience is loyalty." },
            { "In what is on the desk so far. Faces, and papers not yet handed over, are still yours to check.",
              "Papers are in order. Ministry thanks you. Faces and papers not yet given remain your responsibility." },
            { "Call the next entrant.", "Call next entrant. Arstotzka does not wait." },
            { "Open a day in Papers, Please and this fills in by itself.", "Report for duty. Desk will fill when shift begins." },
            { "Nobody in the booth. Meanwhile, the rulebook:", "Booth is empty. Study rulebook. Rulebook is never wrong:" },
            { "Waiting for papers. Values appear here as each one is handed over.", "Await papers. Every value is recorded. Nothing is forgotten." },
            { "Nothing readable on these papers yet.", "Papers say nothing yet." },
            { "Waiting for a day to start.", "Shift has not begun. Rest is permitted." },
            { "No scripted entrants left in today's line.", "No more persons of interest today. Remain vigilant." },
            { "No scripted entrants in today's line.", "No persons of interest today. Remain vigilant." },
            { "The issuing cities of the entrant's nation appear here.", "Issuing cities of entrant's nation will be shown here." },
            { "The stamp is yours.", "Make correct decision. Do not disappoint." },
            { "Detain; do not stamp.", "Detain. No stamp. State will do the rest." },
            { "Deny.", "Deny entry. Arstotzka is protected." },
            { "Detain.", "Detain entrant. Guards are ready." },
            // The small asides beside the panel titles.
            { "booth empty", "booth is empty" },
            { "every value on the desk, side by side", "everything is recorded, everything is compared" },
            { "the last entrant's papers", "papers of last entrant, kept on record" },
            { "last entrant", "last entrant, on file" },
            { "issuing cities, districts", "approved cities, districts" },
            { "cities, districts", "approved cities, districts" },
            { "SCRIPTED EVENT", "PERSON OF INTEREST" },
            { "SCRIPTED EVENT  /  A WRONG MOVE HERE COSTS YOU", "PERSON OF INTEREST  /  ERROR WILL NOT BE FORGIVEN" },
        };

        /// <summary>Lines already written in the ministry's voice, passed through as they are.</summary>
        private static readonly HashSet<string> Spoken = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>The plain line, or its ministry version when the ministry speaks.</summary>
        public static string Pick(string plain, string ministry)
        {
            if (!Arstotzka || ministry == null) return plain;
            lock (Spoken) Spoken.Add(ministry);
            return ministry;
        }

        /// <summary>Phrases rewritten wherever they occur, before the general rules run.</summary>
        private static readonly string[,] Phrases =
        {
            { "Inspect mode: click ", "Inspection: select " },
            { "The stamp is yours.", "Make correct decision. Do not disappoint." },
            { "Detain; do not stamp.", "Detain. No stamp. State will do the rest." },
            { " to interrogate", " for interrogation" },
            { " not yet stated. No verdict until the entrant answers.", " not yet declared. Entrant will speak. Check for lies. No stamp before answer." },
            { "So far: ", "Recorded so far: " },
            { " grounds to deny", " reasons for denial" },
            { " ground to deny", " reason for denial" },
            { " to detain", " for detention" },
            { "their answer", "entrant's answer" },
            { "Do not stamp the passport: denying a wanted criminal is a citation.",
              "Passport is not stamped. Criminal who is only denied is your failure." },
            { "Do not stamp the passport", "Passport is not stamped" },
            { "Matching fingerprints clear it", "If fingerprints match, entrant is cleared" },
            { "a matching record clears it", "matching record clears entrant" },
            { "Stamp a reason before handing the passport back", "Stamp reason before passport is returned" },
            { "Drop it in the drawer, then stamp the seizure slip.", "Place in drawer. Stamp seizure slip. Passport belongs to State." },
            { "Click ", "Select " },
            { "The papers agree.", "Papers are in order." },
            { " to check by eye.", " to inspect with own eyes. Your eyes serve State." },
            { "If it does not fit the person in the booth, interrogate.", "If it does not match entrant, interrogate. Lies are crime." },
            { "If it does not fit, interrogate.", "If it does not match, interrogate. Lies are crime." },
            { "If you agree, interrogate", "If you see this also, interrogate" },
            { "or it is a citation", "or receive citation. Ministry remembers" },
            { "today's orders say so", "Ministry commands it" },
            { "Entry can still be granted.", "Entry may still be granted." },
            { "The booth is empty now.", "Booth is empty." },
            { "They first said", "Entrant first said" },
            { "they said", "entrant said" },
            { "asked about it,", "when questioned," },
            { "Otherwise deny", "Otherwise, deny" },
            { "otherwise deny", "otherwise, deny" },
            { "is usually contraband", "means contraband, usually" },
            { "Look for anything strapped to", "Search for objects on" },
            { "If something is there", "If object is found" },
            { "the window is short", "window is too small" },
        };

        /// <summary>Patterns rewritten after the phrases: the booth's instruments are never doubted.</summary>
        private static readonly KeyValuePair<Regex, string>[] Patterns =
        {
            new KeyValuePair<Regex, string>(new Regex(@"(the booth reads [0-9.]+(?:kg|cm))\."), "$1 and is always accurate, comrade."),
            new KeyValuePair<Regex, string>(new Regex(@"(, as the [A-Za-z ]+ says)\."), "$1. Correction is noted."),
        };

        private static readonly Regex Article = new Regex(@"(?<![\w'])(the|The|a|A|an|An)\s+(?=[A-Za-z0-9#])", RegexOptions.CultureInvariant);

        /// <summary>The commentary in the voice that is on; as it is otherwise.</summary>
        public static string Say(string text)
        {
            if (!Arstotzka || String.IsNullOrEmpty(text)) return text;
            string fixedLine;
            if (Lines.TryGetValue(text, out fixedLine)) return fixedLine;
            lock (Spoken) if (Spoken.Contains(text)) return text;
            string t = text;
            for (int i = 0; i < Phrases.GetLength(0); i++) t = t.Replace(Phrases[i, 0], Phrases[i, 1]);
            foreach (KeyValuePair<Regex, string> p in Patterns) t = p.Key.Replace(t, p.Value);

            // Rules applied outside quoted values only, so "SLIM FIGURE" stays as printed.
            StringBuilder sb = new StringBuilder();
            string[] parts = t.Split('"');
            for (int i = 0; i < parts.Length; i++)
            {
                if (i > 0) sb.Append('"');
                sb.Append(i % 2 == 1 ? parts[i] : Plain(parts[i]));
            }
            return Capitalise(sb.ToString());
        }

        /// <summary>Articles go; a semicolon or a colon between clauses ends the sentence.</summary>
        private static string Plain(string s)
        {
            s = Article.Replace(s, "");
            s = Regex.Replace(s, @"; (\w)", m => ". " + m.Groups[1].Value.ToUpperInvariant());
            s = Regex.Replace(s, @"(?<=[a-z]): ([a-z])", m => ". " + m.Groups[1].Value.ToUpperInvariant());
            s = Regex.Replace(s, @"(?<=[.!?] )([a-z])", m => m.Groups[1].Value.ToUpperInvariant());
            return s;
        }

        private static string Capitalise(string s)
        {
            if (s.Length == 0 || !Char.IsLower(s[0])) return s;
            return Char.ToUpper(s[0], CultureInfo.InvariantCulture) + s.Substring(1);
        }
    }
}
