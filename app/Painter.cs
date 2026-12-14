using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;

namespace Inspector
{
    /// <summary>Everything one frame shows.</summary>
    internal sealed class View
    {
        public Snapshot S = new Snapshot();
        public Report R = new Report();
        /// <summary>Scripted entrants still to come: the place in line, and the game's identifier.</summary>
        public List<KeyValuePair<int, string>> Upcoming = new List<KeyValuePair<int, string>>();
        public bool Replay;
        public string Toast = "";
        /// <summary>With the booth empty: the entrant before, still worth a look.</summary>
        public View Last;
    }

    internal static class Theme
    {
        // The desk the papers lie on: near-black brown with a grid of dots, as in the booth.
        public static readonly Color Back = Color.FromArgb(0x19, 0x12, 0x12);
        public static readonly Color Dots = Color.FromArgb(0x32, 0x25, 0x25);
        public static readonly Color DeskInk = Color.FromArgb(0xe4, 0xe6, 0xbd);
        public static readonly Color DeskDim = Color.FromArgb(0x94, 0x96, 0x7b);
        public static readonly Color DeskRaised = Color.FromArgb(0x32, 0x25, 0x25);
        public static readonly Color DeskRed = Color.FromArgb(0xf0, 0x78, 0x78);
        public static readonly Color DeskAmber = Color.FromArgb(0xe6, 0xb0, 0x5a);
        public static readonly Color DeskGreen = Color.FromArgb(0xa9, 0xc4, 0x7f);
        public static readonly Color DeskBlue = Color.FromArgb(0x9c, 0xc0, 0xd8);

        // The papers: a white bulletin sheet, and the cream rulebook page with its olive cover.
        public static readonly Color Sheet = Color.FromArgb(0xf0, 0xf0, 0xf0);
        public static readonly Color Page = Color.FromArgb(0xe4, 0xe6, 0xbd);
        public static readonly Color Cover = Color.FromArgb(0x94, 0x96, 0x7b);
        public static readonly Color Shadow = Color.FromArgb(0x0c, 0x08, 0x08);
        /// <summary>A slip lying on a paper: a finding, the lit order.</summary>
        public static readonly Color Raised = Color.FromArgb(0xd9, 0xd9, 0xc6);
        public static readonly Color Rule = Color.FromArgb(0xa3, 0xa3, 0xa3);
        /// <summary>The thickness of a paper, seen along its bottom and right edges.</summary>
        public static readonly Color PageEdge = Color.FromArgb(0xc0, 0xc2, 0x9a);
        public static readonly Color BookEdge = Color.FromArgb(0x57, 0x48, 0x48);
        public static readonly Color BulletinInk = Color.FromArgb(0x56, 0x56, 0x56);
        public static readonly Color BulletinDim = Color.FromArgb(0x8c, 0x8c, 0x8c);
        /// <summary>The interrogation printout.</summary>
        public static readonly Color Printout = Color.FromArgb(0xe2, 0xe2, 0xd6);
        public static readonly Color PrintoutInk = Color.FromArgb(0x4f, 0x4a, 0x4a);

        public static Color Blend(Color a, Color b, float amount)
        {
            return Color.FromArgb(
                (int)Math.Round(a.R + (b.R - a.R) * amount),
                (int)Math.Round(a.G + (b.G - a.G) * amount),
                (int)Math.Round(a.B + (b.B - a.B) * amount));
        }

        // Ink on paper.
        public static readonly Color Ink = Color.FromArgb(0x4a, 0x40, 0x40);
        public static readonly Color Dim = Color.FromArgb(0x7a, 0x6e, 0x6a);
        public static readonly Color Faint = Color.FromArgb(0x9c, 0x95, 0x86);
        public static readonly Color Red = Color.FromArgb(0xb4, 0x2b, 0x2b);
        public static readonly Color RedFill = Color.FromArgb(0xf4, 0xc8, 0xbe);
        public static readonly Color Amber = Color.FromArgb(0xa4, 0x62, 0x10);
        public static readonly Color AmberFill = Color.FromArgb(0xf0, 0xdb, 0xa8);
        public static readonly Color Green = Color.FromArgb(0x4e, 0x73, 0x2c);
        public static readonly Color GreenFill = Color.FromArgb(0xd3, 0xe0, 0xa8);
        public static readonly Color Blue = Color.FromArgb(0x3b, 0x66, 0x88);
        public static readonly Color BlueFill = Color.FromArgb(0xcb, 0xda, 0xe0);

        public static Color Of(Severity severity)
        {
            switch (severity)
            {
                case Severity.Detain: return Red;
                case Severity.Deny: return Red;
                case Severity.Interrogate: return Amber;
                case Severity.Action: return Blue;
                case Severity.Cleared: return Green;
                default: return Dim;
            }
        }

        public static Color FillOf(Severity severity)
        {
            switch (severity)
            {
                case Severity.Detain: return RedFill;
                case Severity.Deny: return RedFill;
                case Severity.Interrogate: return AmberFill;
                case Severity.Action: return BlueFill;
                case Severity.Cleared: return GreenFill;
                default: return Raised;
            }
        }

        public static string TagOf(Severity severity)
        {
            switch (severity)
            {
                case Severity.Detain: return "DETAIN - DO NOT STAMP";
                case Severity.Deny: return "GROUNDS TO DENY";
                case Severity.Interrogate: return "INTERROGATE";
                case Severity.Action: return "ORDER";
                case Severity.Cleared: return "EXPLAINED";
                default: return "NOTE";
            }
        }
    }


    /// <summary>What a panel is printed on, after the papers in the booth.</summary>
    internal sealed class Stock
    {
        public Color Paper, Title, Edge;
        /// <summary>How thick the paper looks along its bottom (and right, at 1), in game pixels.</summary>
        public int EdgeGp;
        /// <summary>Title on an olive band, like the rulebook; else in ink over a dotted rule.</summary>
        public bool Band;
        /// <summary>A rough, speckled paper, like an entrant's documents.</summary>
        public bool Rough;
        /// <summary>Perforated ends, like the interrogation printout.</summary>
        public bool Torn;

        private static Stock Make(Color paper, Color title, Color edge, int edgeGp, bool band, bool rough, bool torn)
        {
            Stock s = new Stock();
            s.Paper = paper; s.Title = title; s.Edge = edge; s.EdgeGp = edgeGp; s.Band = band; s.Rough = rough; s.Torn = torn;
            return s;
        }

        public static readonly Stock Notice = Make(Theme.Sheet, Theme.Ink, Theme.Rule, 1, false, false, false);
        public static readonly Stock Bulletin = Make(Theme.Sheet, Theme.BulletinInk, Theme.Rule, 1, false, false, false);
        public static readonly Stock Document = Make(Theme.Page, Theme.Ink, Theme.PageEdge, 1, false, true, false);
        public static readonly Stock Book = Make(Theme.Page, Theme.Page, Theme.BookEdge, 2, true, false, false);
        public static readonly Stock Printout = Make(Theme.Printout, Theme.PrintoutInk, Theme.Rule, 0, false, false, true);
    }

    /// <summary>
    /// Draws the whole desk into a Graphics. Nothing here knows about windows, so the same code
    /// paints the live window and a picture file.
    ///
    /// Panels are placed in layout units, written for a 1920-wide display and scaled to whatever
    /// it is given. Text is not: each panel picks the biggest whole-pixel text that fits what it
    /// has to say into the room it has, so a panel fills up rather than leaving bare paper.
    /// </summary>
    internal sealed class Painter : IDisposable
    {
        private readonly Graphics g;
        private readonly float W, H;
        /// <summary>Screen pixels per layout unit.</summary>
        private readonly float K;
        /// <summary>Screen pixels per pixel of the game's art: desk dots, paper edges, shadows.</summary>
        private readonly int Gp;
        /// <summary>The biggest font pixel a panel's text may use, in screen pixels.</summary>
        private readonly int Cap;
        /// <summary>The font pixel of titles, the header and the footer, in screen pixels.</summary>
        private readonly int Cd;

        // The callout's text, in layout units per font pixel. A capital is 7 font pixels tall.
        private static readonly TextStyle fBig = new TextStyle(3.5f, false, false);
        private static readonly TextStyle fHead = new TextStyle(2.5f, false, false);
        private static readonly TextStyle fLabel = new TextStyle(1.5f, false, false);
        private static readonly TextStyle fBody = new TextStyle(1.5f, false, false);
        private static readonly TextStyle fBold = new TextStyle(1.5f, true, false);
        private static readonly TextStyle fSmall = new TextStyle(1.5f, false, false);

        public static void Draw(Graphics g, Size size, View view, float zoom)
        {
            Draw(g, size, view, zoom, 0);
        }

        /// <param name="gamePixel">Screen pixels per pixel of the game's art; 0 to guess from the size.</param>
        public static void Draw(Graphics g, Size size, View view, float zoom, int gamePixel)
        {
            float fit = Math.Min(size.Width / 1920f, size.Height / 1040f);
            float k = Math.Max(0.3f, fit * zoom);
            int gp = gamePixel > 0 ? gamePixel : Math.Max(1, (int)Math.Round(3 * fit));
            using (Painter p = new Painter(g, k, size.Width / k, size.Height / k, gp, zoom)) p.Paint(view);
        }

        /// <summary>The callout is this wide before scaling; its height follows what it has to say.</summary>
        public const float CalloutWidth = 460;

        /// <summary>
        /// Draws the callout - the verdict, the script note and the flags, nothing else - at the
        /// top left of g, and returns the pixels it took. Small enough to sit on top of the game.
        /// </summary>
        public static Size DrawCallout(Graphics g, View view, float k, bool flash)
        {
            using (Painter p = new Painter(g, k, CalloutWidth, 0, Math.Max(1, (int)Math.Round(3 * k)), 1f))
            {
                float h = p.Callout(view, flash);
                return new Size((int)Math.Ceiling(CalloutWidth * k), (int)Math.Ceiling(h * k));
            }
        }

        /// <summary>The callout has something to say only while someone is in the booth.</summary>
        public static bool HasCallout(View view)
        {
            return view.S.HasTraveler;
        }

