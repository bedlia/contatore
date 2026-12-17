using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace ContatoreApp
{
    // Base per le finestre di dialogo: segue il tema (anche la barra del titolo), Invio conferma, Esc annulla
    internal class DialogoBase : Form
    {
        protected readonly TableLayoutPanel Corpo;
        private readonly List<Button> _pulsanti = new List<Button>(); // da sinistra a destra

        protected static int S(float v) => Program.S(v);

        protected DialogoBase(string titolo)
        {
            Text = titolo;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.None;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Font = new Font("Segoe UI", 10F);
            BackColor = Colori.Sfondo;
            ForeColor = Colori.Testo;

            Corpo = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                Padding = new Padding(S(16), S(14), S(16), S(14)),
                Location = Point.Empty
            };
            Controls.Add(Corpo);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Tema.BarraTitolo(this);
        }

        // Lo stile "primario" (blu) segue il focus: si vede sempre quale pulsante risponde a Invio
        protected Button Bottone(string testo, DialogResult risultato, bool primario)
        {
            var b = new Button
            {
                Text = testo,
                DialogResult = risultato,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                AutoSize = true,
                MinimumSize = new Size(S(100), S(34)),
                Padding = new Padding(S(10), 0, S(10), 0),
                Margin = new Padding(S(8), 0, 0, 0)
            };
            b.GotFocus += (o, e) => AggiornaPulsanti();
            b.LostFocus += (o, e) => AggiornaPulsanti();
            return b;
        }

        private void AggiornaPulsanti()
        {
            bool nessunoAttivo = !_pulsanti.Any(x => x.Focused);
            foreach (var b in _pulsanti)
            {
                bool attivo = b.Focused || (nessunoAttivo && b == AcceptButton);
                b.BackColor = attivo ? Colori.Accento : Colori.Pulsante;
                b.ForeColor = attivo ? Color.White : Colori.Testo;
                b.FlatAppearance.BorderColor = attivo ? Colori.Accento : Colori.Separatore;
                b.FlatAppearance.MouseOverBackColor = attivo ? Colori.AccentoHover : Colori.PulsanteHover;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            AggiornaPulsanti();
        }

        // ←/→ spostano il focus tra i pulsanti (non dentro le caselle di testo)
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            var attivo = ActiveControl as Button;
            if (attivo != null && (keyData == Keys.Left || keyData == Keys.Right))
            {
                int i = _pulsanti.IndexOf(attivo) + (keyData == Keys.Left ? -1 : 1);
                if (i >= 0 && i < _pulsanti.Count) _pulsanti[i].Focus();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // Riga di pulsanti allineata a destra (l'ultimo passato è il più a destra)
        protected void AggiungiPulsanti(params Button[] pulsanti)
        {
            var riga = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Anchor = AnchorStyles.Right,
                Margin = new Padding(0, S(16), 0, 0)
            };
            for (int i = pulsanti.Length - 1; i >= 0; i--) riga.Controls.Add(pulsanti[i]);
            _pulsanti.AddRange(pulsanti);
            Corpo.Controls.Add(riga);
        }

        protected Label Etichetta(string testo, bool grassetto = false, int larghezzaMax = 0)
        {
            var l = new Label
            {
                Text = testo,
                AutoSize = true,
                ForeColor = Colori.Testo,
                Margin = new Padding(0, 0, 0, S(6))
            };
            if (grassetto) l.Font = new Font(Font, FontStyle.Bold);
            if (larghezzaMax > 0) l.MaximumSize = new Size(larghezzaMax, 0);
            return l;
        }
    }

    // Nome nuovo / rinomina
    internal sealed class DialogoNome : DialogoBase
    {
        private readonly TextBox _txt;

        private DialogoNome(string titolo, string iniziale) : base(titolo)
        {
            Corpo.Controls.Add(Etichetta(T.Nome));
            _txt = new TextBox
            {
                Width = S(320),
                Text = iniziale,
                MaxLength = 60,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Colori.Pulsante,
                ForeColor = Colori.Testo,
                Margin = new Padding(0)
            };
            Corpo.Controls.Add(_txt);
            var ok = Bottone(T.Ok, DialogResult.OK, true);
            var annulla = Bottone(T.Annulla, DialogResult.Cancel, false);
            AggiungiPulsanti(ok, annulla);
            AcceptButton = ok;
            CancelButton = annulla;
            _txt.TextChanged += (o, e) => ok.Enabled = Archivio.PulisciNome(_txt.Text) != null;
            Shown += (o, e) => { _txt.Focus(); _txt.SelectAll(); };
        }

        public static string Chiedi(IWin32Window proprietario, string titolo, string iniziale)
        {
            using (var d = new DialogoNome(titolo, iniziale))
                return d.ShowDialog(proprietario) == DialogResult.OK ? Archivio.PulisciNome(d._txt.Text) : null;
        }
    }

    // Conferma (OK/Annulla) o semplice messaggio (solo OK)
    internal sealed class DialogoMessaggio : DialogoBase
    {
        private readonly bool _conAnnulla;

        private DialogoMessaggio(string titolo, string testo, string testoOk, bool conAnnulla) : base(titolo)
        {
            _conAnnulla = conAnnulla;
            Corpo.Controls.Add(Etichetta(testo, false, S(380)));
            var ok = Bottone(conAnnulla ? testoOk + " (" + T.TSi + ")" : testoOk, DialogResult.OK, true);
            AcceptButton = ok;
            if (conAnnulla)
            {
                var annulla = Bottone(T.Annulla + " (N)", DialogResult.Cancel, false);
                AggiungiPulsanti(ok, annulla);
                CancelButton = annulla;
            }
            else
            {
                AggiungiPulsanti(ok);
                CancelButton = ok;
            }
            Shown += (o, e) => ok.Focus();
        }

        // Conferma rapida: S/Y = sì, N = no (oltre a Invio/Esc)
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_conAnnulla)
            {
                if (keyData == Keys.Y || keyData == Keys.S) { DialogResult = DialogResult.OK; return true; }
                if (keyData == Keys.N) { DialogResult = DialogResult.Cancel; return true; }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        public static bool Conferma(IWin32Window proprietario, string titolo, string testo, string testoOk)
        {
            using (var d = new DialogoMessaggio(titolo, testo, testoOk, true))
                return d.ShowDialog(proprietario) == DialogResult.OK;
        }

        public static void Info(IWin32Window proprietario, string titolo, string testo)
        {
            using (var d = new DialogoMessaggio(titolo, testo, T.Ok, false))
                d.ShowDialog(proprietario);
        }
    }

    // Guida ai tasti: tabella a due colonne
    internal sealed class DialogoAiuto : DialogoBase
    {
        private DialogoAiuto() : base(T.GuidaTitolo)
        {
            var tab = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                Margin = new Padding(0)
            };
            bool primo = true;
            foreach (var riga in T.Guida)
            {
                if (riga[0] == "#")
                {
                    var t = Etichetta(riga[1], true);
                    t.ForeColor = Colori.Accento;
                    t.Margin = new Padding(0, primo ? 0 : S(12), 0, S(4));
                    tab.Controls.Add(t);
                    tab.SetColumnSpan(t, 2);
                    primo = false;
                    continue;
                }
                var k = Etichetta(riga[0], true);
                k.Margin = new Padding(0, 0, S(18), S(3));
                var d = Etichetta(riga[1], false, S(360));
                d.Margin = new Padding(0, 0, 0, S(3));
                tab.Controls.Add(k);
                tab.Controls.Add(d);
            }
            Corpo.Controls.Add(tab);
            var chiudi = Bottone(T.Chiudi, DialogResult.OK, true);
            AggiungiPulsanti(chiudi);
            AcceptButton = chiudi;
            CancelButton = chiudi;
            KeyPreview = true;
            KeyDown += (o, e) => { if (e.KeyCode == Keys.F1) Close(); };
        }

        public static void Mostra(IWin32Window proprietario)
        {
            using (var d = new DialogoAiuto()) d.ShowDialog(proprietario);
        }
    }
}
