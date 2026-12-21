using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Orbit
{
    // Features ported from orbit-roblox-instance-manager:
    //   - bulk window ops (hide / show / minimize / maximize / cascade all)
    //   - render saver (shrink idle clients to a tiny borderless viewport + efficiency mode)
    //   - resolution control (exact window size on every client, down to 1x1)
    //   - "Return to default" (restore every window's original size, style, show-state and priority)
    // Everything is best-effort: Roblox can protect a process, in which case it is left alone.
    public static class OrbitWin
    {
        // The original state of a window, taken the first time this app changes it, so one click puts
        // everything back exactly as it was.
        class WinSnap
        {
            public int Pid;
            public int Style;
            public int ExStyle;
            public Rectangle Rect;
            public int ShowCmd;        // SW_RESTORE / SW_MINIMIZE / SW_MAXIMIZE
            public bool WasVisible;
            public ProcessPriorityClass Prio;
            public bool HadPrio;
        }

        static readonly Dictionary<IntPtr, WinSnap> Snaps = new Dictionary<IntPtr, WinSnap>();
        static readonly HashSet<IntPtr> Hidden = new HashSet<IntPtr>();   // handles we hid (not enumerable while hidden)
        static readonly HashSet<int> Throttled = new HashSet<int>();      // pids the render saver throttled

        public static bool AnyChanged { get { return Snaps.Count > 0 || Hidden.Count > 0 || Throttled.Count > 0; } }

        // Every visible Roblox window this app can see.
        static List<WinInfo> Windows()
        {
            return WindowLayout.FindRobloxWindows().Where(w => w.HasWindow).ToList();
        }

        // Remember a window's original state once (ignored if we already have it).
        static void Capture(IntPtr h, int pid)
        {
            if (h == IntPtr.Zero || Snaps.ContainsKey(h) || !Native.IsWindow(h)) return;
            WinSnap s = new WinSnap();
            s.Pid = pid;
            s.Style = Native.GetWindowLong(h, Native.GWL_STYLE);
            s.ExStyle = Native.GetWindowLong(h, Native.GWL_EXSTYLE);
            Native.RECT r;
            s.Rect = Native.GetWindowRect(h, out r) ? Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom) : Rectangle.Empty;
            s.ShowCmd = Native.IsIconic(h) ? Native.SW_MINIMIZE : (Native.IsZoomed(h) ? Native.SW_MAXIMIZE : Native.SW_RESTORE);
            s.WasVisible = Native.IsWindowVisible(h);
            try { using (Process p = Process.GetProcessById(pid)) { s.Prio = p.PriorityClass; s.HadPrio = true; } }
            catch (Exception) { s.HadPrio = false; }
            Snaps[h] = s;
        }

        // ---------------- bulk window operations ----------------
        public static int HideAll()
        {
            int n = 0;
            foreach (WinInfo w in Windows())
            {
                Capture(w.Hwnd, w.Pid);
                if (Native.ShowWindow(w.Hwnd, Native.SW_HIDE)) { Hidden.Add(w.Hwnd); n++; }
            }
            return n;
        }

        public static int ShowAll()
        {
            int n = 0;
            foreach (IntPtr h in new List<IntPtr>(Hidden))
            {
                if (Native.IsWindow(h)) { Native.ShowWindow(h, Native.SW_SHOW); n++; }
            }
            Hidden.Clear();
            foreach (WinInfo w in Windows())
                if (w.Minimized) { Native.ShowWindow(w.Hwnd, Native.SW_RESTORE); n++; }
            return n;
        }

        public static int MinimizeAll()
        {
            int n = 0;
            foreach (WinInfo w in Windows()) { Native.ShowWindow(w.Hwnd, Native.SW_MINIMIZE); n++; }
            return n;
        }

        public static int MaximizeAll()
        {
            int n = 0;
            foreach (WinInfo w in Windows()) { Capture(w.Hwnd, w.Pid); Native.ShowWindow(w.Hwnd, Native.SW_MAXIMIZE); n++; }
            return n;
        }

        public static int Cascade()
        {
            List<WinInfo> wins = Windows();
            if (wins.Count == 0) return 0;
            List<MonitorDesc> mons = WindowLayout.GetMonitors();
            MonitorDesc mon = WindowLayout.PickMonitor(mons, Store.Settings.Layout.Monitor);
            Rectangle area = mon.Work;
            int w = Math.Max(640, (int)(area.Width * 0.6));
            int h = Math.Max(480, (int)(area.Height * 0.6));
            int step = 34;
            int n = 0;
            using (new DpiScope())
            {
                for (int i = 0; i < wins.Count; i++)
                {
                    IntPtr hwnd = wins[i].Hwnd;
                    Capture(hwnd, wins[i].Pid);
                    if (Native.IsIconic(hwnd) || Native.IsZoomed(hwnd)) Native.ShowWindow(hwnd, Native.SW_RESTORE);
                    int x = area.Left + (i * step) % Math.Max(1, area.Width - w);
                    int y = area.Top + (i * step) % Math.Max(1, area.Height - h);
                    Native.SetWindowPos(hwnd, IntPtr.Zero, x, y, w, h,
                        Native.SWP_NOZORDER | Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW | Native.SWP_NOSENDCHANGING);
                    n++;
                }
            }
            return n;
        }

        // ---------------- resolution control ----------------
        // Sets the exact size of every (or the foreground) Roblox window. Reuses WindowLayout.Place, which
        // resizes with SWP_NOSENDCHANGING so Roblox cannot answer with its 816x638 minimum, and removes the
        // border when a tiny size is asked for.
        public static int SetResolution(int w, int h, bool foregroundOnly)
        {
            int n = 0;
            IntPtr fg = Native.GetForegroundWindow();
            LayoutSettings L = new LayoutSettings();
            L.Borderless = w < WindowLayout.FramedMinW || h < WindowLayout.FramedMinH;
            using (new DpiScope())
            {
                foreach (WinInfo win in Windows())
                {
                    if (foregroundOnly && win.Hwnd != fg) continue;
                    Capture(win.Hwnd, win.Pid);
                    Rectangle target = new Rectangle(win.Rect.X, win.Rect.Y, Math.Max(1, w), Math.Max(1, h));
                    WindowLayout.Place(win, target, L, false);
                    n++;
                }
            }
            return n;
        }

        // ---------------- render saver ----------------
        // Shrinks every background client (not the one you are playing) to a tiny borderless viewport and
        // throttles it: idle CPU priority, Windows efficiency mode and a memory trim. A drawn 1x1 pixel plus
        // Windows throttling is the from-outside equivalent of pausing rendering.
        public static int RenderSaverOn()
        {
            int w = Math.Max(1, Store.Settings.RenderSaverW);
            int h = Math.Max(1, Store.Settings.RenderSaverH);
            IntPtr fg = Native.GetForegroundWindow();
            LayoutSettings L = new LayoutSettings();
            L.Borderless = true;
            int n = 0;
            using (new DpiScope())
            {
                foreach (WinInfo win in Windows())
                {
                    if (win.Hwnd == fg) continue;                 // leave the client you are playing alone
                    Capture(win.Hwnd, win.Pid);
                    if (Native.IsIconic(win.Hwnd)) Native.ShowWindow(win.Hwnd, Native.SW_RESTORE);
                    WindowLayout.Place(win, new Rectangle(win.Rect.X, win.Rect.Y, w, h), L, false);
                    MaxAlts.Priority(win.Pid, ProcessPriorityClass.Idle);
                    MaxAlts.Efficiency(win.Pid, true);
                    MaxAlts.Trim(win.Pid);
                    Throttled.Add(win.Pid);
                    n++;
                }
            }
            return n;
        }

        // ---------------- return to default ----------------
        // Puts every window we touched back to the exact state it had before (size, position, border,
        // show-state, visibility and CPU priority), then clears efficiency mode.
        public static int RestoreAll()
        {
            int n = 0;
            // bring hidden windows back first so they can be positioned
            foreach (IntPtr h in new List<IntPtr>(Hidden))
                if (Native.IsWindow(h)) Native.ShowWindow(h, Native.SW_SHOW);
            Hidden.Clear();

            foreach (KeyValuePair<IntPtr, WinSnap> kv in new List<KeyValuePair<IntPtr, WinSnap>>(Snaps))
            {
                IntPtr h = kv.Key;
                WinSnap s = kv.Value;
                if (!Native.IsWindow(h)) continue;
                try
                {
                    Native.SetWindowLong(h, Native.GWL_STYLE, s.Style);
                    Native.SetWindowLong(h, Native.GWL_EXSTYLE, s.ExStyle);
                    if (!s.WasVisible) Native.ShowWindow(h, Native.SW_HIDE);
                    else Native.ShowWindow(h, s.ShowCmd);
                    if (s.ShowCmd == Native.SW_RESTORE && !s.Rect.IsEmpty)
                        Native.SetWindowPos(h, IntPtr.Zero, s.Rect.X, s.Rect.Y, s.Rect.Width, s.Rect.Height,
                            Native.SWP_NOZORDER | Native.SWP_NOACTIVATE | Native.SWP_FRAMECHANGED | Native.SWP_NOSENDCHANGING);
                    else
                        Native.SetWindowPos(h, IntPtr.Zero, 0, 0, 0, 0,
                            Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE | Native.SWP_FRAMECHANGED);
                    if (s.HadPrio) MaxAlts.Priority(s.Pid, s.Prio);
                    n++;
                }
                catch (Exception) { }
            }
            foreach (int pid in Throttled) MaxAlts.Efficiency(pid, false);
            Throttled.Clear();
            Snaps.Clear();
            // keep WindowLayout's own borderless bookkeeping in step
            WindowLayout.OriginalStyles.Clear();
            return n;
        }
    }

    // Rebindable global hotkeys. A chord is a string like "Ctrl+Alt+H". Every action has a default; an entry
    // in Store.Settings.Hotkeys overrides it. Ported from orbit/extras.py.
    public static class HotkeyMap
    {
        // action, default chord, description. The first three keep the original layout hotkeys.
        public static readonly string[][] Defs = new string[][]
        {
            new string[] { "arrange",     "Ctrl+Alt+F9",  "Arrange windows now" },
            new string[] { "focus_prev",  "Ctrl+Alt+F10", "Focus the previous Roblox window" },
            new string[] { "focus_next",  "Ctrl+Alt+F11", "Focus the next Roblox window" },
            new string[] { "hide_all",    "Ctrl+Alt+H",   "Hide all windows" },
            new string[] { "show_all",    "Ctrl+Alt+S",   "Show all windows" },
            new string[] { "interact",    "Ctrl+Alt+I",   "Anti-AFK: interact with all now" },
            new string[] { "restore",     "Ctrl+Alt+R",   "Return all windows to default" },
            new string[] { "toggle_afk",  "Ctrl+Alt+A",   "Toggle automatic anti-AFK" },
        };

        static readonly Dictionary<string, uint> ModByName = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase)
        {
            { "ctrl", Native.MOD_CONTROL }, { "control", Native.MOD_CONTROL },
            { "alt", Native.MOD_ALT }, { "shift", Native.MOD_SHIFT },
            { "win", Native.MOD_WIN }, { "windows", Native.MOD_WIN }, { "meta", Native.MOD_WIN },
        };

        static readonly Dictionary<string, int> NamedVk = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "SPACE", 0x20 }, { "ENTER", 0x0D }, { "RETURN", 0x0D }, { "TAB", 0x09 }, { "ESC", 0x1B }, { "ESCAPE", 0x1B },
            { "BACKSPACE", 0x08 }, { "INSERT", 0x2D }, { "DELETE", 0x2E }, { "DEL", 0x2E }, { "HOME", 0x24 }, { "END", 0x23 },
            { "PAGEUP", 0x21 }, { "PAGEDOWN", 0x22 }, { "UP", 0x26 }, { "DOWN", 0x28 }, { "LEFT", 0x25 }, { "RIGHT", 0x27 },
        };

        public static string DefaultOf(string action)
        {
            foreach (string[] d in Defs) if (d[0] == action) return d[1];
            return "";
        }

        public static string DescOf(string action)
        {
            foreach (string[] d in Defs) if (d[0] == action) return d[2];
            return action;
        }

        // The chord in force for an action (the user's override, or the default).
        public static string ChordOf(string action)
        {
            string v;
            if (Store.Settings.Hotkeys != null && Store.Settings.Hotkeys.TryGetValue(action, out v) && !string.IsNullOrEmpty(v)) return v;
            return DefaultOf(action);
        }

        // Public lookup, used by the anti-AFK custom-key action.
        public static int VkOf(string token) { return KeyToVk(token); }

        static int KeyToVk(string token)
        {
            string t = token.Trim().ToUpperInvariant();
            if (t.Length == 1 && ((t[0] >= 'A' && t[0] <= 'Z') || (t[0] >= '0' && t[0] <= '9'))) return t[0];
            Match m = Regex.Match(t, @"^F([1-9]|1[0-9]|2[0-4])$");
            if (m.Success) return 0x6F + int.Parse(m.Groups[1].Value);   // F1 = 0x70 ... F24 = 0x87
            int vk;
            return NamedVk.TryGetValue(t, out vk) ? vk : 0;
        }

        public static string VkToName(int vk)
        {
            if (vk >= 0x70 && vk <= 0x87) return "F" + (vk - 0x6F);
            foreach (KeyValuePair<string, int> kv in NamedVk) if (kv.Value == vk) return Cap(kv.Key);
            if (vk >= 0x30 && vk <= 0x5A) return ((char)vk).ToString();
            return "0x" + vk.ToString("X2");
        }

        static string Cap(string s) { return s.Length == 0 ? s : char.ToUpper(s[0]) + s.Substring(1).ToLower(); }

        // Parse "Ctrl+Alt+F5" -> modifiers and virtual-key. Returns false if there is no modifier or no key
        // (a global hotkey without a modifier would eat that key for the whole system).
        public static bool Parse(string spec, out uint mods, out uint vk)
        {
            mods = 0; vk = 0;
            if (string.IsNullOrEmpty(spec)) return false;
            foreach (string partRaw in spec.Split('+'))
            {
                string part = partRaw.Trim();
                if (part.Length == 0) continue;
                uint bit;
                if (ModByName.TryGetValue(part, out bit)) mods |= bit;
                else { int k = KeyToVk(part); if (k != 0) vk = (uint)k; }
            }
            return mods != 0 && vk != 0;
        }

        // id -> (mods, vk, action), ready for RegisterHotKey. ids start at the given base.
        public static Dictionary<int, string[]> Build(int idBase, out Dictionary<int, uint[]> keys)
        {
            Dictionary<int, string[]> actions = new Dictionary<int, string[]>();
            keys = new Dictionary<int, uint[]>();
            int id = idBase;
            foreach (string[] d in Defs)
            {
                uint mods, vk;
                if (Parse(ChordOf(d[0]), out mods, out vk))
                {
                    actions[id] = d;
                    keys[id] = new uint[] { mods | Native.MOD_NOREPEAT, vk };
                    id++;
                }
            }
            return actions;
        }
    }

    // A tiny modal that records the next key chord the user presses, so hotkeys can be rebound without
    // typing the spec by hand.
    public class HotkeyCapture : Form
    {
        public string Result = "";
        readonly Label info;

        public HotkeyCapture(string action, string current)
        {
            Text = "Set hotkey";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(360, 150);
            KeyPreview = true;
            try { BackColor = Theme.Panel; ForeColor = Theme.Text; Font = Theme.Base; } catch (Exception) { }

            Label title = new Label();
            title.Text = HotkeyMap.DescOf(action);
            title.AutoSize = true;
            title.Location = new Point(16, 14);
            try { title.Font = Theme.Bold; } catch (Exception) { }
            Controls.Add(title);

            info = new Label();
            info.AutoSize = false;
            info.Size = new Size(328, 56);
            info.Location = new Point(16, 44);
            info.Text = "Press a key combination (with Ctrl, Alt, Shift or Win).\nCurrent: " + current + "\nEsc = cancel, Backspace = reset to default.";
            Controls.Add(info);

            Button ok = new Button();
            ok.Text = "Cancel";
            ok.Location = new Point(250, 110);
            ok.DialogResult = DialogResult.Cancel;
            Controls.Add(ok);
            CancelButton = ok;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            if (key == Keys.Escape) { Result = null; DialogResult = DialogResult.Cancel; return true; }
            if (key == Keys.Back) { Result = ""; DialogResult = DialogResult.OK; return true; }   // "" = reset to default
            if (key == Keys.ControlKey || key == Keys.Menu || key == Keys.ShiftKey ||
                key == Keys.LWin || key == Keys.RWin)
                return base.ProcessCmdKey(ref msg, keyData);   // a bare modifier is not a chord yet

            List<string> parts = new List<string>();
            if ((keyData & Keys.Control) != 0) parts.Add("Ctrl");
            if ((keyData & Keys.Alt) != 0) parts.Add("Alt");
            if ((keyData & Keys.Shift) != 0) parts.Add("Shift");
            if (parts.Count == 0)
            {
                info.Text = "That has no modifier. Use Ctrl, Alt, Shift or Win with the key.\nEsc = cancel, Backspace = reset to default.";
                return true;
            }
            parts.Add(KeyName(key));
            Result = string.Join("+", parts);
            DialogResult = DialogResult.OK;
            return true;
        }

        static string KeyName(Keys k)
        {
            if (k >= Keys.F1 && k <= Keys.F24) return "F" + (int)(k - Keys.F1 + 1);
            if (k >= Keys.A && k <= Keys.Z) return k.ToString();
            if (k >= Keys.D0 && k <= Keys.D9) return ((char)('0' + (k - Keys.D0))).ToString();
            if (k >= Keys.NumPad0 && k <= Keys.NumPad9) return ((char)('0' + (k - Keys.NumPad0))).ToString();
            switch (k)
            {
                case Keys.Space: return "Space";
                case Keys.Return: return "Enter";
                case Keys.Tab: return "Tab";
                case Keys.Insert: return "Insert";
                case Keys.Delete: return "Delete";
                case Keys.Home: return "Home";
                case Keys.End: return "End";
                case Keys.PageUp: return "PageUp";
                case Keys.PageDown: return "PageDown";
                case Keys.Up: return "Up";
                case Keys.Down: return "Down";
                case Keys.Left: return "Left";
                case Keys.Right: return "Right";
                default: return k.ToString();
            }
        }
    }
}
