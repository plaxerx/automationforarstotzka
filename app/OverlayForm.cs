using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Inspector
{
    /// <summary>
    /// The callout, on top of the game: for playing on one display, or for not looking away.
    ///
    /// It is a window of its own that sits in a corner of the game's window. Clicks pass straight
    /// through it and it never takes the keyboard, so the game does not know it is there. It
    /// shows only while someone is in the booth and the game (or this app) is in front.
    /// </summary>
    internal sealed class OverlayForm : Form
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X, Y; }

        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
        [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr window, out RECT rect);
        [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr window, ref POINT point);
        [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr window);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int w, int h, uint flags);

        private const int ExTopmost = 0x8, ExTransparent = 0x20, ExToolWindow = 0x80, ExLayered = 0x80000, ExNoActivate = 0x08000000;
        private static readonly IntPtr Topmost = new IntPtr(-1);
        private const uint NoSize = 0x1, NoMove = 0x2, NoActivate = 0x10;

        public static readonly string[] Corners = { "top right", "bottom right", "bottom left", "top left" };

        private readonly Settings settings;
        private readonly bool replay;
        private readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer();
        private View view = new View();
        private float scale = 1f;

        private static readonly uint OwnProcess = (uint)Process.GetCurrentProcess().Id;

        private IntPtr game = IntPtr.Zero;
        private uint gameProcess;
        private DateTime lookedForGame = DateTime.MinValue;

        private string said = "";
        private DateTime flashUntil = DateTime.MinValue;
        private bool flashing;

        public OverlayForm(Settings settings, bool replay)
        {
            this.settings = settings;
            this.replay = replay;
            Text = "Glorious Automation - Callout";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Theme.Back;
            Opacity = 0.95;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            tick.Interval = 200;
            tick.Tick += delegate { Arrange(); };
            tick.Start();
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                // Set here and not with TopMost: a TopMost form takes the focus when it shows.
                CreateParams p = base.CreateParams;
                p.ExStyle |= ExTopmost | ExTransparent | ExToolWindow | ExLayered | ExNoActivate;
                return p;
            }
        }

        /// <summary>Hands over the latest frame. A new problem, or a scripted entrant, flashes the edge.</summary>
        public void Present(View v)
        {
            view = v;
            string now = Saying(v);
            if (now != said)
            {
                if (now.Length > 0) flashUntil = DateTime.UtcNow.AddMilliseconds(1600);
                said = now;
            }
            Arrange();
            Invalidate();
        }

        /// <summary>What the callout is calling out, so a change in it can be noticed.</summary>
        private static string Saying(View v)
        {
            if (!v.S.HasTraveler) return "";
            List<string> parts = new List<string>();
            foreach (Flag f in v.R.Flags)
                if (f.Severity == Severity.Detain || f.Severity == Severity.Deny || f.Severity == Severity.Interrogate || f.Severity == Severity.Action || f.Loud) parts.Add(f.Code);
            parts.Sort(StringComparer.Ordinal);
            StoryNote note = Story.For(v.S.SpecId);
            if (note != null) parts.Add("script:" + note.Label);
            return parts.Count == 0 ? "" : v.S.TravelerKey + "|" + String.Join(",", parts.ToArray());
        }

        // ---- where it goes ----

        private void Arrange()
        {
            // A replay has no game window: the callout sits in a corner of the screen, clear of
            // the taskbar, and only while this app is in front.
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            bool want = Painter.HasCallout(view);
            if (want && replay) want = InFront();
            else if (want)
            {
                FindGame();
                want = game != IntPtr.Zero && !IsIconic(game) && InFront() && ClientArea(game, out area);
            }
            if (!want)
            {
                if (Visible) Hide();
                return;
            }

            scale = Math.Max(0.6f, Math.Min(3f, area.Height / 1080f * settings.Zoom));
            Size size;
            using (Bitmap scratch = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(scratch))
                size = Painter.DrawCallout(g, view, scale, false);

            int margin = (int)Math.Round(16 * scale);
            int corner = ((settings.Corner % 4) + 4) % 4;
            bool right = corner == 0 || corner == 1, bottom = corner == 1 || corner == 2;
            Rectangle to = new Rectangle(
                right ? area.Right - size.Width - margin : area.Left + margin,
                bottom ? area.Bottom - size.Height - margin : area.Top + margin,
                size.Width, size.Height);
            if (Bounds != to) Bounds = to;
            if (!Visible)
            {
                Show();
                SetWindowPos(Handle, Topmost, 0, 0, 0, 0, NoSize | NoMove | NoActivate);
            }

            bool now = DateTime.UtcNow < flashUntil;
            if (now != flashing) { flashing = now; Invalidate(); }
        }

        /// <summary>The game's window, looked up again every couple of seconds in case it restarted.</summary>
        private void FindGame()
        {
            if (game != IntPtr.Zero && IsWindow(game) && (DateTime.UtcNow - lookedForGame).TotalSeconds < 2) return;
            lookedForGame = DateTime.UtcNow;
            game = IntPtr.Zero;
            gameProcess = 0;
            foreach (Process p in Process.GetProcessesByName("PapersPlease"))
            {
                try
                {
                    if (game == IntPtr.Zero && p.MainWindowHandle != IntPtr.Zero)
                    {
                        game = p.MainWindowHandle;
                        gameProcess = (uint)p.Id;
                    }
                }
                catch (InvalidOperationException) { }
                finally { p.Dispose(); }
            }
        }

        /// <summary>True while the window in front belongs to the game or to this app.</summary>
        private bool InFront()
        {
            uint owner;
            GetWindowThreadProcessId(GetForegroundWindow(), out owner);
            // No window in front reads as process 0: that is neither the game nor this app.
            return owner != 0 && (owner == gameProcess || owner == OwnProcess);
        }

        /// <summary>The size of a window's inside, or an empty size.</summary>
        public static Size ClientSizeOf(IntPtr window)
        {
            RECT r;
            if (window == IntPtr.Zero || !GetClientRect(window, out r)) return Size.Empty;
            return new Size(r.Right - r.Left, r.Bottom - r.Top);
        }

        private static bool ClientArea(IntPtr window, out Rectangle area)
        {
            area = Rectangle.Empty;
            RECT r;
            if (!GetClientRect(window, out r)) return false;
            POINT origin = new POINT();
            if (!ClientToScreen(window, ref origin)) return false;
            area = new Rectangle(origin.X, origin.Y, r.Right - r.Left, r.Bottom - r.Top);
            return area.Width > 200 && area.Height > 200;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Painter.DrawCallout(e.Graphics, view, scale, DateTime.UtcNow < flashUntil);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) tick.Dispose();
            base.Dispose(disposing);
        }
    }
}