        private Painter(Graphics graphics, float k, float w, float h, int gp, float zoom)
        {
            g = graphics;
            K = k;
            W = w;
            H = h;
            Gp = gp;
            Cap = Math.Max(2, (int)Math.Round(gp * zoom));
            Cd = Math.Max(2, (int)Math.Round(2 * k));
            g.ResetTransform();
            g.ScaleTransform(k, k);
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.Half;
        }

        public void Dispose()
        {
        }

        /// <summary>Screen pixels, in layout units.</summary>
        private float L(float pixels)
        {
            return pixels / K;
        }

        /// <summary>Text whose font pixel is this many screen pixels.</summary>
        private TextStyle Ts(int dot)
        {
            return new TextStyle(dot / K, false, false);
        }

        // ---- text that fits ----

        /// <summary>One size of text and the sizes that go with it.</summary>
        private sealed class Kit
        {
            public int D;
            public TextStyle Body, Bold, Head, Big;
            public float Lh, HeadLh, BigLh;
            /// <summary>One font pixel, in layout units.</summary>
            public float Px;
        }

        private Kit MakeKit(int d)
        {
            Kit t = new Kit();
            t.D = d;
            t.Body = new TextStyle(d / K, false, false);
            t.Bold = new TextStyle(d / K, true, false);
            t.Head = new TextStyle((d + 1) / K, false, false);
            t.Big = new TextStyle(2 * d / K, false, false);
            t.Lh = PixelFont.LineHeight(t.Body, K);
            t.HeadLh = PixelFont.LineHeight(t.Head, K);
            t.BigLh = PixelFont.LineHeight(t.Big, K);
            t.Px = d / K;
            return t;
        }

        /// <summary>The biggest text that still gets about this many characters on a line this wide.</summary>
        private int WidthCap(float width, int chars)
        {
            return Math.Max(2, (int)Math.Floor(width * K / (5.5f * chars)));
        }

        // ---- the frame ----

        /// <summary>
        /// Lines a full desk needs in the centre column: the entrant's name, what they handed over
        /// and a scripted banner, then the cross-check's heading and a row for every field.
        /// </summary>
        private const int FullDeskLines = 30;

        /// <summary>The one text size every panel uses, from the window alone.</summary>
        private int Fixed = 2;

        private void Paint(View v)
        {
            Desk(W, H);
            int u = Math.Min(Gp, 3);
            float margin = L(4 * u), gap = L(5 * u);
            float headerH = Header(v, margin, margin, W - 2 * margin);
            float footH = L(10 * Cd);
            float top = margin + headerH + gap;
            float bottom = H - margin - footH - L(4 * Cd);

            // Findings on the left, where the eye starts; the day's orders on the right.
            // The cross-check has the most columns, so the centre gets just over half.
            float spare = W - 2 * margin - 2 * gap;
            float leftW = spare * 0.25f, rightW = spare * 0.23f;
            float centerW = spare - leftW - rightW;
            // With the booth empty, the entrant who just left stays up, marked as such.
            View shown = !v.S.HasTraveler && v.Last != null ? v.Last : v;

            // The text size is set for a full desk and never follows what is on it, so it stays
            // put from one entrant to the next; a busy desk is squeezed, not shrunk.
            float room = (bottom - top) - 2 * Chrome(Stock.Document) - gap;
            int byHeight = (int)Math.Floor(room * K / (FullDeskLines * 12f));
            float paperPad = 2 * L(6 * Cd) + L(Gp);
            int byWidth = Math.Min(WidthCap(centerW - paperPad, 44), Math.Min(WidthCap(leftW - paperPad, 24), WidthCap(rightW - paperPad, 24)));
            Fixed = Math.Max(2, Math.Min(Cap + 1, Math.Min(byWidth, byHeight)));

            float x = margin;
            Findings(v, shown, new RectangleF(x, top, leftW, bottom - top));
            x += leftW + gap;
            Center(v, shown, new RectangleF(x, top, centerW, bottom - top), gap);
            x += centerW + gap;
            Right(v, shown, new RectangleF(x, top, rightW, bottom - top), gap);
            Footer(v, new RectangleF(margin, H - margin - footH, W - 2 * margin, footH));
        }

        /// <summary>The dotted desk the papers lie on: one game pixel of dot every four, as in the booth.</summary>
        private void Desk(float w, float h)
        {
            using (Bitmap tile = new Bitmap(Gp * 4, Gp * 4))
            {
                using (Graphics t = Graphics.FromImage(tile))
                {
                    t.Clear(Theme.Back);
                    using (SolidBrush b = new SolidBrush(Theme.Dots)) t.FillRectangle(b, 0, 0, Gp, Gp);
                }
                Matrix saved = g.Transform;
                g.ResetTransform();
                using (TextureBrush brush = new TextureBrush(tile, WrapMode.Tile))
                    g.FillRectangle(brush, 0, 0, (float)Math.Ceiling(w * K), (float)Math.Ceiling(h * K));
                g.Transform = saved;
                saved.Dispose();
            }
        }

        /// <summary>Draws the header and returns its height.</summary>
        private float Header(View v, float x0, float y0, float w)
        {
            Snapshot s = v.S;
            int dayD = Cd * 5 / 2, midD = Cd + Cd / 2, bigD = 2 * Cd;
            TextStyle label = Ts(Cd), day = Ts(dayD), mid = Ts(midD), big = Ts(bigD);
            // A short window drops the line above the day.
            bool tight = H * K < 900;
            float labelH = tight ? 0 : L(12 * Cd);
            float h = Math.Max(labelH + L(9 * dayD), L(11 * Cd + 9 * bigD));
            if (!tight) Line("ARSTOTZKA  /  INSPECTION DESK  /  GLORIOUS AUTOMATION", label, Theme.DeskDim, x0, y0, w * 0.5f);
            float dayY = y0 + h - L(9 * dayD);
            if (s.HasDay)
            {
                string text = s.Endless ? "ENDLESS" : "DAY " + s.DayId.ToString(CultureInfo.InvariantCulture);
                Line(text, day, Theme.DeskInk, x0, dayY, w * 0.5f);
                string date = Today(v);
                // On the same baseline as the day.
                if (date.Length > 0) Line(date, mid, Theme.DeskDim, x0 + Width(text, day) + L(3 * dayD), dayY + L(8 * dayD - 8 * midD), w * 0.3f);
            }
            else
            {
                Line("NO DAY IN PROGRESS", day, Theme.DeskDim, x0, dayY, w * 0.6f);
            }

            // Status, then the day's counters, from the right edge inwards.
            string status;
            Color colour;
            if (v.Replay) { status = "REPLAY"; colour = Theme.DeskBlue; }
            else if (s.Status == "day") { status = "LIVE"; colour = Theme.DeskGreen; }
            else if (s.Status == "menu") { status = "GAME OPEN"; colour = Theme.DeskAmber; }
            else if (s.Status == "starting") { status = "CONNECTING"; colour = Theme.DeskAmber; }
            else { status = "NO GAME"; colour = Theme.DeskRed; }
            float pillH = L(13 * midD), pillW = Width(status, mid) + L(11 * midD);
            RectangleF pill = new RectangleF(x0 + w - pillW, y0 + h - pillH, pillW, pillH);
            Fill(pill, Theme.DeskRaised);
            Fill(new RectangleF(pill.X + L(3 * midD), pill.Y + L(5 * midD), L(3 * midD), L(3 * midD)), colour);
            Line(status, mid, colour, pill.X + L(8 * midD), pill.Y + L(2 * midD), pillW);

            if (s.HasDay)
            {
                float right = pill.X - L(6 * Cd);
                float valueY = y0 + h - L(9 * bigD), labelY = valueY - L(11 * Cd);
                string[] names = { "DETAINED", "CITATIONS", "PROCESSED", "IN LINE NO." };
                int[] values = { s.Detains, s.Citations, s.NumProcessed, s.NumMade };
                for (int i = 0; i < names.Length; i++)
                {
                    Color c = i == 1 ? (s.Citations > 2 ? Theme.DeskRed : s.Citations > 0 ? Theme.DeskAmber : Theme.DeskInk) : Theme.DeskInk;
                    string value = values[i].ToString(CultureInfo.InvariantCulture);
                    float cw = Math.Max(Width(names[i], label), Width(value, big));
                    Line(names[i], label, Theme.DeskDim, right - cw, labelY, cw, StringAlignment.Far);
                    Line(value, big, c, right - cw, valueY, cw, StringAlignment.Far);
                    right -= cw + L(12 * Cd);
                }
            }
            return h;
        }

        private void Footer(View v, RectangleF r)
        {
            TextStyle f = Ts(Cd);
            string note = v.Toast.Length > 0 ? v.Toast
                : v.S.Status == "nogame" ? "Start Papers, Please. " + v.S.Detail
                : W * K < 1600 ? "" : "Reads the game's memory only. Nothing in the game is changed.";
            // With nothing on the right, the key hints may use the whole line.
            Line("F11 full screen   M next display   O overlay   P overlay corner   L voice   Ctrl +/- zoom   F9 capture", f, Theme.DeskDim, r.X, r.Y, note.Length > 0 ? r.Width * 0.55f : r.Width);
            Line(note, f, v.Toast.Length > 0 ? Theme.DeskGreen : Theme.DeskDim, r.X + r.Width * 0.55f, r.Y, r.Width * 0.45f, StringAlignment.Far);
        }

        // ---- left: the findings ----

        private void Findings(View v, View shown, RectangleF r)
        {
            RectangleF inner = Paper(r, "DISCREPANCIES", shown != v ? "last entrant" : null, Stock.Notice);
            int d = Fixed;
            FindingsBody(v, shown, inner, MakeKit(d), true);
        }

