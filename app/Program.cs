using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("Automation for Arstotzka")]
[assembly: AssemblyProduct("Automation for Arstotzka")]
[assembly: AssemblyDescription("Inspection desk for Papers, Please. Reads the game's memory only.")]
[assembly: AssemblyVersion("0.1.0.0")]
[assembly: AssemblyFileVersion("0.1.0.0")]
[assembly: AssemblyInformationalVersion("0.1.0-initialalpha")]

namespace Inspector
{
    /// <summary>
    /// AutoPapersPlease.exe                              the live window
    ///   --overlay                                       also start with the callout on top of the game
    ///   --with-game game.exe [its arguments]            start the game, open the window beside it, and
    ///                                                   close with it (Steam: --with-game %command%)
    ///   --replay capture.json                           the window, showing a saved capture
    ///   --shot out.png [--replay capture.json] [--size 1920x1040] [--game-pixel 3] [--arstotzka]
    ///                                                   draw one frame to a picture and exit
    ///     [--then next.json]                            ...the frame for next.json, drawn after the
    ///                                                   capture, as the window would show it
    ///   --shot out.png --callout [--replay capture.json] draw only the callout the overlay shows
    ///   --dump out.json                                 write what the game holds right now
    ///   --check capture.json out.txt                    run the cross-check, write the findings
    ///   --test folder out.txt                           check every capture against its "expect"
    /// </summary>
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;

            // From Steam's launch options: everything after --with-game is the game's own command.
            Process game = null;
            int with = Array.IndexOf(args, "--with-game");
            if (with >= 0)
            {
                game = StartGame(args, with + 1);
                if (game == null) return 1;
                string[] own = new string[with];
                Array.Copy(args, own, with);
                args = own;
            }

            string dump = Value(args, "--dump");
            if (dump != null) return Dump(dump);
            string check = Value(args, "--check");
            if (check != null) return Check(check, Last(args));
            string test = Value(args, "--test");
            if (test != null) return Test(test, Last(args));

            Snapshot fixture = null;
            string replay = Value(args, "--replay");
            if (replay != null) fixture = Snapshot.FromJson(Json.Parse(File.ReadAllText(replay)));

            string shot = Value(args, "--shot");
            // The ministry's voice for a picture, as L gives it in the window.
            if (Has(args, "--arstotzka")) Voice.Arstotzka = true;
            if (shot != null) return Shoot(shot, fixture, Value(args, "--then"), Value(args, "--size"), Value(args, "--game-pixel"), Has(args, "--callout"));

            bool first;
            using (Mutex instance = new Mutex(true, "Local\\AutoPapersPlease.App" + (fixture != null ? ".Replay" : ""), out first))
            {
                if (!first)
                {
                    // The window is already open. Stay until the game closes, so Steam sees it running.
                    if (game != null) game.WaitForExit();
                    return 0;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (InspectorForm form = new InspectorForm(Settings.Load(), fixture, Has(args, "--overlay"), game))
                    Application.Run(form);
                GC.KeepAlive(instance);
            }
            return 0;
        }

