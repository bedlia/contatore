using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace CounterApp
{
    internal enum HistoryKind { Value, Reset, Created, Deleted, Renamed }
    internal enum HistorySource { User, Undo, Redo }

    internal sealed class HistoryEntry
    {
        public DateTime Time;
        public int CounterId;
        public string Name;      // nome al momento dell'operazione
        public string OldName;   // solo per le rinomine
        public HistoryKind Kind;
        public HistorySource Source;
        public long Before, After;
    }

    // Registro delle operazioni, dal più vecchio al più recente, salvato in %APPDATA%\Contatore\history.txt
    internal sealed class HistoryLog
    {
        private static readonly string FilePath = Path.Combine(Storage.Folder, "history.txt");
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private readonly List<HistoryEntry> _items = new List<HistoryEntry>();

        public bool Dirty { get; private set; }

        // Dal più recente; counterId null = tutti i contatori
        public List<HistoryEntry> Newest(int? counterId)
        {
            var r = new List<HistoryEntry>();
            for (int i = _items.Count - 1; i >= 0; i--)
                if (counterId == null || _items[i].CounterId == counterId) r.Add(_items[i]);
            return r;
        }

        public void Add(HistoryEntry e, int perCounter, int counters)
        {
            _items.Add(e);
            // Limite per contatore: si toglie la sua operazione più vecchia
            int n = 0;
            foreach (var x in _items) if (x.CounterId == e.CounterId) n++;
            if (n > perCounter) _items.RemoveAt(_items.FindIndex(x => x.CounterId == e.CounterId));
            TrimTotal(perCounter, counters);
            Dirty = true;
        }

        // Riapplica i limiti a tutto il registro (dopo un cambio di impostazione)
        public void TrimAll(int perCounter, int counters)
        {
            var count = new Dictionary<int, int>();
            var keep = new List<HistoryEntry>();
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                int id = _items[i].CounterId, c;
                count.TryGetValue(id, out c);
                if (c < perCounter) keep.Add(_items[i]);
                count[id] = c + 1;
            }
            keep.Reverse();
            if (keep.Count != _items.Count)
            {
                _items.Clear();
                _items.AddRange(keep);
                Dirty = true;
            }
            TrimTotal(perCounter, counters);
        }

        // Tetto complessivo: limita anche lo storico dei contatori eliminati
        private void TrimTotal(int perCounter, int counters)
        {
            int max = perCounter * Math.Max(10, counters);
            if (_items.Count <= max) return;
            _items.RemoveRange(0, _items.Count - max);
            Dirty = true;
        }

        public void Clear(int? counterId)
        {
            int countBefore = _items.Count;
            if (counterId == null) _items.Clear();
            else _items.RemoveAll(x => x.CounterId == counterId);
            if (_items.Count != countBefore) Dirty = true;
        }

        public void Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                foreach (var row in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    if (row.Length == 0 || row[0] == '#') continue;
                    // ticks, id, tipo, origine, prima, dopo, nome, nome precedente
                    var p = row.Split('\t');
                    if (p.Length < 7) continue;
                    long ticks, before, after;
                    int id, kind, source;
                    if (!long.TryParse(p[0], NumberStyles.Integer, Inv, out ticks)
                        || !int.TryParse(p[1], NumberStyles.Integer, Inv, out id)
                        || !int.TryParse(p[2], NumberStyles.Integer, Inv, out kind)
                        || !int.TryParse(p[3], NumberStyles.Integer, Inv, out source)
                        || !long.TryParse(p[4], NumberStyles.Integer, Inv, out before)
                        || !long.TryParse(p[5], NumberStyles.Integer, Inv, out after)
                        || !Enum.IsDefined(typeof(HistoryKind), kind)
                        || !Enum.IsDefined(typeof(HistorySource), source))
                        continue;
                    _items.Add(new HistoryEntry
                    {
                        Time = new DateTime(ticks, DateTimeKind.Local),
                        CounterId = id,
                        Kind = (HistoryKind)kind,
                        Source = (HistorySource)source,
                        Before = before,
                        After = after,
                        Name = p[6],
                        OldName = p.Length > 7 && p[7].Length > 0 ? p[7] : null
                    });
                }
            }
            catch { /* storico illeggibile: si riparte vuoti */ }
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Storage.Folder);
                var sb = new StringBuilder("# Contatore - storico (ticks, id, tipo, origine, prima, dopo, nome, nome precedente)\r\n");
                foreach (var e in _items)
                    sb.Append(e.Time.Ticks.ToString(Inv)).Append('\t')
                      .Append(e.CounterId.ToString(Inv)).Append('\t')
                      .Append(((int)e.Kind).ToString(Inv)).Append('\t')
                      .Append(((int)e.Source).ToString(Inv)).Append('\t')
                      .Append(e.Before.ToString(Inv)).Append('\t')
                      .Append(e.After.ToString(Inv)).Append('\t')
                      .Append(e.Name).Append('\t')
                      .Append(e.OldName ?? "").Append("\r\n");
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
                Dirty = false;
            }
            catch { /* salvataggio non critico */ }
        }
    }

    // ===================== Vista storico =====================
    // Dalla vista contatore: solo quel contatore. Dalla lista: tutti, con il nome del contatore.
    internal sealed class HistoryView : ViewBase
    {
        private int _top; // prima riga visibile

        public HistoryView(MainForm f) : base(f) { }

        private int RowHeight => S(44);
        private Rectangle Area => Rectangle.FromLTRB(0, S(58), ClientSize.Width, Math.Max(S(58), ClientSize.Height - S(34)));
        private int VisibleRows => Math.Max(1, Area.Height / RowHeight);

        public void ResetScroll() { _top = 0; Invalidate(); }

        public void Scroll(int rows)
        {
            int n = F.History.Newest(F.HistoryCounterId).Count;
            _top = Math.Max(0, Math.Min(_top + rows, Math.Max(0, n - VisibleRows)));
            Invalidate();
        }

        public void ScrollPage(int pages) => Scroll(pages * Math.Max(1, VisibleRows - 1));

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Scroll(-e.Delta / 120 * 3);
        }

        protected override void Draw(Graphics g)
        {
            int w = ClientSize.Width;
            var rTitle = DrawTopBar(g, T.BackLabel, "Esc", F.CloseHistory, T.ClearLabel, T.KeyDel, F.ClearHistory);
            // L'icona dello storico è evidenziata: basta il nome del contatore (o "Storico" per tutti)
            string title = F.HistoryCounterId == null ? T.HistorySize : F.NameOf(F.HistoryCounterId.Value, "");
            using (var f = MakeFont(17, true))
                TextRenderer.DrawText(g, title, f, rTitle, Palette.Foreground,
                    TextFlags | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            var area = Area;
            using (var p = new Pen(Palette.Separator)) g.DrawLine(p, 0, area.Top - 1, w, area.Top - 1);

            var entries = F.History.Newest(F.HistoryCounterId);
            _top = Math.Max(0, Math.Min(_top, Math.Max(0, entries.Count - VisibleRows)));
            if (entries.Count == 0)
            {
                using (var f = MakeFont(14))
                    TextRenderer.DrawText(g, T.HistoryEmpty, f, area, Palette.Muted,
                        TextFlags | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            else
            {
                var state = g.Save();
                g.SetClip(area);
                bool showName = F.HistoryCounterId == null;
                // Colonna dell'ora larga uguale per tutte le righe (più larga se ci sono giorni precedenti)
                int last = Math.Min(entries.Count - 1, _top + VisibleRows);
                bool oldDays = false;
                for (int i = _top; i <= last; i++) if (entries[i].Time.Date != DateTime.Today) oldDays = true;
                int timeWidth = S(oldDays ? 112 : 64);
                for (int i = _top; i < entries.Count; i++)
                {
                    int y = area.Top + (i - _top) * RowHeight;
                    if (y > area.Bottom) break;
                    DrawEntry(g, entries[i], new Rectangle(S(12), y, w - S(24), RowHeight), showName, timeWidth);
                }
                g.Restore(state);

                // Indicatore di scorrimento
                int visible = VisibleRows;
                if (entries.Count > visible)
                {
                    int ht = Math.Max(S(24), area.Height * visible / entries.Count);
                    int yt = area.Top + (area.Height - ht) * _top / Math.Max(1, entries.Count - visible);
                    FillRounded(g, new Rectangle(w - S(6), yt, S(4), ht), S(2), Palette.Faint);
                }
            }

            DrawBottomBar(g, T.HintsHistory);
        }

        private void DrawEntry(Graphics g, HistoryEntry e, Rectangle r, bool showName, int timeWidth)
        {
            using (var p = new Pen(Palette.Separator)) g.DrawLine(p, r.Left, r.Bottom - 1, r.Right, r.Bottom - 1);

            // Ora (oggi) o data e ora (giorni precedenti)
            string time = e.Time.Date == DateTime.Today ? e.Time.ToString("HH:mm:ss") : e.Time.ToString("g", CultureInfo.CurrentCulture);
            int x = r.Left;
            using (var f = MakeFont(12))
            {
                TextRenderer.DrawText(g, time, f, new Rectangle(x, r.Top, timeWidth, r.Height), Palette.Muted,
                    TextFlags | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                x += timeWidth + S(8);
            }

            // Valori a destra
            string values = ValuesText(e);
            int vw = 0;
            using (var f = MakeFont(13))
            {
                if (values.Length > 0)
                {
                    vw = TextRenderer.MeasureText(g, values, f, Size.Empty, TextFlags).Width + S(4);
                    TextRenderer.DrawText(g, values, f, new Rectangle(r.Right - vw, r.Top, vw, r.Height), Palette.Muted,
                        TextFlags | TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                }
            }
            int right = r.Right - vw - S(10);

            // Nome del contatore (solo nella vista di tutti)
            if (showName)
            {
                // Larghezza fissa (non dipende dai valori della riga): colonne allineate
                int nw = Math.Min(S(130), Math.Max(S(40), (r.Right - x) / 4));
                using (var f = MakeFont(14, true))
                    TextRenderer.DrawText(g, F.NameOf(e.CounterId, e.Name), f, new Rectangle(x, r.Top, nw, r.Height), Palette.Foreground,
                        TextFlags | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                x += nw + S(10);
            }

            // Operazione (con eventuale "annullato/ripetuto" davanti)
            string prefix = e.Source == HistorySource.Undo ? T.HistUndone : e.Source == HistorySource.Redo ? T.HistRedone : "";
            string what = Description(e);
            Color col = e.Kind == HistoryKind.Value ? (e.After >= e.Before ? Palette.Online : Palette.Danger)
                      : e.Kind == HistoryKind.Deleted ? Palette.Danger : Palette.Foreground;
            using (var fp = MakeFont(12))
            using (var f = MakeFont(14, true))
            {
                if (prefix.Length > 0)
                {
                    int pw = TextRenderer.MeasureText(g, prefix, fp, Size.Empty, TextFlags).Width + S(6);
                    TextRenderer.DrawText(g, prefix, fp, new Rectangle(x, r.Top, Math.Min(pw, Math.Max(0, right - x)), r.Height), Palette.Muted,
                        TextFlags | TextFormatFlags.VerticalCenter);
                    x += pw;
                }
                if (right > x)
                    TextRenderer.DrawText(g, what, f, Rectangle.FromLTRB(x, r.Top, right, r.Bottom), col,
                        TextFlags | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        private static string Description(HistoryEntry e)
        {
            switch (e.Kind)
            {
                case HistoryKind.Value:
                    long d = e.After - e.Before;
                    return (d >= 0 ? "+" : "−") + MainForm.FormatValue(Math.Abs(d));
                case HistoryKind.Reset: return T.HistReset;
                case HistoryKind.Created: return e.Source == HistorySource.User ? T.HistCreated : T.HistRestored;
                case HistoryKind.Deleted: return e.Source == HistorySource.User ? T.HistDeleted : T.HistRemoved;
                default: return T.HistRenamed(e.OldName ?? "");
            }
        }

        private static string ValuesText(HistoryEntry e)
        {
            switch (e.Kind)
            {
                case HistoryKind.Value:
                case HistoryKind.Reset:
                    return MainForm.FormatValue(e.Before) + "  →  " + MainForm.FormatValue(e.After);
                case HistoryKind.Created:
                case HistoryKind.Deleted:
                    return MainForm.FormatValue(e.After);
                default:
                    return "";
            }
        }
    }
}