        private float FindingsBody(View v, View shown, RectangleF inner, Kit t, bool draw)
        {
            string head, sub;
            Color colour, fill;
            Verdict(shown, out head, out sub, out colour, out fill);
            if (shown != v)
            {
                // Grey, so a finding about someone who has gone is not taken for the next one.
                sub = NameOrSomeone(shown) + ": " + head.ToLowerInvariant() + ". The booth is empty now.";
                head = "LAST ENTRANT";
                colour = Theme.Dim;
                fill = Theme.Raised;
            }
            sub = Voice.Say(sub);
            float bar = 2 * t.Px, textX = inner.X + bar + 4 * t.Px, textW = inner.Right - 3 * t.Px - textX;
            TextStyle headStyle = Width(head, t.Big) <= textW ? t.Big : t.Head;
            float headLh = headStyle == t.Big ? t.BigLh : Measure(head, t.Head, textW);
            float subH = Measure(sub, t.Body, textW);
            float y = inner.Y;
            float boxH = 3 * t.Px + headLh + subH + 2 * t.Px;
            if (draw)
            {
                Fill(new RectangleF(inner.X, y, inner.Width, boxH), fill);
                Fill(new RectangleF(inner.X, y, bar, boxH), colour);
                Wrapped(head, headStyle, colour, textX, y + 3 * t.Px, textW);
                Wrapped(sub, t.Body, Theme.Ink, textX, y + 3 * t.Px + headLh, textW);
            }
            y += boxH + 3 * t.Px;

            List<Flag> flags = new List<Flag>(shown.R.Flags);
            flags.Sort(delegate(Flag a, Flag b) { return Rank(a.Severity).CompareTo(Rank(b.Severity)); });
            for (int i = 0; i < flags.Count; i++)
            {
                Flag f = flags[i];
                string tag = Theme.TagOf(f.Severity), detail = f.Detail, advice = f.Advice, inspect = InspectLine(f);
                float h = CardHeight(t, tag, f.Title, detail, advice, inspect, textW);
                if (draw && y + h > inner.Bottom)
                {
                    // Short of room, a card keeps its tag and title, so nothing is hidden outright.
                    float reserve = i < flags.Count - 1 ? t.Lh + 2 * t.Px : 0;
                    detail = advice = inspect = "";
                    h = CardHeight(t, tag, f.Title, "", "", "", textW);
                    if (y + h + reserve > inner.Bottom)
                    {
                        Line("+ " + (flags.Count - i).ToString(CultureInfo.InvariantCulture) + " more below", t.Bold, Theme.Amber, inner.X, y, inner.Width);
                        break;
                    }
                }
                if (draw)
                {
                    Color c = Theme.Of(f.Severity);
                    Fill(new RectangleF(inner.X, y, inner.Width, h), Theme.Raised);
                    Fill(new RectangleF(inner.X, y, bar, h), c);
                    Card(t, tag, c, f.Title, detail, advice, inspect, textX, y, textW);
                }
                y += h + 2 * t.Px;
            }
            return y - inner.Y;
        }

        /// <summary>
        /// A slip's text: a coloured tag, a title, what it is, and what to do, with a little room
        /// above, between the paragraphs, and below. Returns its height without drawing.
        /// </summary>
        private float CardHeight(Kit t, string tag, string title, string detail, string advice, string inspect, float w)
        {
            detail = Voice.Say(detail); advice = Voice.Say(advice); inspect = Voice.Say(inspect);
            float h = 3 * t.Px + Measure(tag, t.Bold, w) + t.Px + Measure(title, t.Head, w);
            if (!String.IsNullOrEmpty(detail)) h += 2 * t.Px + Measure(detail, t.Body, w);
            if (!String.IsNullOrEmpty(advice)) h += 2 * t.Px + Measure(advice, t.Body, w);
            if (!String.IsNullOrEmpty(inspect)) h += 2 * t.Px + Measure(inspect, t.Body, w);
            return h + 2 * t.Px;
        }

        private void Card(Kit t, string tag, Color colour, string title, string detail, string advice, string inspect, float x, float y, float w)
        {
            detail = Voice.Say(detail); advice = Voice.Say(advice); inspect = Voice.Say(inspect);
            y += 3 * t.Px;
            y += Wrapped(tag, t.Bold, colour, x, y, w) + t.Px;
            y += Wrapped(title, t.Head, Theme.Ink, x, y, w);
            if (!String.IsNullOrEmpty(detail)) y += 2 * t.Px + Wrapped(detail, t.Body, Theme.Dim, x, y + 2 * t.Px, w);
            if (!String.IsNullOrEmpty(advice)) y += 2 * t.Px + Wrapped(advice, t.Body, Theme.Ink, x, y + 2 * t.Px, w);
            if (!String.IsNullOrEmpty(inspect)) Wrapped(inspect, t.Body, Theme.Blue, x, y + 2 * t.Px, w);
        }

        /// <summary>Where to raise it in the game's inspect mode, as the card says it.</summary>
        private static string InspectLine(Flag f)
        {
            return f.Inspect.Length == 0 ? "" : "Inspect mode: " + Char.ToLowerInvariant(f.Inspect[0]) + f.Inspect.Substring(1);
        }

        /// <summary>Findings only the player's eyes can settle: a description, a photo, the scan.</summary>
        private static int ByEye(Report rep)
        {
            int n = 0;
            foreach (Flag f in rep.Flags)
                if (f.Severity == Severity.Info && f.Code != "STAMPED" && f.Code != "CHECK-ERROR") n++;
            return n;
        }

        /// <summary>The one-line answer for the entrant in the booth, and its colour.</summary>
        private static void Verdict(View v, out string head, out string sub, out Color colour, out Color fill)
        {
            Snapshot s = v.S;
            Report rep = v.R;
            int problems = rep.Problems;
            if (!s.HasTraveler)
            {
                head = "STANDING BY";
                sub = "Findings appear when someone steps into the booth.";
                colour = Theme.Faint; fill = Theme.Raised;
            }
            else if (rep.Docs.Count == 0)
            {
                head = "AWAITING PAPERS";
                sub = "Nothing has been handed over yet.";
                colour = Theme.Dim; fill = Theme.Raised;
            }
            else if (rep.Unsaid.Count > 0)
            {
                // An answer still to come can disagree with the permit, so no verdict yet.
                head = "AWAITING ANSWERS";
                string what = rep.Unsaid.Count == 2 ? "Purpose and length of stay" : rep.Unsaid[0] == "purpose" ? "Purpose" : "Length of stay";
                sub = what + " not yet stated. No verdict until the entrant answers.";
                if (problems > 0)
                    sub += " So far: " + problems.ToString(CultureInfo.InvariantCulture) + (problems == 1 ? " discrepancy." : " discrepancies.");
                colour = Theme.Dim; fill = Theme.Raised;
            }
            else if (problems > 0)
            {
                head = problems.ToString(CultureInfo.InvariantCulture) + (problems == 1 ? " DISCREPANCY" : " DISCREPANCIES");
                int detain = rep.Count(Severity.Detain), deny = rep.Count(Severity.Deny), ask = rep.Count(Severity.Interrogate);
                List<string> parts = new List<string>();
                if (detain > 0 && deny + ask > 0) parts.Add(detain.ToString(CultureInfo.InvariantCulture) + " to detain");
                if (deny > 0) parts.Add(deny.ToString(CultureInfo.InvariantCulture) + (deny == 1 ? " ground to deny" : " grounds to deny"));
                if (ask > 0) parts.Add(ask.ToString(CultureInfo.InvariantCulture) + " to interrogate");
                // Detaining is not a stamp, so the usual "the stamp is yours" would mislead.
                sub = (parts.Count > 0 ? String.Join(", ", parts.ToArray()) + ". " : "") + (detain > 0 ? "Detain; do not stamp." : "The stamp is yours.");
                colour = detain + deny > 0 ? Theme.Red : Theme.Amber;
                fill = detain + deny > 0 ? Theme.RedFill : Theme.AmberFill;
            }
            else if (ByEye(rep) > 0)
            {
                // Nothing on the papers disagrees, but something only the player can see might.
                int eye = ByEye(rep);
                head = "POSSIBLE DISCREPANCY";
                sub = "The papers agree. " + (eye == 1 ? "1 thing" : eye.ToString(CultureInfo.InvariantCulture) + " things")
                    + " to check by eye.";
                colour = Theme.Amber;
                fill = Theme.AmberFill;
            }
            else
            {
                head = "NO DISCREPANCY";
                sub = "In what is on the desk so far. Faces, and papers not yet handed over, are still yours to check.";
                colour = Theme.Green; fill = Theme.GreenFill;
            }
        }

        // ---- centre: the entrant and the cross-check ----

        private void Center(View v, View shown, RectangleF r, float gap)
        {
            float chrome = Chrome(Stock.Document);
            float innerW = r.Width - 2 * L(6 * Cd) - L(Gp);
            RectangleF probe = new RectangleF(0, 0, innerW, 0);
            Kit kit = MakeKit(Fixed);
            float cardH = chrome + EntrantBody(v, shown, probe, kit, false);

            RectangleF inner = Paper(new RectangleF(r.X, r.Y, r.Width, cardH), "ENTRANT", shown != v ? "booth empty" : null, Stock.Document);
            EntrantBody(v, shown, inner, kit, true);
            float gridY = r.Y + cardH + gap;
            inner = Paper(new RectangleF(r.X, gridY, r.Width, r.Bottom - gridY), "CROSS-CHECK",
                shown != v ? "the last entrant's papers" : "every value on the desk, side by side", Stock.Document);
            GridBody(shown, inner, kit, true);
        }

