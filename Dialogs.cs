using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace CounterApp
{
    // Base per le finestre di dialogo: segue il tema (anche la barra del titolo), Invio conferma, Esc annulla
    internal class DialogBase : Form
    {
        protected readonly TableLayoutPanel Body;
        private readonly List<Button> _buttons = new List<Button>(); // da sinistra a destra

        protected static int S(float v) => Program.S(v);

        protected DialogBase(string title)
        {
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.None;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Font = new Font("Segoe UI", 10F);
            BackColor = Palette.Background;
            ForeColor = Palette.Foreground;

            Body = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                Padding = new Padding(S(16), S(14), S(16), S(14)),
                Location = Point.Empty
            };
            Controls.Add(Body);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.ApplyTitleBar(this);
        }

        // Lo stile "primario" (blu) segue il focus: si vede sempre quale pulsante risponde a Invio
        protected Button MakeButton(string text, DialogResult result, bool primary)
        {
            var b = new Button
            {
                Text = text,
                DialogResult = result,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                AutoSize = true,
                MinimumSize = new Size(S(100), S(34)),
                Padding = new Padding(S(10), 0, S(10), 0),
                Margin = new Padding(S(8), 0, 0, 0)
            };
            b.GotFocus += (o, e) => UpdateButtons();
            b.LostFocus += (o, e) => UpdateButtons();
            return b;
        }

        private void UpdateButtons()
        {
            bool noneFocused = !_buttons.Any(x => x.Focused);
            foreach (var b in _buttons)
            {
                bool active = b.Focused || (noneFocused && b == AcceptButton);
                b.BackColor = active ? Palette.Accent : Palette.ButtonFill;
                b.ForeColor = active ? Color.White : Palette.Foreground;
                b.FlatAppearance.BorderColor = active ? Palette.Accent : Palette.Separator;
                b.FlatAppearance.MouseOverBackColor = active ? Palette.AccentHover : Palette.ButtonHover;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            UpdateButtons();
        }

        // ←/→ spostano il focus tra i pulsanti (non dentro le caselle di testo)
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            var active = ActiveControl as Button;
            if (active != null && (keyData == Keys.Left || keyData == Keys.Right))
            {
                int i = _buttons.IndexOf(active) + (keyData == Keys.Left ? -1 : 1);
                if (i >= 0 && i < _buttons.Count) _buttons[i].Focus();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // Riga di pulsanti allineata a destra (l'ultimo passato è il più a destra)
        protected void AddButtons(params Button[] buttons)
        {
            var row = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Anchor = AnchorStyles.Right,
                Margin = new Padding(0, S(16), 0, 0)
            };
            for (int i = buttons.Length - 1; i >= 0; i--) row.Controls.Add(buttons[i]);
            _buttons.AddRange(buttons);
            Body.Controls.Add(row);
        }

        protected Label MakeLabel(string text, bool bold = false, int maxWidth = 0)
        {
            var l = new Label
            {
                Text = text,
                AutoSize = true,
                ForeColor = Palette.Foreground,
                Margin = new Padding(0, 0, 0, S(6))
            };
            if (bold) l.Font = new Font(Font, FontStyle.Bold);
            if (maxWidth > 0) l.MaximumSize = new Size(maxWidth, 0);
            return l;
        }
    }

    // Nome nuovo / rinomina
    internal sealed class NameDialog : DialogBase
    {
        private readonly TextBox _txt;

        private NameDialog(string title, string initial) : base(title)
        {
            Body.Controls.Add(MakeLabel(T.NameLabel));
            _txt = new TextBox
            {
                Width = S(320),
                Text = initial,
                MaxLength = 60,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Palette.ButtonFill,
                ForeColor = Palette.Foreground,
                Margin = new Padding(0)
            };
            Body.Controls.Add(_txt);
            var ok = MakeButton(T.Ok, DialogResult.OK, true);
            var cancel = MakeButton(T.CancelLabel, DialogResult.Cancel, false);
            AddButtons(ok, cancel);
            AcceptButton = ok;
            CancelButton = cancel;
            _txt.TextChanged += (o, e) => ok.Enabled = Storage.CleanName(_txt.Text) != null;
            Shown += (o, e) => { _txt.Focus(); _txt.SelectAll(); };
        }

        public static string Ask(IWin32Window owner, string title, string initial)
        {
            using (var d = new NameDialog(title, initial))
                return d.ShowDialog(owner) == DialogResult.OK ? Storage.CleanName(d._txt.Text) : null;
        }
    }

    // Conferma (OK/Annulla) o semplice messaggio (solo OK)
    internal sealed class MessageDialog : DialogBase
    {
        private readonly bool _withCancel;

        private MessageDialog(string title, string text, string okText, bool withCancel) : base(title)
        {
            _withCancel = withCancel;
            Body.Controls.Add(MakeLabel(text, false, S(380)));
            var ok = MakeButton(withCancel ? okText + " (" + T.KeyYes + ")" : okText, DialogResult.OK, true);
            AcceptButton = ok;
            if (withCancel)
            {
                var cancel = MakeButton(T.CancelLabel + " (N)", DialogResult.Cancel, false);
                AddButtons(ok, cancel);
                CancelButton = cancel;
            }
            else
            {
                AddButtons(ok);
                CancelButton = ok;
            }
            Shown += (o, e) => ok.Focus();
        }

        // Conferma rapida: S/Y = sì, N = no (oltre a Invio/Esc)
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_withCancel)
            {
                if (keyData == Keys.Y || keyData == Keys.S) { DialogResult = DialogResult.OK; return true; }
                if (keyData == Keys.N) { DialogResult = DialogResult.Cancel; return true; }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        public static bool Confirm(IWin32Window owner, string title, string text, string okText)
        {
            using (var d = new MessageDialog(title, text, okText, true))
                return d.ShowDialog(owner) == DialogResult.OK;
        }

        public static void Info(IWin32Window owner, string title, string text)
        {
            using (var d = new MessageDialog(title, text, T.Ok, false))
                d.ShowDialog(owner);
        }
    }

    // Guida ai tasti: tabella a due colonne
    internal sealed class HelpDialog : DialogBase
    {
        private HelpDialog() : base(T.HelpTitle)
        {
            var tab = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                Margin = new Padding(0)
            };
            bool first = true;
            foreach (var row in T.Help)
            {
                if (row[0] == "#")
                {
                    var t = MakeLabel(row[1], true);
                    t.ForeColor = Palette.Accent;
                    t.Margin = new Padding(0, first ? 0 : S(12), 0, S(4));
                    tab.Controls.Add(t);
                    tab.SetColumnSpan(t, 2);
                    first = false;
                    continue;
                }
                var k = MakeLabel(row[0], true);
                k.Margin = new Padding(0, 0, S(18), S(3));
                var d = MakeLabel(row[1], false, S(360));
                d.Margin = new Padding(0, 0, 0, S(3));
                tab.Controls.Add(k);
                tab.Controls.Add(d);
            }
            Body.Controls.Add(tab);
            var closeButton = MakeButton(T.CloseLabel, DialogResult.OK, true);
            AddButtons(closeButton);
            AcceptButton = closeButton;
            CancelButton = closeButton;
            KeyPreview = true;
            KeyDown += (o, e) => { if (e.KeyCode == Keys.F1) Close(); };
        }

        public static void Open(IWin32Window owner)
        {
            using (var d = new HelpDialog()) d.ShowDialog(owner);
        }
    }

    // Importo a scelta: + / − cambiano operazione, ↑↓ ±1, anteprima del risultato
    internal sealed class AmountDialog : DialogBase
    {
        private readonly TextBox _txt;
        private readonly Button _add, _sub, _ok;
        private readonly Label _preview;
        private readonly Counter _counter;
        private readonly bool _allowNegatives;
        private bool _subtract;

        private AmountDialog(Counter counter, bool subtract, long last, bool allowNegatives) : base(T.AmountTitle)
        {
            _counter = counter;
            _subtract = subtract;
            _allowNegatives = allowNegatives;

            var modes = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Margin = new Padding(0, 0, 0, S(10))
            };
            _add = ModeButton(T.AmountAdd, false);
            _sub = ModeButton(T.AmountSubtract, true);
            modes.Controls.Add(_add);
            modes.Controls.Add(_sub);
            Body.Controls.Add(modes);

            _txt = new TextBox
            {
                Width = S(300),
                Font = new Font("Segoe UI", 16F),
                MaxLength = 9,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Palette.ButtonFill,
                ForeColor = Palette.Foreground,
                Text = last > 0 ? last.ToString(CultureInfo.InvariantCulture) : "",
                Margin = new Padding(0)
            };
            Body.Controls.Add(_txt);

            _preview = MakeLabel("", true);
            _preview.Margin = new Padding(0, S(10), 0, S(2));
            Body.Controls.Add(_preview);
            var hint = MakeLabel(T.AmountHint, false, S(320));
            hint.ForeColor = Palette.Muted;
            hint.Font = new Font("Segoe UI", 8.5F);
            Body.Controls.Add(hint);

            _ok = MakeButton(T.Ok, DialogResult.OK, true);
            var cancel = MakeButton(T.CancelLabel, DialogResult.Cancel, false);
            AddButtons(_ok, cancel);
            AcceptButton = _ok;
            CancelButton = cancel;

            // Solo cifre; + e − cambiano operazione invece di essere scritti
            _txt.KeyPress += (o, e) =>
            {
                if (e.KeyChar == '+') { SetMode(false); e.Handled = true; }
                else if (e.KeyChar == '-') { SetMode(true); e.Handled = true; }
                else if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
            };
            _txt.KeyDown += (o, e) =>
            {
                if (e.KeyCode != Keys.Up && e.KeyCode != Keys.Down) return;
                long v = Math.Max(1, Amount + (e.KeyCode == Keys.Up ? 1 : -1));
                _txt.Text = v.ToString(CultureInfo.InvariantCulture);
                _txt.SelectionStart = _txt.Text.Length;
                e.Handled = e.SuppressKeyPress = true;
            };
            _txt.TextChanged += (o, e) => UpdateState();
            Shown += (o, e) => { _txt.Focus(); _txt.SelectAll(); };
            UpdateState();
        }

        private Button ModeButton(string text, bool subtract)
        {
            var b = new Button
            {
                Text = text,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                TabStop = false,
                AutoSize = true,
                MinimumSize = new Size(S(140), S(34)),
                Margin = new Padding(0, 0, S(8), 0)
            };
            b.Click += (o, e) => { SetMode(subtract); _txt.Focus(); };
            return b;
        }

        private long Amount
        {
            get
            {
                long v;
                return long.TryParse(_txt.Text, NumberStyles.None, CultureInfo.InvariantCulture, out v) && v > 0 ? v : 0;
            }
        }

        private void SetMode(bool subtract)
        {
            _subtract = subtract;
            UpdateState();
        }

        private void UpdateState()
        {
            foreach (var b in new[] { _add, _sub })
            {
                bool active = (b == _sub) == _subtract;
                b.BackColor = active ? Palette.Accent : Palette.ButtonFill;
                b.ForeColor = active ? Color.White : Palette.Foreground;
                b.FlatAppearance.BorderColor = active ? Palette.Accent : Palette.Separator;
            }
            long a = Amount;
            _ok.Enabled = a > 0;
            long after = _counter.Value + (_subtract ? -a : a);
            if (_subtract && !_allowNegatives && after < 0) after = Math.Min(0, _counter.Value);
            _preview.Text = a > 0
                ? _counter.Name + ":  " + MainForm.FormatValue(_counter.Value) + "  →  " + MainForm.FormatValue(after)
                : _counter.Name + ":  " + MainForm.FormatValue(_counter.Value);
        }

        // Restituisce la variazione con segno, oppure null se annullato
        public static long? Ask(IWin32Window owner, Counter counter, bool subtract, long last, bool allowNegatives)
        {
            using (var d = new AmountDialog(counter, subtract, last, allowNegatives))
            {
                if (d.ShowDialog(owner) != DialogResult.OK || d.Amount <= 0) return null;
                return d._subtract ? -d.Amount : d.Amount;
            }
        }
    }
}
