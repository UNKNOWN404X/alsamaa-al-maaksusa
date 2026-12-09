using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Shaqlebha")]
[assembly: AssemblyDescription("Flip text typed in the wrong Arabic/English keyboard layout. unknown x elias vair")]
[assembly: AssemblyProduct("Shaqlebha")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]

namespace Shaqlebha
{
    // ------------------------------------------------------------------
    //  Win32
    // ------------------------------------------------------------------
    internal static class Native
    {
        public const int HOTKEY_ID = 0x5A17;
        public const int WM_HOTKEY = 0x0312;
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_SHIFT = 0x0004;
        public const uint MOD_NOREPEAT = 0x4000;
        public const byte VK_SHIFT = 0x10;
        public const byte VK_CONTROL = 0x11;
        public const byte VK_MENU = 0x12;
        public const uint KEYEVENTF_KEYUP = 0x0002;

        [DllImport("user32.dll")]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")]
        public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);
        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll")]
        public static extern uint MapVirtualKey(uint uCode, uint uMapType);
        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);
    }

    // ------------------------------------------------------------------
    //  Theme  (palette taken from the unknown x elias vair mask logo)
    // ------------------------------------------------------------------
    internal static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(6, 8, 7);
        public static readonly Color Card = Color.FromArgb(13, 17, 14);
        public static readonly Color Card2 = Color.FromArgb(20, 27, 21);
        public static readonly Color Input = Color.FromArgb(8, 11, 9);
        public static readonly Color Border = Color.FromArgb(38, 50, 36);
        public static readonly Color Lime = Color.FromArgb(194, 253, 7);
        public static readonly Color Lime2 = Color.FromArgb(104, 226, 56);
        public static readonly Color Text = Color.FromArgb(237, 245, 230);
        public static readonly Color Muted = Color.FromArgb(142, 158, 136);
        public static readonly Color Faint = Color.FromArgb(90, 104, 86);
        public static readonly Color Warn = Color.FromArgb(255, 190, 80);
        public static readonly Color Danger = Color.FromArgb(255, 100, 100);

        public static bool HasIconFont;

        static Theme()
        {
            try
            {
                foreach (FontFamily f in FontFamily.Families)
                    if (f.Name == "Segoe MDL2 Assets") { HasIconFont = true; break; }
            }
            catch { }
        }

        public static Font Ui(float size, FontStyle style) { return new Font("Segoe UI", size, style); }
        public static Font Mono(float size, FontStyle style) { return new Font("Consolas", size, style); }
        public static Font Icon(float size)
        {
            return new Font(HasIconFont ? "Segoe MDL2 Assets" : "Segoe UI Symbol", size, FontStyle.Regular);
        }

        // MDL2 glyph with a plain-unicode fallback for old Windows versions.
        public static string Glyph(string mdl2, string fallback) { return HasIconFont ? mdl2 : fallback; }

        // Colour that a child control should use to blend into its parent.
        public static Color Fill(Control c)
        {
            Control p = c.Parent;
            while (p != null)
            {
                RoundedPanel rp = p as RoundedPanel;
                if (rp != null) return rp.FillColor;
                if (p.BackColor != Color.Transparent) return p.BackColor;
                p = p.Parent;
            }
            return Bg;
        }

        public static GraphicsPath Rounded(Rectangle r, int radius)
        {
            int d = radius * 2;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    // ------------------------------------------------------------------
    //  Converter  (QWERTY  <->  Arabic 101 layout)
    // ------------------------------------------------------------------
    public static class Converter
    {
        private static readonly Dictionary<char, string> EnToAr = new Dictionary<char, string>();
        private static readonly Dictionary<char, char> ArToEn = new Dictionary<char, char>();

        private static void Add(char en, string ar)
        {
            EnToAr[en] = ar;
            if (ar.Length == 1 && !ArToEn.ContainsKey(ar[0])) ArToEn[ar[0]] = en;
        }

        static Converter()
        {
            string keys = "`qwertyuiop[]asdfghjkl;'zxcvbnm,./";
            string[] vals = new string[]
            {
                "\u0630","\u0636","\u0635","\u062B","\u0642","\u0641","\u063A","\u0639","\u0647","\u062E","\u062D",
                "\u062C","\u062F","\u0634","\u0633","\u064A","\u0628","\u0644","\u0627","\u062A","\u0646","\u0645",
                "\u0643","\u0637","\u0626","\u0621","\u0624","\u0631","\u0644\u0627","\u0649","\u0629","\u0648",
                "\u0632","\u0638"
            };
            for (int i = 0; i < keys.Length; i++) Add(keys[i], vals[i]);

            // Shifted keys of the Arabic 101 layout
            Add('Q', "\u064E"); Add('W', "\u064B"); Add('E', "\u064F"); Add('R', "\u064C");
            Add('T', "\u0644\u0625"); Add('Y', "\u0625"); Add('U', "\u2018");
            Add('I', "\u00F7"); Add('O', "\u00D7"); Add('P', "\u061B");
            Add('A', "\u0650"); Add('S', "\u064D"); Add('D', "]"); Add('F', "[");
            Add('G', "\u0644\u0623"); Add('H', "\u0623"); Add('J', "\u0640");
            Add('K', "\u060C"); Add('L', "/");
            Add('Z', "~"); Add('X', "\u0652"); Add('C', "}"); Add('V', "{");
            Add('B', "\u0644\u0622"); Add('N', "\u0622"); Add('M', "\u2019");
            Add('<', ","); Add('>', "."); Add('?', "\u061F");
            Add('{', "<"); Add('}', ">"); Add('~', "\u0651");
        }

        public static bool IsArabicLetter(char c) { return c >= '\u0600' && c <= '\u06FF'; }

        public static bool IsMostlyArabic(string text)
        {
            int ar = 0, en = 0;
            foreach (char c in text)
            {
                if (IsArabicLetter(c)) ar++;
                else if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')) en++;
            }
            return ar >= en && ar > 0;
        }

        public static string Flip(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            int ar = 0, en = 0;
            foreach (char c in text)
            {
                if (IsArabicLetter(c)) ar++;
                else if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')) en++;
            }
            // numbers / punctuation only (dates, prices...): leave untouched
            if (ar == 0 && en == 0) return text;
            return ar >= en ? ArabicToEnglish(text) : EnglishToArabic(text);
        }

        private static string EnglishToArabic(string text)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in text)
            {
                string ar;
                if (EnToAr.TryGetValue(c, out ar)) sb.Append(ar);
                else if (EnToAr.TryGetValue(char.ToLower(c), out ar)) sb.Append(ar);
                else sb.Append(c);
            }
            return sb.ToString();
        }

        private static bool IsVowelKey(char arabic)
        {
            // keys a e i o u on the Arabic layout
            return arabic == '\u0634' || arabic == '\u062B' || arabic == '\u0647' ||
                   arabic == '\u062E' || arabic == '\u0639';
        }

        private static string ArabicToEnglish(string text)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '\u0644' && i + 1 < text.Length)
                {
                    char n = text[i + 1];
                    if (n == '\u0625') { sb.Append('T'); i++; continue; }
                    if (n == '\u0623') { sb.Append('G'); i++; continue; }
                    if (n == '\u0622') { sb.Append('B'); i++; continue; }
                    if (n == '\u0627')
                    {
                        // "la" can come from the single key B, or from the two keys G then H.
                        // Single key B is far more common in English ("be", "about", "book"),
                        // so use it unless the context clearly says "gh" (light, night, high...).
                        char prev = sb.Length > 0 ? sb[sb.Length - 1] : '\0';
                        char next = i + 2 < text.Length ? text[i + 2] : '\0';
                        bool gh = next == '\u0641' || (prev == 'i' && !IsVowelKey(next));
                        sb.Append(gh ? "gh" : "b");
                        i++;
                        continue;
                    }
                }
                char en;
                sb.Append(ArToEn.TryGetValue(c, out en) ? en : c);
            }
            return sb.ToString();
        }
    }

    // ------------------------------------------------------------------
    //  Hotkey model + rules + persistence
    // ------------------------------------------------------------------
    internal struct Hot
    {
        public uint Mods;
        public uint Vk;
        public static readonly Hot Default = new Hot(Native.MOD_CONTROL | Native.MOD_ALT, (uint)Keys.K);

        public Hot(uint mods, uint vk) { Mods = mods; Vk = vk; }

        public string[] Parts()
        {
            return HotRules.PartsOf(Mods, (Keys)Vk, true);
        }

        public override string ToString() { return string.Join(" + ", Parts()); }
    }

    internal static class HotRules
    {
        public static bool IsModifierKey(Keys k)
        {
            switch (k)
            {
                case Keys.ControlKey: case Keys.ShiftKey: case Keys.Menu:
                case Keys.LControlKey: case Keys.RControlKey:
                case Keys.LShiftKey: case Keys.RShiftKey:
                case Keys.LMenu: case Keys.RMenu:
                case Keys.LWin: case Keys.RWin:
                case Keys.Capital: case Keys.NumLock: case Keys.Scroll:
                case Keys.None:
                    return true;
            }
            return false;
        }

        public static string[] PartsOf(uint mods, Keys key, bool includeKey)
        {
            List<string> p = new List<string>();
            if ((mods & Native.MOD_CONTROL) != 0) p.Add("Ctrl");
            if ((mods & Native.MOD_ALT) != 0) p.Add("Alt");
            if ((mods & Native.MOD_SHIFT) != 0) p.Add("Shift");
            if (includeKey) p.Add(KeyName(key));
            return p.ToArray();
        }

        public static string KeyName(Keys k)
        {
            if (k >= Keys.D0 && k <= Keys.D9) return ((int)(k - Keys.D0)).ToString();
            if (k >= Keys.NumPad0 && k <= Keys.NumPad9) return "Num" + ((int)(k - Keys.NumPad0)).ToString();
            if (k >= Keys.A && k <= Keys.Z) return k.ToString();
            if (k >= Keys.F1 && k <= Keys.F24) return k.ToString();
            switch (k)
            {
                case Keys.Oem3: return "`";
                case Keys.OemMinus: return "-";
                case Keys.Oemplus: return "=";
                case Keys.Oem4: return "[";
                case Keys.Oem6: return "]";
                case Keys.Oem5: return "\\";
                case Keys.Oem1: return ";";
                case Keys.Oem7: return "'";
                case Keys.Oemcomma: return ",";
                case Keys.OemPeriod: return ".";
                case Keys.Oem2: return "/";
                case Keys.Return: return "Enter";
                case Keys.Space: return "Space";
                case Keys.Back: return "Backspace";
                case Keys.Tab: return "Tab";
                case Keys.Delete: return "Del";
                case Keys.Insert: return "Ins";
                case Keys.Home: return "Home";
                case Keys.End: return "End";
                case Keys.PageUp: return "PgUp";
                case Keys.PageDown: return "PgDn";
                case Keys.Up: return "\u2191";
                case Keys.Down: return "\u2193";
                case Keys.Left: return "\u2190";
                case Keys.Right: return "\u2192";
                case Keys.Pause: return "Pause";
                case Keys.PrintScreen: return "PrtSc";
            }
            return k.ToString();
        }

        private static int CountMods(uint mods)
        {
            int n = 0;
            if ((mods & Native.MOD_CONTROL) != 0) n++;
            if ((mods & Native.MOD_ALT) != 0) n++;
            if ((mods & Native.MOD_SHIFT) != 0) n++;
            return n;
        }

        // null = allowed, "" = not a complete combination yet, otherwise = message for the user
        public static string Check(uint mods, Keys key)
        {
            if (IsModifierKey(key)) return "";
            bool fkey = key >= Keys.F1 && key <= Keys.F24;
            bool hasCtrlOrAlt = (mods & (Native.MOD_CONTROL | Native.MOD_ALT)) != 0;
            if (!hasCtrlOrAlt && !fkey)
                return "لازم تضغط Ctrl أو Alt مع الزرار (أو زرار F لوحده)";
            if (CountMods(mods) > 2)
                return "اختار مفتاحين تعديل بالكتير مع الزرار";
            if (mods == Native.MOD_CONTROL)
            {
                switch (key)
                {
                    case Keys.C: case Keys.V: case Keys.X: case Keys.Z: case Keys.Y:
                    case Keys.A: case Keys.S: case Keys.P: case Keys.F: case Keys.W:
                        return "الاختصار ده بتاع النسخ واللصق والتحرير، اختار غيره";
                }
            }
            if (mods == Native.MOD_ALT && (key == Keys.F4 || key == Keys.Tab))
                return "الاختصار ده بتاع الويندوز، اختار غيره";
            return null;
        }
    }

    internal static class Settings
    {
        private const string KeyPath = @"Software\EliasVair\Shaqlebha";

        public static Hot LoadHot()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(KeyPath, false))
                {
                    if (k != null)
                    {
                        object m = k.GetValue("HotMods");
                        object v = k.GetValue("HotVk");
                        if (m is int && v is int)
                        {
                            Hot h = new Hot((uint)(int)m, (uint)(int)v);
                            if (h.Vk != 0 && HotRules.Check(h.Mods, (Keys)h.Vk) == null) return h;
                        }
                    }
                }
            }
            catch { }
            return Hot.Default;
        }

        public static void SaveHot(Hot h)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(KeyPath))
                {
                    k.SetValue("HotMods", (int)h.Mods, RegistryValueKind.DWord);
                    k.SetValue("HotVk", (int)h.Vk, RegistryValueKind.DWord);
                }
            }
            catch { }
        }

        public static bool LoadRestore()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(KeyPath, false))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("RestoreClipboard");
                        if (v is int) return (int)v != 0;
                    }
                }
            }
            catch { }
            return true;
        }

        public static void SaveRestore(bool value)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(KeyPath))
                    k.SetValue("RestoreClipboard", value ? 1 : 0, RegistryValueKind.DWord);
            }
            catch { }
        }
    }

    // ------------------------------------------------------------------
    //  Custom controls
    // ------------------------------------------------------------------

    // Text with explicit right-to-left reading order and alignment (no bidi surprises).
    internal class Txt : Control
    {
        public bool Rtl = true;
        public bool AlignRight = true;
        public bool Center;
        public bool Wrap;

        public Txt(string text, Font font, Color color, int x, int y, int w, int h)
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Text = text;
            Font = font;
            ForeColor = color;
            Location = new Point(x, y);
            Size = new Size(w, h);
            TabStop = false;
        }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
        protected override void OnForeColorChanged(EventArgs e) { base.OnForeColorChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            TextFormatFlags f = TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (Center) f |= TextFormatFlags.HorizontalCenter;
            else if (AlignRight) f |= TextFormatFlags.Right;
            else f |= TextFormatFlags.Left;
            if (Rtl) f |= TextFormatFlags.RightToLeft;
            if (Wrap) f |= TextFormatFlags.WordBreak | TextFormatFlags.Top;
            else f |= TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ForeColor, f);
        }
    }

    // "unknown  x  elias vair" with the x highlighted - the signature line.
    internal class Signature : Control
    {
        public Signature(Font font, int x, int y, int w, int h)
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Font = font;
            Location = new Point(x, y);
            Size = new Size(w, h);
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            string[] parts = new string[] { "unknown", "x", "elias vair" };
            Color[] colors = new Color[] { Theme.Muted, Theme.Lime, Theme.Text };
            TextFormatFlags f = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix |
                                TextFormatFlags.SingleLine | TextFormatFlags.Left | TextFormatFlags.VerticalCenter;
            int gap = 8;
            int[] widths = new int[parts.Length];
            int total = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                widths[i] = TextRenderer.MeasureText(e.Graphics, parts[i], Font,
                    new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
                total += widths[i];
            }
            total += gap * (parts.Length - 1);
            int x = Width - total;
            for (int i = 0; i < parts.Length; i++)
            {
                Rectangle r = new Rectangle(x, 0, widths[i] + 4, Height);
                TextRenderer.DrawText(e.Graphics, parts[i], Font, r, colors[i], f);
                x += widths[i] + gap;
            }
        }
    }

    internal class RoundedPanel : Panel
    {
        public int Radius = 16;
        public Color FillColor = Theme.Card;
        public Color BorderColor = Theme.Border;
        public bool AccentLine;

        public RoundedPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            BackColor = Theme.Bg;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Parent != null ? Theme.Fill(this) : Theme.Bg);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.Rounded(r, Radius))
            {
                using (SolidBrush fill = new SolidBrush(FillColor))
                    e.Graphics.FillPath(fill, path);
                using (Pen pen = new Pen(BorderColor, 1f))
                    e.Graphics.DrawPath(pen, path);
            }
            if (AccentLine)
            {
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    new Point(18, 0), new Point(Width - 18, 0), Theme.Lime, Theme.Lime2))
                using (Pen pen = new Pen(brush, 2f))
                    e.Graphics.DrawLine(pen, 22, 1, Width - 22, 1);
            }
        }
    }

    internal class GradientButton : Button
    {
        public bool Primary;
        public string Glyph = "";
        private bool hover;

        public GradientButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            Font = Theme.Ui(10.5f, FontStyle.Bold);
            TabStop = false;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Theme.Fill(this));
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fg;
            using (GraphicsPath path = Theme.Rounded(r, 12))
            {
                if (Primary)
                {
                    Color a = hover ? Color.FromArgb(214, 255, 70) : Theme.Lime;
                    Color b = hover ? Color.FromArgb(130, 240, 80) : Theme.Lime2;
                    using (LinearGradientBrush brush = new LinearGradientBrush(r, a, b, 0f))
                        e.Graphics.FillPath(brush, path);
                    fg = Color.FromArgb(8, 14, 4);
                }
                else
                {
                    using (SolidBrush fill = new SolidBrush(hover ? Theme.Card2 : Theme.Input))
                        e.Graphics.FillPath(fill, path);
                    using (Pen pen = new Pen(hover ? Theme.Lime : Theme.Border, 1f))
                        e.Graphics.DrawPath(pen, path);
                    fg = hover ? Theme.Lime : Theme.Text;
                }
            }

            // glyph (icon font) + text, centred together
            TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            Size huge = new Size(int.MaxValue, int.MaxValue);
            int textW = TextRenderer.MeasureText(e.Graphics, Text, Font, huge, flags).Width;
            int glyphW = 0;
            Font gf = null;
            if (Glyph.Length > 0)
            {
                gf = Theme.Icon(12f);
                glyphW = TextRenderer.MeasureText(e.Graphics, Glyph, gf, huge, flags).Width + 8;
            }
            int x = (Width - (textW + glyphW)) / 2;
            if (gf != null)
            {
                TextRenderer.DrawText(e.Graphics, Glyph, gf, new Rectangle(x, 0, glyphW, Height), fg,
                    flags | TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
                gf.Dispose();
                x += glyphW;
            }
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(x, 0, textW + 4, Height), fg,
                flags | TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.RightToLeft);
        }
    }

    internal class ToggleSwitch : CheckBox
    {
        public ToggleSwitch()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Size = new Size(52, 28);
            Cursor = Cursors.Hand;
            Text = "";
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Theme.Fill(this));
            Rectangle track = new Rectangle(0, 2, Width - 1, Height - 5);
            using (GraphicsPath path = Theme.Rounded(track, 12))
            {
                if (Checked)
                {
                    using (LinearGradientBrush brush = new LinearGradientBrush(track, Theme.Lime, Theme.Lime2, 0f))
                        e.Graphics.FillPath(brush, path);
                }
                else
                {
                    using (SolidBrush fill = new SolidBrush(Color.FromArgb(26, 35, 27)))
                        e.Graphics.FillPath(fill, path);
                    using (Pen pen = new Pen(Theme.Border))
                        e.Graphics.DrawPath(pen, path);
                }
            }
            int knob = Height - 12;
            int x = Checked ? Width - knob - 5 : 5;
            using (SolidBrush fill = new SolidBrush(Checked ? Color.FromArgb(10, 16, 6) : Theme.Muted))
                e.Graphics.FillEllipse(fill, x, 6, knob, knob);
        }
    }

    internal class IconBadge : Control
    {
        public string Glyph = "";
        public Color Accent = Theme.Lime;

        public IconBadge(string glyph, Color accent, int size)
        {
            Glyph = glyph;
            Accent = accent;
            Size = new Size(size, size);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Theme.Fill(this));
            Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(16, 26, 12)))
                e.Graphics.FillEllipse(fill, r);
            using (Pen pen = new Pen(Accent, 1.2f))
                e.Graphics.DrawEllipse(pen, r);
            using (Font f = Theme.Icon(Width > 38 ? 15f : 13f))
                TextRenderer.DrawText(e.Graphics, Glyph, f, r, Accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    internal class LogoBox : Control
    {
        public Image Img;

        public LogoBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.Clear(Theme.Fill(this));
            Rectangle r = new Rectangle(3, 3, Width - 7, Height - 7);
            // soft lime glow
            for (int i = 3; i >= 1; i--)
            {
                Rectangle gr = new Rectangle(r.X - i, r.Y - i, r.Width + i * 2, r.Height + i * 2);
                using (GraphicsPath gp = Theme.Rounded(gr, 14 + i))
                using (Pen pen = new Pen(Color.FromArgb(28 - i * 7, Theme.Lime), 1f))
                    g.DrawPath(pen, gp);
            }
            using (GraphicsPath path = Theme.Rounded(r, 14))
            {
                if (Img != null)
                {
                    GraphicsState st = g.Save();
                    g.SetClip(path);
                    g.DrawImage(Img, r);
                    g.Restore(st);
                }
                using (Pen pen = new Pen(Theme.Lime, 1.6f))
                    g.DrawPath(pen, path);
            }
        }
    }

    // The row of key "caps" that shows the current hotkey (or the recording prompt).
    internal class KeyChips : Control
    {
        private string[] keys = new string[0];
        private bool recording;
        private bool pulse;
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();

        public KeyChips()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            TabStop = false;
            timer.Interval = 450;
            timer.Tick += delegate { pulse = !pulse; Invalidate(); };
        }

        public void SetKeys(string[] k) { keys = k ?? new string[0]; Invalidate(); }

        public bool Recording
        {
            get { return recording; }
            set
            {
                recording = value;
                pulse = true;
                if (value) timer.Start(); else timer.Stop();
                Invalidate();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) timer.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Fill(this));
            Font font = Theme.Mono(10.5f, FontStyle.Bold);
            Size huge = new Size(int.MaxValue, int.MaxValue);
            TextFormatFlags tf = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

            if (recording && keys.Length == 0)
            {
                Rectangle box = new Rectangle(0, 2, Width - 1, Height - 5);
                using (GraphicsPath p = Theme.Rounded(box, 10))
                {
                    using (SolidBrush fill = new SolidBrush(Color.FromArgb(18, 26, 12)))
                        g.FillPath(fill, p);
                    using (Pen pen = new Pen(pulse ? Theme.Lime : Theme.Lime2, 1.4f))
                    {
                        pen.DashStyle = DashStyle.Dash;
                        g.DrawPath(pen, p);
                    }
                }
                using (Font hf = Theme.Ui(9.5f, FontStyle.Bold))
                    TextRenderer.DrawText(g, "اضغط الاختصار الجديد...", hf, box, Theme.Lime,
                        tf | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.RightToLeft);
                font.Dispose();
                return;
            }

            List<string> items = new List<string>(keys);
            if (recording) items.Add("?");
            int sep = 16;
            int[] widths = new int[items.Count];
            int total = 0;
            for (int i = 0; i < items.Count; i++)
            {
                widths[i] = TextRenderer.MeasureText(g, items[i], font, huge, tf).Width + 24;
                total += widths[i];
            }
            total += sep * (items.Count - 1);
            int x = Width - total;
            int h = 32;
            int y = (Height - h) / 2;
            for (int i = 0; i < items.Count; i++)
            {
                bool ghost = recording && i == items.Count - 1;
                Rectangle r = new Rectangle(x, y, widths[i] - 1, h - 1);
                using (GraphicsPath path = Theme.Rounded(r, 8))
                {
                    using (SolidBrush fill = new SolidBrush(Color.FromArgb(20, 28, 18)))
                        g.FillPath(fill, path);
                    using (Pen pen = new Pen(ghost ? Theme.Lime2 : Theme.Border))
                    {
                        if (ghost) pen.DashStyle = DashStyle.Dash;
                        g.DrawPath(pen, path);
                    }
                    if (!ghost)
                        using (Pen pen = new Pen(Theme.Lime, 2f))
                            g.DrawLine(pen, r.X + 8, r.Bottom - 1, r.Right - 8, r.Bottom - 1);
                }
                TextRenderer.DrawText(g, items[i], font, r, ghost ? Theme.Faint : Theme.Text,
                    tf | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                x += widths[i];
                if (i < items.Count - 1)
                {
                    TextRenderer.DrawText(g, "+", font, new Rectangle(x, y, sep, h), Theme.Faint,
                        tf | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    x += sep;
                }
            }
            font.Dispose();
        }
    }

    internal class Chip : Control
    {
        public Color Accent = Theme.Lime;

        public Chip(string text)
        {
            Text = text;
            Font = Theme.Mono(10f, FontStyle.Bold);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Theme.Fill(this));
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.Rounded(r, 8))
            {
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(20, 28, 18)))
                    e.Graphics.FillPath(fill, path);
                using (Pen pen = new Pen(Theme.Border))
                    e.Graphics.DrawPath(pen, path);
                using (Pen pen = new Pen(Accent, 2f))
                    e.Graphics.DrawLine(pen, 8, Height - 2, Width - 8, Height - 2);
            }
            TextRenderer.DrawText(e.Graphics, Text, Font, r, Theme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    // ------------------------------------------------------------------
    //  Main window
    // ------------------------------------------------------------------
    public class MainForm : Form
    {
        private readonly TextBox inputBox;
        private readonly TextBox outputBox;
        private readonly Txt statusLabel;
        private readonly Txt directionLabel;
        private readonly ToggleSwitch startupToggle;
        private readonly ToggleSwitch restoreToggle;
        private readonly KeyChips chips;
        private readonly GradientButton changeButton;
        private readonly GradientButton resetButton;
        private readonly NotifyIcon trayIcon;
        private readonly bool startHidden;
        private bool firstShowDone;
        private bool reallyExit;
        private bool flipping;
        private bool recording;
        private bool hotkeyRegistered;
        private Hot hot;

        public MainForm(bool startHidden)
        {
            this.startHidden = startHidden;
            hot = Settings.LoadHot();

            Text = "شقلبها  |  unknown x elias vair";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(500, 700);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.Ui(10f, FontStyle.Regular);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // ---------- Header ----------
            RoundedPanel header = Card(20, 14, 460, 104, true);
            Controls.Add(header);

            LogoBox logo = new LogoBox();
            logo.Location = new Point(364, 12);
            logo.Size = new Size(80, 80);
            logo.Img = LoadLogo();
            header.Controls.Add(logo);

            header.Controls.Add(new Txt("شقلبها", Theme.Ui(25f, FontStyle.Bold), Theme.Text, 120, 8, 232, 48));
            Txt sub = new Txt("K E Y B O A R D   F L I P P E R", Theme.Mono(8.5f, FontStyle.Bold), Theme.Lime, 100, 58, 252, 16);
            sub.Rtl = false;
            header.Controls.Add(sub);
            header.Controls.Add(new Signature(Theme.Mono(10.5f, FontStyle.Bold), 100, 76, 252, 20));

            Chip version = new Chip("v1.2");
            version.Location = new Point(16, 16);
            version.Size = new Size(54, 26);
            header.Controls.Add(version);

            // ---------- Hotkey card ----------
            RoundedPanel hotkeyCard = Card(20, 128, 460, 126, false);
            Controls.Add(hotkeyCard);
            hotkeyCard.Controls.Add(new IconBadge(Theme.Glyph("\uE765", "\u2328"), Theme.Lime, 40) { Location = new Point(402, 12) });
            hotkeyCard.Controls.Add(new Txt("اختصار الجهاز كله", Theme.Ui(12f, FontStyle.Bold), Theme.Text, 18, 12, 378, 24));
            hotkeyCard.Controls.Add(new Txt("حدّد النص الغلط في أي برنامج واضغط الاختصار", Theme.Ui(9f, FontStyle.Regular), Theme.Muted, 18, 38, 378, 18));

            chips = new KeyChips();
            chips.Location = new Point(212, 70);
            chips.Size = new Size(230, 40);
            chips.SetKeys(hot.Parts());
            hotkeyCard.Controls.Add(chips);

            changeButton = new GradientButton();
            changeButton.Text = "غيّر الاختصار";
            changeButton.Primary = true;
            changeButton.Font = Theme.Ui(9.5f, FontStyle.Bold);
            changeButton.Location = new Point(18, 70);
            changeButton.Size = new Size(106, 40);
            changeButton.Click += delegate { ToggleRecording(); };
            hotkeyCard.Controls.Add(changeButton);

            resetButton = new GradientButton();
            resetButton.Text = "الافتراضي";
            resetButton.Font = Theme.Ui(9.5f, FontStyle.Bold);
            resetButton.Location = new Point(130, 70);
            resetButton.Size = new Size(76, 40);
            resetButton.Click += delegate { ResetHotkey(); };
            hotkeyCard.Controls.Add(resetButton);

            // ---------- Converter card ----------
            RoundedPanel converter = Card(20, 264, 460, 274, true);
            Controls.Add(converter);
            converter.Controls.Add(new IconBadge(Theme.Glyph("\uE72C", "\u21C4"), Theme.Lime, 36) { Location = new Point(406, 12) });
            converter.Controls.Add(new Txt("المحوّل اليدوي", Theme.Ui(12f, FontStyle.Bold), Theme.Text, 150, 14, 250, 26));
            directionLabel = new Txt("EN  →  عربي", Theme.Mono(9.5f, FontStyle.Bold), Theme.Lime, 22, 18, 126, 20);
            directionLabel.Rtl = false;
            directionLabel.AlignRight = false;
            converter.Controls.Add(directionLabel);

            converter.Controls.Add(new Txt("النص اللي اتكتب غلط", Theme.Ui(9f, FontStyle.Bold), Theme.Muted, 18, 56, 424, 16));
            inputBox = TextArea(converter, 18, 76, 424, 56, false);

            GradientButton flipButton = new GradientButton();
            flipButton.Text = "شقلبها وانسخ";
            flipButton.Glyph = Theme.Glyph("\uE8AB", "\u21C4");
            flipButton.Primary = true;
            flipButton.Location = new Point(236, 142);
            flipButton.Size = new Size(206, 40);
            flipButton.Click += delegate { CopyResult(); };
            converter.Controls.Add(flipButton);

            GradientButton pasteButton = new GradientButton();
            pasteButton.Text = "الصق من الحافظة";
            pasteButton.Glyph = Theme.Glyph("\uE77F", "\u2398");
            pasteButton.Location = new Point(18, 142);
            pasteButton.Size = new Size(206, 40);
            pasteButton.Click += delegate { PasteIntoInput(); };
            converter.Controls.Add(pasteButton);

            converter.Controls.Add(new Txt("النتيجة", Theme.Ui(9f, FontStyle.Bold), Theme.Muted, 18, 192, 424, 16));
            outputBox = TextArea(converter, 18, 212, 424, 56, true);

            inputBox.TextChanged += delegate
            {
                outputBox.Text = Converter.Flip(inputBox.Text);
                directionLabel.Text = Converter.IsMostlyArabic(inputBox.Text) ? "عربي  →  EN" : "EN  →  عربي";
            };

            // ---------- Settings card ----------
            RoundedPanel settings = Card(20, 548, 460, 98, false);
            Controls.Add(settings);

            settings.Controls.Add(new IconBadge(Theme.Glyph("\uE7E8", "\u23FB"), Theme.Lime, 34) { Location = new Point(408, 10) });
            settings.Controls.Add(new Txt("التشغيل مع الويندوز", Theme.Ui(10.5f, FontStyle.Bold), Theme.Text, 90, 9, 310, 22));
            settings.Controls.Add(new Txt("يفتح مستخبي جنب الساعة بعد الريستارت", Theme.Ui(8.5f, FontStyle.Regular), Theme.Muted, 90, 31, 310, 16));
            startupToggle = new ToggleSwitch();
            startupToggle.Location = new Point(18, 13);
            startupToggle.Checked = IsStartupEnabled();
            startupToggle.CheckedChanged += delegate { SetStartup(startupToggle.Checked); };
            settings.Controls.Add(startupToggle);

            settings.Controls.Add(new IconBadge(Theme.Glyph("\uE8C8", "\u2398"), Theme.Lime, 34) { Location = new Point(408, 54) });
            settings.Controls.Add(new Txt("استعادة الحافظة", Theme.Ui(10.5f, FontStyle.Bold), Theme.Text, 90, 53, 310, 22));
            settings.Controls.Add(new Txt("يرجّع اللي كنت ناسخه قبل الشقلبة زي ما كان", Theme.Ui(8.5f, FontStyle.Regular), Theme.Muted, 90, 75, 310, 16));
            restoreToggle = new ToggleSwitch();
            restoreToggle.Location = new Point(18, 57);
            restoreToggle.Checked = Settings.LoadRestore();
            restoreToggle.CheckedChanged += delegate { Settings.SaveRestore(restoreToggle.Checked); };
            settings.Controls.Add(restoreToggle);

            // ---------- Status + footer ----------
            statusLabel = new Txt("", Theme.Ui(9.5f, FontStyle.Bold), Theme.Lime, 20, 654, 460, 20);
            statusLabel.Center = true;
            Controls.Add(statusLabel);

            Txt footer = new Txt("U N K N O W N   X   E L I A S   V A I R   \u2022   D A R K   E N T I T Y",
                Theme.Mono(7.5f, FontStyle.Bold), Theme.Faint, 20, 678, 460, 16);
            footer.Center = true;
            footer.Rtl = false;
            Controls.Add(footer);

            // ---------- Tray ----------
            trayIcon = new NotifyIcon();
            trayIcon.Icon = Icon != null ? Icon : SystemIcons.Application;
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("افتح شقلبها", null, delegate { ShowFromTray(); });
            menu.Items.Add("خروج", null, delegate { reallyExit = true; Close(); });
            trayIcon.ContextMenuStrip = menu;
            trayIcon.DoubleClick += delegate { ShowFromTray(); };
            trayIcon.Visible = true;
            UpdateTrayText();

            inputBox.Text = "sghl";
            Shown += delegate { inputBox.SelectionStart = inputBox.TextLength; inputBox.SelectionLength = 0; };

            // the window handle must exist before RegisterHotKey, even when we start hidden
            IntPtr force = Handle;
            RegisterCurrentHotkey(true);

            // a second launch just brings this window forward instead of showing an error
            Thread listener = new Thread(delegate()
            {
                while (true)
                {
                    Program.ShowEvent.WaitOne();
                    try { BeginInvoke(new MethodInvoker(ShowFromTray)); } catch { }
                }
            });
            listener.IsBackground = true;
            listener.Start();
        }

        // ----- UI helpers -----
        private RoundedPanel Card(int x, int y, int w, int h, bool accent)
        {
            RoundedPanel card = new RoundedPanel();
            card.Location = new Point(x, y);
            card.Size = new Size(w, h);
            card.FillColor = Theme.Card;
            card.AccentLine = accent;
            return card;
        }

        private TextBox TextArea(Control parent, int x, int y, int w, int h, bool readOnly)
        {
            RoundedPanel box = new RoundedPanel();
            box.Location = new Point(x, y);
            box.Size = new Size(w, h);
            box.Radius = 12;
            box.FillColor = Theme.Input;
            box.BorderColor = Theme.Border;
            parent.Controls.Add(box);

            TextBox text = new TextBox();
            text.Location = new Point(12, 6);
            text.Size = new Size(w - 24, h - 12);
            text.Multiline = true;
            text.WordWrap = true;
            text.ScrollBars = ScrollBars.None;
            text.RightToLeft = RightToLeft.Yes;
            text.Font = Theme.Ui(11.5f, FontStyle.Regular);
            text.BackColor = Theme.Input;
            text.ForeColor = readOnly ? Theme.Lime : Theme.Text;
            text.BorderStyle = BorderStyle.None;
            text.ReadOnly = readOnly;
            box.Controls.Add(text);
            return text;
        }

        private Image LoadLogo()
        {
            try
            {
                string external = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logo.png");
                if (File.Exists(external))
                {
                    using (FileStream fs = new FileStream(external, FileMode.Open, FileAccess.Read))
                    using (Image tmp = Image.FromStream(fs))
                        return new Bitmap(tmp);
                }
                Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Shaqlebha.logo.png");
                if (stream != null)
                {
                    using (stream)
                    using (Image tmp = Image.FromStream(stream))
                        return new Bitmap(tmp);
                }
            }
            catch { }
            return null;
        }

        private void SetStatus(string text) { SetStatus(text, Theme.Lime); }
        private void SetStatus(string text, Color color) { statusLabel.ForeColor = color; statusLabel.Text = text; }

        private void UpdateTrayText()
        {
            string t = "شقلبها \u2014 " + hot.ToString();
            trayIcon.Text = t.Length > 62 ? t.Substring(0, 62) : t;
        }

        private void ShowFromTray()
        {
            Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        // ----- converter card actions -----
        private void CopyResult()
        {
            if (outputBox.Text.Length == 0) return;
            try
            {
                Clipboard.SetDataObject(outputBox.Text, true, 10, 40);
                SetStatus("●  اتشقلبت واتنسخت النتيجة");
            }
            catch { SetStatus("مقدرتش أنسخ، الحافظة مشغولة", Theme.Warn); }
        }

        private void PasteIntoInput()
        {
            try
            {
                if (Clipboard.ContainsText())
                {
                    inputBox.Text = Clipboard.GetText();
                    SetStatus("●  اتلصق النص واتشقلب");
                }
                else SetStatus("مفيش نص في الحافظة", Theme.Warn);
            }
            catch { SetStatus("مقدرتش أقرا الحافظة", Theme.Warn); }
        }

        // ----- hotkey picking -----
        private bool RegisterCurrentHotkey(bool announce)
        {
            if (hotkeyRegistered) { Native.UnregisterHotKey(Handle, Native.HOTKEY_ID); hotkeyRegistered = false; }
            hotkeyRegistered = Native.RegisterHotKey(Handle, Native.HOTKEY_ID, hot.Mods | Native.MOD_NOREPEAT, hot.Vk);
            if (announce)
            {
                if (hotkeyRegistered) SetStatus("●  الاختصار شغّال على الجهاز كله");
                else SetStatus("تنبيه: الاختصار ده مستخدم في برنامج تاني، غيّره من فوق", Theme.Warn);
            }
            return hotkeyRegistered;
        }

        private void ToggleRecording()
        {
            if (recording) { StopRecording(true); SetStatus("اتلغى تغيير الاختصار", Theme.Muted); }
            else StartRecording();
        }

        private void StartRecording()
        {
            // free the current hotkey so pressing it again reaches this window
            if (hotkeyRegistered) { Native.UnregisterHotKey(Handle, Native.HOTKEY_ID); hotkeyRegistered = false; }
            recording = true;
            chips.SetKeys(new string[0]);
            chips.Recording = true;
            changeButton.Text = "إلغاء";
            changeButton.Primary = false;
            changeButton.Invalidate();
            SetStatus("اضغط الاختصار اللي عايزه (Esc للإلغاء)", Theme.Lime);
        }

        private void StopRecording(bool restore)
        {
            recording = false;
            chips.Recording = false;
            chips.SetKeys(hot.Parts());
            changeButton.Text = "غيّر الاختصار";
            changeButton.Primary = true;
            changeButton.Invalidate();
            if (restore) RegisterCurrentHotkey(false);
        }

        private void ResetHotkey()
        {
            if (recording) StopRecording(false);
            Hot old = hot;
            hot = Hot.Default;
            if (RegisterCurrentHotkey(false))
            {
                Settings.SaveHot(hot);
                chips.SetKeys(hot.Parts());
                UpdateTrayText();
                SetStatus("●  رجع الاختصار الافتراضي");
            }
            else
            {
                hot = old;
                RegisterCurrentHotkey(false);
                chips.SetKeys(hot.Parts());
                SetStatus("الاختصار الافتراضي مشغول في برنامج تاني", Theme.Warn);
            }
        }

        private void HandleRecordedKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            uint mods = 0;
            if ((keyData & Keys.Control) != 0) mods |= Native.MOD_CONTROL;
            if ((keyData & Keys.Alt) != 0) mods |= Native.MOD_ALT;
            if ((keyData & Keys.Shift) != 0) mods |= Native.MOD_SHIFT;

            if (key == Keys.Escape && mods == 0)
            {
                StopRecording(true);
                SetStatus("اتلغى تغيير الاختصار", Theme.Muted);
                return;
            }

            if (HotRules.IsModifierKey(key))
            {
                chips.SetKeys(HotRules.PartsOf(mods, Keys.None, false));
                return;
            }

            string problem = HotRules.Check(mods, key);
            if (problem != null)
            {
                chips.SetKeys(HotRules.PartsOf(mods, key, true));
                SetStatus(problem, Theme.Warn);
                return;
            }

            Hot candidate = new Hot(mods, (uint)key);
            if (Native.RegisterHotKey(Handle, Native.HOTKEY_ID, candidate.Mods | Native.MOD_NOREPEAT, candidate.Vk))
            {
                hot = candidate;
                hotkeyRegistered = true;
                Settings.SaveHot(hot);
                recording = false;
                chips.Recording = false;
                chips.SetKeys(hot.Parts());
                changeButton.Text = "غيّر الاختصار";
                changeButton.Primary = true;
                changeButton.Invalidate();
                UpdateTrayText();
                SetStatus("●  اتغيّر الاختصار واتحفظ");
            }
            else
            {
                chips.SetKeys(HotRules.PartsOf(mods, key, true));
                SetStatus("الاختصار ده محجوز لبرنامج تاني، جرّب غيره", Theme.Warn);
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (recording)
            {
                HandleRecordedKey(keyData);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (recording) { StopRecording(true); SetStatus("اتلغى تغيير الاختصار", Theme.Muted); }
        }

        // ----- window lifecycle -----
        protected override void SetVisibleCore(bool value)
        {
            if (startHidden && !firstShowDone)
            {
                firstShowDone = true;
                if (!IsHandleCreated) CreateHandle();
                value = false;
            }
            base.SetVisibleCore(value);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // dark title bar on Windows 10/11 (silently ignored where unsupported)
            try
            {
                int on = 1;
                if (Native.DwmSetWindowAttribute(Handle, 20, ref on, 4) != 0)
                    Native.DwmSetWindowAttribute(Handle, 19, ref on, 4);
                int caption = Theme.Bg.R | (Theme.Bg.G << 8) | (Theme.Bg.B << 16);
                Native.DwmSetWindowAttribute(Handle, 35, ref caption, 4);
                int border = Theme.Border.R | (Theme.Border.G << 8) | (Theme.Border.B << 16);
                Native.DwmSetWindowAttribute(Handle, 34, ref border, 4);
                int textc = Theme.Text.R | (Theme.Text.G << 8) | (Theme.Text.B << 16);
                Native.DwmSetWindowAttribute(Handle, 36, ref textc, 4);
            }
            catch { }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!reallyExit && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                if (recording) StopRecording(true);
                Hide();
                trayIcon.ShowBalloonTip(1800, "شقلبها لسه شغالة",
                    "حدّد النص واضغط " + hot.ToString() + " في أي برنامج.", ToolTipIcon.Info);
                return;
            }
            Native.UnregisterHotKey(Handle, Native.HOTKEY_ID);
            trayIcon.Visible = false;
            trayIcon.Dispose();
            base.OnFormClosing(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_HOTKEY && m.WParam.ToInt32() == Native.HOTKEY_ID)
            {
                FlipSelectionEverywhere();
                return;
            }
            base.WndProc(ref m);
        }

        // ----- the actual flip, in any program -----
        private static bool IsDown(int vk) { return (Native.GetAsyncKeyState(vk) & 0x8000) != 0; }

        private void WaitForKeysUp()
        {
            DateTime end = DateTime.UtcNow.AddMilliseconds(1500);
            while (DateTime.UtcNow < end)
            {
                if (!IsDown(Native.VK_CONTROL) && !IsDown(Native.VK_MENU) &&
                    !IsDown(Native.VK_SHIFT) && !IsDown((int)hot.Vk)) return;
                Thread.Sleep(15);
            }
            // still held after 1.5s: release them virtually so Ctrl+C is not polluted
            Native.keybd_event(Native.VK_MENU, 0, Native.KEYEVENTF_KEYUP, UIntPtr.Zero);
            Native.keybd_event(Native.VK_SHIFT, 0, Native.KEYEVENTF_KEYUP, UIntPtr.Zero);
            Native.keybd_event(Native.VK_CONTROL, 0, Native.KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        // Sends Ctrl+<vk> using virtual-key codes, so it works whatever keyboard layout is active.
        private static void SendCtrl(byte vk)
        {
            byte ctrlScan = (byte)Native.MapVirtualKey(Native.VK_CONTROL, 0);
            byte keyScan = (byte)Native.MapVirtualKey(vk, 0);
            Native.keybd_event(Native.VK_CONTROL, ctrlScan, 0, UIntPtr.Zero);
            Native.keybd_event(vk, keyScan, 0, UIntPtr.Zero);
            Native.keybd_event(vk, keyScan, Native.KEYEVENTF_KEYUP, UIntPtr.Zero);
            Native.keybd_event(Native.VK_CONTROL, ctrlScan, Native.KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        // Keeps our temporary clipboard text out of Windows clipboard history / cloud sync.
        private static DataObject HiddenText(string text)
        {
            DataObject d = new DataObject();
            d.SetText(text, TextDataFormat.UnicodeText);
            try
            {
                d.SetData("ExcludeClipboardContentFromMonitorProcessing", new MemoryStream(new byte[4]));
                d.SetData("CanIncludeInClipboardHistory", new MemoryStream(new byte[4]));
                d.SetData("CanUploadToCloudClipboard", new MemoryStream(new byte[4]));
            }
            catch { }
            return d;
        }

        private static bool PutText(string text)
        {
            try { Clipboard.SetDataObject(HiddenText(text), true, 10, 40); return true; }
            catch { return false; }
        }

        private static string GetText()
        {
            try { return Clipboard.ContainsText() ? Clipboard.GetText() : null; }
            catch { return null; }
        }

        // Copies every format on the clipboard (text, images, files...) so nothing is lost.
        private static DataObject SnapshotClipboard()
        {
            try
            {
                IDataObject src = Clipboard.GetDataObject();
                if (src == null) return null;
                DataObject copy = new DataObject();
                bool any = false;
                foreach (string fmt in src.GetFormats(false))
                {
                    try
                    {
                        object data = src.GetData(fmt, false);
                        if (data != null) { copy.SetData(fmt, false, data); any = true; }
                    }
                    catch { }
                }
                return any ? copy : null;
            }
            catch { return null; }
        }

        private static void RestoreClipboard(DataObject snapshot)
        {
            try
            {
                if (snapshot == null) { Clipboard.Clear(); return; }
                try
                {
                    snapshot.SetData("ExcludeClipboardContentFromMonitorProcessing", new MemoryStream(new byte[4]));
                    snapshot.SetData("CanIncludeInClipboardHistory", new MemoryStream(new byte[4]));
                }
                catch { }
                Clipboard.SetDataObject(snapshot, true, 10, 40);
            }
            catch { }
        }

        private void FlipSelectionEverywhere()
        {
            if (flipping) return;
            flipping = true;
            DataObject snapshot = null;
            bool restore = restoreToggle.Checked;
            try
            {
                WaitForKeysUp();
                if (restore) snapshot = SnapshotClipboard();

                string marker = "\uE000SHAQLEBHA" + Guid.NewGuid().ToString("N") + "\uE001";
                if (!PutText(marker)) { SetStatus("الحافظة مشغولة، جرّب تاني", Theme.Warn); return; }

                SendCtrl(0x43); // Ctrl+C

                string selected = null;
                for (int i = 0; i < 25; i++)
                {
                    Thread.Sleep(30);
                    string t = GetText();
                    if (t != null && t != marker) { selected = t; break; }
                }

                if (string.IsNullOrEmpty(selected))
                {
                    if (restore) RestoreClipboard(snapshot);
                    SetStatus("حدّد النص الأول وبعدين اضغط الاختصار", Theme.Warn);
                    return;
                }

                string flipped = Converter.Flip(selected);
                if (!PutText(flipped)) { if (restore) RestoreClipboard(snapshot); SetStatus("الحافظة مشغولة، جرّب تاني", Theme.Warn); return; }
                Thread.Sleep(40);
                SendCtrl(0x56); // Ctrl+V
                Thread.Sleep(300);
                if (restore) RestoreClipboard(snapshot);
                SetStatus("●  اتشقلبت بنجاح");
            }
            catch (Exception ex) { SetStatus("حصلت مشكلة: " + ex.Message, Theme.Danger); }
            finally { flipping = false; }
        }

        // ----- start with Windows -----
        private bool IsStartupEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Run", false))
                    return key != null && key.GetValue("Shaqlebha") != null;
            }
            catch { return false; }
        }

        private void SetStartup(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key == null) return;
                    if (enabled)
                        key.SetValue("Shaqlebha", "\"" + Application.ExecutablePath + "\" --startup");
                    else key.DeleteValue("Shaqlebha", false);
                }
                SetStatus(enabled
                    ? "●  هتشتغل مستخبية جنب الساعة مع الويندوز"
                    : "مش هتشتغل تلقائياً مع الويندوز", enabled ? Theme.Lime : Theme.Muted);
            }
            catch (Exception ex) { SetStatus("مش قادر أغيّر إعداد التشغيل: " + ex.Message, Theme.Danger); }
        }
    }

    internal static class Program
    {
        public static EventWaitHandle ShowEvent;

        [STAThread]
        private static void Main(string[] args)
        {
            bool startHidden = false;
            foreach (string arg in args)
                if (arg == "--startup") startHidden = true;

            bool createdNew;
            ShowEvent = new EventWaitHandle(false, EventResetMode.AutoReset, "Shaqlebha-Show-unknown-x-elias-vair");
            using (Mutex mutex = new Mutex(true, "Shaqlebha-unknown-x-elias-vair", out createdNew))
            {
                if (!createdNew)
                {
                    try { ShowEvent.Set(); } catch { }
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += delegate { };
                Application.Run(new MainForm(startHidden));
            }
        }
    }
}