        private float EntrantBody(View v, View shown, RectangleF inner, Kit t, bool draw)
        {
            float y = inner.Y;
            if (!shown.S.HasTraveler)
            {
                Snapshot s = v.S;
                string idle = s.Status == "day" ? "Booth empty" : s.Status == "menu" ? "Waiting for the booth" : "Waiting for the game";
                string hint = Voice.Say(s.Status == "day" ? "Call the next entrant." : "Open a day in Papers, Please and this fills in by itself.");
                if (draw) Line(idle, t.Big, Theme.Faint, inner.X, y, inner.Width);
                y += t.BigLh;
                if (draw) Wrapped(hint, t.Body, Theme.Faint, inner.X, y, inner.Width);
                return y + Measure(hint, t.Body, inner.Width) - inner.Y;
            }

            Report rep = shown.R;
            string name = NameOnPapers(rep);
            if (shown != v)
            {
                if (draw) Line("Booth empty", t.Big, Theme.Faint, inner.X, y, inner.Width);
                y += t.BigLh;
                string last = Voice.Say("Last entrant: " + (name.Length > 0 ? name : "no name read") + ". Call the next one.");
                if (draw) Wrapped(last, t.Body, Theme.Dim, inner.X, y, inner.Width);
                return y + Measure(last, t.Body, inner.Width) - inner.Y;
            }

            TextStyle nameStyle = Width(name, t.Big) <= inner.Width ? t.Big : t.Head;
            if (draw) Line(name.Length > 0 ? name : "No name on the desk yet", nameStyle, name.Length > 0 ? Theme.Ink : Theme.Dim, inner.X, y, inner.Width);
            y += nameStyle == t.Big ? t.BigLh : t.HeadLh;
            List<string> parts = new List<string>();
            if (rep.Nation.Length > 0) parts.Add(World.NationName(rep.Nation));
            string purpose = PurposeText(rep.Purpose);
            if (purpose.Length > 0) parts.Add(purpose);
            List<string> docs = new List<string>();
            foreach (string doc in rep.Docs) docs.Add(World.PaperName(doc));
            parts.Add(docs.Count == 0 ? "no papers handed over" : docs.Count.ToString(CultureInfo.InvariantCulture) + (docs.Count == 1 ? " paper: " : " papers: ") + String.Join(", ", docs.ToArray()));
            string about = String.Join("  /  ", parts.ToArray());
            if (draw) Wrapped(about, t.Body, Theme.Dim, inner.X, y, inner.Width);
            y += Measure(about, t.Body, inner.Width);

            StoryNote note = Story.For(shown.S.SpecId);
            if (note != null)
            {
                y += 3 * t.Px;
                float bar = 2 * t.Px, textX = inner.X + bar + 4 * t.Px, textW = inner.Right - 3 * t.Px - textX;
                string tag = Voice.Say(note.Critical ? "SCRIPTED EVENT  /  A WRONG MOVE HERE COSTS YOU" : "SCRIPTED EVENT");
                float h = CardHeight(t, tag, note.Label, note.What, note.Advice, "", textW);
                if (draw)
                {
                    Color c = note.Critical ? Theme.Red : Theme.Amber;
                    Fill(new RectangleF(inner.X, y, inner.Width, h), note.Critical ? Theme.RedFill : Theme.AmberFill);
                    Fill(new RectangleF(inner.X, y, bar, h), c);
                    Card(t, tag, c, note.Label, note.What, note.Advice, "", textX, y, textW);
                }
                y += h;
            }
            return y - inner.Y;
        }

        private static readonly string[][] FieldOrder =
        {
            new[] { "Name", "Name" }, new[] { "Alias", "Also known as" }, new[] { "IdNumber", "ID" }, new[] { "Nation", "Nation" },
            new[] { "BirthDate", "Born" }, new[] { "Gender", "Sex" }, new[] { "IssuingCity", "City" }, new[] { "District", "District" },
            new[] { "ExpirationDate", "Expires" }, new[] { "UseDate", "Valid on" }, new[] { "Purpose", "Purpose" }, new[] { "Duration", "Duration" },
            new[] { "Job", "Job" }, new[] { "WorkEndDate", "Work ends" }, new[] { "AccessNations", "Access" }, new[] { "Height", "Height" },
            new[] { "Weight", "Weight" }, new[] { "Description", "Looks" }, new[] { "Face", "Photo" }, new[] { "Emblem", "Seal" }, new[] { "VaccineDrugs", "Vaccines" },
            new[] { "VaccineDates", "Given" }, new[] { "Fingerprints", "Prints" }, new[] { "Thumbprint", "Thumb" },
        };

        /// <summary>Fields where every paper should say the same thing.</summary>
        private static readonly string[] Comparable = { "Name", "IdNumber", "Nation", "BirthDate", "Height", "Weight", "Purpose", "Duration" };

        private static string FieldKey(string path)
        {
            int cut = path.IndexOf('/');
            if (cut < 0) return "";
            string field = path.Substring(cut + 1);
            return field.StartsWith("Emblem/", StringComparison.Ordinal) ? "Emblem" : field;
        }

        private static bool OwnPaper(string column)
        {
            return column != "Booth" && column != "Speech";
        }

        /// <summary>
        /// The cells of one row, as runs of columns: side-by-side papers that say the same thing,
        /// with nothing marked on them, make one run.
        /// </summary>
        private static List<int[]> Spans(Report rep, Dictionary<string, string> at, List<string> cols, string key)
        {
            List<int[]> spans = new List<int[]>();
            string lastSame = null;
            for (int c = 0; c < cols.Count; c++)
            {
                string path;
                if (!at.TryGetValue(cols[c], out path)) { lastSame = null; continue; }
                bool plain = !rep.Marks(path) && !rep.MarksCleared(path);
                string same = plain ? SameAs(key, CellText(rep, cols[c], key, path)) : null;
                if (same != null && same.Length > 0 && same == lastSame) spans[spans.Count - 1][1] = c;
                else spans.Add(new[] { c, c });
                lastSame = same;
            }
            return spans;
        }

        /// <summary>A value boiled down for comparing: case, spacing and, for names, word order ignored.</summary>
        private static string SameAs(string key, string text)
        {
            if (key != "Name" && key != "Alias") return Rules.Squash(text);
            List<string> words = new List<string>();
            foreach (string word in text.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries)) words.Add(Rules.Squash(word));
            words.Sort(StringComparer.Ordinal);
            return String.Join(" ", words.ToArray());
        }

        private static string CellText(Report rep, string column, string key, string path)
        {
            string text = Clean(rep.Visible[path]);
            if (column == "Speech" && key == "Duration") text = World.DurationText(text);
            // The game holds a photo or a seal as its verdict, not as a picture.
            if (key == "Face") text = text == "VALID" ? "matches" : "no match";
            if (key == "Emblem") text = text == "VALID" ? "genuine" : text.Length == 0 || text == "NONE" ? "none" : "not genuine";
            return text;
        }

