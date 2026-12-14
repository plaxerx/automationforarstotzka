using System;
using System.Collections.Generic;
using System.IO;

namespace Inspector
{
    /// <summary>What the window remembers between runs, in %LOCALAPPDATA%\AutoPapersPlease.</summary>
    internal sealed class Settings
    {
        public const float ZoomMin = 0.7f;
        public const float ZoomMax = 1.6f;

        public float Zoom = 1f;
        public bool HasWindow;
        public int WindowX;
        public int WindowY;
        /// <summary>Whether the callout is shown on top of the game, and in which corner of it.</summary>
        public bool Overlay;
        /// <summary>False until the player has turned the overlay on or off themself.</summary>
        public bool OverlayChosen;
        public int Corner;
        /// <summary>The commentary in the ministry's own voice (L).</summary>
        public bool Arstotzka;

        public static string Folder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AutoPapersPlease"); }
        }

        public void SetWindow(int x, int y)
        {
            HasWindow = true;
            WindowX = x;
            WindowY = y;
        }

        public static Settings Load()
        {
            Settings s = new Settings();
            try
            {
                string path = Path.Combine(Folder, "settings.json");
                if (!File.Exists(path)) return s;
                object saved = Json.Parse(File.ReadAllText(path));
                s.Zoom = (float)Math.Max(ZoomMin, Math.Min(ZoomMax, Json.Num(saved, "zoom", 1)));
                s.OverlayChosen = Json.Get(saved, "overlay") is double;
                s.Overlay = Json.Int(saved, "overlay", 0) != 0;
                // One of the four corners, whatever a hand-edited file says.
                s.Corner = ((Json.Int(saved, "corner", 0) % 4) + 4) % 4;
                s.Arstotzka = Json.Int(saved, "arstotzka", 0) != 0;
                if (Json.Get(saved, "x") is double && Json.Get(saved, "y") is double)
                    s.SetWindow(Json.Int(saved, "x", 0), Json.Int(saved, "y", 0));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (FormatException) { }
            return s;
        }

        public void Save()
        {
            try
            {
                Dictionary<string, object> o = new Dictionary<string, object>();
                o["zoom"] = (double)Zoom;
                if (OverlayChosen) o["overlay"] = Overlay ? 1.0 : 0.0;
                o["corner"] = (double)Corner;
                o["arstotzka"] = Arstotzka ? 1.0 : 0.0;
                if (HasWindow) { o["x"] = WindowX; o["y"] = WindowY; }
                Directory.CreateDirectory(Folder);
                File.WriteAllText(Path.Combine(Folder, "settings.json"), Json.Write(o));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
