using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Contatore")]
[assembly: AssemblyProduct("Contatore")]
[assembly: AssemblyDescription("Contatori multipli")]
[assembly: AssemblyVersion("2.7.0.0")]
[assembly: AssemblyFileVersion("2.7.0.0")]

namespace CounterApp
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        // Nome del mutex che garantisce una sola istanza
        private const string MutexName = "ContatoreApp_IstanzaUnica";

        // Fattore di scala DPI (1 = 100%, 1.5 = 150%...)
        public static float Scale = 1f;

        [STAThread]
        private static void Main()
        {
            // Una sola istanza: due copie aperte si sovrascriverebbero i dati a vicenda
            bool isNew;
            using (var mutex = new Mutex(true, MutexName, out isNew))
            {
                if (!isNew)
                {
                    ActivateExistingInstance();
                    return;
                }
                StartApp();
                GC.KeepAlive(mutex);
            }
        }

        private static void ActivateExistingInstance()
        {
            try
            {
                var current = Process.GetCurrentProcess();
                foreach (var p in Process.GetProcessesByName(current.ProcessName))
                {
                    if (p.Id == current.Id || p.MainWindowHandle == IntPtr.Zero) continue;
                    if (IsIconic(p.MainWindowHandle)) ShowWindow(p.MainWindowHandle, 9); // SW_RESTORE
                    SetForegroundWindow(p.MainWindowHandle);
                    break;
                }
            }
            catch { /* non critico */ }
        }

        private static void StartApp()
        {
            // Testo nitido su schermi ad alta risoluzione
            try { SetProcessDPIAware(); } catch { /* non disponibile: si prosegue senza */ }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try { using (var g = Graphics.FromHwnd(IntPtr.Zero)) Scale = Math.Max(1f, g.DpiX / 96f); } catch { }
            Application.Run(new MainForm());
        }

        public static int S(float v) => (int)Math.Round(v * Scale);
    }

    // Palette corrente (chiara o scura)
    internal static class Palette
    {
        public static bool Dark;
        public static Color Background, Foreground, Muted, Faint, ButtonFill, ButtonHover, Accent, AccentHover,
                            AccentSoft, Selection, RowHover, Danger, Separator, Online, Offline;

        static Palette() { Apply(false); }

        public static void Apply(bool dark)
        {
            Dark = dark;
            AccentSoft = Color.FromArgb(191, 219, 254);
            Online = dark ? Color.FromArgb(74, 222, 128) : Color.FromArgb(34, 197, 94);
            Offline = dark ? Color.FromArgb(248, 113, 113) : Color.FromArgb(239, 68, 68);
            if (!dark)
            {
                Background = Color.White;
                Foreground = Color.FromArgb(30, 41, 59);
                Muted = Color.FromArgb(100, 116, 139);
                Faint = Color.FromArgb(203, 213, 225);
                ButtonFill = Color.FromArgb(241, 245, 249);
                ButtonHover = Color.FromArgb(226, 232, 240);
                Accent = Color.FromArgb(37, 99, 235);
                AccentHover = Color.FromArgb(29, 78, 216);
                Selection = Color.FromArgb(219, 234, 254);
                RowHover = Color.FromArgb(248, 250, 252);
                Danger = Color.FromArgb(220, 38, 38);
                Separator = Color.FromArgb(226, 232, 240);
            }
            else
            {
                Background = Color.FromArgb(32, 32, 32);
                Foreground = Color.FromArgb(241, 245, 249);
                Muted = Color.FromArgb(148, 163, 184);
                Faint = Color.FromArgb(82, 88, 99);
                ButtonFill = Color.FromArgb(48, 48, 52);
                ButtonHover = Color.FromArgb(64, 64, 70);
                Accent = Color.FromArgb(59, 130, 246);
                AccentHover = Color.FromArgb(37, 99, 235);
                Selection = Color.FromArgb(23, 37, 84);
                RowHover = Color.FromArgb(40, 40, 44);
                Danger = Color.FromArgb(248, 113, 113);
                Separator = Color.FromArgb(58, 58, 62);
            }
        }
    }

    internal static class Theme
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        public static readonly string[] Codes = { "auto", "light", "dark" };

        // Impostazione Windows "Modalità app": AppsUseLightTheme = 0 → scuro
        public static bool WindowsIsDark()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    var v = k == null ? null : k.GetValue("AppsUseLightTheme");
                    return v is int && (int)v == 0;
                }
            }
            catch { return false; }
        }

        public static bool Resolve(string theme) => theme == "dark" || (theme != "light" && WindowsIsDark());

        // Barra del titolo scura/chiara (Windows 10 20H1+ e Windows 11)
        public static void ApplyTitleBar(Form f)
        {
            if (!f.IsHandleCreated) return;
            try
            {
                int v = Palette.Dark ? 1 : 0;
                if (DwmSetWindowAttribute(f.Handle, 20, ref v, 4) != 0)
                    DwmSetWindowAttribute(f.Handle, 19, ref v, 4);
            }
            catch { /* non Windows o versione vecchia */ }
        }
    }

    internal sealed class Counter
    {
        public int Id;      // identificativo stabile (lo storico lo usa anche dopo una rinomina)
        public string Name;
        public long Value;
        public Counter(string name, long value, int id = 0) { Name = name; Value = value; Id = id; }
        public Counter Clone() => new Counter(Name, Value, Id);
    }

    internal sealed class Settings
    {
        public bool AllowNegatives = true;   // false: −1 si ferma a 0
        public string Theme = "auto";   // auto | light | dark
        public string Language = "auto"; // auto | it | en
        public long LastAmount;           // ultimo importo usato con A (0 = nessuno)
        public int HistorySize = 50;      // operazioni di storico tenute per contatore
        public int NextId = 1;            // prossimo identificativo libero per un contatore

        public static readonly int[] HistorySizes = { 10, 20, 50, 100, 200, 500 };
    }

    // Persistenza in %APPDATA%\Contatore\contatori.txt (una riga per contatore: valore<TAB>nome)
    internal static class Storage
    {
        public static readonly string Folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Contatore");
        private static readonly string DataFile = Path.Combine(Folder, "counters.txt");
        private static readonly string LegacyFileV2 = Path.Combine(Folder, "contatori.txt"); // versioni 2.0-2.3
        private static readonly string LegacyFileV1 = Path.Combine(Folder, "valore.txt");    // versione 1
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static void Load(List<Counter> list, Settings prefs, out int current, out Rectangle window)
        {
            current = 0;
            window = Rectangle.Empty;
            try
            {
                string file = File.Exists(DataFile) ? DataFile : File.Exists(LegacyFileV2) ? LegacyFileV2 : null;
                if (file != null)
                {
                    foreach (var row in File.ReadAllLines(file, Encoding.UTF8))
                    {
                        if (row.Length == 0 || row[0] == '#') continue;
                        // Riga contatore: valore<TAB>nome[<TAB>id]
                        var parts = row.Split('\t');
                        long v;
                        if (parts.Length >= 2 && long.TryParse(parts[0], NumberStyles.Integer, Inv, out v))
                        {
                            int id;
                            if (parts.Length < 3 || !int.TryParse(parts[2], NumberStyles.Integer, Inv, out id)) id = 0;
                            list.Add(new Counter(CleanName(parts[1]) ?? "Contatore", v, id));
                            continue;
                        }
                        int eq = row.IndexOf('=');
                        if (eq <= 0) continue;
                        string key = row.Substring(0, eq).Trim(), val = row.Substring(eq + 1).Trim();
                        // Chiavi nuove (inglese) e vecchie (italiano, fino alla 2.3)
                        switch (key)
                        {
                            case "current":
                            case "corrente":
                                int.TryParse(val, NumberStyles.Integer, Inv, out current);
                                break;
                            case "negatives":
                            case "negativi":
                                prefs.AllowNegatives = val != "0";
                                break;
                            case "theme":
                            case "tema":
                                val = val == "chiaro" ? "light" : val == "scuro" ? "dark" : val;
                                prefs.Theme = Array.IndexOf(Theme.Codes, val) >= 0 ? val : "auto";
                                break;
                            case "language":
                            case "lingua":
                                prefs.Language = Array.IndexOf(T.Codes, val) >= 0 ? val : "auto";
                                break;
                            case "amount":
                                long a;
                                if (long.TryParse(val, NumberStyles.Integer, Inv, out a) && a > 0) prefs.LastAmount = a;
                                break;
                            case "history":
                                int hs;
                                if (int.TryParse(val, NumberStyles.Integer, Inv, out hs) && Array.IndexOf(Settings.HistorySizes, hs) >= 0)
                                    prefs.HistorySize = hs;
                                break;
                            case "nextid":
                                int ni;
                                if (int.TryParse(val, NumberStyles.Integer, Inv, out ni) && ni > 0) prefs.NextId = ni;
                                break;
                            case "window":
                            case "finestra":
                                var p = val.Split(',');
                                int x, y, w, h;
                                if (p.Length == 4 && int.TryParse(p[0], NumberStyles.Integer, Inv, out x)
                                    && int.TryParse(p[1], NumberStyles.Integer, Inv, out y)
                                    && int.TryParse(p[2], NumberStyles.Integer, Inv, out w)
                                    && int.TryParse(p[3], NumberStyles.Integer, Inv, out h))
                                    window = new Rectangle(x, y, w, h);
                                break;
                        }
                    }
                }
                else if (File.Exists(LegacyFileV1))
                {
                    // Migrazione dalla versione 1 (contatore singolo)
                    long v;
                    if (long.TryParse(File.ReadAllText(LegacyFileV1).Trim(), NumberStyles.Integer, Inv, out v))
                        list.Add(new Counter("Contatore 1", v));
                }
            }
            catch { /* file illeggibile: si riparte da zero */ }

            current = Math.Max(0, Math.Min(current, Math.Max(0, list.Count - 1)));
        }

        public static void Save(List<Counter> list, Settings prefs, int current, Rectangle window)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                var sb = new StringBuilder();
                sb.AppendLine("# Contatore - dati (valore<TAB>nome)");
                sb.AppendLine("current=" + current.ToString(Inv));
                sb.AppendLine("negatives=" + (prefs.AllowNegatives ? "1" : "0"));
                sb.AppendLine("theme=" + prefs.Theme);
                sb.AppendLine("language=" + prefs.Language);
                if (prefs.LastAmount > 0) sb.AppendLine("amount=" + prefs.LastAmount.ToString(Inv));
                sb.AppendLine("history=" + prefs.HistorySize.ToString(Inv));
                sb.AppendLine("nextid=" + prefs.NextId.ToString(Inv));
                if (!window.IsEmpty)
                    sb.AppendLine(string.Format(Inv, "window={0},{1},{2},{3}", window.X, window.Y, window.Width, window.Height));
                foreach (var c in list)
                    sb.Append(c.Value.ToString(Inv)).Append('\t').Append(c.Name).Append('\t').AppendLine(c.Id.ToString(Inv));

                // Scrittura su file temporaneo e sostituzione: niente file troncati
                string tmp = DataFile + ".tmp";
                File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
                try
                {
                    if (File.Exists(DataFile)) File.Replace(tmp, DataFile, null);
                    else File.Move(tmp, DataFile);
                }
                catch
                {
                    File.Copy(tmp, DataFile, true);
                    File.Delete(tmp);
                }
                // Dopo il primo salvataggio nel nuovo formato il file vecchio non serve più
                if (File.Exists(LegacyFileV2)) File.Delete(LegacyFileV2);
            }
            catch { /* salvataggio non critico */ }
        }

        public static string CleanName(string s)
        {
            if (s == null) return null;
            s = s.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim();
            if (s.Length > 60) s = s.Substring(0, 60).Trim();
            return s.Length == 0 ? null : s;
        }
    }
}