        /// <summary>
        /// Every value on the desk, one row per field and one column per paper. Measuring, it
        /// returns the height it needs, or more than any room if a value would not fit in two
        /// lines; drawing, it spreads its rows over the room it has.
        /// </summary>
        private float GridBody(View view, RectangleF area, Kit t, bool draw)
        {
            Snapshot s = view.S;
            Report rep = view.R;
            if (!s.HasTraveler)
            {
                // Nobody to check: the whole rulebook, meanwhile.
                string idle = Voice.Say("Nobody in the booth. Meanwhile, the rulebook:");
                float ih = Measure(idle, t.Body, area.Width) + 2 * t.Px;
                if (draw) Wrapped(idle, t.Body, Theme.Faint, area.X, area.Y, area.Width);
                return ih + ReferenceBody(view, new RectangleF(area.X, area.Y + ih, area.Width, Math.Max(0, area.Height - ih)), t, true, draw);
            }
            if (rep.Docs.Count == 0)
            {
                string idle = Voice.Say("Waiting for papers. Values appear here as each one is handed over.");
                if (draw) Wrapped(idle, t.Body, Theme.Faint, area.X, area.Y, area.Width);
                return Measure(idle, t.Body, area.Width);
            }

            List<string> cols = new List<string>();
            foreach (string d in rep.Docs) if (d != "Photo") cols.Add(d);
            cols.Add("Booth");
            cols.Add("Speech");

            // row key -> column -> fact path
            Dictionary<string, Dictionary<string, string>> cells = new Dictionary<string, Dictionary<string, string>>();
            foreach (KeyValuePair<string, FactVal> f in rep.Visible)
            {
                int cut = f.Key.IndexOf('/');
                string root = cut < 0 ? f.Key : f.Key.Substring(0, cut);
                string key = FieldKey(f.Key);
                if (key.Length == 0 || key == "Approval" || !cols.Contains(root)) continue;
                if (root == "Booth" && key != "Height" && key != "Weight") continue;
                if (root == "Speech" && key != "Purpose" && key != "Duration" && key != "Name") continue;
                if (Clean(f.Value).Length == 0) continue;
                if (!cells.ContainsKey(key)) cells[key] = new Dictionary<string, string>();
                cells[key][root] = f.Key;
            }
            cols.RemoveAll(delegate(string c)
            {
                foreach (Dictionary<string, string> row in cells.Values) if (row.ContainsKey(c)) return false;
                return true;
            });

            List<KeyValuePair<string, string>> rows = new List<KeyValuePair<string, string>>();
            foreach (string[] f in FieldOrder)
                if (cells.ContainsKey(f[0])) rows.Add(new KeyValuePair<string, string>(f[0], f[1]));
            List<string> extra = new List<string>(cells.Keys);
            extra.Sort(StringComparer.Ordinal);
            foreach (string key in extra)
            {
                bool listed = false;
                foreach (KeyValuePair<string, string> row in rows) if (row.Key == key) listed = true;
                if (!listed) rows.Add(new KeyValuePair<string, string>(key, key));
            }
            if (cols.Count == 0 || rows.Count == 0)
            {
                string none = Voice.Say("Nothing readable on these papers yet.");
                if (draw) Wrapped(none, t.Body, Theme.Faint, area.X, area.Y, area.Width);
                return Measure(none, t.Body, area.Width);
            }

            // Column widths: each takes what its longest value needs and the spare room is shared
            // out evenly; short of room, the papers give way and wrap.
            float pad = 3 * t.Px;
            float labelW = 0;
            foreach (KeyValuePair<string, string> row in rows) labelW = Math.Max(labelW, Width(row.Value, t.Body));
            labelW += 2 * pad;
            float markW = Width("\u2260", t.Bold) + 2 * pad;
            List<int[]>[] spans = new List<int[]>[rows.Count];
            for (int i = 0; i < rows.Count; i++) spans[i] = Spans(rep, cells[rows[i].Key], cols, rows[i].Key);
            float[] colW = new float[cols.Count], colMin = new float[cols.Count];
            float total = 0, paperTotal = 0, longest = Width("MMMMMMMMMMMMMMMMMMMM", t.Body);
            for (int c = 0; c < cols.Count; c++)
            {
                float w = 0;
                // A heading may take two lines, so its longest word is what it needs.
                foreach (string word in World.PaperName(cols[c]).ToUpperInvariant().Split(' ')) w = Math.Max(w, Width(word, t.Body));
                colMin[c] = w;
                for (int i = 0; i < rows.Count; i++)
                    foreach (int[] span in spans[i])
                    {
                        if (span[0] != c || span[1] != c) continue;
                        string text = CellText(rep, cols[c], rows[i].Key, cells[rows[i].Key][cols[c]]);
                        w = Math.Max(w, Width(text, t.Bold));
                        // A date or an ID number should not break, so no column is narrower than its longest word.
                        foreach (string word in text.Split(' ')) colMin[c] = Math.Max(colMin[c], Width(word, t.Bold));
                    }
                colW[c] = Math.Min(w, longest) + 2 * pad;
                colMin[c] = Math.Min(colMin[c], longest) + 2 * pad;
                total += colW[c];
                if (OwnPaper(cols[c])) paperTotal += colW[c];
            }
            float spare = area.Width - labelW - markW - total;
            if (spare >= 0)
            {
                for (int c = 0; c < cols.Count; c++) colW[c] += spare / cols.Count;
            }
            else if (paperTotal > 0)
            {
                // Take the shortfall from the papers' slack above their longest word, evenly.
                float slack = 0;
                for (int c = 0; c < cols.Count; c++) if (OwnPaper(cols[c])) slack += Math.Max(0, colW[c] - colMin[c]);
                float take = Math.Min(1f, slack > 0 ? -spare / slack : 1f);
                for (int c = 0; c < cols.Count; c++)
                    if (OwnPaper(cols[c])) colW[c] -= Math.Max(0, colW[c] - colMin[c]) * take;
                if (-spare > slack)
                {
                    // Still too wide: squeeze the papers anyway, and they wrap.
                    float rest = -spare - slack, papersNow = 0;
                    for (int c = 0; c < cols.Count; c++) if (OwnPaper(cols[c])) papersNow += colW[c];
                    float shrink = Math.Max(0.1f, (papersNow - rest) / papersNow);
                    for (int c = 0; c < cols.Count; c++)
                    {
                        if (!OwnPaper(cols[c])) continue;
                        colW[c] *= shrink;
                        if (!draw && colW[c] < Width("MMMMMM", t.Body) + 2 * pad) return float.MaxValue;
                    }
                }
            }

            // Lines each row needs: one, or two for a long value.
            int headLines = 1;
            for (int c = 0; c < cols.Count; c++)
                headLines = Math.Max(headLines, Math.Min(2, PixelFont.Wrap(World.PaperName(cols[c]).ToUpperInvariant(), t.Body, K, colW[c] - 2 * pad).Count));
            float[] colX = new float[cols.Count + 1];
            colX[0] = area.X + labelW + markW;
            for (int c = 0; c < cols.Count; c++) colX[c + 1] = colX[c] + colW[c];
            int[] lines = new int[rows.Count];
            for (int i = 0; i < rows.Count; i++)
            {
                lines[i] = 1;
                foreach (int[] span in spans[i])
                {
                    string path = cells[rows[i].Key][cols[span[0]]];
                    int n = PixelFont.Wrap(CellText(rep, cols[span[0]], rows[i].Key, path), rep.Marks(path) ? t.Bold : t.Body, K, colX[span[1] + 1] - colX[span[0]] - 2 * pad).Count;
                    if (n > 2 && !draw) return float.MaxValue;
                    lines[i] = Math.Max(lines[i], Math.Min(2, n));
                }
            }
            float headH = headLines * t.Lh + 2 * t.Px;
            float natural = headH;
            for (int i = 0; i < rows.Count; i++) natural += lines[i] * t.Lh + 2 * t.Px;
            if (!draw) return natural;

            // Too short for every row: hide rows nothing is wrong with, those only one paper
            // carries first, from the bottom up. A row with a finding always stays.
            int hidden = 0;
            if (natural > area.Height)
            {
                float room = area.Height - t.Lh;
                for (int pass = 0; pass < 2 && natural > room; pass++)
                    for (int i = rows.Count - 1; i >= 0 && natural > room; i--)
                    {
                        if (lines[i] == 0) continue;
                        Dictionary<string, string> at = cells[rows[i].Key];
                        bool flagged = false;
                        foreach (string path in at.Values) if (rep.Marks(path) || rep.MarksCleared(path)) flagged = true;
                        if (flagged || (pass == 0 && at.Count > 1)) continue;
                        natural -= lines[i] * t.Lh + 2 * t.Px;
                        lines[i] = 0;
                        hidden++;
                    }
            }
            int shownRows = rows.Count - hidden;

            // Spread the rows over the room there is, up to a line apart.
            float spread = hidden == 0 && area.Height > natural ? Math.Min(t.Lh, (area.Height - natural) / shownRows) : 0;
            float y = area.Y;
            float x0 = area.X + labelW + markW;
            float x = x0;
            for (int c = 0; c < cols.Count; c++)
            {
                Clipped(World.PaperName(cols[c]).ToUpperInvariant(), t.Body, OwnPaper(cols[c]) ? Theme.Ink : Theme.Blue, new RectangleF(x + pad, y, colW[c] - 2 * pad, headLines * t.Lh));
                x += colW[c];
            }
            y += headH;
            Rule(area.X, y - t.Px, area.Width, t.D);

            for (int i = 0; i < rows.Count; i++)
            {
                if (lines[i] == 0) continue;
                KeyValuePair<string, string> row = rows[i];
                Dictionary<string, string> at = cells[row.Key];
                float rowH = lines[i] * t.Lh + 2 * t.Px + spread;
                if (y + rowH > area.Bottom + t.Px) { hidden += shownRows; break; }
                shownRows--;
                bool bad = false, cleared = false;
                foreach (string path in at.Values)
                {
                    if (rep.Marks(path)) bad = true;
                    else if (rep.MarksCleared(path)) cleared = true;
                }
                float oneY = y + (rowH - t.Lh) / 2 + t.Px / 2;
                Line(row.Value, t.Body, Theme.Dim, area.X, oneY, labelW - pad);
                bool compared = Array.IndexOf(Comparable, row.Key) >= 0 && at.Count > 1;
                string mark = bad ? "\u2260" : cleared ? "~" : compared ? "=" : "";
                if (mark.Length > 0) Line(mark, t.Bold, bad ? Theme.Red : cleared ? Theme.Green : Theme.Faint, area.X + labelW, oneY, markW);

                foreach (int[] span in spans[i])
                {
                    string path = at[cols[span[0]]];
                    float sx = colX[span[0]], sw = colX[span[1] + 1] - sx;
                    bool marked = rep.Marks(path);
                    bool ok = !marked && rep.MarksCleared(path);
                    RectangleF cell = new RectangleF(sx + t.Px, y + t.Px, sw - 2 * t.Px, rowH - 2 * t.Px);
                    if (marked) Fill(cell, Theme.RedFill);
                    else if (ok) Fill(cell, Theme.GreenFill);
                    // Papers that agree share one cell, so a value that differs stands out.
                    else if (span[1] > span[0]) Fill(cell, Theme.Blend(Theme.Page, Theme.GreenFill, 0.55f));
                    string text = CellText(rep, cols[span[0]], row.Key, path);
                    TextStyle font = marked ? t.Bold : t.Body;
                    int n = Math.Min(2, PixelFont.Wrap(text, font, K, sw - 2 * pad).Count);
                    Clipped(text, font, marked ? Theme.Red : Theme.Ink, new RectangleF(sx + pad, y + (rowH - n * t.Lh) / 2 + t.Px / 2, sw - 2 * pad, n * t.Lh));
                }
                y += rowH;
                if (i + 1 < rows.Count) Fill(new RectangleF(area.X, y - L(1), area.Width, L(1)), Theme.Blend(Theme.Page, Theme.Cover, 0.35f));
            }
            if (hidden > 0)
            {
                Line(Voice.Say(hidden.ToString(CultureInfo.InvariantCulture) + (hidden == 1 ? " row" : " rows") + " with nothing wrong hidden: the window is short"), t.Body, Theme.Faint, area.X, y + t.Px, area.Width);
                y += t.Lh;
            }
            return y - area.Y;
        }

        // ---- right: the orders, the script and the rulebook ----

