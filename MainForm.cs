using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CounterApp
{
    internal enum ViewKind { Single, List, Settings, History }

    internal sealed class MainForm : Form
    {
        private sealed class Snapshot
        {
            public readonly List<Counter> Counters;
            public readonly int Index;
            public Snapshot(List<Counter> c, int i) { Counters = c; Index = i; }
        }

        public readonly List<Counter> Counters = new List<Counter>();
        public readonly Settings Prefs = new Settings();
        public int Index { get; private set; }
        public Counter Current => Counters[Index];
        public ViewKind ActiveView { get; private set; }
        public string NoticeText { get; private set; }
        public readonly HistoryLog History = new HistoryLog();
        // Contatore mostrato nello storico (null = tutti)
        public int? HistoryCounterId { get; private set; }

        private readonly CounterView _counterView;
        private readonly CounterListView _listView;
        private readonly SettingsView _settingsView;
        private readonly HistoryView _historyView;
        private readonly List<Snapshot> _undoStack = new List<Snapshot>();
        private readonly List<Snapshot> _redoStack = new List<Snapshot>();
        // Salvataggio dello storico raggruppato: tenendo premuto un tasto non si riscrive il file a ogni ripetizione
        private readonly Timer _historyTimer = new Timer { Interval = 1500 };
        private ViewKind _historyReturn = ViewKind.Single;
        private readonly Timer _noticeTimer = new Timer { Interval = 3000 };
        // Controllo periodico del primo piano (copre anche i passaggi tra finestre dell'app)
        private readonly Timer _foregroundTimer = new Timer { Interval = 250 };

        // True se una finestra dell'app (principale o dialogo) è quella attiva in Windows
        public bool IsForeground { get; private set; }
        private ViewKind _previousView = ViewKind.Single;
        private Rectangle _windowBounds;

        public MainForm()
        {
            int index;
            Storage.Load(Counters, Prefs, out index, out _windowBounds);
            Index = index;
            T.Apply(Prefs.Language);
            if (Counters.Count == 0) Counters.Add(new Counter(T.DefaultName(1), 0));
            // Identificativi stabili (i dati delle versioni precedenti non li avevano)
            int maxId = Counters.Max(c => c.Id);
            if (Prefs.NextId <= maxId) Prefs.NextId = maxId + 1;
            foreach (var c in Counters) if (c.Id == 0) c.Id = Prefs.NextId++;
            History.Load();
            History.TrimAll(Prefs.HistorySize, Counters.Count);
            Palette.Apply(Theme.Resolve(Prefs.Theme));

            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            AutoScaleMode = AutoScaleMode.None;
            MinimumSize = new Size(Program.S(440), Program.S(490));
            ClientSize = new Size(Program.S(520), Program.S(500));
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Palette.Background;

            // Ripristina posizione e dimensione solo se ancora visibili su uno schermo
            if (!_windowBounds.IsEmpty && Screen.AllScreens.Any(sc => sc.WorkingArea.IntersectsWith(_windowBounds)))
            {
                StartPosition = FormStartPosition.Manual;
                Bounds = new Rectangle(_windowBounds.Location,
                    new Size(Math.Max(_windowBounds.Width, MinimumSize.Width), Math.Max(_windowBounds.Height, MinimumSize.Height)));
            }

            _counterView = new CounterView(this);
            _listView = new CounterListView(this) { Visible = false };
            _settingsView = new SettingsView(this) { Visible = false };
            _historyView = new HistoryView(this) { Visible = false };
            Controls.Add(_historyView);
            Controls.Add(_settingsView);
            Controls.Add(_listView);
            Controls.Add(_counterView);
            UpdateTitle();

            _noticeTimer.Tick += (o, e) => { _noticeTimer.Stop(); NoticeText = null; RedrawAll(); };
            _historyTimer.Tick += (o, e) => { _historyTimer.Stop(); if (History.Dirty) History.Save(); };

            // Tema automatico: segue i cambi di modalità chiara/scura di Windows
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

            KeyPreview = true;
            Activated += (o, e) => { _downHeld = false; CheckForeground(); };
            Deactivate += (o, e) => { if (IsHandleCreated && !IsDisposed) BeginInvoke((Action)CheckForeground); };
            _foregroundTimer.Tick += (o, e) => CheckForeground();
            _foregroundTimer.Start();
            Shown += (o, e) => _counterView.Focus();
            FormClosing += (o, e) =>
            {
                _windowBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
                Save();
                _historyTimer.Stop();
                if (History.Dirty) History.Save();
            };
            FormClosed += (o, e) =>
            {
                _foregroundTimer.Stop();
                SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.ApplyTitleBar(this);
        }

        private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (Prefs.Theme == "auto" && IsHandleCreated) BeginInvoke((Action)ApplyTheme);
        }

        public static string FormatValue(long v) => v.ToString("N0", CultureInfo.CurrentCulture);

        // ---------- tastiera ----------

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            return HandleKey(keyData) || base.ProcessCmdKey(ref msg, keyData);
        }

        // ↓ crea un contatore solo con una pressione nuova, non tenendo premuto per scorrere
        private bool _downHeld;

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            if (e.KeyCode == Keys.Down) _downHeld = false;
        }

        private bool HandleKey(Keys k)
        {
            Keys key = k & Keys.KeyCode;
            bool ctrl = (k & Keys.Control) != 0, shift = (k & Keys.Shift) != 0, alt = (k & Keys.Alt) != 0;
            if (alt) return false;

            // Tasti validi ovunque
            switch (key)
            {
                case Keys.F1: ShowHelp(); return true;
                case Keys.S:
                    if (ctrl) return false;
                    ToggleSettings(); return true;
                case Keys.L:
                    if (ctrl) return false;
                    ShowView(ActiveView == ViewKind.List ? ViewKind.Single : ViewKind.List); return true;
                case Keys.H:
                    if (ctrl) return false;
                    ToggleHistory(); return true;
                // Ctrl+Z annulla, Ctrl+Y (o Ctrl+Maiusc+Z) ripete
                case Keys.Z:
                    if (!ctrl) return false;
                    if (shift) Redo(); else Undo();
                    return true;
                case Keys.Y:
                    if (!ctrl) return false;
                    Redo(); return true;
            }

            if (ActiveView == ViewKind.History)
            {
                switch (key)
                {
                    case Keys.Up: _historyView.Scroll(-1); return true;
                    case Keys.Down: _historyView.Scroll(+1); return true;
                    case Keys.PageUp: _historyView.ScrollPage(-1); return true;
                    case Keys.PageDown: _historyView.ScrollPage(+1); return true;
                    case Keys.Home: _historyView.Scroll(-int.MaxValue / 2); return true;
                    case Keys.End: _historyView.Scroll(int.MaxValue / 2); return true;
                    case Keys.Delete: ClearHistory(); return true;
                    case Keys.Escape:
                    case Keys.Back: CloseHistory(); return true;
                }
                return false;
            }

            if (ActiveView == ViewKind.Settings)
            {
                switch (key)
                {
                    case Keys.Up: _settingsView.MoveSelection(-1); return true;
                    case Keys.Down: _settingsView.MoveSelection(+1); return true;
                    case Keys.Left: _settingsView.ChangeValue(-1); return true;
                    case Keys.Right: _settingsView.ChangeValue(+1); return true;
                    case Keys.Enter:
                    case Keys.Space: _settingsView.Execute(); return true;
                    case Keys.Escape:
                    case Keys.Back: CloseSettings(); return true;
                }
                return false;
            }

            switch (key)
            {
                case Keys.Add:
                case Keys.Oemplus:
                case Keys.Space:
                    if (ctrl) return false;
                    Adjust(+1); return true;
                case Keys.Subtract:
                case Keys.OemMinus:
                    if (ctrl) return false;
                    Adjust(-1); return true;

                // Uguale in entrambe le viste: ↑↓ contatore, ←→ valore, Ctrl+↑↓ sposta
                case Keys.Up:
                    if (ctrl) MoveBy(-1); else GoBy(-1);
                    return true;
                case Keys.Down:
                {
                    bool freshPress = !_downHeld;
                    _downHeld = true;
                    if (ctrl) MoveBy(+1);
                    else if (Index < Counters.Count - 1) GoBy(+1);
                    else if (freshPress) NewCounter(); // ↓ sull'ultimo = nuovo contatore
                    return true;
                }
                case Keys.Left:
                    if (!ctrl) Adjust(-1);
                    return true;
                case Keys.Right:
                    if (!ctrl) Adjust(+1);
                    return true;

                case Keys.Home: GoTo(0); return true;
                case Keys.End: GoTo(Counters.Count - 1); return true;

                // Canc elimina (con conferma), 0 azzera
                case Keys.Delete:
                    if (ctrl) return false;
                    DeleteCurrent(); return true;
                // 1…9: +N, Maiusc+1…9: −N (il tastierino solo per aggiungere: con Maiusc Windows lo trasforma in frecce)
                case Keys.D1: case Keys.D2: case Keys.D3: case Keys.D4: case Keys.D5:
                case Keys.D6: case Keys.D7: case Keys.D8: case Keys.D9:
                    if (ctrl) return false;
                    Adjust(shift ? -(DigitOf(key, Keys.D0)) : DigitOf(key, Keys.D0));
                    return true;
                case Keys.NumPad1: case Keys.NumPad2: case Keys.NumPad3: case Keys.NumPad4: case Keys.NumPad5:
                case Keys.NumPad6: case Keys.NumPad7: case Keys.NumPad8: case Keys.NumPad9:
                    if (ctrl) return false;
                    Adjust(DigitOf(key, Keys.NumPad0));
                    return true;
                // A: importo a scelta (Maiusc+A parte da "sottrai")
                case Keys.A:
                    if (ctrl) return false;
                    AskAmount(shift);
                    return true;
                case Keys.D0:
                case Keys.NumPad0:
                    if (ctrl || shift) return false;
                    Reset(); return true;
                case Keys.Escape:
                case Keys.Enter:
                    if (ActiveView != ViewKind.List) return false;
                    ShowView(ViewKind.Single); return true;
                case Keys.N: NewCounter(); return true;
                case Keys.R:
                case Keys.F2:
                    if (ctrl) return false;
                    Rename(); return true;
            }
            return false;
        }

        // ---------- viste ----------

        private void ShowView(ViewKind v)
        {
            if (v == ViewKind.Settings && ActiveView != ViewKind.Settings) _previousView = ActiveView;
            ActiveView = v;
            _counterView.Visible = v == ViewKind.Single;
            _listView.Visible = v == ViewKind.List;
            _settingsView.Visible = v == ViewKind.Settings;
            _historyView.Visible = v == ViewKind.History;
            if (v == ViewKind.List) _listView.EnsureVisible(Index);
            Control active = v == ViewKind.Single ? (Control)_counterView : v == ViewKind.List ? (Control)_listView
                           : v == ViewKind.Settings ? (Control)_settingsView : _historyView;
            active.Invalidate();
            active.Focus();
        }

        public void ShowList() => ShowView(ViewKind.List);
        public void ShowCounter() => ShowView(ViewKind.Single);
        public void CloseSettings() => ShowView(_previousView);
        public void ToggleSettings()
        {
            if (ActiveView == ViewKind.Settings) CloseSettings();
            else ShowView(ViewKind.Settings);
        }

        // Storico: dalla vista contatore mostra quel contatore, altrimenti tutti
        public void ToggleHistory()
        {
            if (ActiveView == ViewKind.History) { CloseHistory(); return; }
            HistoryCounterId = ActiveView == ViewKind.Single ? Current.Id : (int?)null;
            _historyReturn = ActiveView;
            _historyView.ResetScroll();
            ShowView(ViewKind.History);
        }

        public void CloseHistory() => ShowView(_historyReturn);

        public void ClearHistory()
        {
            string text = HistoryCounterId == null
                ? T.ConfirmClearHistoryAll
                : T.ConfirmClearHistoryOf(NameOf(HistoryCounterId.Value, ""));
            if (!MessageDialog.Confirm(this, T.ClearHistoryTitle, text, T.ClearLabel)) return;
            History.Clear(HistoryCounterId);
            History.Save();
            _historyView.ResetScroll();
        }

        // Nome attuale del contatore (o quello registrato, se nel frattempo è stato eliminato)
        public string NameOf(int id, string fallback)
        {
            var c = Counters.FirstOrDefault(x => x.Id == id);
            return c != null ? c.Name : fallback;
        }

        private void RedrawAll()
        {
            _counterView.Invalidate();
            _listView.Invalidate();
            _settingsView.Invalidate();
            _historyView.Invalidate();
        }

        private void CheckForeground()
        {
            bool now = Form.ActiveForm != null && WindowState != FormWindowState.Minimized;
            if (now == IsForeground) return;
            IsForeground = now;
            RedrawAll();
        }

        public void ShowNotice(string text)
        {
            NoticeText = text;
            _noticeTimer.Stop();
            _noticeTimer.Start();
            RedrawAll();
        }

        public void ShowHelp() => HelpDialog.Open(this);

        // ---------- operazioni sui contatori ----------

        private void Save() => Storage.Save(Counters, Prefs, Index, _windowBounds);

        private void UpdateTitle() => Text = "Contatore — " + Current.Name;

        private Snapshot CaptureState() => new Snapshot(Counters.Select(c => c.Clone()).ToList(), Index);

        // Prima di ogni modifica: punto di annullamento. Una modifica nuova cancella i "ripeti" in sospeso.
        private void TakeSnapshot()
        {
            _undoStack.Add(CaptureState());
            if (_undoStack.Count > 200) _undoStack.RemoveAt(0);
            _redoStack.Clear();
        }

        private void CommitChange()
        {
            Save();
            UpdateTitle();
            _listView.EnsureVisible(Index);
            _counterView.Invalidate();
            _historyView.Invalidate();
        }

        private void Log(Counter c, HistoryKind kind, long before, long after,
                         HistorySource source = HistorySource.User, string oldName = null)
        {
            History.Add(new HistoryEntry
            {
                Time = DateTime.Now,
                CounterId = c.Id,
                Name = c.Name,
                OldName = oldName,
                Kind = kind,
                Source = source,
                Before = before,
                After = after
            }, Prefs.HistorySize, Counters.Count);
            _historyTimer.Stop();
            _historyTimer.Start();
        }

        // Annulla/ripeti: registra nello storico le differenze tra lo stato di prima e quello di dopo
        private void LogDiff(List<Counter> before, List<Counter> after, HistorySource source)
        {
            var old = new Dictionary<int, Counter>();
            foreach (var c in before) old[c.Id] = c;
            var now = new HashSet<int>(after.Select(c => c.Id));
            foreach (var c in after)
            {
                Counter o;
                if (!old.TryGetValue(c.Id, out o)) { Log(c, HistoryKind.Created, c.Value, c.Value, source); continue; }
                if (o.Name != c.Name) Log(c, HistoryKind.Renamed, c.Value, c.Value, source, o.Name);
                if (o.Value != c.Value) Log(c, HistoryKind.Value, o.Value, c.Value, source);
            }
            foreach (var c in before)
                if (!now.Contains(c.Id)) Log(c, HistoryKind.Deleted, c.Value, c.Value, source);
        }

        private void Restore(Snapshot s, HistorySource source)
        {
            var before = Counters.ToList();
            Counters.Clear();
            Counters.AddRange(s.Counters.Select(c => c.Clone()));
            Index = Math.Max(0, Math.Min(s.Index, Counters.Count - 1));
            LogDiff(before, Counters, source);
            CommitChange();
        }

        public bool CanDecrease(Counter c) => Prefs.AllowNegatives || c.Value > 0;

        private static int DigitOf(Keys key, Keys zero) => (int)key - (int)zero;

        public void Adjust(long delta)
        {
            if (delta < 0 && !Prefs.AllowNegatives)
            {
                if (Current.Value <= 0)
                {
                    ShowNotice(T.NoticeNegatives);
                    return;
                }
                if (Current.Value + delta < 0)
                {
                    // Con i valori sotto zero bloccati, un −N troppo grande si ferma a 0
                    delta = -Current.Value;
                    ShowNotice(T.NoticeStoppedAtZero);
                }
            }
            TakeSnapshot();
            long old = Current.Value;
            Current.Value += delta;
            Log(Current, HistoryKind.Value, old, Current.Value);
            CommitChange();
        }

        public void AskAmount(bool subtract)
        {
            long? delta = AmountDialog.Ask(this, Current, subtract, Prefs.LastAmount, Prefs.AllowNegatives);
            _downHeld = false;
            if (delta == null) return;
            Prefs.LastAmount = Math.Abs(delta.Value);
            Adjust(delta.Value);
        }

        public void AdjustAt(int k, long delta)
        {
            Index = k;
            Adjust(delta);
        }

        public void Reset()
        {
            if (Current.Value == 0) return;
            TakeSnapshot();
            Log(Current, HistoryKind.Reset, Current.Value, 0);
            Current.Value = 0;
            CommitChange();
        }

        public void GoBy(int delta) => GoTo(Index + delta);

        public void GoTo(int k)
        {
            k = Math.Max(0, Math.Min(k, Counters.Count - 1));
            if (k == Index) return;
            Index = k;
            CommitChange();
        }

        public void MoveBy(int delta)
        {
            int j = Index + delta;
            if (j < 0 || j >= Counters.Count) return;
            MoveTo(Index, j);
        }

        public void MoveTo(int src, int a)
        {
            if (src < 0 || src >= Counters.Count) return;
            a = Math.Max(0, Math.Min(a, Counters.Count - 1));
            if (src != a)
            {
                TakeSnapshot();
                var c = Counters[src];
                Counters.RemoveAt(src);
                Counters.Insert(a, c);
            }
            Index = a;
            CommitChange();
        }

        public void DeleteCurrent()
        {
            if (Counters.Count <= 1)
            {
                MessageDialog.Info(this, T.DeleteTitle, T.AtLeastOne);
                return;
            }
            var c = Current;
            if (!MessageDialog.Confirm(this, T.DeleteTitle, T.ConfirmDelete(c.Name, FormatValue(c.Value)), T.DeleteLabel))
                return;
            TakeSnapshot();
            Log(c, HistoryKind.Deleted, c.Value, c.Value);
            Counters.RemoveAt(Index);
            if (Index >= Counters.Count) Index = Counters.Count - 1;
            CommitChange();
        }

        public void DeleteAt(int k)
        {
            GoTo(k);
            DeleteCurrent();
        }

        public void NewCounter()
        {
            var name = NameDialog.Ask(this, T.NewCounter, FreeName());
            _downHeld = false; // il rilascio del tasto è arrivato al dialogo
            if (name == null) return;
            TakeSnapshot();
            var created = new Counter(name, 0, Prefs.NextId++);
            Counters.Insert(Index + 1, created);
            Index++;
            Log(created, HistoryKind.Created, 0, 0);
            CommitChange();
        }

        private string FreeName()
        {
            for (int k = Counters.Count + 1; ; k++)
            {
                string s = T.DefaultName(k);
                if (!Counters.Any(c => c.Name == s)) return s;
            }
        }

        public void Rename()
        {
            var name = NameDialog.Ask(this, T.RenameTitle, Current.Name);
            if (name == null || name == Current.Name) return;
            TakeSnapshot();
            string oldName = Current.Name;
            Current.Name = name;
            Log(Current, HistoryKind.Renamed, Current.Value, Current.Value, HistorySource.User, oldName);
            CommitChange();
        }

        public void Undo()
        {
            if (_undoStack.Count == 0)
            {
                ShowNotice(T.NoticeNothingToUndo);
                return;
            }
            var s = _undoStack[_undoStack.Count - 1];
            _undoStack.RemoveAt(_undoStack.Count - 1);
            _redoStack.Add(CaptureState());
            Restore(s, HistorySource.Undo);
        }

        public void Redo()
        {
            if (_redoStack.Count == 0)
            {
                ShowNotice(T.NoticeNothingToRedo);
                return;
            }
            var s = _redoStack[_redoStack.Count - 1];
            _redoStack.RemoveAt(_redoStack.Count - 1);
            _undoStack.Add(CaptureState());
            if (_undoStack.Count > 200) _undoStack.RemoveAt(0);
            Restore(s, HistorySource.Redo);
        }

        public void SetHistorySize(int size)
        {
            Prefs.HistorySize = size;
            History.TrimAll(size, Counters.Count);
            if (History.Dirty) History.Save();
            Save();
            RedrawAll();
        }

        // ---------- impostazioni ----------

        public void SetAllowNegatives(bool allowed)
        {
            Prefs.AllowNegatives = allowed;
            Save();
            RedrawAll();
        }

        public void SetTheme(string theme)
        {
            Prefs.Theme = theme;
            Save();
            ApplyTheme();
        }

        public void SetLanguage(string language)
        {
            Prefs.Language = language;
            T.Apply(language);
            Save();
            UpdateTitle();
            RedrawAll();
        }

        private void ApplyTheme()
        {
            Palette.Apply(Theme.Resolve(Prefs.Theme));
            BackColor = Palette.Background;
            Theme.ApplyTitleBar(this);
            RedrawAll();
        }

        // CSV con ";" e BOM UTF-8: si apre correttamente con Excel in italiano
        public void ExportCsv()
        {
            using (var d = new SaveFileDialog
            {
                Title = T.ExportTitle,
                Filter = T.CsvFilter,
                FileName = T.CsvFileName,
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
                    sb.Append(T.HeaderName).Append(sep).Append(T.HeaderValue).Append("\r\n");
                    foreach (var c in Counters)
                        sb.Append(CsvField(c.Name, sep)).Append(sep).Append(c.Value.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
                    File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true));
                    ShowNotice(T.NoticeExported(Counters.Count, Path.GetFileName(d.FileName)));
                }
                catch (Exception ex)
                {
                    MessageDialog.Info(this, T.ExportFailed, ex.Message);
                }
            }
        }

        private static string CsvField(string s, string sep) =>
            s.Contains(sep) || s.Contains("\"") ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;

        // Testo separato da tabulazioni: incollato in Excel finisce in due colonne
        public void CopyToClipboard()
        {
            var sb = new StringBuilder(T.HeaderName + "\t" + T.HeaderValue + "\r\n");
            foreach (var c in Counters)
                sb.Append(c.Name).Append('\t').Append(c.Value.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
            try
            {
                Clipboard.SetText(sb.ToString());
                ShowNotice(T.NoticeCopied(Counters.Count));
            }
            catch (Exception ex)
            {
                MessageDialog.Info(this, T.CopyFailed, ex.Message);
            }
        }
    }
}
