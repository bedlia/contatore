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
[assembly: AssemblyVersion("2.3.0.0")]
[assembly: AssemblyFileVersion("2.3.0.0")]

namespace ContatoreApp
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
        private const string NomeMutex = "ContatoreApp_IstanzaUnica";

        // Fattore di scala DPI (1 = 100%, 1.5 = 150%...)
        public static float Scala = 1f;

        [STAThread]
        private static void Main()
        {
            // Una sola istanza: due copie aperte si sovrascriverebbero i dati a vicenda
            bool nuova;
            using (var mutex = new Mutex(true, NomeMutex, out nuova))
            {
                if (!nuova)
                {
                    AttivaIstanzaEsistente();
                    return;
                }
                Avvia();
                GC.KeepAlive(mutex);
            }
        }

        private static void AttivaIstanzaEsistente()
        {
            try
            {
                var corrente = Process.GetCurrentProcess();
                foreach (var p in Process.GetProcessesByName(corrente.ProcessName))
                {
                    if (p.Id == corrente.Id || p.MainWindowHandle == IntPtr.Zero) continue;
                    if (IsIconic(p.MainWindowHandle)) ShowWindow(p.MainWindowHandle, 9); // SW_RESTORE
                    SetForegroundWindow(p.MainWindowHandle);
                    break;
                }
            }
            catch { /* non critico */ }
        }

        private static void Avvia()
        {
            // Testo nitido su schermi ad alta risoluzione
            try { SetProcessDPIAware(); } catch { /* non disponibile: si prosegue senza */ }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try { using (var g = Graphics.FromHwnd(IntPtr.Zero)) Scala = Math.Max(1f, g.DpiX / 96f); } catch { }
            Application.Run(new FormPrincipale());
        }

        public static int S(float v) => (int)Math.Round(v * Scala);
    }

    // Palette corrente (chiara o scura)
    internal static class Colori
    {
        public static bool Scuro;
        public static Color Sfondo, Testo, Tenue, Chiaro, Pulsante, PulsanteHover, Accento, AccentoHover,
                            AccentoTenue, Selezione, RigaHover, Pericolo, Separatore;

        static Colori() { Applica(false); }

        public static void Applica(bool scuro)
        {
            Scuro = scuro;
            AccentoTenue = Color.FromArgb(191, 219, 254);
            if (!scuro)
            {
                Sfondo = Color.White;
                Testo = Color.FromArgb(30, 41, 59);
                Tenue = Color.FromArgb(100, 116, 139);
                Chiaro = Color.FromArgb(203, 213, 225);
                Pulsante = Color.FromArgb(241, 245, 249);
                PulsanteHover = Color.FromArgb(226, 232, 240);
                Accento = Color.FromArgb(37, 99, 235);
                AccentoHover = Color.FromArgb(29, 78, 216);
                Selezione = Color.FromArgb(219, 234, 254);
                RigaHover = Color.FromArgb(248, 250, 252);
                Pericolo = Color.FromArgb(220, 38, 38);
                Separatore = Color.FromArgb(226, 232, 240);
            }
            else
            {
                Sfondo = Color.FromArgb(32, 32, 32);
                Testo = Color.FromArgb(241, 245, 249);
                Tenue = Color.FromArgb(148, 163, 184);
                Chiaro = Color.FromArgb(82, 88, 99);
                Pulsante = Color.FromArgb(48, 48, 52);
                PulsanteHover = Color.FromArgb(64, 64, 70);
                Accento = Color.FromArgb(59, 130, 246);
                AccentoHover = Color.FromArgb(37, 99, 235);
                Selezione = Color.FromArgb(23, 37, 84);
                RigaHover = Color.FromArgb(40, 40, 44);
                Pericolo = Color.FromArgb(248, 113, 113);
                Separatore = Color.FromArgb(58, 58, 62);
            }
        }
    }

    internal static class Tema
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attributo, ref int valore, int dimensione);

        public static readonly string[] Codici = { "auto", "chiaro", "scuro" };

        // Impostazione Windows "Modalità app": AppsUseLightTheme = 0 → scuro
        public static bool WindowsScuro()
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

        public static bool Risolvi(string tema) => tema == "scuro" || (tema != "chiaro" && WindowsScuro());

        // Barra del titolo scura/chiara (Windows 10 20H1+ e Windows 11)
        public static void BarraTitolo(Form f)
        {
            if (!f.IsHandleCreated) return;
            try
            {
                int v = Colori.Scuro ? 1 : 0;
                if (DwmSetWindowAttribute(f.Handle, 20, ref v, 4) != 0)
                    DwmSetWindowAttribute(f.Handle, 19, ref v, 4);
            }
            catch { /* non Windows o versione vecchia */ }
        }
    }

    internal sealed class Contatore
    {
        public string Nome;
        public long Valore;
        public Contatore(string nome, long valore) { Nome = nome; Valore = valore; }
        public Contatore Copia() => new Contatore(Nome, Valore);
    }

    internal sealed class Impostazioni
    {
        public bool Negativi = true;   // false: −1 si ferma a 0
        public string Tema = "auto";   // auto | chiaro | scuro
        public string Lingua = "auto"; // auto | it | en
    }

    // Persistenza in %APPDATA%\Contatore\contatori.txt (una riga per contatore: valore<TAB>nome)
    internal static class Archivio
    {
        private static readonly string Cartella = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Contatore");
        private static readonly string FileDati = Path.Combine(Cartella, "contatori.txt");
        private static readonly string FileV1 = Path.Combine(Cartella, "valore.txt");
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static void Carica(List<Contatore> lista, Impostazioni imp, out int corrente, out Rectangle finestra)
        {
            corrente = 0;
            finestra = Rectangle.Empty;
            try
            {
                if (File.Exists(FileDati))
                {
                    foreach (var riga in File.ReadAllLines(FileDati, Encoding.UTF8))
                    {
                        if (riga.Length == 0 || riga[0] == '#') continue;
                        int tab = riga.IndexOf('\t');
                        long v;
                        if (tab > 0 && long.TryParse(riga.Substring(0, tab), NumberStyles.Integer, Inv, out v))
                            lista.Add(new Contatore(PulisciNome(riga.Substring(tab + 1)) ?? "Contatore", v));
                        else if (riga.StartsWith("corrente="))
                            int.TryParse(riga.Substring(9), NumberStyles.Integer, Inv, out corrente);
                        else if (riga.StartsWith("negativi="))
                            imp.Negativi = riga.Substring(9).Trim() != "0";
                        else if (riga.StartsWith("tema="))
                            imp.Tema = Array.IndexOf(Tema.Codici, riga.Substring(5).Trim()) >= 0 ? riga.Substring(5).Trim() : "auto";
                        else if (riga.StartsWith("lingua="))
                            imp.Lingua = Array.IndexOf(T.Codici, riga.Substring(7).Trim()) >= 0 ? riga.Substring(7).Trim() : "auto";
                        else if (riga.StartsWith("finestra="))
                        {
                            var p = riga.Substring(9).Split(',');
                            int x, y, w, h;
                            if (p.Length == 4 && int.TryParse(p[0], NumberStyles.Integer, Inv, out x)
                                && int.TryParse(p[1], NumberStyles.Integer, Inv, out y)
                                && int.TryParse(p[2], NumberStyles.Integer, Inv, out w)
                                && int.TryParse(p[3], NumberStyles.Integer, Inv, out h))
                                finestra = new Rectangle(x, y, w, h);
                        }
                    }
                }
                else if (File.Exists(FileV1))
                {
                    // Migrazione dalla versione 1 (contatore singolo)
                    long v;
                    if (long.TryParse(File.ReadAllText(FileV1).Trim(), NumberStyles.Integer, Inv, out v))
                        lista.Add(new Contatore("Contatore 1", v));
                }
            }
            catch { /* file illeggibile: si riparte da zero */ }

            corrente = Math.Max(0, Math.Min(corrente, Math.Max(0, lista.Count - 1)));
        }

        public static void Salva(List<Contatore> lista, Impostazioni imp, int corrente, Rectangle finestra)
        {
            try
            {
                Directory.CreateDirectory(Cartella);
                var sb = new StringBuilder();
                sb.AppendLine("# Contatore - dati (valore<TAB>nome)");
                sb.AppendLine("corrente=" + corrente.ToString(Inv));
                sb.AppendLine("negativi=" + (imp.Negativi ? "1" : "0"));
                sb.AppendLine("tema=" + imp.Tema);
                sb.AppendLine("lingua=" + imp.Lingua);
                if (!finestra.IsEmpty)
                    sb.AppendLine(string.Format(Inv, "finestra={0},{1},{2},{3}", finestra.X, finestra.Y, finestra.Width, finestra.Height));
                foreach (var c in lista)
                    sb.Append(c.Valore.ToString(Inv)).Append('\t').AppendLine(c.Nome);

                // Scrittura su file temporaneo e sostituzione: niente file troncati
                string tmp = FileDati + ".tmp";
                File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
                try
                {
                    if (File.Exists(FileDati)) File.Replace(tmp, FileDati, null);
                    else File.Move(tmp, FileDati);
                }
                catch
                {
                    File.Copy(tmp, FileDati, true);
                    File.Delete(tmp);
                }
            }
            catch { /* salvataggio non critico */ }
        }

        public static string PulisciNome(string s)
        {
            if (s == null) return null;
            s = s.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim();
            if (s.Length > 60) s = s.Substring(0, 60).Trim();
            return s.Length == 0 ? null : s;
        }
    }
}