        private void Right(View v, View shown, RectangleF r, float gap)
        {
            Snapshot s = v.S;
            // Endless has no scripted entrants, so the panel is left out and the rest get its room.
            bool script = s.HasDay && !s.Endless;
            float innerW = r.Width - 2 * L(6 * Cd) - L(Gp);
            RectangleF probe = new RectangleF(0, 0, innerW, 0);
            int max = Fixed;
            bool brief = false;
            Func<Kit, float> orders = t => Chrome(Stock.Bulletin) + OrdersBody(v, probe, t, brief, false);
            Func<Kit, bool, float> book = (t, all) => Chrome(Stock.Book) + ReferenceBody(shown, probe, t, all, false);
            Func<Kit, float> story = t => Chrome(Stock.Printout) + ScriptBody(v, probe, t, false);

            // The biggest text that fits everything; failing that, the script is cut short.
            // Without a script, the rulebook has room for every nation.
            // With the booth empty the cross-check shows the whole rulebook, so it is not shown twice.
            bool bookHere = shown.S.HasTraveler;
            if (!bookHere) book = (t, all) => -gap;
            int d = 0;
            bool full = false;
            for (int n = max; n >= max && d == 0; n--)
            {
                Kit t = MakeKit(n);
                if (!script && bookHere && orders(t) + gap + book(t, true) <= r.Height) { d = n; full = true; }
                else if (orders(t) + gap + book(t, false) + (script ? gap + story(t) : 0) <= r.Height) d = n;
            }
            for (int n = max; n >= max && d == 0; n--)
            {
                Kit t = MakeKit(n);
                if (orders(t) + gap + book(t, false) + gap + Chrome(Stock.Printout) + 5 * t.Lh <= r.Height) d = n;
            }
            // A short window: orders that do not apply to this entrant take one line each, and
            // then the rulebook gives way, as the findings check the cities anyway.
            if (d == 0 && (script || bookHere))
            {
                brief = true;
                Kit t = MakeKit(max);
                if (orders(t) + gap + book(t, false) + (script ? gap + Chrome(Stock.Printout) + 5 * t.Lh : 0) <= r.Height) d = max;
            }
            bool showBook = bookHere;
            if (d == 0)
            {
                d = max;
                Kit t = MakeKit(d);
                showBook = bookHere && !script && orders(t) + gap + book(t, false) <= r.Height;
            }
            Kit kit = MakeKit(d);
            if (script && !brief && showBook && orders(kit) + gap + book(kit, true) + gap + story(kit) <= r.Height) full = true;
            if (!script && brief && showBook && orders(kit) + gap + book(kit, true) <= r.Height) full = true;

            float ordersH = !script && !showBook ? r.Height : orders(kit);
            RectangleF inner = Paper(new RectangleF(r.X, r.Y, r.Width, ordersH), "ORDERS OF THE DAY", null, Stock.Bulletin);
            OrdersBody(v, inner, kit, brief, true);
            float y = r.Y + ordersH + gap;
            float bookH = showBook ? book(kit, full) : 0;
            if (script)
            {
                float end = showBook ? r.Bottom - bookH - gap : r.Bottom;
                inner = Paper(new RectangleF(r.X, y, r.Width, end - y), "SCRIPTED EVENTS TODAY", null, Stock.Printout);
                ScriptBody(v, inner, kit, true);
                y = end + gap;
            }
            if (!showBook) return;
            inner = Paper(new RectangleF(r.X, y, r.Width, r.Bottom - y), "RULEBOOK", full ? "issuing cities, districts" : "cities, districts", Stock.Book);
            ReferenceBody(shown, inner, kit, full, true);
        }

        private sealed class Order
        {
            public string Who;
            public string Text;
            public Color Colour;
            public bool Active;
        }

        private static List<Order> Orders(Snapshot s, Report r)
        {
            List<Order> list = new List<Order>();
            bool known = s.HasTraveler && r.Nation.Length > 0;
            bool citizen = known && !r.Foreigner;
            bool foreigner = known && r.Foreigner;
            bool special = r.Purpose == "diplomat" || r.Purpose == "asylum";
            bool citizensOnly = s.HasRule("RuleArstotzkaOnly");
            Color ink = Theme.BulletinInk;

            string papers = "Passport";
            if (s.HasRule("RuleNeedIdCard")) papers += ", ID card";
            Add(list, "CITIZENS", papers, ink, citizen);

            if (citizensOnly) Add(list, "FOREIGNERS", "Deny. Citizens only today.", Theme.Red, foreigner);
            else
            {
                bool access = s.HasRule("RuleNeedAccessPermit");
                papers = "Passport";
                if (access) papers += ", access permit";
                else if (s.HasRule("RuleNeedEntryPermit")) papers += ", entry permit";
                else if (s.HasRule("RuleNeedEntryTicket")) papers += ", entry ticket";
                if (!access && s.HasRule("RuleNeedIdSupplement")) papers += ", ID supplement";
                Add(list, "FOREIGNERS", papers, ink, foreigner && !special);
                if (s.HasRule("RuleNeedWorkPermit")) Add(list, "WORKERS", "also a work pass", ink, foreigner && r.Purpose == "work");
                if (s.HasRule("RuleNeedDiplomaticAuth")) Add(list, "DIPLOMATS", "Passport, diplomatic authorization", ink, r.Purpose == "diplomat");
                if (s.HasRule("RuleNeedAsylumGrant")) Add(list, "ASYLUM", "Passport, grant of asylum; take fingerprints", ink, r.Purpose == "asylum");
            }
            if (s.HasRule("RuleNeedVaccineCert")) Add(list, "EVERYONE", "also a polio vaccine certificate", ink, known);

            foreach (string rule in s.Rules)
            {
                string banned = World.RuleNation(rule);
                if (banned != null) Add(list, "DENY", "All entrants from " + World.NationName(banned), Theme.Red, r.Nation == banned);
            }
            if (s.HasRule("RuleSearchKolechia")) Add(list, "SEARCH", "All Kolechians", Theme.Blue, r.Nation == "Kolechia");
            if (s.HasRule("RuleNoContraband")) Add(list, "DETAIN", "Weapons or contraband on the scan", Theme.Blue, false);
            if (s.Confiscation == "DistrictAltan") Add(list, "CONFISCATE", "Passports of Altan residents", Theme.Blue, false);
            if (s.Confiscation == "Native") Add(list, "CONFISCATE", "All Arstotzkan passports", Theme.Blue, citizen);
            return list;
        }

        private static void Add(List<Order> list, string who, string text, Color colour, bool active)
        {
            Order o = new Order();
            o.Who = who;
            o.Text = text;
            o.Colour = colour;
            o.Active = active;
            list.Add(o);
        }

        private float OrdersBody(View v, RectangleF inner, Kit t, bool brief, bool draw)
        {
            Snapshot s = v.S;
            List<Order> orders = s.HasDay ? Orders(s, v.R) : new List<Order>();
            if (orders.Count == 0)
            {
                string idle = Voice.Say("Waiting for a day to start.");
                if (draw) Wrapped(idle, t.Body, Theme.BulletinDim, inner.X, inner.Y, inner.Width);
                return Measure(idle, t.Body, inner.Width);
            }
            float whoW = 0;
            foreach (Order o in orders) whoW = Math.Max(whoW, Width(o.Who, t.Body));
            whoW += 4 * t.Px;
            // Names beside the orders, or above them if that is shorter.
            float beside = 0, above = 0;
            foreach (Order o in orders)
            {
                TextStyle style = o.Active && !brief ? t.Bold : t.Body;
                beside += brief && !o.Active ? t.Lh : Math.Max(t.Lh, Measure(o.Text, style, inner.Width - whoW));
                above += t.Lh + Measure(o.Text, style, inner.Width);
            }
            bool stacked = !brief && above < beside;
            float textX = stacked ? inner.X : inner.X + whoW, textW = inner.Right - textX;
            float y = inner.Y;
            foreach (Order o in orders)
            {
                TextStyle style = o.Active && !brief ? t.Bold : t.Body;
                bool oneLine = brief && !o.Active;
                float th = oneLine ? t.Lh : Measure(o.Text, style, textW);
                float h = stacked ? t.Lh + th : Math.Max(t.Lh, th);
                if (draw)
                {
                    bool plain = o.Colour == Theme.BulletinInk;
                    if (o.Active)
                    {
                        Fill(new RectangleF(inner.X - 3 * t.Px, y - t.Px, inner.Width + 6 * t.Px, h + t.Px), Theme.Blend(Theme.Sheet, Theme.Rule, 0.3f));
                        Fill(new RectangleF(inner.X - 3 * t.Px, y - t.Px, t.Px * 2, h + t.Px), plain ? Theme.Green : o.Colour);
                    }
                    Line(o.Who, t.Body, plain ? Theme.BulletinDim : o.Colour, inner.X, y, stacked ? inner.Width : whoW);
                    if (oneLine) Line(o.Text, style, o.Colour, textX, y, textW);
                    else Wrapped(o.Text, style, o.Colour, textX, stacked ? y + t.Lh : y, textW);
                }
                y += h + 2 * t.Px;
            }
            return y - inner.Y;
        }

        /// <summary>The day's script, printed out like an interrogation transcript.</summary>
        private float ScriptBody(View v, RectangleF inner, Kit t, bool draw)
        {
            Snapshot s = v.S;
            Color ink = Theme.PrintoutInk, dim = Theme.Blend(Theme.PrintoutInk, Theme.Printout, 0.4f);
            float y = inner.Y;
            if (!s.HasDay)
            {
                string idle = Voice.Say("Nothing yet.");
                if (draw) Wrapped(idle, t.Body, dim, inner.X, y, inner.Width);
                return Measure(idle, t.Body, inner.Width);
            }
            float indent = 5 * t.Px;
            foreach (string said in Story.DayNotes(s))
            {
                string note = Voice.Say(said);
                if (draw)
                {
                    Fill(new RectangleF(inner.X, y + 4 * t.Px, 2 * t.Px, 2 * t.Px), Theme.Amber);
                    Wrapped(note, t.Body, ink, inner.X + indent, y, inner.Width - indent);
                }
                y += Measure(note, t.Body, inner.Width - indent) + 2 * t.Px;
            }
            if (y > inner.Y)
            {
                if (draw) Rule(inner.X, y + t.Px, inner.Width, t.D);
                y += 4 * t.Px;
            }

            if (v.Upcoming.Count == 0)
            {
                string none = Voice.Say(s.NumMade > 0 ? "No scripted entrants left in today's line." : "No scripted entrants in today's line.");
                if (draw) Wrapped(none, t.Body, dim, inner.X, y, inner.Width);
                return y + Measure(none, t.Body, inner.Width) - inner.Y;
            }
            if (draw) Line("STILL TO COME", t.Body, dim, inner.X, y, inner.Width);
            y += t.Lh;
            float numW = Width("#00", t.Bold) + 3 * t.Px;
            for (int i = 0; i < v.Upcoming.Count; i++)
            {
                StoryNote note = Story.For(v.Upcoming[i].Value);
                if (note == null) continue;
                string what = Voice.Say(note.What);
                float w = inner.Width - numW;
                float h = Measure(note.Label, t.Bold, w) + Measure(what, t.Body, w) + 3 * t.Px;
                // Short of room, the rest are named on one line each, then counted.
                bool squeezed = draw && y + h > inner.Bottom;
                bool lastLine = y + 2 * t.Lh > inner.Bottom;
                if (squeezed && (lastLine && i < v.Upcoming.Count - 1 || y + t.Lh > inner.Bottom))
                {
                    Line("+ " + (v.Upcoming.Count - i).ToString(CultureInfo.InvariantCulture) + " more", t.Body, dim, inner.X, y, inner.Width);
                    break;
                }
                if (squeezed)
                {
                    Line("#" + v.Upcoming[i].Key.ToString(CultureInfo.InvariantCulture), t.Bold, note.Critical ? Theme.Red : Theme.Amber, inner.X, y, numW);
                    Line(note.Label, t.Bold, ink, inner.X + numW, y, w);
                    y += t.Lh;
                    // Whatever room is left (less a line for the count of the rest) takes the start of its description.
                    float left = inner.Bottom - y - (i < v.Upcoming.Count - 1 ? t.Lh : 0);
                    int lines = (int)Math.Floor(left / t.Lh + 0.01f);
                    if (lines > 0 && what.Length > 0)
                    {
                        Clipped(what, t.Body, dim, new RectangleF(inner.X + numW, y, w, lines * t.Lh));
                        y += Math.Min(lines * t.Lh, Measure(what, t.Body, w)) + 3 * t.Px;
                    }
                    continue;
                }
                if (draw)
                {
                    Line("#" + v.Upcoming[i].Key.ToString(CultureInfo.InvariantCulture), t.Bold, note.Critical ? Theme.Red : Theme.Amber, inner.X, y, numW);
                    float ty = y + Wrapped(note.Label, t.Bold, ink, inner.X + numW, y, w);
                    Wrapped(what, t.Body, dim, inner.X + numW, ty, w);
                }
                y += h;
            }
            return y - inner.Y;
        }

