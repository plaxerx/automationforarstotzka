using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Inspector
{
    internal enum Severity
    {
        /// <summary>Must be detained: denying is not enough, and the passport is not stamped.</summary>
        Detain,
        /// <summary>Grounds to deny as it stands.</summary>
        Deny,
        /// <summary>Does not add up; interrogate, and the answer decides.</summary>
        Interrogate,
        /// <summary>Something the day's orders require you to do to this entrant.</summary>
        Action,
        /// <summary>A discrepancy that a later paper has explained.</summary>
        Cleared,
        Info
    }

    internal sealed class Flag
    {
        public Severity Severity;
        public string Code;
        public string Title;
        public string Detail;
        public string Advice;
        /// <summary>The fact paths this is about, so the cross-check grid can mark them.</summary>
        public List<string> Paths = new List<string>();
        /// <summary>What to click in the game's inspect mode to raise it with the entrant, or "".</summary>
        public string Inspect = "";

        /// <summary>
        /// A by-eye note that only appears when something really differs (the sex on the
        /// passport, a photo against the record), so it is shown and flashed like a finding,
        /// not tucked away with the routine notes.
        /// </summary>
        public bool Loud
        {
            get { return Severity == Severity.Info && (Code == "SEX" || Code == "FACE"); }
        }

        public Flag(Severity severity, string code, string title, string detail, string advice, params string[] paths)
        {
            Severity = severity;
            Code = code;
            Title = title;
            Detail = detail ?? "";
            Advice = advice ?? "";
            Paths.AddRange(paths);
        }
    }

    /// <summary>What the rules made of one snapshot.</summary>
    internal sealed class Report
    {
        public List<Flag> Flags = new List<Flag>();
        /// <summary>The entrant's own papers that are on the desk, in a fixed order.</summary>
        public List<string> Docs = new List<string>();
        /// <summary>Only the facts an inspector could read right now.</summary>
        public Dictionary<string, FactVal> Visible = new Dictionary<string, FactVal>(StringComparer.Ordinal);
        /// <summary>visit, transit, work, immigrate, diplomat, asylum, native, or empty.</summary>
        public string Purpose = "";
        public bool Foreigner;
        public string Nation = "";
        /// <summary>True until the entrant has handed something over.</summary>
        public bool Waiting;
        /// <summary>
        /// Answers the entrant is still to give ("purpose", "length of stay"). Until they are in
        /// the transcript the verdict is held: the answer can still disagree with the permit.
        /// </summary>
        public List<string> Unsaid = new List<string>();

        public int Count(Severity severity)
        {
            int n = 0;
            foreach (Flag f in Flags) if (f.Severity == severity) n++;
            return n;
        }

        public int Problems
        {
            get { return Count(Severity.Detain) + Count(Severity.Deny) + Count(Severity.Interrogate); }
        }

        public bool Marks(string path)
        {
            foreach (Flag f in Flags)
                if ((f.Severity == Severity.Detain || f.Severity == Severity.Deny || f.Severity == Severity.Interrogate) && f.Paths.Contains(path)) return true;
            return false;
        }

        public bool MarksCleared(string path)
        {
            foreach (Flag f in Flags)
                if (f.Severity == Severity.Cleared && f.Paths.Contains(path)) return true;
            return false;
        }
    }

    /// <summary>The fixed facts of the world, as printed in the rulebook.</summary>
    internal static class World
    {
        public static readonly string[] Nations = { "Antegria", "Arstotzka", "Impor", "Kolechia", "Obristan", "Republia", "UnitedFed" };

        public static readonly Dictionary<string, string[]> Cities = new Dictionary<string, string[]>
        {
            { "Antegria", new[] { "St. Marmero", "Glorian", "Outer Grouse" } },
            { "Arstotzka", new[] { "Orvech Vonor", "East Grestin", "Paradizna" } },
            { "Impor", new[] { "Enkyo", "Haihan", "Tsunkeido" } },
            { "Kolechia", new[] { "Yurko City", "Vedor", "West Grestin" } },
            { "Obristan", new[] { "Skal", "Lorndaz", "Mergerous" } },
            { "Republia", new[] { "True Glorian", "Lesrenadi", "Bostan" } },
            { "UnitedFed", new[] { "Great Rapid", "Shingleton", "Korista City" } },
        };

        public static readonly string[] Districts = { "Altan", "Vescillo", "Burnton", "Octovalis", "Gennistora", "Lendiforma", "Wozenfield", "Fardesto" };

        /// <summary>The entrant's own documents, in the order the grid shows them.</summary>
        public static readonly string[] EntrantDocs =
        {
            "Passport", "SecondPassport", "IdCard", "EntryTicket", "EntryPermit", "AccessPermit", "WorkPermit",
            "IdSupplement", "DiplomaticAuth", "AsylumGrant", "VaccineCert", "PressPass", "Pezpert",
            "IdentityRecord", "Fingerprints", "Photo"
        };

        /// <summary>The paper's name inside a sentence: lower case, but ID stays ID.</summary>
        public static string PaperWord(string kind)
        {
            return PaperName(kind).ToLowerInvariant().Replace("id ", "ID ");
        }

        public static string PaperName(string kind)
        {
            switch (kind)
            {
                case "Passport": return "Passport";
                case "SecondPassport": return "2nd passport";
                case "IdCard": return "ID card";
                case "EntryTicket": return "Entry ticket";
                case "EntryPermit": return "Entry permit";
                case "AccessPermit": return "Access permit";
                case "WorkPermit": return "Work pass";
                case "IdSupplement": return "ID supplement";
                case "DiplomaticAuth": return "Diplomatic auth";
                case "AsylumGrant": return "Asylum grant";
                case "VaccineCert": return "Vaccine cert";
                case "IdentityRecord": return "Identity record";
                case "Fingerprints": return "Fingerprints";
                case "Photo": return "Body scan";
                case "PressPass": return "Press pass";
                case "Pezpert": return "\"Passport\"";
                case "Booth": return "Booth";
                case "Speech": return "Said";
                default: return kind;
            }
        }

        public static string NationName(string nation)
        {
            return nation == "UnitedFed" ? "United Federation" : nation;
        }

        public static string RuleNation(string rule)
        {
            switch (rule)
            {
                case "RuleNoAntegria": return "Antegria";
                case "RuleNoKolechia": return "Kolechia";
                case "RuleNoObristan": return "Obristan";
                case "RuleNoImpor": return "Impor";
                case "RuleNoUnitedFed": return "UnitedFed";
                default: return null;
            }
        }

        /// <summary>Durations as the game counts them, in months. FOREVER is 0.</summary>
        public static bool DurationMonths(string text, out double months)
        {
            months = 0;
            if (text == null) return false;
            string t = text.Trim().ToUpperInvariant();
            switch (t)
            {
                case "2 DAYS": months = 0.07; return true;
                case "14 DAYS": months = 0.5; return true;
                case "1 MONTH": months = 1; return true;
                case "2 MONTHS": months = 2; return true;
                case "3 MONTHS": months = 3; return true;
                case "6 MONTHS": months = 6; return true;
                case "1 YEAR": months = 12; return true;
                case "FOREVER": months = 0; return true;
            }
            return Double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out months);
        }

        /// <summary>A length of stay in words, whether it was printed or held as a count of months.</summary>
        public static string DurationText(string text)
        {
            double months;
            if (text == null || !Double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out months)) return text ?? "";
            if (months == 0) return "forever";
            if (Math.Abs(months - 0.07) < 0.001) return "2 days";
            if (Math.Abs(months - 0.5) < 0.001) return "14 days";
            if (months == 12) return "1 year";
            return months.ToString("0.##", CultureInfo.InvariantCulture) + (months == 1 ? " month" : " months");
        }

        /// <summary>The first story day is 23 November 1982.</summary>
        public static DateTime DateOfDay(int dayId)
        {
            return new DateTime(1982, 11, 22).AddDays(Math.Max(1, dayId));
        }

        /// <summary>
        /// The game keeps every date as a Julian day with a stray time of day attached
        /// (2445324.5 is 21 December 1982). Two dates are the same day when this agrees.
        /// </summary>
        public static long DayNumber(double julian)
        {
            return (long)Math.Floor(julian + 0.5);
        }

        public static DateTime CivilDate(double julian)
        {
            return new DateTime(1858, 11, 17).AddDays(DayNumber(julian) - 2400001);
        }
    }

    /// <summary>
    /// The inspector's cross-check, done the way the rulebook says to: every value on every
    /// paper on the desk compared with the others, with the booth's own readings, with what the
    /// entrant said, and with the day's orders.
    ///
    /// It works only from what is in front of the player. A paper the entrant has not handed
    /// over contributes nothing, and the game's internal answer (which facts it made wrong) is
    /// never read. So the output is a list of discrepancies to interrogate, not a verdict:
    /// some of them clear up - a different name that turns out to be a recorded alias, a wrong
    /// weight that a body scan explains - and the list updates when the clearing paper lands.
    ///
    /// Field names, value formats and date units here were checked against entrants recorded
    /// from the running game (story days 21 and 29). What those days did not produce - a forged
    /// seal, a diplomat, a fingerprint slip, a body scan - is written from the rulebook and is
    /// marked "unverified" where it is checked.
    /// </summary>
    internal static class Rules
    {
        public static Report Evaluate(Snapshot s)
        {
            Report r = new Report();
            if (!s.HasTraveler) { r.Waiting = true; return r; }

            foreach (string doc in World.EntrantDocs)
                if (s.Held(doc)) r.Docs.Add(doc);
            bool anyDoc = r.Docs.Count > 0;
            r.Waiting = !anyDoc;

            foreach (KeyValuePair<string, FactVal> f in s.Facts)
            {
                string root = Root(f.Key);
                string field = Field(f.Key);
                if (field == "Exists" || field == "Visible") continue;
                bool visible;
                switch (root)
                {
                    case "Traveler": visible = false; break;
                    case "Booth": case "Bulletin": case "Rules": visible = true; break;
                    // Said aloud only once the transcript has printed the line.
                    case "Speech": visible = s.Transcript.Contains(f.Key); break;
                    default: visible = s.Held(root); break;
                }
                if (visible) r.Visible[f.Key] = f.Value;
            }

            // The passport's cover is the entrant's nation; no error ever forges it.
            if (s.Held("Passport") || s.Held("SecondPassport")) r.Nation = MatchNation(s.Nationality ?? "");
            else
            {
                foreach (string doc in new[] { "AccessPermit", "DiplomaticAuth", "AsylumGrant" })
                {
                    string n = Text(r, doc + "/Nation");
                    if (n.Length > 0) { r.Nation = MatchNation(n); break; }
                }
                if (r.Nation.Length == 0 && s.Held("IdCard")) r.Nation = "Arstotzka";
            }
            r.Foreigner = r.Nation.Length > 0 && r.Nation != "Arstotzka";
            r.Purpose = Purpose(s, r);

            if (!anyDoc) return r;

            Bans(s, r);
            Required(s, r);
            Names(s, r);
            Same(r, "IdNumber", "ID number", "IDNUMBER", "Deny: a mistyped number is a forged paper.", Severity.Deny);
            Same(r, "BirthDate", "Date of birth", "BIRTHDATE", "Deny.", Severity.Deny);
            Nation(s, r);
            Measure(s, r, "Height", "cm", 2.0, "Interrogate, then fingerprint: a matching record clears it.");
            Measure(s, r, "Weight", "kg", 1.0, s.HasRule("RuleNoContraband")
                ? "Interrogate, then search: extra weight is usually contraband. If the scan shows it, detain; do not stamp."
                : "Interrogate, then search: extra weight is usually contraband.");
            Appearance(s, r);
            Dates(s, r);
            Seals(r);
            Places(s, r);
            Diplomat(r);
            Statements(s, r);
            Vaccine(s, r);
            Prints(r);
            Orders(s, r);
            ByEye(s, r);
            Unsaid(s, r);
            foreach (Flag f in r.Flags)
                if (f.Inspect.Length == 0) f.Inspect = Inspect.For(f);
            return r;
        }

        // ---- the checks ----

        private static void Bans(Snapshot s, Report r)
        {
            if (r.Nation.Length == 0) return;
            if (s.HasRule("RuleArstotzkaOnly") && r.Foreigner)
                r.Flags.Add(new Flag(Severity.Deny, "BAN-FOREIGN", "Arstotzkan citizens only",
                    World.NationName(r.Nation) + " passport. Today's orders admit citizens only.", "Deny.", "Passport"));
            foreach (string rule in s.Rules)
            {
                string banned = World.RuleNation(rule);
                if (banned != null && banned == r.Nation)
                    r.Flags.Add(new Flag(Severity.Deny, "BAN-NATION", "No entry from " + World.NationName(banned),
                        "Today's orders deny every entrant from " + World.NationName(banned) + ".", "Deny.", "Passport"));
            }
            if (s.HasRule("RuleSearchKolechia") && r.Nation == "Kolechia" && !s.Held("Photo"))
                r.Flags.Add(new Flag(Severity.Action, "SEARCH-KOLECHIA", "Search this Kolechian",
                    "All Kolechians must be searched before approval.", "Highlight the passport and the search rule, interrogate, then scan."));
        }

        private static void Required(Snapshot s, Report r)
        {
            bool diplomat = r.Purpose == "diplomat";
            bool asylum = r.Purpose == "asylum";
            // Everyone needs a passport, whatever today's rule list says, and a slip on the desk
            // does not stand in for one (slips are for denials). A passport you confiscated was
            // still seen, so it is not reported missing once it is in the drawer.
            if (!s.Held("Passport"))
            {
                string detail = s.Held("Pezpert") ? "The paper offered is not a passport of any real country." : "Everyone needs a passport. None has been handed over.";
                Missing(r, "Passport", detail);
            }
            if (r.Nation.Length == 0) return;

            if (!r.Foreigner)
            {
                if (s.HasRule("RuleNeedIdCard") && !s.Held("IdCard")) Missing(r, "IdCard", "Citizens must show an ID card.");
            }
            else
            {
                bool permitRule = s.HasRule("RuleNeedEntryPermit");
                bool accessRule = s.HasRule("RuleNeedAccessPermit");
                if (!diplomat && !asylum)
                {
                    if (s.HasRule("RuleNeedEntryTicket") && !permitRule && !accessRule && !s.Held("EntryTicket"))
                        Missing(r, "EntryTicket", "Foreigners need an entry ticket.");
                    // The access permit, once required, stands in for the entry permit and the supplement.
                    if (permitRule && !accessRule && !s.Held("EntryPermit"))
                        Missing(r, "EntryPermit", s.Held("EntryTicket") ? "An entry ticket is no longer enough." : "Foreigners need an entry permit.");
                    if (s.HasRule("RuleNeedIdSupplement") && !accessRule && !s.Held("IdSupplement"))
                        Missing(r, "IdSupplement", "Foreigners need an identity supplement.");
                    if (accessRule && !s.Held("AccessPermit"))
                        Missing(r, "AccessPermit", s.Held("EntryPermit") ? "The entry permit has been replaced by the access permit." : "Foreigners need an access permit.");
                    if (s.HasRule("RuleNeedWorkPermit") && r.Purpose == "work" && !s.Held("WorkPermit"))
                        Missing(r, "WorkPermit", "Entering to work needs a work pass.");
                }
                if (diplomat && s.HasRule("RuleNeedDiplomaticAuth") && !s.Held("DiplomaticAuth"))
                    Missing(r, "DiplomaticAuth", "Diplomats need a diplomatic authorization.");
                if (asylum && s.HasRule("RuleNeedAsylumGrant") && !s.Held("AsylumGrant"))
                    Missing(r, "AsylumGrant", "Asylum seekers need a grant of asylum.");
            }
            if (s.HasRule("RuleNeedVaccineCert") && !s.Held("VaccineCert"))
                Missing(r, "VaccineCert", "Every entrant needs a certificate of vaccination.");
        }

        private static void Missing(Report r, string doc, string detail)
        {
            r.Flags.Add(new Flag(Severity.Deny, "MISSING-" + doc, "Missing: " + World.PaperName(doc), detail,
                "Interrogate against the rule. If they have it, they hand it over; if not, deny.", doc));
        }

        private static void Names(Snapshot s, Report r)
        {
            List<KeyValuePair<string, string>> names = new List<KeyValuePair<string, string>>();
            foreach (string doc in r.Docs)
            {
                if (doc == "IdentityRecord") continue;
                FactVal v;
                if (r.Visible.TryGetValue(doc + "/Name", out v))
                {
                    string key = NameKey(v);
                    if (key.Length > 0) names.Add(new KeyValuePair<string, string>(doc + "/Name", key));
                }
            }
            if (names.Count < 2) return;

            string reference = Majority(names);
            List<string> odd = new List<string>();
            foreach (KeyValuePair<string, string> n in names)
                if (n.Value != reference) odd.Add(n.Key);
            if (odd.Count == 0) return;

            // After fingerprinting, the identity record lists the names this person has used.
            List<string> known = new List<string>();
            bool haveRecord = s.Held("IdentityRecord");
            if (haveRecord)
            {
                FactVal rec;
                if (r.Visible.TryGetValue("IdentityRecord/Name", out rec)) known.Add(NameKey(rec));
                if (r.Visible.TryGetValue("IdentityRecord/Alias", out rec))
                    foreach (string alias in SplitList(rec.Text)) known.Add(NameKey(alias));
            }

            foreach (string path in odd)
            {
                string doc = Root(path);
                string shown = r.Visible[path].Display.Replace("\n", " ");
                string against = Root(FirstWith(names, reference));
                string other = r.Visible[FirstWith(names, reference)].Display.Replace("\n", " ");
                string detail = World.PaperName(doc) + " says \"" + shown + "\"; " + World.PaperWord(against) + " says \"" + other + "\".";
                string oddKey = NameKey(r.Visible[path]);
                if (haveRecord && known.Contains(oddKey) && known.Contains(reference))
                    r.Flags.Add(new Flag(Severity.Cleared, "NAME", "Name difference explained: a recorded alias", detail + " Both names are on the identity record.", "This difference alone is no longer grounds to deny. Other findings still stand.", path));
                else if (haveRecord)
                    r.Flags.Add(new Flag(Severity.Deny, "NAME", "Name does not match record", detail + " The identity record does not list it.", "Deny, or detain if the button is lit.", path, "IdentityRecord/Alias"));
                else
                    r.Flags.Add(new Flag(Severity.Interrogate, "NAME", "Name mismatch", detail, "Interrogate, then fingerprint: a listed alias clears it.", path, FirstWith(names, reference)));
            }
        }

        /// <summary>Flags any document whose field disagrees with the same field elsewhere.</summary>
        private static void Same(Report r, string field, string label, string code, string advice, Severity severity)
        {
            List<KeyValuePair<string, string>> values = new List<KeyValuePair<string, string>>();
            foreach (string doc in r.Docs)
            {
                FactVal v;
                if (!r.Visible.TryGetValue(doc + "/" + field, out v)) continue;
                string key = v.HasDate ? "d" + World.DayNumber(v.Date).ToString(CultureInfo.InvariantCulture) : Squash(v.Text);
                if (key.Length > 0) values.Add(new KeyValuePair<string, string>(doc + "/" + field, key));
            }
            if (values.Count < 2) return;
            string reference = Majority(values);
            foreach (KeyValuePair<string, string> v in values)
            {
                if (v.Value == reference) continue;
                string against = FirstWith(values, reference);
                r.Flags.Add(new Flag(severity, code, label + " mismatch",
                    World.PaperName(Root(v.Key)) + " has " + r.Visible[v.Key].Display + "; " + World.PaperWord(Root(against)) + " has " + r.Visible[against].Display + ".",
                    advice, v.Key, against));
            }
        }

        private static void Nation(Snapshot s, Report r)
        {
            if (!s.Held("Passport") || r.Nation.Length == 0) return;
            foreach (string doc in r.Docs)
            {
                string n = Text(r, doc + "/Nation");
                if (n.Length == 0) continue;
                if (MatchNation(n) != r.Nation)
                    r.Flags.Add(new Flag(Severity.Deny, "NATION", "Nation mismatch",
                        World.PaperName(doc) + " is made out for " + n + "; the passport is " + World.NationName(r.Nation) + ".", "Deny.", doc + "/Nation", "Passport"));
            }
        }

        private static void Measure(Snapshot s, Report r, string field, string unit, double tolerance, string advice)
        {
            double booth;
            bool haveBooth = Number(Text(r, "Booth/" + field), out booth);
            if (haveBooth && field == "Height" && booth < 3) booth *= 100;

            List<KeyValuePair<string, double>> values = new List<KeyValuePair<string, double>>();
            foreach (string doc in r.Docs)
            {
                double v;
                if (!Number(Text(r, doc + "/" + field), out v)) continue;
                if (field == "Height" && v < 3) v *= 100;
                values.Add(new KeyValuePair<string, double>(doc + "/" + field, v));
            }
            if (values.Count == 0) return;

            bool explained = field == "Weight" ? s.Held("Photo") : s.Held("IdentityRecord");
            foreach (KeyValuePair<string, double> v in values)
            {
                double reference = haveBooth ? booth : values[0].Value;
                if (Math.Abs(v.Value - reference) <= tolerance) continue;
                string against = haveBooth ? "the booth reads " + Trim(reference) + unit : World.PaperWord(Root(values[0].Key)) + " has " + Trim(reference) + unit;
                string detail = World.PaperName(Root(v.Key)) + " has " + Trim(v.Value) + unit + "; " + against + ".";
                if (explained)
                    r.Flags.Add(new Flag(Severity.Info, field.ToUpperInvariant(), field + " mismatch - check the " + (field == "Weight" ? "scan" : "record"),
                        detail, field == "Weight" ? "Contraband on the scan: detain. A clean scan clears it." : "Matching fingerprints clear it; otherwise deny.", v.Key));
                else
                    r.Flags.Add(new Flag(Severity.Interrogate, field.ToUpperInvariant(), field + " mismatch", detail, advice, v.Key, "Booth/" + field));
            }
        }

        /// <summary>
        /// The three checks an inspector makes by looking. The game keeps no picture to compare,
        /// only the outcome: a photo fact reads VALID when it shows the person in the booth and
        /// holds some other face when it does not, and the entrant carries the number of the
        /// wanted photo they appear on. Those are what is read here.
        /// </summary>
        private static void Appearance(Snapshot s, Report r)
        {
            foreach (string doc in new[] { "Passport", "IdCard", "AsylumGrant", "PressPass" })
            {
                string photo = Text(r, doc + "/Face");
                if (photo.Length == 0 || photo.ToUpperInvariant() == "VALID") continue;
                if (s.Held("IdentityRecord"))
                    r.Flags.Add(new Flag(Severity.Info, "FACE", "Photo differs - check the record", World.PaperName(doc) + " photo is not the face in the booth.",
                        "Matching fingerprints clear it; otherwise deny.", doc + "/Face"));
                else
                    r.Flags.Add(new Flag(Severity.Interrogate, "FACE", "Photo does not match", World.PaperName(doc) + " photo is not the face in the booth.",
                        "Interrogate, then fingerprint: a matching record clears it.", doc + "/Face", "Booth/Face"));
            }

            // The face the game draws is made as male or female, and that is what the booth
            // shows. A passport that says otherwise is a discrepancy to raise with the entrant;
            // the body scan, if it is on the desk, settles it.
            string sex = Text(r, "Passport/Gender").ToUpperInvariant();
            string seen = s.FaceMale ? "M" : "F";
            if (s.HasFace && (sex == "M" || sex == "F") && sex != seen)
            {
                string looks = s.FaceMale ? "male" : "female";
                if (s.Held("Photo"))
                    r.Flags.Add(new Flag(Severity.Interrogate, "SEX", "Sex differs - check the scan",
                        "Passport says " + sex + "; the entrant's face is " + looks + ".",
                        "Interrogate. If the scan contradicts the passport, deny.", "Passport/Gender"));
                else
                    r.Flags.Add(new Flag(Severity.Interrogate, "SEX", "Sex does not match face",
                        "Passport says " + sex + "; the entrant's face is " + looks + ".",
                        "Interrogate, then search: the scan settles it. If it contradicts the passport, deny.", "Passport/Gender", "Booth/Face"));
            }

            if (s.CriminalIndex >= 0)
                r.Flags.Add(new Flag(Severity.Detain, "WANTED", "Wanted criminal",
                    "The face is wanted photo " + (s.CriminalIndex + 1) + " in today's bulletin.", "Detain. Do not stamp the passport: denying a wanted criminal is a citation.",
                    "Bulletin/Criminal" + s.CriminalIndex, "Booth/Face"));
        }

        private static void Dates(Snapshot s, Report r)
        {
            long today;
            if (!Today(s, r, out today)) return;

            if (s.HasRule("RuleNeedCurrentDocs") || s.DayId >= 2 || s.Endless)
            {
                foreach (string doc in r.Docs)
                {
                    FactVal v;
                    if (!r.Visible.TryGetValue(doc + "/ExpirationDate", out v) || !v.HasDate) continue;
                    if (World.DayNumber(v.Date) < today)
                        r.Flags.Add(new Flag(Severity.Deny, "EXPIRED", World.PaperName(doc) + " expired",
                            "Expired " + v.Display + ".", "Deny.", doc + "/ExpirationDate", "Bulletin/NowDate"));
                }
            }

            FactVal use;
            if (r.Visible.TryGetValue("EntryTicket/UseDate", out use) && use.HasDate && World.DayNumber(use.Date) != today)
                r.Flags.Add(new Flag(Severity.Deny, "TICKET-DATE", "Entry ticket for another day",
                    "The ticket is valid on " + use.Display + " only.", "Deny.", "EntryTicket/UseDate", "Bulletin/NowDate"));

            FactVal end;
            if (r.Visible.TryGetValue("WorkPermit/WorkEndDate", out end) && end.HasDate)
            {
                if (World.DayNumber(end.Date) < today)
                    r.Flags.Add(new Flag(Severity.Deny, "WORK-END", "Work pass expired", "Work ended " + end.Display + ".", "Deny.", "WorkPermit/WorkEndDate"));
                else
                {
                    // The pass has to cover the stay the permit grants. Unverified: the game's
                    // own arithmetic for the end of a stay was not seen, so months are 30 days.
                    foreach (string permit in new[] { "EntryPermit", "AccessPermit" })
                    {
                        double months;
                        if (!World.DurationMonths(Text(r, permit + "/Duration"), out months) || months <= 0) continue;
                        long stayEnds = today + (long)Math.Round(months * 30);
                        if (World.DayNumber(end.Date) < stayEnds)
                            r.Flags.Add(new Flag(Severity.Deny, "WORK-END", "Work pass ends before the stay",
                                "Work ends " + end.Display + " but the permit grants " + r.Visible[permit + "/Duration"].Display + ".", "Deny.",
                                "WorkPermit/WorkEndDate", permit + "/Duration"));
                    }
                }
            }
        }

        private static void Seals(Report r)
        {
            Seal(r, "EntryPermit", "MinistryOfAdmission");
            Seal(r, "AccessPermit", "MinistryOfAdmission");
            Seal(r, "AsylumGrant", "MinistryOfAdmission");
            Seal(r, "WorkPermit", "MinistryOfLabor");
            Seal(r, "DiplomaticAuth", "DiplomaticAuth");
        }

        /// <summary>
        /// A seal fact reads VALID when the seal is one of the genuine designs, INVALID when it is
        /// forged and NONE when the paper carries none. Those are the three values the game's own
        /// code writes; only VALID was seen while recording.
        /// </summary>
        private static void Seal(Report r, string doc, string emblem)
        {
            string prefix = doc + "/Emblem/";
            foreach (KeyValuePair<string, FactVal> f in r.Visible)
            {
                if (!f.Key.StartsWith(prefix, StringComparison.Ordinal)) continue;
                string text = (f.Value.Text ?? "").Trim().ToUpperInvariant();
                if (text == "VALID") continue;
                if (text.Length == 0 || text == "NONE")
                    r.Flags.Add(new Flag(Severity.Deny, "SEAL", World.PaperName(doc) + " has no seal", "The document must carry a ministry seal.", "Forgery: interrogate, detain.", f.Key));
                else
                    r.Flags.Add(new Flag(Severity.Deny, "SEAL", World.PaperName(doc) + " seal is forged", "The seal is not one of the genuine designs in the rulebook.", "Forgery: interrogate, detain.", f.Key));
            }
        }

        private static void Places(Snapshot s, Report r)
        {
            string city = Text(r, "Passport/IssuingCity");
            if (city.Length > 0 && r.Nation.Length > 0 && World.Cities.ContainsKey(r.Nation))
            {
                bool ok = false;
                foreach (string c in World.Cities[r.Nation]) if (Squash(c) == Squash(city)) ok = true;
                if (!ok)
                    r.Flags.Add(new Flag(Severity.Deny, "CITY", "Issuing city is not in " + World.NationName(r.Nation),
                        "\"" + city + "\" - genuine: " + String.Join(", ", World.Cities[r.Nation]) + ".", "Interrogate, detain if offered, else deny.", "Passport/IssuingCity"));
            }

            string district = Text(r, "IdCard/District");
            if (district.Length > 0)
            {
                bool ok = false;
                foreach (string d in World.Districts) if (Squash(district).StartsWith(Squash(d), StringComparison.Ordinal)) ok = true;
                if (!ok)
                    r.Flags.Add(new Flag(Severity.Deny, "DISTRICT", "No such district", "\"" + district + "\" is not an Arstotzkan district.", "Deny.", "IdCard/District"));
            }
        }

        private static void Diplomat(Report r)
        {
            FactVal v;
            if (!r.Visible.TryGetValue("DiplomaticAuth/AccessNations", out v)) return;
            if ((v.Text ?? "").IndexOf("Arstotzka", StringComparison.OrdinalIgnoreCase) < 0)
                r.Flags.Add(new Flag(Severity.Deny, "DIPLO-ACCESS", "No diplomatic access to Arstotzka",
                    "Authorized for: " + v.Display.Replace("\n", ", ") + ".", "Deny.", "DiplomaticAuth/AccessNations"));
        }

        /// <summary>
        /// The answers still to come. The game sets up what an entrant will say when they step in,
        /// and prints each answer a moment later; only whether an answer is coming is read here,
        /// never what it is. Citizens are not asked (purpose "native"), and nobody is asked a
        /// length of stay they do not have (asylum, citizens: 0). Once the passport is stamped
        /// the verdict has been given, so nothing is held.
        /// </summary>
        private static void Unsaid(Snapshot s, Report r)
        {
            foreach (Flag f in r.Flags) if (f.Code == "STAMPED") return;
            FactVal v;
            if (s.Facts.TryGetValue("Speech/Purpose", out v) && !String.IsNullOrEmpty(v.Text)
                && !v.Text.Equals("native", StringComparison.OrdinalIgnoreCase) && !s.Transcript.Contains("Speech/Purpose"))
                r.Unsaid.Add("purpose");
            double months;
            // Diplomats are not asked how long they stay; their other papers decide it. That holds
            // from the moment they say they are one, before the authorization is handed over.
            bool diplomat = r.Purpose == "diplomat" || Text(r, "Speech/Purpose").ToLowerInvariant().Contains("diplomat");
            if (s.Facts.TryGetValue("Speech/Duration", out v) && World.DurationMonths(v.Text ?? "", out months) && months > 0
                && !diplomat && !s.Transcript.Contains("Speech/Duration"))
                r.Unsaid.Add("length of stay");
        }

        private static void Statements(Snapshot s, Report r)
        {
            string saidPurpose = Text(r, "Speech/Purpose").ToLowerInvariant();
            double saidStay;
            bool haveStay = World.DurationMonths(Text(r, "Speech/Duration"), out saidStay);
            // Asked about it in inspect mode, the entrant gives the stay again in a later line;
            // the game keeps the first answer as the fact, so the latest line is the one that counts.
            double firstStay = saidStay, corrected;
            if (haveStay && LatestStay(s, out corrected) && Math.Abs(corrected - saidStay) > 0.001)
            {
                saidStay = corrected;
                FactVal now = new FactVal();
                now.Text = corrected.ToString(CultureInfo.InvariantCulture);
                now.Shown = World.DurationText(now.Text).ToUpperInvariant();
                r.Visible["Speech/Duration"] = now;
            }
            foreach (string permit in new[] { "EntryPermit", "AccessPermit" })
            {
                string purpose = Text(r, permit + "/Purpose").ToLowerInvariant();
                if (IsPurpose(saidPurpose) && IsPurpose(purpose) && Squash(saidPurpose) != Squash(purpose))
                    r.Flags.Add(new Flag(Severity.Interrogate, "SAID-PURPOSE", "Stated purpose differs",
                        "Said \"" + saidPurpose + "\"; the " + World.PaperWord(permit) + " says " + purpose + ".",
                        "Interrogate: the transcript line against the permit.", "Speech/Purpose", permit + "/Purpose"));
                double stay;
                if (haveStay && saidStay != firstStay && World.DurationMonths(Text(r, permit + "/Duration"), out stay)
                    && Math.Abs(stay - saidStay) <= 0.001 && Math.Abs(stay - firstStay) > 0.001)
                    r.Flags.Add(new Flag(Severity.Cleared, "SAID-STAY", "Stated stay corrected",
                        "They first said " + World.DurationText(firstStay.ToString(CultureInfo.InvariantCulture)) + "; asked about it, " + World.DurationText(saidStay.ToString(CultureInfo.InvariantCulture)) + ", as the " + World.PaperWord(permit) + " says.",
                        "", "Speech/Duration", permit + "/Duration"));
                else if (haveStay && World.DurationMonths(Text(r, permit + "/Duration"), out stay) && Math.Abs(stay - saidStay) > 0.001)
                    r.Flags.Add(new Flag(Severity.Interrogate, "SAID-STAY", "Stated length of stay differs",
                        "The " + World.PaperWord(permit) + " grants " + r.Visible[permit + "/Duration"].Display + "; they said " + World.DurationText(Text(r, "Speech/Duration")) + ".",
                        "Interrogate: the transcript line against the permit.", "Speech/Duration", permit + "/Duration"));
            }
        }

        /// <summary>
        /// The last length of stay the entrant said, from the transcript's own lines, counting
        /// only from the line the game filed as the stated stay. False if none is in words.
        /// </summary>
        private static bool LatestStay(Snapshot s, out double months)
        {
            months = 0;
            int from = s.Transcript.IndexOf("Speech/Duration");
            if (from < 0) return false;
            bool found = false;
            for (int i = from; i < s.Transcript.Count; i++)
            {
                FactVal line;
                if (!s.Facts.TryGetValue("Transcript/Speech" + i.ToString(CultureInfo.InvariantCulture), out line) || line.Text == null) continue;
                if (line.Text.StartsWith("@", StringComparison.Ordinal)) continue;   // the inspector's own line
                double m;
                if (StayIn(line.Text, out m)) { months = m; found = true; }
            }
            return found;
        }

        private static readonly System.Text.RegularExpressions.Regex StayWords = new System.Text.RegularExpressions.Regex(
            @"\bhalf\s+(?:an?\s+)?(?<unit>year|month)\b|\b(?<count>\d+|a|an|one|two|three|four|six|eight|twelve|fourteen)\s+(?<unit>day|days|week|weeks|month|months|year|years)(?<half>\s+and\s+a\s+half)?\b|\bforever\b",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        /// <summary>The last length of stay said in a line of speech, in months as the permits hold it.</summary>
        public static bool StayIn(string text, out double months)
        {
            months = 0;
            System.Text.RegularExpressions.Match last = null;
            foreach (System.Text.RegularExpressions.Match m in StayWords.Matches(text ?? "")) last = m;
            if (last == null) return false;
            if (last.Value.ToLowerInvariant() == "forever") { months = 0; return true; }
            string count = last.Groups["count"].Value.ToLowerInvariant();
            double n;
            // "half a year", "a year and a half"
            if (!last.Groups["count"].Success) count = "half";
            switch (count)
            {
                case "half": n = 0.5; break;
                case "a": case "an": case "one": n = 1; break;
                case "two": n = 2; break;
                case "three": n = 3; break;
                case "four": n = 4; break;
                case "six": n = 6; break;
                case "eight": n = 8; break;
                case "twelve": n = 12; break;
                case "fourteen": n = 14; break;
                default: n = Double.Parse(count, CultureInfo.InvariantCulture); break;
            }
            if (last.Groups["half"].Success) n += 0.5;
            string unit = last.Groups["unit"].Value.ToLowerInvariant().TrimEnd('s');
            double days = unit == "day" ? n : 0;
            if (unit == "month") months = n;
            else if (unit == "year") months = 12 * n;
            // The game counts a month as four weeks: 2 weeks is the permit's 14 days (half a
            // month), 8 weeks is 2 months, 52 weeks is a year.
            else if (unit == "week") months = Math.Abs(n - 52) < 0.01 ? 12 : Math.Round(n / 4.0, 2);
            else if (Math.Abs(days - 2) < 0.01) months = 0.07;
            else if (Math.Abs(days - 14) < 0.01) months = 0.5;
            else months = Math.Round(days / 30.0, 2);
            return true;
        }

        /// <summary>Only the purposes the rulebook knows are compared, never free text.</summary>
        private static bool IsPurpose(string text)
        {
            switch (Squash(text))
            {
                case "VISIT": case "TRANSIT": case "WORK": case "IMMIGRATE": case "DIPLOMAT": case "ASYLUM": return true;
                default: return false;
            }
        }

        private static void Vaccine(Snapshot s, Report r)
        {
            FactVal drugs;
            if (!r.Visible.TryGetValue("VaccineCert/VaccineDrugs", out drugs)) return;
            List<string> names = SplitList(drugs.Text);
            int polio = -1;
            for (int i = 0; i < names.Count; i++)
                if (names[i].Trim().ToUpperInvariant() == "POLIO") polio = i;
            if (polio < 0 && (drugs.Text ?? "").IndexOf("POLIO", StringComparison.OrdinalIgnoreCase) >= 0) return;
            if (polio < 0)
            {
                r.Flags.Add(new Flag(Severity.Deny, "VACCINE", "No polio vaccine", "The certificate lists: " + String.Join(", ", names.ToArray()) + ".", "Deny.", "VaccineCert/VaccineDrugs"));
                return;
            }
            FactVal dates;
            if (!r.Visible.TryGetValue("VaccineCert/VaccineDates", out dates)) return;
            List<string> when = SplitList(dates.Text);
            DateTime given;
            if (when.Count == names.Count && ParseDate(when[polio], DayFirst(s), out given))
            {
                DateTime today = s.DayDate > 1000000 ? World.CivilDate(s.DayDate) : World.DateOfDay(s.DayId);
                if (given.AddYears(3) < today)
                    r.Flags.Add(new Flag(Severity.Deny, "VACCINE", "Polio vaccine expired", "Given " + when[polio].Trim() + "; vaccines are good for 3 years.", "Deny.", "VaccineCert/VaccineDates"));
            }
        }

        /// <summary>
        /// Vaccination dates are printed, not stored, in whichever order the player chose in the
        /// game's options. Today's date is held both ways, so it says which order that is.
        /// </summary>
        private static bool DayFirst(Snapshot s)
        {
            FactVal now;
            if (s.DayDate < 1000000 || !s.Facts.TryGetValue("Bulletin/NowDate", out now)) return false;
            List<int> n = Numbers(now.Text);
            DateTime today = World.CivilDate(s.DayDate);
            if (n.Count != 3 || today.Day == today.Month) return false;
            return n[0] == today.Day && n[1] == today.Month;
        }

        private static void Prints(Report r)
        {
            string record = Squash(Text(r, "IdentityRecord/Fingerprints"));
            string taken = Squash(Text(r, "Fingerprints/Fingerprints"));
            if (record.Length > 0 && taken.Length > 0)
            {
                if (record == taken)
                    r.Flags.Add(new Flag(Severity.Cleared, "PRINTS", "Fingerprints match the identity record", "This is the person on the record. That explains a different face or height on the papers, nothing more.", "Other findings still stand."));
                else
                    r.Flags.Add(new Flag(Severity.Deny, "PRINTS", "Fingerprints do not match the record", "The prints taken are not the ones on file for this name.", "Detain.",
                        "IdentityRecord/Fingerprints", "Fingerprints/Fingerprints"));
            }
            string grant = Squash(Text(r, "AsylumGrant/Fingerprints"));
            if (grant.Length > 0 && taken.Length > 0 && grant != taken)
                r.Flags.Add(new Flag(Severity.Deny, "PRINTS", "Asylum grant fingerprints differ", "The prints on the grant are not the prints just taken.", "Deny.",
                    "AsylumGrant/Fingerprints", "Fingerprints/Fingerprints"));
            string thumb = Squash(Text(r, "IdSupplement/Thumbprint"));
            if (thumb.Length > 0 && taken.Length > 0 && taken.IndexOf(thumb, StringComparison.Ordinal) < 0 && thumb.IndexOf(taken, StringComparison.Ordinal) < 0)
                r.Flags.Add(new Flag(Severity.Deny, "PRINTS", "Thumbprint differs", "The supplement's thumbprint is not among the prints just taken.", "Detain.",
                    "IdSupplement/Thumbprint", "Fingerprints/Fingerprints"));
        }

        private static void Orders(Snapshot s, Report r)
        {
            if (s.Held("SecondPassport"))
                r.Flags.Add(new Flag(Severity.Deny, "TWO-PASSPORTS", "Holds two passports", "Conflicting passports for one person.", "Deny or detain.", "SecondPassport", "Passport"));

            // Every body scan carries the three contraband slots, filled or not, so what the
            // scan shows is the player's to look at; a weight that differs is the usual sign.
            if (s.OnDesk("Photo") && r.Flags.TrueForAll(f => f.Code != "WEIGHT"))
            {
                Flag scan = new Flag(Severity.Info, "SCAN", "Check the scan for contraband",
                    "Look for anything strapped to the back or legs.",
                    s.HasRule("RuleNoContraband")
                        ? "If something is there, detain: today's orders say so. Do not stamp the passport."
                        : "If something is there, interrogate, then detain.");
                scan.Inspect = "Click the item on the scan, then the no-contraband rule in the rulebook.";
                r.Flags.Add(scan);
            }

            if (r.Nation != "Arstotzka" || !s.Held("Passport")) return;
            if (s.Confiscation == "Native")
                r.Flags.Add(new Flag(Severity.Action, "CONFISCATE", "Confiscate this passport", "All Arstotzkan passports are to be confiscated.",
                    "Drop it in the drawer, then stamp the seizure slip. Entry can still be granted."));
            else if (s.Confiscation == "DistrictAltan")
            {
                string district = Text(r, "IdCard/District");
                if (Squash(district).StartsWith("ALTAN", StringComparison.Ordinal))
                    r.Flags.Add(new Flag(Severity.Action, "CONFISCATE", "Confiscate this passport", "Altan resident. Passports from Altan district are to be confiscated.",
                        "Drop it in the drawer, then stamp the seizure slip. Entry can still be granted.", "IdCard/District"));
            }
        }

        /// <summary>
        /// What only eyes can settle. A written description has nothing in the game's data to
        /// be held against, so it is put in front of the player instead of being passed over.
        /// </summary>
        private static void ByEye(Snapshot s, Report r)
        {
            foreach (string doc in new[] { "IdSupplement", "AccessPermit" })
            {
                string description = Text(r, doc + "/Description");
                if (description.Length > 0)
                {
                    Flag eye = new Flag(Severity.Info, "EYE", "Check by eye: \"" + description + "\"",
                        "", "If it does not fit the person in the booth, interrogate.");
                    eye.Inspect = "Click the description on the " + World.PaperWord(doc) + ", then the entrant in the booth.";
                    r.Flags.Add(eye);
                }
            }
            string stamp = Text(r, "Passport/Approval");
            if (stamp.Length > 0)
            {
                r.Flags.Add(new Flag(Severity.Info, "STAMPED", "Passport stamped " + StampText(stamp), "", ""));
                // Endless modes can require the reason stamp beside a denial; the bulletin says so.
                string squashed = Squash(stamp);
                if (squashed.Contains("DENIED") && !squashed.Contains("REASON") && Squash(BulletinNotice(s)).Contains("REASONFORDENIAL"))
                    r.Flags.Add(new Flag(Severity.Action, "REASON-STAMP", "Denied without the reason stamp",
                        "Today's bulletin requires the REASON FOR DENIAL stamp when denying entry.",
                        "Stamp a reason before handing the passport back, or it is a citation.", "Passport/Approval"));
            }
        }

        /// <summary>The bulletin's notice for the day, as printed, or "".</summary>
        public static string BulletinNotice(Snapshot s)
        {
            FactVal v;
            return s.Facts.TryGetValue("Bulletin/Notice0", out v) && v.Text != null ? v.Text : "";
        }

        /// <summary>
        /// The stamp as words. The game keeps it as one run of capitals, such as DENIEDREASONED
        /// for a denial with the reason stamp beside it.
        /// </summary>
        public static string StampText(string raw)
        {
            string s = Squash(raw);
            string verdict = s.Contains("APPROVED") ? "APPROVED" : s.Contains("DENIED") ? "DENIED" : raw.Trim();
            return s.Contains("REASON") ? verdict + ", with the reason stamp" : verdict;
        }

        // ---- shared ----

        private static string Purpose(Snapshot s, Report r)
        {
            if (s.Held("DiplomaticAuth")) return "diplomat";
            if (s.Held("AsylumGrant")) return "asylum";
            foreach (string permit in new[] { "AccessPermit", "EntryPermit" })
            {
                string p = Text(r, permit + "/Purpose").ToLowerInvariant();
                if (p.Length > 0) return p;
            }
            string said = Text(r, "Speech/Purpose").ToLowerInvariant();
            if (said.Length > 0) return said;
            if (s.Held("WorkPermit")) return "work";
            return r.Nation == "Arstotzka" ? "native" : "";
        }

        private static bool Today(Snapshot s, Report r, out long today)
        {
            today = 0;
            FactVal now;
            if (s.DayDate > 1000000) today = World.DayNumber(s.DayDate);
            else if (r.Visible.TryGetValue("Bulletin/NowDate", out now) && now.HasDate) today = World.DayNumber(now.Date);
            return today != 0;
        }

        private static string Root(string path)
        {
            int cut = path.IndexOf('/');
            return cut < 0 ? path : path.Substring(0, cut);
        }

        private static string Field(string path)
        {
            int cut = path.IndexOf('/');
            return cut < 0 ? "" : path.Substring(cut + 1);
        }

        private static string Text(Report r, string path)
        {
            FactVal v;
            return r.Visible.TryGetValue(path, out v) && v.Text != null ? v.Text.Trim() : "";
        }

        /// <summary>Letters and digits only, upper case: how two printed values are compared.</summary>
        public static string Squash(string text)
        {
            if (text == null) return "";
            StringBuilder sb = new StringBuilder();
            foreach (char c in text)
                if (Char.IsLetterOrDigit(c)) sb.Append(Char.ToUpperInvariant(c));
            return sb.ToString();
        }

        /// <summary>
        /// A name as an order-free set of words, since each document prints it its own way:
        /// "Costava, Jorji", "JORJI COSTAVA", "COSTAVA," over "JORJI".
        /// </summary>
        private static string NameKey(FactVal v)
        {
            string text = !String.IsNullOrEmpty(v.Text) ? v.Text : (v.First + " " + v.Last);
            return NameKey(text);
        }

        private static string NameKey(string text)
        {
            List<string> words = new List<string>();
            StringBuilder word = new StringBuilder();
            foreach (char c in (text ?? "") + " ")
            {
                if (Char.IsLetter(c) || c == '\'' || c == '-') word.Append(Char.ToUpperInvariant(c));
                else if (word.Length > 0) { words.Add(word.ToString()); word.Length = 0; }
            }
            words.Sort(StringComparer.Ordinal);
            return String.Join(" ", words.ToArray());
        }

        private static string Majority(List<KeyValuePair<string, string>> values)
        {
            Dictionary<string, int> count = new Dictionary<string, int>();
            foreach (KeyValuePair<string, string> v in values)
            {
                int n;
                count.TryGetValue(v.Value, out n);
                count[v.Value] = n + 1;
            }
            // Ties go to the earlier document: the passport is listed first and is the reference.
            string best = values[0].Value;
            foreach (KeyValuePair<string, string> v in values)
                if (count[v.Value] > count[best]) best = v.Value;
            return best;
        }

        private static string FirstWith(List<KeyValuePair<string, string>> values, string value)
        {
            foreach (KeyValuePair<string, string> v in values)
                if (v.Value == value) return v.Key;
            return values[0].Key;
        }

        private static string MatchNation(string text)
        {
            string squashed = Squash(text);
            foreach (string n in World.Nations)
                if (Squash(n) == squashed || Squash(World.NationName(n)) == squashed) return n;
            if (squashed.StartsWith("UNITEDFED", StringComparison.Ordinal)) return "UnitedFed";
            return text;
        }

        private static bool Number(string text, out double value)
        {
            value = 0;
            if (String.IsNullOrEmpty(text)) return false;
            int start = -1, end = -1;
            for (int i = 0; i < text.Length; i++)
            {
                bool digit = Char.IsDigit(text[i]) || (text[i] == '.' && start >= 0 && i + 1 < text.Length && Char.IsDigit(text[i + 1]));
                if (digit) { if (start < 0) start = i; end = i; }
                else if (start >= 0) break;
            }
            return start >= 0 && Double.TryParse(text.Substring(start, end - start + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private static string Trim(double value)
        {
            return Math.Abs(value - Math.Round(value)) < 0.05 ? Math.Round(value).ToString(CultureInfo.InvariantCulture) : value.ToString("0.#", CultureInfo.InvariantCulture);
        }

        private static List<string> SplitList(string text)
        {
            List<string> parts = new List<string>();
            foreach (string p in (text ?? "").Split(new[] { '\n', ';', ',', '|' }, StringSplitOptions.RemoveEmptyEntries))
                if (p.Trim().Length > 0) parts.Add(p.Trim());
            return parts;
        }

        private static List<int> Numbers(string text)
        {
            List<int> numbers = new List<int>();
            int current = -1;
            foreach (char c in (text ?? "") + " ")
            {
                if (Char.IsDigit(c)) current = (current < 0 ? 0 : current) * 10 + (c - '0');
                else if (current >= 0) { numbers.Add(current); current = -1; }
            }
            return numbers;
        }

        /// <summary>Reads a printed date: year first, or month.day.year, or day.month.year.</summary>
        private static bool ParseDate(string text, bool dayFirst, out DateTime date)
        {
            date = DateTime.MinValue;
            List<int> numbers = Numbers(text);
            if (numbers.Count != 3) return false;
            int y, m, d;
            if (numbers[0] > 31) { y = numbers[0]; m = numbers[1]; d = numbers[2]; }
            else if (dayFirst) { y = numbers[2]; m = numbers[1]; d = numbers[0]; }
            else { y = numbers[2]; m = numbers[0]; d = numbers[1]; }
            if (m > 12 && d <= 12) { int swap = m; m = d; d = swap; }
            if (y < 100) y += 1900;
            if (m < 1 || m > 12 || d < 1 || d > DateTime.DaysInMonth(y, m)) return false;
            date = new DateTime(y, m, d);
            return true;
        }
    }
}

namespace Inspector
{
    /// <summary>
    /// What to click in the game's inspect mode to raise a finding with the entrant. The pairs
    /// follow the game's own list of things that can be held against each other: a date against
    /// the clock, a missing paper's rule against the empty counter, a description or a weight
    /// against the entrant in the booth.
    /// </summary>
    internal static class Inspect
    {
        public static string For(Flag f)
        {
            if (f.Severity == Severity.Cleared) return "";   // already settled, nothing to raise
            switch (f.Code)
            {
                case "STAMPED": case "CONFISCATE": case "REASON-STAMP": case "WANTED": case "CHECK-ERROR":
                    return "";
            }
            List<string> things = new List<string>();
            if (f.Code.StartsWith("MISSING-", StringComparison.Ordinal))
            {
                string paper = f.Code.Substring("MISSING-".Length);
                things.Add("the rule in the rulebook that asks for the " + World.PaperWord(paper));
                things.Add("the empty counter");
                return Say(things);
            }
            foreach (string path in f.Paths) Add(things, Thing(path));
            switch (f.Code)
            {
                case "SEAL": Add(things, "the seals page in the rulebook"); break;
                case "CITY": Add(things, "the nation's issuing cities in the rulebook"); break;
                case "DISTRICT": Add(things, "the districts page in the rulebook"); break;
                case "BAN-FOREIGN": case "BAN-NATION": Add(things, "the ban in the rulebook"); break;
                case "DIPLO-ACCESS": Add(things, "the diplomatic access page in the rulebook"); break;
                case "SEARCH-KOLECHIA": Add(things, "the passport"); Add(things, "the search rule in the rulebook"); break;
                case "WORK-END": Add(things, "the clock in the booth"); break;
                case "VACCINE":
                    if (f.Paths.Contains("VaccineCert/VaccineDates")) Add(things, "the clock in the booth");
                    else Add(things, "the vaccine rule in the rulebook");
                    break;
                case "SEX":
                    Add(things, f.Title.EndsWith("scan", StringComparison.Ordinal) ? "the body on the scan" : "the entrant in the booth");
                    break;
                case "FACE": case "WEIGHT": case "HEIGHT":
                    Add(things, "the entrant in the booth");
                    break;
            }
            return Say(things);
        }

        private static void Add(List<string> things, string thing)
        {
            if (thing.Length > 0 && !things.Contains(thing)) things.Add(thing);
        }

        private static string Say(List<string> things)
        {
            if (things.Count < 2) return "";
            return "Click " + things[0] + ", then " + things[1] + ".";
        }

        /// <summary>A fact path as the thing on screen it is, or "" if it is not one to click.</summary>
        private static string Thing(string path)
        {
            int cut = path.IndexOf('/');
            string root = cut < 0 ? path : path.Substring(0, cut);
            string field = cut < 0 ? "" : path.Substring(cut + 1);
            switch (root)
            {
                // The booth's readings (face, scale, height chart) are all raised on the entrant.
                case "Booth": return "the entrant in the booth";
                case "Bulletin":
                    return field == "NowDate" ? "the clock in the booth" : "";
                case "Speech": return "their answer in the transcript";
                case "Rules": return "the rule in the rulebook";
                case "Photo": return field.StartsWith("Contraband", StringComparison.Ordinal) ? "the item on the scan" : "the body on the scan";
            }
            string paper = World.PaperWord(root);
            if (field.Length == 0) return "the " + paper;
            if (field.StartsWith("Emblem", StringComparison.Ordinal)) return "the seal on the " + paper;
            return "the " + FieldName(field) + " on the " + paper;
        }

        private static string FieldName(string field)
        {
            switch (field)
            {
                case "IdNumber": return "ID number";
                case "BirthDate": return "date of birth";
                case "Gender": return "sex";
                case "IssuingCity": return "issuing city";
                case "ExpirationDate": return "expiry date";
                case "Face": return "photo";
                case "UseDate": return "date";
                case "WorkEndDate": return "end date";
                case "AccessNations": return "list of nations";
                case "VaccineDrugs": return "vaccines";
                case "VaccineDates": return "vaccination dates";
                default: return field.ToLowerInvariant();
            }
        }
    }
}
