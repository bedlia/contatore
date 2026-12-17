using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ContatoreApp
{
    internal enum Vista { Singola, Lista, Impostazioni }

    internal sealed class FormPrincipale : Form
    {
        private sealed class Stato
        {
            public readonly List<Contatore> Contatori;
            public readonly int Indice;
            public Stato(List<Contatore> c, int i) { Contatori = c; Indice = i; }
        }

        public readonly List<Contatore> Contatori = new List<Contatore>();
        public readonly Impostazioni Imp = new Impostazioni();
        public int Indice { get; private set; }
        public Contatore Corrente => Contatori[Indice];
        public Vista VistaAttiva { get; private set; }
        public string TestoAvviso { get; private set; }

        private readonly VistaSingola _singola;
        private readonly VistaLista _lista;
        private readonly VistaImpostazioni _imp;
        private readonly List<Stato> _annulla = new List<Stato>();
        private readonly Timer _timerAvviso = new Timer { Interval = 3000 };
        private Vista _vistaPrecedente = Vista.Singola;
        private Rectangle _finestra;

        public FormPrincipale()
        {
            int indice;
            Archivio.Carica(Contatori, Imp, out indice, out _finestra);
            Indice = indice;
            T.Applica(Imp.Lingua);
            if (Contatori.Count == 0) Contatori.Add(new Contatore(T.NomePredefinito(1), 0));
            Colori.Applica(Tema.Risolvi(Imp.Tema));

            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            AutoScaleMode = AutoScaleMode.None;
            MinimumSize = new Size(Program.S(440), Program.S(470));
            ClientSize = new Size(Program.S(520), Program.S(490));
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Colori.Sfondo;

            // Ripristina posizione e dimensione solo se ancora visibili su uno schermo
            if (!_finestra.IsEmpty && Screen.AllScreens.Any(sc => sc.WorkingArea.IntersectsWith(_finestra)))
            {
                StartPosition = FormStartPosition.Manual;
                Bounds = new Rectangle(_finestra.Location,
                    new Size(Math.Max(_finestra.Width, MinimumSize.Width), Math.Max(_finestra.Height, MinimumSize.Height)));
            }

            _singola = new VistaSingola(this);
            _lista = new VistaLista(this) { Visible = false };
            _imp = new VistaImpostazioni(this) { Visible = false };
            Controls.Add(_imp);
            Controls.Add(_lista);
            Controls.Add(_singola);
            AggiornaTitolo();

            _timerAvviso.Tick += (o, e) => { _timerAvviso.Stop(); TestoAvviso = null; Ridisegna(); };

            // Tema automatico: segue i cambi di modalità chiara/scura di Windows
            SystemEvents.UserPreferenceChanged += PreferenzeCambiate;

            KeyPreview = true;
            Activated += (o, e) => _giuTenuto = false;
            Shown += (o, e) => _singola.Focus();
            FormClosing += (o, e) =>
            {
                _finestra = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
                Salva();
            };
            FormClosed += (o, e) => SystemEvents.UserPreferenceChanged -= PreferenzeCambiate;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Tema.BarraTitolo(this);
        }

        private void PreferenzeCambiate(object sender, UserPreferenceChangedEventArgs e)
        {
            if (Imp.Tema == "auto" && IsHandleCreated) BeginInvoke((Action)ApplicaTema);
        }

        public static string Testo(long v) => v.ToString("N0", CultureInfo.CurrentCulture);

        // ---------- tastiera ----------

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            return GestisciTasto(keyData) || base.ProcessCmdKey(ref msg, keyData);
        }

        // ↓ crea un contatore solo con una pressione nuova, non tenendo premuto per scorrere
        private bool _giuTenuto;

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            if (e.KeyCode == Keys.Down) _giuTenuto = false;
        }

        private bool GestisciTasto(Keys k)
        {
            Keys tasto = k & Keys.KeyCode;
            bool ctrl = (k & Keys.Control) != 0, shift = (k & Keys.Shift) != 0, alt = (k & Keys.Alt) != 0;
            if (alt) return false;

            // Tasti validi ovunque
            switch (tasto)
            {
                case Keys.F1: Aiuto(); return true;
                case Keys.S:
                    if (ctrl) return false;
                    AlternaImpostazioni(); return true;
                case Keys.L:
                    if (ctrl) return false;
                    Mostra(VistaAttiva == Vista.Lista ? Vista.Singola : Vista.Lista); return true;
            }

            if (VistaAttiva == Vista.Impostazioni)
            {
                switch (tasto)
                {
                    case Keys.Up: _imp.Muovi(-1); return true;
                    case Keys.Down: _imp.Muovi(+1); return true;
                    case Keys.Left: _imp.CambiaValore(-1); return true;
                    case Keys.Right: _imp.CambiaValore(+1); return true;
                    case Keys.Enter:
                    case Keys.Space: _imp.Esegui(); return true;
                    case Keys.Escape:
                    case Keys.Back: ChiudiImpostazioni(); return true;
                }
                return false;
            }

            switch (tasto)
            {
                case Keys.Add:
                case Keys.Oemplus:
                case Keys.Space:
                    if (ctrl) return false;
                    Cambia(+1); return true;
                case Keys.Subtract:
                case Keys.OemMinus:
                    if (ctrl) return false;
                    Cambia(-1); return true;

                // Uguale in entrambe le viste: ↑↓ contatore, ←→ valore, Ctrl+↑↓ sposta
                case Keys.Up:
                    if (ctrl) Sposta(-1); else Vai(-1);
                    return true;
                case Keys.Down:
                {
                    bool nuovaPressione = !_giuTenuto;
                    _giuTenuto = true;
                    if (ctrl) Sposta(+1);
                    else if (Indice < Contatori.Count - 1) Vai(+1);
                    else if (nuovaPressione) Nuovo(); // ↓ sull'ultimo = nuovo contatore
                    return true;
                }
                case Keys.Left:
                    if (!ctrl) Cambia(-1);
                    return true;
                case Keys.Right:
                    if (!ctrl) Cambia(+1);
                    return true;

                case Keys.Home: VaiA(0); return true;
                case Keys.End: VaiA(Contatori.Count - 1); return true;

                // Canc elimina (con conferma), 0 azzera
                case Keys.Delete:
                    if (ctrl) return false;
                    Elimina(); return true;
                case Keys.D0:
                case Keys.NumPad0:
                    if (ctrl || shift) return false;
                    Reset(); return true;
                case Keys.Escape:
                case Keys.Enter:
                    if (VistaAttiva != Vista.Lista) return false;
                    Mostra(Vista.Singola); return true;
                case Keys.N: Nuovo(); return true;
                case Keys.R:
                case Keys.F2:
                    if (ctrl) return false;
                    Rinomina(); return true;
                case Keys.Z:
                    if (!ctrl) return false;
                    Annulla(); return true;
            }
            return false;
        }

        // ---------- viste ----------

        private void Mostra(Vista v)
        {
            if (v == Vista.Impostazioni && VistaAttiva != Vista.Impostazioni) _vistaPrecedente = VistaAttiva;
            VistaAttiva = v;
            _singola.Visible = v == Vista.Singola;
            _lista.Visible = v == Vista.Lista;
            _imp.Visible = v == Vista.Impostazioni;
            if (v == Vista.Lista) _lista.AssicuraVisibile(Indice);
            Control attiva = v == Vista.Singola ? (Control)_singola : v == Vista.Lista ? (Control)_lista : _imp;
            attiva.Invalidate();
            attiva.Focus();
        }

        public void MostraLista() => Mostra(Vista.Lista);
        public void MostraSingola() => Mostra(Vista.Singola);
        public void ChiudiImpostazioni() => Mostra(_vistaPrecedente);
        public void AlternaImpostazioni()
        {
            if (VistaAttiva == Vista.Impostazioni) ChiudiImpostazioni();
            else Mostra(Vista.Impostazioni);
        }

        private void Ridisegna()
        {
            _singola.Invalidate();
            _lista.Invalidate();
            _imp.Invalidate();
        }

        public void Avviso(string testo)
        {
            TestoAvviso = testo;
            _timerAvviso.Stop();
            _timerAvviso.Start();
            Ridisegna();
        }

        public void Aiuto() => DialogoAiuto.Mostra(this);

        // ---------- operazioni sui contatori ----------

        private void Salva() => Archivio.Salva(Contatori, Imp, Indice, _finestra);

        private void AggiornaTitolo() => Text = "Contatore — " + Corrente.Nome;

        private void Fotografa()
        {
            _annulla.Add(new Stato(Contatori.Select(c => c.Copia()).ToList(), Indice));
            if (_annulla.Count > 200) _annulla.RemoveAt(0);
        }

        private void Aggiornato()
        {
            Salva();
            AggiornaTitolo();
            _lista.AssicuraVisibile(Indice);
            _singola.Invalidate();
        }

        public bool PuoDiminuire(Contatore c) => Imp.Negativi || c.Valore > 0;

        public void Cambia(int delta)
        {
            if (delta < 0 && !PuoDiminuire(Corrente))
            {
                Avviso(T.AvvisoNegativi);
                return;
            }
            Fotografa();
            Corrente.Valore += delta;
            Aggiornato();
        }

        public void CambiaIndice(int k, int delta)
        {
            Indice = k;
            Cambia(delta);
        }

        public void Reset()
        {
            if (Corrente.Valore == 0) return;
            Fotografa();
            Corrente.Valore = 0;
            Aggiornato();
        }

        public void Vai(int delta) => VaiA(Indice + delta);

        public void VaiA(int k)
        {
            k = Math.Max(0, Math.Min(k, Contatori.Count - 1));
            if (k == Indice) return;
            Indice = k;
            Aggiornato();
        }

        public void Sposta(int delta)
        {
            int j = Indice + delta;
            if (j < 0 || j >= Contatori.Count) return;
            SpostaA(Indice, j);
        }

        public void SpostaA(int da, int a)
        {
            if (da < 0 || da >= Contatori.Count) return;
            a = Math.Max(0, Math.Min(a, Contatori.Count - 1));
            if (da != a)
            {
                Fotografa();
                var c = Contatori[da];
                Contatori.RemoveAt(da);
                Contatori.Insert(a, c);
            }
            Indice = a;
            Aggiornato();
        }

        public void Elimina()
        {
            if (Contatori.Count <= 1)
            {
                DialogoMessaggio.Info(this, T.EliminaTitolo, T.AlmenoUno);
                return;
            }
            var c = Corrente;
            if (!DialogoMessaggio.Conferma(this, T.EliminaTitolo, T.ConfermaElimina(c.Nome, Testo(c.Valore)), T.Elimina))
                return;
            Fotografa();
            Contatori.RemoveAt(Indice);
            if (Indice >= Contatori.Count) Indice = Contatori.Count - 1;
            Aggiornato();
        }

        public void EliminaIndice(int k)
        {
            VaiA(k);
            Elimina();
        }

        public void Nuovo()
        {
            var nome = DialogoNome.Chiedi(this, T.NuovoContatore, NomeLibero());
            _giuTenuto = false; // il rilascio del tasto è arrivato al dialogo
            if (nome == null) return;
            Fotografa();
            Contatori.Insert(Indice + 1, new Contatore(nome, 0));
            Indice++;
            Aggiornato();
        }

        private string NomeLibero()
        {
            for (int k = Contatori.Count + 1; ; k++)
            {
                string s = T.NomePredefinito(k);
                if (!Contatori.Any(c => c.Nome == s)) return s;
            }
        }

        public void Rinomina()
        {
            var nome = DialogoNome.Chiedi(this, T.RinominaTitolo, Corrente.Nome);
            if (nome == null || nome == Corrente.Nome) return;
            Fotografa();
            Corrente.Nome = nome;
            Aggiornato();
        }

        public void Annulla()
        {
            if (_annulla.Count == 0)
            {
                Avviso(T.AvvisoNienteDaAnnullare);
                return;
            }
            var s = _annulla[_annulla.Count - 1];
            _annulla.RemoveAt(_annulla.Count - 1);
            Contatori.Clear();
            Contatori.AddRange(s.Contatori);
            Indice = Math.Max(0, Math.Min(s.Indice, Contatori.Count - 1));
            Aggiornato();
        }

        // ---------- impostazioni ----------

        public void ImpostaNegativi(bool consentiti)
        {
            Imp.Negativi = consentiti;
            Salva();
            Ridisegna();
        }

        public void ImpostaTema(string tema)
        {
            Imp.Tema = tema;
            Salva();
            ApplicaTema();
        }

        public void ImpostaLingua(string lingua)
        {
            Imp.Lingua = lingua;
            T.Applica(lingua);
            Salva();
            AggiornaTitolo();
            Ridisegna();
        }

        private void ApplicaTema()
        {
            Colori.Applica(Tema.Risolvi(Imp.Tema));
            BackColor = Colori.Sfondo;
            Tema.BarraTitolo(this);
            Ridisegna();
        }

        // CSV con ";" e BOM UTF-8: si apre correttamente con Excel in italiano
        public void EsportaCsv()
        {
            using (var d = new SaveFileDialog
            {
                Title = T.EsportaTitolo,
                Filter = T.FiltroCsv,
                FileName = T.FileCsv,
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                OverwritePrompt = true
            })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    // Separatore delle impostazioni regionali (";" in Italia, "," negli USA): è quello che usa Excel
                    string sep = CultureInfo.CurrentCulture.TextInfo.ListSeparator;
                    if (string.IsNullOrEmpty(sep)) sep = ";";
                    var sb = new StringBuilder();
                    sb.Append(T.IntestazioneNome).Append(sep).Append(T.IntestazioneValore).Append("\r\n");
                    foreach (var c in Contatori)
                        sb.Append(CampoCsv(c.Nome, sep)).Append(sep).Append(c.Valore.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
                    File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true));
                    Avviso(T.AvvisoEsportati(Contatori.Count, Path.GetFileName(d.FileName)));
                }
                catch (Exception ex)
                {
                    DialogoMessaggio.Info(this, T.EsportazioneFallita, ex.Message);
                }
            }
        }

        private static string CampoCsv(string s, string sep) =>
            s.Contains(sep) || s.Contains("\"") ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;

        // Testo separato da tabulazioni: incollato in Excel finisce in due colonne
        public void CopiaAppunti()
        {
            var sb = new StringBuilder(T.IntestazioneNome + "\t" + T.IntestazioneValore + "\r\n");
            foreach (var c in Contatori)
                sb.Append(c.Nome).Append('\t').Append(c.Valore.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
            try
            {
                Clipboard.SetText(sb.ToString());
                Avviso(T.AvvisoCopiati(Contatori.Count));
            }
            catch (Exception ex)
            {
                DialogoMessaggio.Info(this, T.CopiaFallita, ex.Message);
            }
        }
    }
}