        /// <summary>
        /// Issuing cities and districts, with the entrant's nation and city lit: only the
        /// entrant's nation, or every nation when full. Returns the height it needs.
        /// </summary>
        private float ReferenceBody(View v, RectangleF inner, Kit t, bool full, bool draw)
        {
            string city = "", nation = "";
            FactVal issued;
            if (v.R.Visible.TryGetValue("Passport/IssuingCity", out issued)) city = Rules.Squash(issued.Text);
            nation = v.R.Nation;

            float labelW = Width("DISTRICTS", t.Body);
            foreach (string n in World.Nations) labelW = Math.Max(labelW, Width(World.NationName(n).ToUpperInvariant(), t.Bold));
            labelW += 4 * t.Px;
            bool stacked = labelW > inner.Width * 0.38f;
            float y = inner.Y;
            if (full)
            {
                foreach (string n in World.Nations)
                    y = Flow(World.NationName(n).ToUpperInvariant(), World.Cities[n], n == nation ? city : null, n == nation, inner, labelW, stacked, t, y, draw) + t.Px;
            }
            else if (nation.Length > 0 && World.Cities.ContainsKey(nation))
            {
                y = Flow(World.NationName(nation).ToUpperInvariant(), World.Cities[nation], city, false, inner, labelW, stacked, t, y, draw);
            }
            else
            {
                string idle = Voice.Say("The issuing cities of the entrant's nation appear here.");
                if (draw) Wrapped(idle, t.Body, Theme.Faint, inner.X, y, inner.Width);
                y += Measure(idle, t.Body, inner.Width);
            }
            if (draw) Rule(inner.X, y + t.Px, inner.Width, t.D);
            y += 4 * t.Px;
            y = Flow("DISTRICTS", World.Districts, null, false, inner, labelW, stacked, t, y, draw);
            return y - inner.Y;
        }

        /// <summary>A label and a list of names flowing after it, or under it when stacked. Returns the next y.</summary>
        private float Flow(string label, string[] names, string lit, bool here, RectangleF inner, float labelW, bool stacked, Kit t, float y, bool draw)
        {
            float top = y;
            float left = stacked ? inner.X : inner.X + labelW, right = inner.Right;
            float lineY = stacked ? y + t.Lh : y;
            float x = left;
            float space = Width(" ", t.Body) + t.Px;
            List<KeyValuePair<PointF, int>> spots = new List<KeyValuePair<PointF, int>>();
            for (int i = 0; i < names.Length; i++)
            {
                bool match = lit != null && lit.Length > 0 && Rules.Squash(names[i]) == lit;
                string text = names[i] + (i + 1 < names.Length ? "," : "");
                float w = Width(text, match ? t.Bold : t.Body);
                if (x > left && x + w > right) { x = left; lineY += t.Lh; }
                spots.Add(new KeyValuePair<PointF, int>(new PointF(x, lineY), i));
                x += w + space;
            }
            float bottom = lineY + t.Lh;
            if (draw)
            {
                if (here) Fill(new RectangleF(inner.X - 3 * t.Px, top - t.Px, inner.Width + 6 * t.Px, bottom - top + t.Px), Theme.Raised);
                Line(label, here ? t.Bold : t.Body, here ? Theme.Ink : Theme.Dim, inner.X, top, stacked ? inner.Width : labelW);
                foreach (KeyValuePair<PointF, int> spot in spots)
                {
                    string name = names[spot.Value];
                    bool match = lit != null && lit.Length > 0 && Rules.Squash(name) == lit;
                    string text = name + (spot.Value + 1 < names.Length ? "," : "");
                    PixelFont.Draw(g, text, spot.Key.X, spot.Key.Y, match ? t.Bold : t.Body, K, match ? Theme.Green : Theme.Ink);
                }
            }
            return bottom;
        }

        // ---- the callout: the same findings, on top of the game ----

        private float Callout(View v, bool flash)
        {
            Snapshot s = v.S;
            Report rep = v.R;
            g.Clear(Theme.Sheet);
            const float pad = 10, bar = 6, inset = 20;
            float textW = W - 2 * pad - inset - 10;

            string head, sub;
            Color colour, fill;
            Verdict(v, out head, out sub, out colour, out fill);
            sub = Voice.Say(sub);
            string who = (s.First + " " + s.Last).Trim();
            if (rep.Nation.Length > 0) who += "  /  " + World.NationName(rep.Nation);
            if (rep.Purpose.Length > 0 && rep.Purpose != "native") who += "  /  " + PurposeText(rep.Purpose);
            const float boxH = 74;
            Fill(new RectangleF(0, 0, W, boxH), fill);
            Fill(new RectangleF(0, 0, bar, boxH), colour);
            // A long verdict steps down a size rather than being cut short.
            if (Width(head, fBig) <= W - inset - pad) Line(head, fBig, colour, inset, 6, W - inset - pad);
            else Line(head, fHead, colour, inset, 12, W - inset - pad);
            Line(who, fSmall, Theme.Ink, inset, 46, W - inset - pad);
            float y = boxH + 8;

            StoryNote note = Story.For(s.SpecId);
            if (note != null)
            {
                Color c = note.Critical ? Theme.Red : Theme.Blue;
                float h = 8 + 20 + 32 + Measure(Voice.Say(note.Advice), fBody, textW) + 10;
                Fill(new RectangleF(pad, y, W - 2 * pad, h), Theme.Raised);
                Fill(new RectangleF(pad, y, bar, h), c);
                Line(note.Critical ? "SCRIPTED  /  A WRONG MOVE HERE COSTS YOU" : "SCRIPTED", fLabel, c, pad + inset, y + 8, textW);
                Line(note.Label, fHead, Theme.Ink, pad + inset, y + 28, textW);
                Wrapped(Voice.Say(note.Advice), fBody, Theme.Ink, pad + inset, y + 60, textW);
                y += h + 6;
            }

            List<Flag> flags = new List<Flag>(rep.Flags);
            flags.Sort(delegate(Flag a, Flag b) { return Rank(a.Severity).CompareTo(Rank(b.Severity)); });
            int shown = 0, more = 0;
            List<string> notes = new List<string>();
            foreach (Flag f in flags)
            {
                if (f.Severity == Severity.Cleared) continue;
                if (f.Severity == Severity.Info && !f.Loud) { notes.Add(f.Title); continue; }
                if (shown == 5) { more++; continue; }
                shown++;
                Color c = f.Loud ? Theme.Amber : Theme.Of(f.Severity);
                string inspect = Voice.Say(InspectLine(f)), detail = Voice.Say(f.Detail), advice = Voice.Say(f.Advice);
                float h = 8 + 20 + 32 + Measure(detail, fSmall, textW) + (advice.Length > 0 ? 6 + Measure(advice, fBody, textW) : 0)
                    + (inspect.Length > 0 ? 6 + Measure(inspect, fSmall, textW) : 0) + 10;
                Fill(new RectangleF(pad, y, W - 2 * pad, h), Theme.Raised);
                Fill(new RectangleF(pad, y, bar, h), c);
                float ty = y + 8;
                Line(Theme.TagOf(f.Severity), fLabel, c, pad + inset, ty, textW);
                ty += 20;
                Line(f.Title, fHead, Theme.Ink, pad + inset, ty, textW);
                ty += 32;
                ty += Wrapped(detail, fSmall, Theme.Dim, pad + inset, ty, textW);
                if (advice.Length > 0) ty += 6 + Wrapped(advice, fBody, Theme.Ink, pad + inset, ty + 6, textW);
                if (inspect.Length > 0) Wrapped(inspect, fSmall, Theme.Blue, pad + inset, ty + 6, textW);
                y += h + 6;
            }
            if (more > 0)
            {
                Line("+ " + more.ToString(CultureInfo.InvariantCulture) + " more on the desk screen", fBold, Theme.Amber, pad + inset, y, textW);
                y += 26;
            }
            for (int i = 0; i < notes.Count && i < 3; i++)
                y += Wrapped(notes[i], fSmall, Theme.Dim, pad + inset, y, textW) + 4;
            if (shown == 0 && note == null)
                y += Wrapped(sub, fSmall, Theme.Dim, pad + inset, y, textW) + 4;
            y += 6;

            float edge = flash ? 4 : 1;
            using (Pen pen = new Pen(flash ? colour : Theme.Cover, edge))
                g.DrawRectangle(pen, edge / 2, edge / 2, W - edge, y - edge);
            return y;
        }

