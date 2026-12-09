using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Inspector
{
    /// <summary>
    /// What has to carry over from one poll to the next.
    ///
    /// The line: the game keeps the day's scripted entrants as a list of identifiers and counts
    /// along it (the list does not shrink), so the entries past "made so far" are still ahead.
    ///
    /// The desk: the game only lists the papers lying on the desk right now. Once a paper is
    /// handed back its values have still been seen, so the kinds each entrant has shown are
    /// remembered until the next entrant; otherwise returning a stamped passport would read
    /// as "no passport".
    /// </summary>
    internal sealed class LineWatch
    {
        private int day = -1;
        private int lastCount = -1;
        private bool consumed;
        private string entrant = "";
        private readonly List<string> shown = new List<string>();
        /// <summary>The last entrant who handed papers over, kept on the desk once they have gone.</summary>
        public View Last;

        public void Remember(Snapshot s)
        {
            string key = s.TravelerKey;
            if (key != entrant) { entrant = key; shown.Clear(); }
            if (key.Length == 0) return;
            foreach (string doc in World.EntrantDocs)
                if (!shown.Contains(doc) && s.OnDesk(doc)) shown.Add(doc);
            s.Seen = new List<string>(shown);
        }

        public List<KeyValuePair<int, string>> Upcoming(Snapshot s)
        {
            List<KeyValuePair<int, string>> list = new List<KeyValuePair<int, string>>();
            if (!s.HasDay || s.Endless) return list;
            if (s.DayId != day) { day = s.DayId; lastCount = -1; consumed = false; }
            if (lastCount >= 0 && s.TravelerIds.Count < lastCount) consumed = true;
            lastCount = s.TravelerIds.Count;

            int skip = consumed ? 0 : Math.Min(s.NumMade, s.TravelerIds.Count);
            for (int i = skip; i < s.TravelerIds.Count; i++)
            {
                string id = (s.TravelerIds[i] ?? "").Trim();
                if (Story.For(id) != null) list.Add(new KeyValuePair<int, string>(s.NumMade + 1 + (i - skip), id));
            }
            return list;
        }
    }

    /// <summary>
    /// The window: one custom-painted surface, repainted whenever the game changes.
    ///
    /// A background thread polls the game four times a second and hands over a finished View;
    /// the window only ever draws the latest one.
    /// </summary>
    internal sealed class InspectorForm : Form
    {
        private readonly Settings settings;
        private readonly Snapshot fixture;
        private readonly LineWatch line = new LineWatch();
        private Thread poller;
        private volatile bool closing;
        private volatile View view = new View();
        private volatile string toast = "";
        private DateTime toastUntil = DateTime.MinValue;

        private readonly bool startWithOverlay;
        /// <summary>The game, when this app started it for Steam; the window closes with it.</summary>
        private readonly Process game;
        private OverlayForm overlay;

        // Ctrl+Alt+O and Ctrl+Alt+P work from inside the game, where this window has no keyboard.
        [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
        [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr window, int id);
        private const int HotKeyMessage = 0x0312, HotToggle = 1, HotCorner = 2;
        private const uint ModAlt = 0x1, ModControl = 0x2, ModNoRepeat = 0x4000;

        private bool borderless;
        private FormBorderStyle previousBorder;
        private FormWindowState previousState;
        private Rectangle previousBounds;

        public InspectorForm(Settings settings, Snapshot fixture, bool overlay, Process game)
        {
            this.settings = settings;
            Voice.Arstotzka = settings.Arstotzka;
            this.fixture = fixture;
            this.game = game;
            // With one display there is no second screen to look at, so the overlay is the default.
            startWithOverlay = overlay || (settings.OverlayChosen ? settings.Overlay : Screen.AllScreens.Length == 1);
            Text = "Glorious Automation - Inspection Desk";
            BackColor = Theme.Back;
            MinimumSize = new Size(960, 600);
            KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Icon = MakeIcon();
            Place();
            if (fixture != null) view = Build(fixture, true);
        }

        /// <summary>One frame's worth of everything, from one snapshot.</summary>
        public static View Compose(Snapshot s, LineWatch line, bool replay)
        {
            View v = new View();
            v.S = s;
            v.Replay = replay;
            try
            {
                line.Remember(s);
                v.R = Rules.Evaluate(s);
            }
            catch (Exception e)
            {
                // A value in a shape the rules did not expect. Say so instead of going blank.
                v.R = new Report();
                v.R.Flags.Add(new Flag(Severity.Info, "CHECK-ERROR", "The cross-check hit something unexpected",
                    e.GetType().Name + ": " + e.Message, "Press F9 to save a capture of this entrant so it can be fixed."));
            }
            v.Upcoming = line.Upcoming(s);
            if (s.HasTraveler && v.R.Docs.Count > 0) line.Last = v;
            else if (!s.HasDay) line.Last = null;
            else if (!s.HasTraveler && line.Last != null && line.Last.S.DayId == s.DayId && line.Last.S.Endless == s.Endless) v.Last = line.Last;
            return v;
        }

        private View Build(Snapshot s, bool replay)
        {
            View v = Compose(s, line, replay);
            v.Toast = toast;
            return v;
        }

        // ---- where the window goes ----

        /// <summary>
        /// Opens filling a display that is not the one the game is on: where it was last time,
        /// else the first display that is not the primary.
        /// </summary>
        private void Place()
        {
            Screen target = null;
            if (settings.HasWindow)
            {
                foreach (Screen screen in Screen.AllScreens)
                    if (screen.Bounds.Contains(settings.WindowX + 40, settings.WindowY + 40)) target = screen;
            }
            if (target == null)
            {
                foreach (Screen screen in Screen.AllScreens)
                    if (!screen.Primary) { target = screen; break; }
            }
            if (target == null) target = Screen.PrimaryScreen;

            StartPosition = FormStartPosition.Manual;
            Rectangle area = target.WorkingArea;
            Bounds = new Rectangle(area.X + area.Width / 8, area.Y + area.Height / 8, area.Width * 3 / 4, area.Height * 3 / 4);
            WindowState = FormWindowState.Maximized;
        }

        private void ToggleBorderless()
        {
            if (!borderless)
            {
                previousBorder = FormBorderStyle;
                previousState = WindowState;
                previousBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
                Screen screen = Screen.FromControl(this);
                WindowState = FormWindowState.Normal;
                FormBorderStyle = FormBorderStyle.None;
                Bounds = screen.Bounds;
                borderless = true;
            }
            else
            {
                FormBorderStyle = previousBorder;
                Bounds = previousBounds;
                WindowState = previousState;
                borderless = false;
            }
        }

        private void NextDisplay()
        {
            Screen[] screens = Screen.AllScreens;
            if (screens.Length < 2) { Say("Only one display is connected."); return; }
            int here = Array.IndexOf(screens, Screen.FromControl(this));
            Screen next = screens[(here + 1) % screens.Length];
            if (borderless) { Bounds = next.Bounds; return; }
            WindowState = FormWindowState.Normal;
            Rectangle area = next.WorkingArea;
            Bounds = new Rectangle(area.X + area.Width / 8, area.Y + area.Height / 8, area.Width * 3 / 4, area.Height * 3 / 4);
            WindowState = FormWindowState.Maximized;
        }

        // ---- the game ----

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (startWithOverlay) SetOverlay(true, false);
            if (game != null)
            {
                game.EnableRaisingEvents = true;
                game.Exited += delegate
                {
                    try { BeginInvoke((MethodInvoker)Close); }
                    catch (InvalidOperationException) { }
                };
                if (game.HasExited) Close();
            }
            if (fixture != null) return;
            poller = new Thread(Poll);
            poller.IsBackground = true;
            poller.Name = "game reader";
            poller.Start();
        }

        private void Poll()
        {
            using (GameReader reader = new GameReader())
            {
                string last = null;
                while (!closing)
                {
                    Snapshot s = reader.Read();
                    string now = Json.Write(s.ToJson()) + "|" + s.Detail + "|" + toast;
                    if (now != last)
                    {
                        last = now;
                        view = Build(s, false);
                        try { BeginInvoke((MethodInvoker)Repaint); }
                        catch (InvalidOperationException) { return; }
                    }
                    if (toast.Length > 0 && DateTime.UtcNow > toastUntil) toast = "";
                    Thread.Sleep(250);
                }
            }
        }

        // ---- the callout on top of the game ----

        private void Repaint()
        {
            Invalidate();
            if (overlay != null) overlay.Present(view);
        }

        private void SetOverlay(bool on, bool say)
        {
            if (on && overlay == null)
            {
                overlay = new OverlayForm(settings, fixture != null);
                overlay.Present(view);
            }
            else if (!on && overlay != null)
            {
                overlay.Close();
                overlay.Dispose();
                overlay = null;
            }
            if (say)
            {
                settings.Overlay = on;
                settings.OverlayChosen = true;
                settings.Save();
            }
            if (say) Say(on ? "Overlay on: " + OverlayForm.Corners[settings.Corner % 4] + " of the game. Ctrl+Alt+O turns it off, Ctrl+Alt+P moves it."
                            : "Overlay off.");
        }

        private void NextCorner()
        {
            settings.Corner = (settings.Corner + 1) % 4;
            settings.Save();
            if (overlay != null) overlay.Present(view);
            Say("Overlay corner: " + OverlayForm.Corners[settings.Corner] + ".");
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // If another program already holds one of these, the keys in this window still work.
            RegisterHotKey(Handle, HotToggle, ModControl | ModAlt | ModNoRepeat, (uint)Keys.O);
            RegisterHotKey(Handle, HotCorner, ModControl | ModAlt | ModNoRepeat, (uint)Keys.P);
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            UnregisterHotKey(Handle, HotToggle);
            UnregisterHotKey(Handle, HotCorner);
            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == HotKeyMessage)
            {
                if (m.WParam.ToInt32() == HotToggle) SetOverlay(overlay == null, true);
                else if (m.WParam.ToInt32() == HotCorner) NextCorner();
            }
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            closing = true;
            if (overlay != null) { overlay.Close(); overlay.Dispose(); overlay = null; }
            Point at = WindowState == FormWindowState.Normal && !borderless ? Location : (borderless ? previousBounds.Location : RestoreBounds.Location);
            if (WindowState == FormWindowState.Maximized) at = Screen.FromControl(this).WorkingArea.Location;
            settings.SetWindow(at.X, at.Y);
            settings.Save();
            base.OnFormClosing(e);
        }

        // ---- painting and keys ----

        protected override void OnPaint(PaintEventArgs e)
        {
            Painter.Draw(e.Graphics, ClientSize, view, settings.Zoom, GamePixel());
        }

        private int gamePixel;
        private DateTime gamePixelAt = DateTime.MinValue;

        /// <summary>
        /// How many screen pixels one pixel of the game's art takes: the game scales its picture
        /// by whole steps to fit its window, 3 at 1080p and 4 at 1440p. The desk's dots are drawn
        /// that size so they match the booth. Without the game, the display this window is on.
        /// </summary>
        private int GamePixel()
        {
            if (gamePixel > 0 && DateTime.UtcNow - gamePixelAt < TimeSpan.FromSeconds(3)) return gamePixel;
            gamePixelAt = DateTime.UtcNow;
            Size area = Size.Empty;
            try
            {
                foreach (Process p in Process.GetProcessesByName("PapersPlease"))
                    using (p) if (area.Width < 570 || area.Height < 320) area = OverlayForm.ClientSizeOf(p.MainWindowHandle);
            }
            catch (InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception) { }
            if (area.Width < 570 || area.Height < 320) area = Screen.FromControl(this).Bounds.Size;
            gamePixel = Math.Max(1, Math.Min(area.Width / 570, area.Height / 320));
            return gamePixel;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
        }

        /// <summary>L: the commentary in plain words, or as the ministry writes it.</summary>
        private void ToggleVoice()
        {
            settings.Arstotzka = !settings.Arstotzka;
            Voice.Arstotzka = settings.Arstotzka;
            settings.Save();
            if (overlay != null) overlay.Present(view);
            Say(Voice.Arstotzka ? "Glory to Arstotzka. The ministry speaks now (L for plain words)." : "Plain words (L for the ministry's voice).");
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.F11) ToggleBorderless();
            else if (e.KeyCode == Keys.Escape && borderless) ToggleBorderless();
            else if (e.KeyCode == Keys.M && !e.Control && !e.Alt) NextDisplay();
            else if (e.KeyCode == Keys.F9) SaveCapture();
            else if (e.KeyCode == Keys.O && !e.Control && !e.Alt) SetOverlay(overlay == null, true);
            else if (e.KeyCode == Keys.P && !e.Control && !e.Alt) NextCorner();
            else if (e.KeyCode == Keys.L && !e.Control && !e.Alt) ToggleVoice();
            else if (e.Control && (e.KeyCode == Keys.Oemplus || e.KeyCode == Keys.Add)) Zoom(+0.1f);
            else if (e.Control && (e.KeyCode == Keys.OemMinus || e.KeyCode == Keys.Subtract)) Zoom(-0.1f);
            else if (e.Control && (e.KeyCode == Keys.D0 || e.KeyCode == Keys.NumPad0)) Zoom(0);
        }

        private void Zoom(float step)
        {
            settings.Zoom = step == 0 ? 1f : Math.Max(Settings.ZoomMin, Math.Min(Settings.ZoomMax, settings.Zoom + step));
            settings.Save();
            Repaint();
        }

        /// <summary>
        /// F9 writes exactly what the app read for the entrant in the booth. A capture replays
        /// with --replay, which is how a wrong or missing flag gets reproduced and fixed.
        /// </summary>
        private void SaveCapture()
        {
            Snapshot s = view.S;
            try
            {
                string folder = Path.Combine(Settings.Folder, "captures");
                Directory.CreateDirectory(folder);
                string name = String.Format(CultureInfo.InvariantCulture, "day{0:00}-entrant{1:00}-{2:HHmmss}.json", s.DayId, s.NumMade, DateTime.Now);
                File.WriteAllText(Path.Combine(folder, name), Json.Write(s.ToJson()));
                Say("Saved " + Path.Combine(folder, name));
            }
            catch (IOException e) { Say("Could not save the capture: " + e.Message); }
            catch (UnauthorizedAccessException e) { Say("Could not save the capture: " + e.Message); }
        }

        private void Say(string message)
        {
            toast = message;
            toastUntil = DateTime.UtcNow.AddSeconds(6);
            View v = view;
            v.Toast = message;
            Invalidate();
            if (fixture != null)
            {
                System.Windows.Forms.Timer clear = new System.Windows.Forms.Timer();
                clear.Interval = 6000;
                clear.Tick += delegate { clear.Dispose(); toast = ""; view.Toast = ""; Invalidate(); };
                clear.Start();
            }
        }

        /// <summary>A plain mark for the taskbar, drawn here so the app ships no picture files.</summary>
        private static Icon MakeIcon()
        {
            using (Bitmap bitmap = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    g.Clear(Theme.Back);
                    using (SolidBrush b = new SolidBrush(Theme.Page)) g.FillRectangle(b, 6, 4, 20, 24);
                    using (SolidBrush b = new SolidBrush(Theme.Faint))
                    {
                        g.FillRectangle(b, 9, 8, 14, 2);
                        g.FillRectangle(b, 9, 12, 14, 2);
                        g.FillRectangle(b, 9, 16, 9, 2);
                    }
                    using (SolidBrush b = new SolidBrush(Theme.Red)) g.FillRectangle(b, 14, 19, 10, 7);
                }
                return Icon.FromHandle(bitmap.GetHicon());
            }
        }
    }
}