        /// <summary>
        /// Starts the command Steam handed over, from the game's own folder and with Steam's
        /// environment, which this process inherited. Says so and returns null if it cannot.
        /// </summary>
        private static Process StartGame(string[] args, int from)
        {
            if (from >= args.Length)
            {
                MessageBox.Show("--with-game needs the game's command after it. In Steam's launch options that is:\n\n\"" +
                    Application.ExecutablePath + "\" --with-game %command%", "Glorious Automation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }
            StringBuilder rest = new StringBuilder();
            for (int i = from + 1; i < args.Length; i++)
            {
                if (rest.Length > 0) rest.Append(' ');
                rest.Append(Quote(args[i]));
            }
            try
            {
                ProcessStartInfo info = new ProcessStartInfo(args[from], rest.ToString());
                info.UseShellExecute = false;
                info.WorkingDirectory = Path.GetDirectoryName(Path.GetFullPath(args[from]));
                return Process.Start(info);
            }
            catch (Exception e)
            {
                if (!(e is Win32Exception || e is IOException || e is ArgumentException || e is InvalidOperationException || e is NotSupportedException)) throw;
                MessageBox.Show("Could not start the game:\n" + args[from] + "\n\n" + e.Message, "Glorious Automation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }
        }

        /// <summary>One argument, quoted the way Windows programs split their command line.</summary>
        private static string Quote(string arg)
        {
            if (arg.Length > 0 && arg.IndexOfAny(new[] { ' ', '\t', '"' }) < 0) return arg;
            StringBuilder sb = new StringBuilder("\"");
            int slashes = 0;
            foreach (char c in arg)
            {
                if (c == '\\') { slashes++; continue; }
                sb.Append('\\', c == '"' ? slashes * 2 + 1 : slashes);
                slashes = 0;
                sb.Append(c);
            }
            sb.Append('\\', slashes * 2).Append('"');
            return sb.ToString();
        }

        /// <summary>Reads the game until it answers, for up to ten seconds.</summary>
        private static Snapshot ReadLive()
        {
            using (GameReader reader = new GameReader())
            {
                Snapshot s = reader.Read();
                DateTime until = DateTime.UtcNow.AddSeconds(10);
                while ((s.Status == "nogame" || s.Status == "starting") && DateTime.UtcNow < until)
                {
                    Thread.Sleep(500);
                    s = reader.Read();
                }
                return s;
            }
        }

        private static int Dump(string path)
        {
            Snapshot s = ReadLive();
            Dictionary<string, object> o = s.ToJson();
            if (s.Detail.Length > 0) o["detail"] = s.Detail;
            File.WriteAllText(path, Json.Write(o));
            return s.Status == "nogame" ? 1 : 0;
        }

        private static int Shoot(string path, Snapshot fixture, string then, string sizeText, string pixelText, bool callout)
        {
            if (callout) return ShootCallout(path, fixture);
            Size size = new Size(1920, 1040);
            string[] parts = (sizeText ?? "").Split('x');
            int w, h;
            if (parts.Length == 2 && Int32.TryParse(parts[0], out w) && Int32.TryParse(parts[1], out h) && w > 0 && h > 0) size = new Size(w, h);

            int gamePixel;
            if (!Int32.TryParse(pixelText ?? "", out gamePixel)) gamePixel = 0;
            LineWatch line = new LineWatch();
            View view = InspectorForm.Compose(fixture ?? ReadLive(), line, fixture != null);
            if (then != null) view = InspectorForm.Compose(Snapshot.FromJson(Json.Parse(File.ReadAllText(then))), line, true);
            using (Bitmap bitmap = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb))
            {
                using (Graphics g = Graphics.FromImage(bitmap)) Painter.Draw(g, size, view, 1f, gamePixel);
                bitmap.Save(path, ImageFormat.Png);
            }
            return 0;
        }

        /// <summary>The callout alone, at the size it has on a 1080-line game window.</summary>
        private static int ShootCallout(string path, Snapshot fixture)
        {
            View view = InspectorForm.Compose(fixture ?? ReadLive(), new LineWatch(), fixture != null);
            Size size;
            using (Bitmap scratch = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(scratch))
                size = Painter.DrawCallout(g, view, 1f, false);
            using (Bitmap bitmap = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb))
            {
                using (Graphics g = Graphics.FromImage(bitmap)) Painter.DrawCallout(g, view, 1f, false);
                bitmap.Save(path, ImageFormat.Png);
            }
            return 0;
        }

        private static string Describe(Report r)
        {
            StringBuilder sb = new StringBuilder();
            foreach (Flag f in r.Flags)
                sb.Append(f.Severity.ToString().ToUpperInvariant()).Append(' ').Append(f.Code).Append(" | ").Append(f.Title).Append(" | ")
                    .Append(f.Detail).Append(" | ").Append(String.Join(",", f.Paths.ToArray()))
                    .Append(f.Inspect.Length > 0 ? " | " + f.Inspect : "").Append("\r\n");
            if (r.Flags.Count == 0) sb.Append(r.Waiting ? "(waiting for papers)\r\n" : "(no discrepancy found)\r\n");
            if (r.Unsaid.Count > 0) sb.Append("(awaiting answers: ").Append(String.Join(", ", r.Unsaid.ToArray())).Append(")\r\n");
            return sb.ToString();
        }

        private static int Check(string capture, string output)
        {
            Snapshot s = Snapshot.FromJson(Json.Parse(File.ReadAllText(capture)));
            File.WriteAllText(output, Describe(Rules.Evaluate(s)));
            return 0;
        }

        /// <summary>
        /// Each capture in the folder may carry "expect": the codes of the flags that should
        /// come out, cleared and informational ones aside. Order does not matter; count does.
        /// </summary>
        private static int Test(string folder, string output)
        {
            StringBuilder sb = new StringBuilder();
            int failed = 0, ran = 0;
            string[] files = Directory.GetFiles(folder, "*.json");
            Array.Sort(files, StringComparer.Ordinal);
            foreach (string file in files)
            {
                object node = Json.Parse(File.ReadAllText(file));
                if (Json.Get(node, "expect") == null) continue;
                ran++;
                List<string> expect = Json.Strings(node, "expect");
                expect.Sort(StringComparer.Ordinal);
                Report r = Rules.Evaluate(Snapshot.FromJson(node));
                List<string> got = new List<string>();
                foreach (Flag f in r.Flags)
                    if (f.Severity == Severity.Detain || f.Severity == Severity.Deny || f.Severity == Severity.Interrogate || f.Severity == Severity.Action) got.Add(f.Code);
                got.Sort(StringComparer.Ordinal);
                bool ok = String.Join(",", got.ToArray()) == String.Join(",", expect.ToArray());
                if (Json.Get(node, "expectUnsaid") != null)
                {
                    List<string> unsaid = Json.Strings(node, "expectUnsaid");
                    if (String.Join(",", unsaid.ToArray()) != String.Join(",", r.Unsaid.ToArray()))
                    {
                        ok = false;
                        got.Add("unsaid=" + String.Join("+", r.Unsaid.ToArray()));
                    }
                }
                string script = Json.Str(node, "expectScript");
                if (script != null)
                {
                    Snapshot s = Snapshot.FromJson(node);
                    StoryNote note = s.HasTraveler ? Story.For(s.SpecId) : null;
                    if ((note == null ? "" : note.Label) != script) { ok = false; got.Add("script=" + (note == null ? "none" : note.Label)); }
                }
                if (!ok) failed++;
                sb.Append(ok ? "PASS  " : "FAIL  ").Append(Path.GetFileNameWithoutExtension(file));
                if (!ok) sb.Append("\r\n      expected: ").Append(String.Join(",", expect.ToArray())).Append("\r\n      got:      ").Append(String.Join(",", got.ToArray()));
                sb.Append("\r\n");
            }
            sb.Append(ran - failed).Append(" of ").Append(ran).Append(" passed\r\n");
            File.WriteAllText(output, sb.ToString());
            return failed;
        }

        private static string Value(string[] args, string name)
        {
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }

        private static bool Has(string[] args, string name)
        {
            return Array.IndexOf(args, name) >= 0;
        }

        private static string Last(string[] args)
        {
            return args[args.Length - 1];
        }
    }
}