        private static int Rank(Severity severity)
        {
            switch (severity)
            {
                case Severity.Detain: return 0;
                case Severity.Deny: return 1;
                case Severity.Interrogate: return 2;
                case Severity.Action: return 3;
                case Severity.Info: return 4;
                default: return 5;
            }
        }

        // ---- words ----

        private static string Today(View v)
        {
            FactVal now;
            if (v.S.Facts.TryGetValue("Bulletin/NowDate", out now))
            {
                string shown = Clean(now);
                if (shown.Length > 0 && shown.Length < 20 && !IsNumber(shown)) return shown;
            }
            if (v.S.Endless || v.S.DayId < 1) return "";
            return World.DateOfDay(v.S.DayId).ToString("d MMM yyyy", CultureInfo.InvariantCulture).ToUpperInvariant();
        }

        private static string NameOnPapers(Report rep)
        {
            foreach (string doc in rep.Docs)
            {
                FactVal v;
                if (rep.Visible.TryGetValue(doc + "/Name", out v))
                {
                    string name = Clean(v);
                    if (name.Length > 0) return name;
                }
            }
            return "";
        }

        private static string NameOrSomeone(View v)
        {
            string name = NameOnPapers(v.R);
            return name.Length > 0 ? name : "the last entrant";
        }

        private static string PurposeText(string purpose)
        {
            switch (purpose)
            {
                case "visit": return "visiting";
                case "transit": return "in transit";
                case "work": return "coming to work";
                case "immigrate": return "immigrating";
                case "diplomat": return "diplomat";
                case "asylum": return "seeking asylum";
                case "native": return "citizen returning";
                default: return purpose ?? "";
            }
        }

        private static bool IsNumber(string text)
        {
            double n;
            return Double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out n);
        }

        /// <summary>A value as one line of text: the page's own wording, line breaks flattened.</summary>
        public static string Clean(FactVal v)
        {
            string text = v.Display;
            if (text.Length == 0 && v.IsName) text = ((v.First ?? "") + " " + (v.Last ?? "")).Trim();
            if (text.IndexOf('\n') < 0 && text.IndexOf('\r') < 0 && text.IndexOf("  ", StringComparison.Ordinal) < 0) return text.Trim();
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            bool space = false;
            foreach (char c in text)
            {
                if (Char.IsWhiteSpace(c)) { space = sb.Length > 0; continue; }
                if (space) sb.Append(' ');
                space = false;
                sb.Append(c);
            }
            return sb.ToString();
        }

        // ---- paper ----

        private float PaperTop(Stock st)
        {
            float torn = st.Torn ? L(Gp) : 0;
            return st.Band ? L(20 * Cd) : torn + L(20 * Cd);
        }

        private float PaperBottom(Stock st)
        {
            return L(5 * Cd) + L(st.EdgeGp * Gp) + (st.Torn ? L(Gp) : 0);
        }

        /// <summary>Height a paper of this stock takes beyond what it holds.</summary>
        private float Chrome(Stock st)
        {
            return PaperTop(st) + PaperBottom(st);
        }

        /// <summary>
        /// A paper lying on the desk, casting a shadow, with its thickness showing along the
        /// bottom edge as the booth's papers do. Returns the room left inside.
        /// </summary>
        private RectangleF Paper(RectangleF r, string title, string aside, Stock st)
        {
            aside = Voice.Say(aside);
            float px = L(Gp), pad = L(6 * Cd);
            Fill(new RectangleF(r.X + 2 * px, r.Y + 2 * px, r.Width, r.Height), Theme.Shadow);
            Fill(r, st.Paper);
            if (st.Rough) Rough(r, st.Paper);
            if (st.EdgeGp > 0)
            {
                float e = st.EdgeGp * px;
                Fill(new RectangleF(r.X, r.Bottom - e, r.Width, e), st.Edge);
                if (st.EdgeGp == 1) Fill(new RectangleF(r.Right - e, r.Y, e, r.Height), st.Edge);
            }
            if (st.Torn) Torn(r);
            TextStyle ts = Ts(Cd);
            float right = r.Width - 2 * pad - (st.EdgeGp == 1 ? px : 0);
            if (st.Band)
            {
                float bandH = L(15 * Cd);
                Fill(new RectangleF(r.X, r.Y, r.Width, bandH), Theme.Cover);
                Line(title, ts, Theme.Page, r.X + pad, r.Y + L(3 * Cd), right);
                if (aside != null) Line(aside, ts, Theme.Raised, r.X + pad, r.Y + L(3 * Cd), right, StringAlignment.Far);
            }
            else
            {
                float ty = r.Y + (st.Torn ? px : 0) + L(4 * Cd);
                Line(title, ts, st.Title, r.X + pad, ty, right);
                if (aside != null) Line(aside, ts, Theme.Faint, r.X + pad, ty, right, StringAlignment.Far);
                Rule(r.X + pad, ty + L(11 * Cd), right, Math.Max(1, Cd / 2));
            }
            float top = PaperTop(st);
            return new RectangleF(r.X + pad, r.Y + top, right, r.Height - top - PaperBottom(st));
        }

        /// <summary>Specks and fibres, one game pixel each, like the entrants' papers.</summary>
        private void Rough(RectangleF r, Color paper)
        {
            const int n = 40;
            Color dark = Theme.Blend(paper, Theme.Cover, 0.2f), light = Theme.Blend(paper, Color.White, 0.45f);
            using (Bitmap tile = new Bitmap(n * Gp, n * Gp))
            {
                using (Graphics t = Graphics.FromImage(tile))
                using (SolidBrush bd = new SolidBrush(dark))
                using (SolidBrush bl = new SolidBrush(light))
                {
                    t.Clear(Color.Transparent);
                    Random rnd = new Random(1982);
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < n; x++)
                        {
                            double p = rnd.NextDouble();
                            if (p < 0.045) t.FillRectangle(bd, x * Gp, y * Gp, Gp * (rnd.NextDouble() < 0.35 ? 2 : 1), Gp);
                            else if (p < 0.075) t.FillRectangle(bl, x * Gp, y * Gp, Gp, Gp);
                        }
                }
                Matrix saved = g.Transform;
                g.ResetTransform();
                int x0 = (int)Math.Round(r.X * K), y0 = (int)Math.Round(r.Y * K);
                int x1 = (int)Math.Round(r.Right * K), y1 = (int)Math.Round(r.Bottom * K);
                using (TextureBrush brush = new TextureBrush(tile, WrapMode.Tile))
                {
                    brush.TranslateTransform(x0, y0);
                    g.FillRectangle(brush, x0, y0, x1 - x0, y1 - y0);
                }
                g.Transform = saved;
                saved.Dispose();
            }
        }

        /// <summary>A printout's perforated ends: a notch every other game pixel.</summary>
        private void Torn(RectangleF r)
        {
            float px = L(Gp);
            for (float x = r.X; x + px <= r.Right; x += 2 * px)
            {
                Fill(new RectangleF(x, r.Y, px, px), Theme.Back);
                Fill(new RectangleF(x + px, r.Bottom - px, px, px), Theme.Shadow);
            }
        }

        // ---- drawing ----

        private void Fill(RectangleF r, Color c)
        {
            using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, r);
        }

        /// <summary>A dotted line, as ruled on the bulletin, its dots this many screen pixels.</summary>
        private void Rule(float x, float y, float w, int dot)
        {
            int left = (int)Math.Round(x * K), right = (int)Math.Round((x + w) * K), top = (int)Math.Round(y * K);
            List<Rectangle> dots = new List<Rectangle>();
            for (int at = left; at + dot <= right; at += 2 * dot) dots.Add(new Rectangle(at, top, dot, dot));
            if (dots.Count == 0) return;
            Matrix saved = g.Transform;
            g.ResetTransform();
            using (SolidBrush b = new SolidBrush(Theme.Rule)) g.FillRectangles(b, dots.ToArray());
            g.Transform = saved;
            saved.Dispose();
        }

        private float Width(string text, TextStyle f)
        {
            return PixelFont.Width(text, f, K);
        }

        private float Measure(string text, TextStyle f, float w)
        {
            if (String.IsNullOrEmpty(text)) return 0;
            return PixelFont.Wrap(text, f, K, w).Count * PixelFont.LineHeight(f, K);
        }

        private float Wrapped(string text, TextStyle f, Color c, float x, float y, float w)
        {
            if (String.IsNullOrEmpty(text)) return 0;
            float lh = PixelFont.LineHeight(f, K);
            List<string> lines = PixelFont.Wrap(text, f, K, w);
            for (int i = 0; i < lines.Count; i++) PixelFont.Draw(g, lines[i], x, y + i * lh, f, K, c);
            return lines.Count * lh;
        }

        /// <summary>Wraps inside a fixed box and trims what does not fit.</summary>
        private void Clipped(string text, TextStyle f, Color c, RectangleF box)
        {
            float lh = PixelFont.LineHeight(f, K);
            List<string> lines = PixelFont.Wrap(text, f, K, box.Width);
            int room = Math.Max(1, (int)Math.Floor(box.Height / lh + 0.01f));
            for (int i = 0; i < lines.Count && i < room; i++)
            {
                string line = lines[i];
                if (i == room - 1 && lines.Count > room) line = PixelFont.Fit(line + " " + lines[i + 1], f, K, box.Width);
                PixelFont.Draw(g, line, box.X, box.Y + i * lh, f, K, c);
            }
        }

        private void Line(string text, TextStyle f, Color c, float x, float y, float w)
        {
            Line(text, f, c, x, y, w, StringAlignment.Near);
        }

        private void Line(string text, TextStyle f, Color c, float x, float y, float w, StringAlignment align)
        {
            if (String.IsNullOrEmpty(text) || w <= 0) return;
            string shown = PixelFont.Fit(text, f, K, w);
            float width = Width(shown, f);
            float at = align == StringAlignment.Far ? x + w - width : align == StringAlignment.Center ? x + (w - width) / 2 : x;
            PixelFont.Draw(g, shown, at, y, f, K, c);
        }
    }
}
