using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Inspector
{
    /// <summary>A size of pixel text: how many layout units one font pixel takes, bold, fixed width.</summary>
    internal sealed class TextStyle
    {
        public readonly float Size;
        public readonly bool Bold;
        public readonly bool Mono;

        public TextStyle(float size, bool bold, bool mono)
        {
            Size = size;
            Bold = bold;
            Mono = mono;
        }
    }

    /// <summary>
    /// A small pixel font, drawn here pixel by pixel so the app ships no font files and every
    /// letter lands on whole screen pixels at any size.
    ///
    /// Each glyph is 7 pixels to the top of a capital, with 2 more below the line for g, j, p,
    /// q and y. One line of the table is one glyph: the character, a space, then its rows from
    /// the top separated by '/', '#' for ink. Rows left out at the bottom are empty.
    /// </summary>
    internal static class PixelFont
    {
        private const int Rows = 9;
        /// <summary>Empty font pixels above each line and between lines.</summary>
        private const int Above = 1, Between = 2;

        private const string Table = @"
A .###./#...#/#...#/#####/#...#/#...#/#...#
B ####./#...#/#...#/####./#...#/#...#/####.
C .###./#...#/#..../#..../#..../#...#/.###.
D ####./#...#/#...#/#...#/#...#/#...#/####.
E #####/#..../#..../####./#..../#..../#####
F #####/#..../#..../####./#..../#..../#....
G .###./#...#/#..../#.###/#...#/#...#/.####
H #...#/#...#/#...#/#####/#...#/#...#/#...#
I ###/.#./.#./.#./.#./.#./###
J ..###/...#./...#./...#./...#./#..#./.##..
K #...#/#..#./#.#../##.../#.#../#..#./#...#
L #..../#..../#..../#..../#..../#..../#####
M #...#/##.##/#.#.#/#.#.#/#...#/#...#/#...#
N #...#/##..#/##..#/#.#.#/#..##/#..##/#...#
O .###./#...#/#...#/#...#/#...#/#...#/.###.
P ####./#...#/#...#/####./#..../#..../#....
Q .###./#...#/#...#/#...#/#.#.#/#..#./.##.#
R ####./#...#/#...#/####./#.#../#..#./#...#
S .###./#...#/#..../.###./....#/#...#/.###.
T #####/..#../..#../..#../..#../..#../..#..
U #...#/#...#/#...#/#...#/#...#/#...#/.###.
V #...#/#...#/#...#/#...#/#...#/.#.#./..#..
W #...#/#...#/#...#/#.#.#/#.#.#/##.##/#...#
X #...#/#...#/.#.#./..#../.#.#./#...#/#...#
Y #...#/#...#/.#.#./..#../..#../..#../..#..
Z #####/....#/...#./..#../.#.../#..../#####
a ...../...../.###./....#/.####/#...#/.####
b #..../#..../####./#...#/#...#/#...#/####.
c ..../..../.###/#.../#.../#.../.###
d ....#/....#/.####/#...#/#...#/#...#/.####
e ...../...../.###./#...#/#####/#..../.###.
f ..##/.#../###./.#../.#../.#../.#..
g ...../...../.####/#...#/#...#/#...#/.####/....#/.###.
h #..../#..../####./#...#/#...#/#...#/#...#
i #/./#/#/#/#/#
j ..#/.../..#/..#/..#/..#/..#/#.#/.#.
k #.../#.../#..#/#.#./##../#.#./#..#
l #./#./#./#./#./#./.#
m ...../...../##.#./#.#.#/#.#.#/#.#.#/#.#.#
n ...../...../####./#...#/#...#/#...#/#...#
o ...../...../.###./#...#/#...#/#...#/.###.
p ...../...../####./#...#/#...#/#...#/####./#..../#....
q ...../...../.####/#...#/#...#/#...#/.####/....#/....#
r ..../..../#.##/##../#.../#.../#...
s ...../...../.####/#..../.###./....#/####.
t .#../.#../###./.#../.#../.#../..##
u ...../...../#...#/#...#/#...#/#...#/.####
v ...../...../#...#/#...#/#...#/.#.#./..#..
w ...../...../#...#/#...#/#.#.#/#.#.#/.#.#.
x ...../...../#...#/.#.#./..#../.#.#./#...#
y ...../...../#...#/#...#/#...#/#...#/.####/....#/.###.
z ...../...../#####/...#./..#../.#.../#####
0 .###./#...#/#..##/#.#.#/##..#/#...#/.###.
1 .#./##./.#./.#./.#./.#./###
2 .###./#...#/....#/...#./..#../.#.../#####
3 .###./#...#/....#/..##./....#/#...#/.###.
4 ...#./..##./.#.#./#..#./#####/...#./...#.
5 #####/#..../####./....#/....#/#...#/.###.
6 .###./#..../#..../####./#...#/#...#/.###.
7 #####/....#/...#./..#../..#../..#../..#..
8 .###./#...#/#...#/.###./#...#/#...#/.###.
9 .###./#...#/#...#/.####/....#/....#/.###.
. ./././././.#
, ../../../../../.#/.#/#.
: ./././#/./././#
; ../../.#/../../../.#/#.
! #/#/#/#/#/./#
? .###./#...#/....#/...#./..#../...../..#..
' #/#
"" #.#/#.#
- ..../..../..../####
+ ...../..#../..#../#####/..#../..#..
= ..../..../####/..../####
* ...../#.#.#/.###./#####/.###./#.#.#
/ ....#/....#/...#./..#../.#.../#..../#....
\ #..../#..../.#.../..#../...#./....#/....#
( ..#/.#./#../#../#../.#./..#
) #../.#./..#/..#/..#/.#./#..
[ ###/#../#../#../#../#../###
] ###/..#/..#/..#/..#/..#/###
{ ..##/.#../.#../#.../.#../.#../..##
} ##../..#./..#./...#/..#./..#./##..
< ...#/..#./.#../#.../.#../..#./...#
> #.../.#../..#./...#/..#./.#../#...
_ ...../...../...../...../...../...../...../#####
# .#.#./.#.#./#####/.#.#./#####/.#.#./.#.#.
% ##..#/##..#/...#./..#../.#.../#..##/#..##
& .##../#..#./#.#../.#.../#.#.#/#..#./.##.#
@ .###./#...#/#.###/#.#.#/#.###/#..../.###.
$ ..#../.####/#.#../.###./..#.#/####./..#..
^ ..#../.#.#./#...#
` #./.#
| #/#/#/#/#/#/#/#/#
~ ...../...../.#.../#.#.#/...#.
";

        /// <summary>The not-equal sign, kept out of the table so the source stays plain ASCII.</summary>
        private const string NotEqual = "≠ ....#/...#./#####/..#../#####/.#.../#....";

        private sealed class Glyph
        {
            public int Width;
            public bool[,] Ink;
        }

        private static readonly Dictionary<char, Glyph> Glyphs = Parse();

        private static Dictionary<char, Glyph> Parse()
        {
            Dictionary<char, Glyph> map = new Dictionary<char, Glyph>();
            foreach (string raw in (Table + "\n" + NotEqual).Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length < 3) continue;
                char key = line[0];
                string body = line.Substring(2);
                string[] rows = body.Split('/');
                int width = 0;
                foreach (string row in rows) width = Math.Max(width, row.Length);
                Glyph g = new Glyph();
                g.Width = width;
                g.Ink = new bool[Rows, width];
                for (int y = 0; y < rows.Length && y < Rows; y++)
                    for (int x = 0; x < rows[y].Length; x++)
                        g.Ink[y, x] = rows[y][x] == '#';
                map[key] = g;
            }
            return map;
        }

        private static Glyph Get(char c)
        {
            Glyph g;
            if (Glyphs.TryGetValue(c, out g)) return g;
            if (Glyphs.TryGetValue(Char.ToUpperInvariant(c), out g)) return g;
            return Glyphs['?'];
        }

        /// <summary>Screen pixels per font pixel: the style's size at this scale, to a whole number.</summary>
        public static int Dot(TextStyle style, float k)
        {
            int p = (int)Math.Floor(style.Size * k + 0.5f);
            return p < 1 ? 1 : p;
        }

        /// <summary>A space that does not break a line: words in quotes are kept together with it.</summary>
        private const char Nbsp = (char)0xA0;

        private static int Advance(char c, TextStyle style)
        {
            int extra = style.Bold ? 1 : 0;
            if (style.Mono) return 6 + extra;
            if (c == ' ' || c == Nbsp) return 3;
            return Get(c).Width + 1 + extra;
        }

        /// <summary>Width in layout units.</summary>
        public static float Width(string text, TextStyle style, float k)
        {
            if (String.IsNullOrEmpty(text)) return 0;
            int units = 0;
            foreach (char c in text) units += Advance(c, style);
            return (units - 1) * Dot(style, k) / k;
        }

        /// <summary>One line, from the top of its space to the top of the next, in layout units.</summary>
        public static float LineHeight(TextStyle style, float k)
        {
            return (Above + Rows + Between) * Dot(style, k) / k;
        }

        /// <summary>The text, cut short with "..." if it is wider than the room.</summary>
        public static string Fit(string text, TextStyle style, float k, float room)
        {
            if (String.IsNullOrEmpty(text) || Width(text, style, k) <= room) return text ?? "";
            int n = text.Length;
            while (n > 0 && Width(text.Substring(0, n).TrimEnd() + "...", style, k) > room) n--;
            return n == 0 ? "" : text.Substring(0, n).TrimEnd() + "...";
        }

        /// <summary>Breaks text into lines no wider than the room, at spaces where it can.</summary>
        /// <summary>Joins the words of a quoted phrase, such as "SLIM FIGURE", so they wrap as one.</summary>
        private static string KeepQuotes(string text)
        {
            if (text.IndexOf('"') < 0) return text;
            char[] chars = text.ToCharArray();
            bool quoted = false;
            for (int i = 0; i < chars.Length; i++)
            {
                if (chars[i] == '"') quoted = !quoted;
                else if (quoted && chars[i] == ' ') chars[i] = Nbsp;
            }
            return new string(chars);
        }

        public static List<string> Wrap(string text, TextStyle style, float k, float room)
        {
            List<string> lines = new List<string>();
            if (String.IsNullOrEmpty(text)) return lines;
            foreach (string paragraph in text.Replace("\r", "").Split('\n'))
            {
                string line = "";
                List<string> words = new List<string>(KeepQuotes(paragraph).Split(' '));
                for (int i = 0; i < words.Count; i++)
                {
                    string word = words[i];
                    if (word.Length == 0) continue;
                    // A quoted phrase too long for a line of its own breaks like any other words.
                    if (word.IndexOf(Nbsp) >= 0 && Width(word, style, k) > room)
                    {
                        words.InsertRange(i + 1, word.Split(Nbsp));
                        continue;
                    }
                    string tried = line.Length == 0 ? word : line + " " + word;
                    if (Width(tried, style, k) <= room) { line = tried; continue; }
                    if (line.Length > 0) lines.Add(line);
                    line = word;
                    // A word wider than the room on its own is broken where it has to be.
                    while (Width(line, style, k) > room && line.Length > 1)
                    {
                        int n = line.Length - 1;
                        while (n > 1 && Width(line.Substring(0, n), style, k) > room) n--;
                        lines.Add(line.Substring(0, n));
                        line = line.Substring(n);
                    }
                }
                lines.Add(line);
            }
            return lines;
        }

        /// <summary>
        /// Draws one line with its top left at (x, y) in layout units. g is scaled by k; the
        /// pixels are placed on whole screen pixels so the letters stay sharp.
        /// </summary>
        public static void Draw(Graphics g, string text, float x, float y, TextStyle style, float k, Color colour)
        {
            if (String.IsNullOrEmpty(text)) return;
            int p = Dot(style, k);
            int left = (int)Math.Round(x * k);
            int top = (int)Math.Round(y * k) + Above * p;
            List<Rectangle> dots = new List<Rectangle>();
            int at = left;
            int w = style.Bold ? 2 * p : p;
            foreach (char c in text)
            {
                if (c != ' ' && c != Nbsp)
                {
                    Glyph glyph = Get(c);
                    int shift = style.Mono ? (5 - glyph.Width + 1) / 2 : 0;
                    for (int row = 0; row < Rows; row++)
                        for (int col = 0; col < glyph.Width; col++)
                            if (glyph.Ink[row, col]) dots.Add(new Rectangle(at + (col + shift) * p, top + row * p, w, p));
                }
                at += Advance(c, style) * p;
            }
            if (dots.Count == 0) return;

            Matrix saved = g.Transform;
            SmoothingMode smoothing = g.SmoothingMode;
            g.ResetTransform();
            g.SmoothingMode = SmoothingMode.None;
            using (SolidBrush brush = new SolidBrush(colour)) g.FillRectangles(brush, dots.ToArray());
            g.SmoothingMode = smoothing;
            g.Transform = saved;
            saved.Dispose();
        }
    }
}
