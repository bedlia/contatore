using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CounterApp
{
    // Area cliccabile disegnata a mano (pulsanti, strisce, righe...)
    internal sealed class HitZone
    {
        public Rectangle R;
        public readonly Action OnClick;
        public readonly bool HandCursor;
        public HitZone(Rectangle r, Action action, bool handCursor = true) { R = r; OnClick = action; HandCursor = handCursor; }
    }

    internal enum Glyph { Up, Down, Plus }

    internal abstract class ViewBase : Control
    {
        // PreserveGraphicsClipping: senza, su Windows il testo (GDI) ignora il ritaglio delle liste e sborda sulle barre
        protected const TextFormatFlags TextFlags = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine
                                                    | TextFormatFlags.PreserveGraphicsClipping;
        protected readonly MainForm F;
        protected readonly List<HitZone> Zones = new List<HitZone>();
        protected Point Mouse = new Point(-1, -1);
        private HitZone _pressed;

        protected ViewBase(MainForm f)
        {
            F = f;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Dock = DockStyle.Fill;
        }

        protected static int S(float v) => Program.S(v);

        protected static Font MakeFont(float px, bool bold = false) =>
            new Font("Segoe UI", S(px), bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);

        protected abstract void Draw(Graphics g);

        protected override void OnPaint(PaintEventArgs e)
        {
            Zones.Clear();
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Palette.Background);
            Draw(e.Graphics);
        }

        protected HitZone ZoneAt(Point p)
        {
            for (int i = Zones.Count - 1; i >= 0; i--)
                if (Zones[i].R.Contains(p)) return Zones[i];
            return null;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var before = ZoneAt(Mouse);
            Mouse = e.Location;
            var after = ZoneAt(Mouse);
            if (before != after) Invalidate();
            Cursor = after != null && after.HandCursor ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            Mouse = new Point(-1, -1);
            Invalidate();
        }

        // Click gestito a mano (pressione + rilascio sulla stessa zona): ogni click conta,
        // anche quelli rapidi che verrebbero interpretati come doppio click
        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            base.OnMouseDown(e);
            _pressed = e.Button == MouseButtons.Left ? ZoneAt(e.Location) : null;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            var z = _pressed;
            _pressed = null;
            if (e.Button != MouseButtons.Left || z == null || !ClickEnabled()) return;
            if (z.R.Contains(e.Location) && z.OnClick != null) z.OnClick();
        }

        protected virtual bool ClickEnabled() => true;

        public static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            var p = new GraphicsPath();
            int d = radius * 2;
            if (d <= 0 || r.Width < d || r.Height < d) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        protected static void FillRounded(Graphics g, Rectangle r, int radius, Color c)
        {
            using (var p = RoundedRect(r, radius))
            using (var b = new SolidBrush(c))
                g.FillPath(b, p);
        }

        protected static void StrokeRounded(Graphics g, Rectangle r, int radius, Color c, bool dashed = false)
        {
            using (var p = RoundedRect(r, radius))
            using (var pen = new Pen(c, Math.Max(1, S(1))))
            {
                if (dashed) pen.DashStyle = DashStyle.Dash;
                g.DrawPath(pen, p);
            }
        }

        // Pulsante con etichetta e, se c'è spazio, il tasto rapido in grigio; restituisce il colore di sfondo
        protected Color DrawButton(Graphics g, Rectangle r, string text, string key, Action action,
                                 bool primary = false, bool enabled = true, bool danger = false, float px = 14)
        {
            bool hover = enabled && r.Contains(Mouse);
            Color background = primary ? (hover ? Palette.AccentHover : Palette.Accent)
                                    : (hover ? Palette.ButtonHover : Palette.ButtonFill);
            Color textColor = !enabled ? Palette.Faint : primary ? Color.White : danger ? Palette.Danger : Palette.Foreground;
            FillRounded(g, r, S(6), background);

            if (!string.IsNullOrEmpty(text))
                using (var f = MakeFont(px, true))
                using (var fk = MakeFont(px - 2))
                {
                    var st = TextRenderer.MeasureText(g, text, f, Size.Empty, TextFlags);
                    var sk = Size.Empty;
                    int gap = S(8);
                    if (!string.IsNullOrEmpty(key))
                    {
                        sk = TextRenderer.MeasureText(g, key, fk, Size.Empty, TextFlags);
                        if (st.Width + gap + sk.Width > r.Width - S(12)) sk = Size.Empty;
                    }
                    int tot = st.Width + (sk.IsEmpty ? 0 : gap + sk.Width);
                    int x = r.Left + Math.Max(0, (r.Width - tot) / 2);
                    TextRenderer.DrawText(g, text, f, new Rectangle(x, r.Top, Math.Min(st.Width + 2, r.Width), r.Height),
                                          textColor, TextFlags | TextFormatFlags.VerticalCenter);
                    if (!sk.IsEmpty)
                        TextRenderer.DrawText(g, key, fk, new Rectangle(x + st.Width + gap, r.Top, sk.Width + 2, r.Height),
                                              primary ? Palette.AccentSoft : Palette.Muted, TextFlags | TextFormatFlags.VerticalCenter);
                }
            if (enabled) Zones.Add(new HitZone(r, action));
            return background;
        }

        protected static void DrawGlyph(Graphics g, Glyph glyph, int x, int midY, int size, Color col)
        {
            int dy = Math.Max(2, size / 4);
            using (var pen = new Pen(col, Math.Max(2, S(2))))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                if (glyph == Glyph.Up)
                    g.DrawLines(pen, new[] { new Point(x, midY + dy), new Point(x + size / 2, midY - dy), new Point(x + size, midY + dy) });
                else if (glyph == Glyph.Down)
                    g.DrawLines(pen, new[] { new Point(x, midY - dy), new Point(x + size / 2, midY + dy), new Point(x + size, midY - dy) });
                else
                {
                    g.DrawLine(pen, x, midY, x + size, midY);
                    g.DrawLine(pen, x + size / 2, midY - size / 2, x + size / 2, midY + size / 2);
                }
            }
        }

        // Ingranaggio disegnato a mano (nessuna dipendenza da font di simboli)
        protected static void DrawGear(Graphics g, Rectangle r, Color col, Color background)
        {
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f, R = 7f * Program.Scale;
            using (var pen = new Pen(col, 3.4f * Program.Scale))
                for (int k = 0; k < 8; k++)
                {
                    double a = k * Math.PI / 4;
                    float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                    g.DrawLine(pen, cx + c * R * 0.6f, cy + s * R * 0.6f, cx + c * R * 1.25f, cy + s * R * 1.25f);
                }
            using (var b = new SolidBrush(col)) g.FillEllipse(b, cx - R, cy - R, 2 * R, 2 * R);
            float ri = 3f * Program.Scale;
            using (var b = new SolidBrush(background)) g.FillEllipse(b, cx - ri, cy - ri, 2 * ri, 2 * ri);
        }

        // Barra superiore comune: pulsante a sinistra; a destra "+ Nuovo" (opzionale), impostazioni, guida.
        // Restituisce lo spazio libero centrale.
        // Orologio disegnato a mano (icona dello storico)
        protected static void DrawClock(Graphics g, Rectangle r, Color col)
        {
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f, R = 8f * Program.Scale;
            using (var pen = new Pen(col, 2f * Program.Scale))
            {
                pen.StartCap = pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                g.DrawEllipse(pen, cx - R, cy - R, 2 * R, 2 * R);
                g.DrawLine(pen, cx, cy, cx, cy - R * 0.55f);
                g.DrawLine(pen, cx, cy, cx + R * 0.45f, cy);
            }
        }

        // Barra superiore comune: pulsante a sinistra; a destra un pulsante opzionale, storico, impostazioni, guida.
        // Restituisce lo spazio libero centrale.
        protected Rectangle DrawTopBar(Graphics g, string leftText, string leftKey, Action leftAction,
                                       string rightText = null, string rightKey = null, Action rightAction = null)
        {
            int w = ClientSize.Width, m = S(12), bh = S(34);
            var rLeft = new Rectangle(m, m, S(118), bh);
            DrawButton(g, rLeft, leftText, leftKey, leftAction);

            var rHelp = new Rectangle(w - m - bh, m, bh, bh);
            DrawButton(g, rHelp, "?", null, F.ShowHelp);

            var rSettings = new Rectangle(rHelp.Left - S(6) - bh, m, bh, bh);
            bool active = F.ActiveView == ViewKind.Settings;
            var background = DrawButton(g, rSettings, "", null, F.ToggleSettings, primary: active);
            DrawGear(g, rSettings, active ? Color.White : Palette.Foreground, background);

            var rHistory = new Rectangle(rSettings.Left - S(6) - bh, m, bh, bh);
            bool inHistory = F.ActiveView == ViewKind.History;
            DrawButton(g, rHistory, "", null, F.ToggleHistory, primary: inHistory);
            DrawClock(g, rHistory, inHistory ? Color.White : Palette.Foreground);

            int right = rHistory.Left;
            if (rightText != null)
            {
                var rExtra = new Rectangle(rHistory.Left - S(6) - S(112), m, S(112), bh);
                DrawButton(g, rExtra, rightText, rightKey, rightAction);
                right = rExtra.Left;
            }
            return Rectangle.FromLTRB(rLeft.Right + S(12), m, right - S(12), m + bh);
        }

        // Riga di suggerimenti in basso (o l'avviso temporaneo, se presente); restituisce la sua area
        protected Rectangle DrawBottomBar(Graphics g, string hints)
        {
            int w = ClientSize.Width, h = ClientSize.Height, m = S(12);
            var r = Rectangle.FromLTRB(m, h - S(34), w - m - S(22), h);
            // Sfondo pieno: copre qualunque cosa sbordi dalle liste sopra
            using (var b = new SolidBrush(Palette.Background)) g.FillRectangle(b, 0, r.Top, w, h - r.Top);
            using (var p = new Pen(Palette.Separator)) g.DrawLine(p, 0, r.Top, w, r.Top);

            // Pallino di stato: verde = app in primo piano (i tasti arrivano qui), rosso = in background
            int d = S(10);
            var rDot = new Rectangle(w - m - d, r.Top + (r.Height - d) / 2, d, d);
            using (var b = new SolidBrush(F.IsForeground ? Palette.Online : Palette.Offline)) g.FillEllipse(b, rDot);
            bool notice = F.NoticeText != null;
            using (var f = MakeFont(12, notice))
                TextRenderer.DrawText(g, notice ? F.NoticeText : hints, f, r, notice ? Palette.Accent : Palette.Muted,
                    TextFlags | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            return r;
        }

        // Riga selezionabile in stile lista (sfondo, barra d'accento se selezionata, bordo altrimenti)
        protected void DrawRowBackground(Graphics g, Rectangle r, bool selected, bool hover)
        {
            FillRounded(g, r, S(8), selected ? Palette.Selection : hover ? Palette.RowHover : Palette.Background);
            if (selected) FillRounded(g, new Rectangle(r.X, r.Y + S(8), S(4), r.Height - S(16)), S(2), Palette.Accent);
            else StrokeRounded(g, r, S(8), Palette.Separator);
        }
    }

    // ===================== Vista del singolo contatore =====================
    internal sealed class CounterView : ViewBase
    {
        private DateTime _lastNameClick = DateTime.MinValue;

        public CounterView(MainForm f) : base(f) { }

        protected override void Draw(Graphics g)
        {
            int w = ClientSize.Width, m = S(12);
            var c = F.Current;
            int i = F.Index, n = F.Counters.Count;

            DrawTopBar(g, T.ListLabel, "L", F.ShowList, T.NewLabel, "N", F.NewCounter);

            // Contatore precedente (sopra): ↑ o click
            var rPrev = new Rectangle(m, m + S(34) + S(8), w - 2 * m, S(36));
            if (i > 0) DrawStrip(g, rPrev, F.Counters[i - 1].Name, MainForm.FormatValue(F.Counters[i - 1].Value), Glyph.Up, () => F.GoBy(-1));

            // Nome (doppio click per rinominare) e posizione
            var rName = new Rectangle(m, rPrev.Bottom + S(6), w - 2 * m, S(40));
            using (var f = MakeFont(26, true))
                TextRenderer.DrawText(g, c.Name, f, rName, Palette.Foreground,
                    TextFlags | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            Zones.Add(new HitZone(rName, NameClicked, false));
            var rPos = new Rectangle(m, rName.Bottom, w - 2 * m, S(16));
            if (n > 1)
                using (var f = MakeFont(12))
                    TextRenderer.DrawText(g, T.Position(i + 1, n), f, rPos, Palette.Muted,
                        TextFlags | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            // Dal basso: suggerimenti, contatore successivo (o "nuovo"), reset
            var rHint = DrawBottomBar(g, T.HintsCounter);
            var rNext = new Rectangle(m, rHint.Top - S(6) - S(36), w - 2 * m, S(36));
            if (i < n - 1) DrawStrip(g, rNext, F.Counters[i + 1].Name, MainForm.FormatValue(F.Counters[i + 1].Value), Glyph.Down, () => F.GoBy(+1));
            else DrawStrip(g, rNext, T.NewCounter, null, Glyph.Plus, F.NewCounter);

            var rReset = new Rectangle((w - S(150)) / 2, rNext.Top - S(8) - S(32), S(150), S(32));
            DrawButton(g, rReset, T.ResetLabel, "0", F.Reset, px: 14);

            // Centro: −1 a sinistra, valore, +1 a destra
            int top = rPos.Bottom + S(6), bottom = rReset.Top - S(6);
            int bw = Math.Min(S(100), w / 5), bh = Math.Max(S(40), Math.Min(bottom - top, S(150)));
            int by = top + (bottom - top - bh) / 2;
            var rMinus = new Rectangle(m, by, bw, bh);
            var rPlus = new Rectangle(w - m - bw, by, bw, bh);
            DrawButton(g, rMinus, "−1", "←", () => F.Adjust(-1), enabled: F.CanDecrease(c), px: 20);
            DrawButton(g, rPlus, "+1", "→", () => F.Adjust(+1), primary: true, px: 20);
            var rValue = Rectangle.FromLTRB(rMinus.Right + S(8), top, rPlus.Left - S(8), bottom);
            DrawValue(g, rValue, MainForm.FormatValue(c.Value));
            Zones.Add(new HitZone(rValue, () => F.AskAmount(false)));
        }

        // Striscia cliccabile con icona, testo e (opzionale) valore
        private void DrawStrip(Graphics g, Rectangle r, string text, string value, Glyph glyph, Action action)
        {
            bool hover = r.Contains(Mouse);
            if (hover) FillRounded(g, r, S(8), Palette.ButtonFill);
            Color col = hover ? Palette.Foreground : Palette.Muted;
            string t = value == null ? text : text + "   " + value;
            using (var f = MakeFont(14))
            {
                int cw = S(12), gap = S(10);
                int tw = Math.Min(TextRenderer.MeasureText(g, t, f, Size.Empty, TextFlags).Width, r.Width - S(60));
                int x0 = r.X + (r.Width - cw - gap - tw) / 2;
                DrawGlyph(g, glyph, x0, r.Y + r.Height / 2, cw, col);
                TextRenderer.DrawText(g, t, f, new Rectangle(x0 + cw + gap, r.Y, tw + 2, r.Height), col,
                    TextFlags | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
            Zones.Add(new HitZone(r, action));
        }

        // Il carattere si riduce finché il numero sta nello spazio disponibile
        private static void DrawValue(Graphics g, Rectangle r, string text)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            float px = Math.Min(r.Height * 0.8f, Program.S(150));
            while (true)
            {
                using (var f = new Font("Segoe UI", Math.Max(px, 10f), FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    var sz = TextRenderer.MeasureText(g, text, f, Size.Empty, TextFlags);
                    if ((sz.Width <= r.Width * 0.95f && sz.Height <= r.Height) || px <= 10f)
                    {
                        TextRenderer.DrawText(g, text, f, r, Palette.Foreground,
                            TextFlags | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                        return;
                    }
                }
                px -= 4f;
            }
        }

        private void NameClicked()
        {
            if ((DateTime.Now - _lastNameClick).TotalMilliseconds <= SystemInformation.DoubleClickTime)
            {
                _lastNameClick = DateTime.MinValue;
                F.Rename();
            }
            else _lastNameClick = DateTime.Now;
        }
    }

    // ===================== Vista elenco =====================
    // Selezione, +1/-1/elimina per riga, riordino con trascinamento, riga finale "nuovo contatore"
    internal sealed class CounterListView : ViewBase
    {
        private int _scroll;
        private int _dragFrom = -1, _dropAt = -1;
        private bool _dragging;
        private Point _dragStart;
        private int _lastClickRow = -1;
        private DateTime _lastClick = DateTime.MinValue;

        public CounterListView(MainForm f) : base(f) { }

        private int RowHeight => S(54);
        private Rectangle Area => Rectangle.FromLTRB(0, S(58), ClientSize.Width, Math.Max(S(58), ClientSize.Height - S(34)));

        protected override void Draw(Graphics g)
        {
            int w = ClientSize.Width, n = F.Counters.Count;

            var rTitle = DrawTopBar(g, T.BackLabel, "Esc", F.ShowCounter, T.NewLabel, "N", F.NewCounter);
            using (var f = MakeFont(17, true))
                TextRenderer.DrawText(g, T.CountersTitle(n), f, rTitle, Palette.Foreground,
                    TextFlags | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            var area = Area;
            using (var p = new Pen(Palette.Separator)) g.DrawLine(p, 0, area.Top - 1, w, area.Top - 1);
            ClampScroll();

            var state = g.Save();
            g.SetClip(area);
            int rh = RowHeight;
            for (int k = 0; k <= n; k++) // k == n: riga "nuovo contatore"
            {
                int y = area.Top + k * rh - _scroll;
                if (y + rh < area.Top || y > area.Bottom) continue;
                int firstZone = Zones.Count;
                var r = new Rectangle(S(8), y + S(3), w - S(16), rh - S(6));
                if (k < n) DrawRow(g, k, r, area);
                else DrawNewRow(g, r, area);
                // I pulsanti di righe tagliate sono cliccabili solo nella parte visibile
                for (int z = firstZone; z < Zones.Count; z++) Zones[z].R = Rectangle.Intersect(Zones[z].R, area);
            }
            if (_dragging && _dropAt >= 0)
            {
                int yl = area.Top + _dropAt * rh - _scroll;
                using (var p = new Pen(Palette.Accent, S(3))) g.DrawLine(p, S(8), yl, w - S(8), yl);
            }
            g.Restore(state);

            // Indicatore di scorrimento
            int content = (n + 1) * rh;
            if (content > area.Height && area.Height > 0)
            {
                int ht = Math.Max(S(24), area.Height * area.Height / content);
                int yt = area.Top + (area.Height - ht) * _scroll / (content - area.Height);
                FillRounded(g, new Rectangle(w - S(6), yt, S(4), ht), S(2), Palette.Faint);
            }

            DrawBottomBar(g, T.HintsList);
        }

        private void DrawRow(Graphics g, int k, Rectangle r, Rectangle area)
        {
            var c = F.Counters[k];
            bool sel = k == F.Index;
            bool hover = r.Contains(Mouse) && area.Contains(Mouse) && !_dragging;
            bool dragged = _dragging && k == _dragFrom;
            DrawRowBackground(g, r, sel, hover || dragged);

            // Maniglia di trascinamento (6 puntini)
            int hx = r.Left + S(13), hy = r.Top + r.Height / 2, d = Math.Max(2, S(3));
            using (var b = new SolidBrush(hover || dragged ? Palette.Muted : Palette.Faint))
                for (int col = 0; col < 2; col++)
                    for (int row = -1; row <= 1; row++)
                        g.FillEllipse(b, hx + col * S(6), hy + row * S(6) - d / 2, d, d);

            // Pulsanti
            int pb = S(34), py = r.Top + (r.Height - pb) / 2;
            var rDel = new Rectangle(r.Right - S(8) - S(36), py, S(36), pb);
            var rPlus = new Rectangle(rDel.Left - S(12) - S(46), py, S(46), pb);
            var rMinus = new Rectangle(rPlus.Left - S(6) - S(46), py, S(46), pb);
            int idx = k;
            DrawButton(g, rMinus, "−1", null, () => F.AdjustAt(idx, -1), enabled: F.CanDecrease(c));
            DrawButton(g, rPlus, "+1", null, () => F.AdjustAt(idx, +1), primary: sel);
            DrawButton(g, rDel, "×", null, () => F.DeleteAt(idx), enabled: F.Counters.Count > 1, danger: true, px: 20);

            // Valore e nome
            using (var fv = MakeFont(20, true))
            using (var fn = MakeFont(15, sel))
            {
                string t = MainForm.FormatValue(c.Value);
                var sz = TextRenderer.MeasureText(g, t, fv, Size.Empty, TextFlags);
                int vw = Math.Max(S(56), sz.Width + S(4));
                var rv = new Rectangle(rMinus.Left - S(12) - vw, r.Top, vw, r.Height);
                TextRenderer.DrawText(g, t, fv, rv, Palette.Foreground, TextFlags | TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                var rn = Rectangle.FromLTRB(r.Left + S(30), r.Top, rv.Left - S(10), r.Bottom);
                TextRenderer.DrawText(g, c.Name, fn, rn, Palette.Foreground,
                    TextFlags | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        private void DrawNewRow(Graphics g, Rectangle r, Rectangle area)
        {
            bool hover = r.Contains(Mouse) && area.Contains(Mouse) && !_dragging;
            if (hover) FillRounded(g, r, S(8), Palette.RowHover);
            StrokeRounded(g, r, S(8), Palette.Faint, true);
            Color col = hover ? Palette.Foreground : Palette.Muted;
            string text = T.NewCounter;
            using (var f = MakeFont(14))
            using (var fk = MakeFont(12))
            {
                int cw = S(12), gap = S(10);
                int tw = TextRenderer.MeasureText(g, text, f, Size.Empty, TextFlags).Width;
                int kw = TextRenderer.MeasureText(g, "N", fk, Size.Empty, TextFlags).Width;
                int x0 = r.X + (r.Width - cw - gap - tw - gap - kw) / 2;
                DrawGlyph(g, Glyph.Plus, x0, r.Y + r.Height / 2, cw, col);
                TextRenderer.DrawText(g, text, f, new Rectangle(x0 + cw + gap, r.Y, tw + 2, r.Height), col, TextFlags | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g, "N", fk, new Rectangle(x0 + cw + gap + tw + gap, r.Y, kw + 2, r.Height), Palette.Muted, TextFlags | TextFormatFlags.VerticalCenter);
            }
            Zones.Add(new HitZone(r, F.NewCounter));
        }

        private int RowAt(Point p)
        {
            var area = Area;
            if (!area.Contains(p)) return -1;
            int k = (p.Y - area.Top + _scroll) / RowHeight;
            return k >= 0 && k < F.Counters.Count ? k : -1;
        }

        private void ClampScroll()
        {
            int max = Math.Max(0, (F.Counters.Count + 1) * RowHeight - Area.Height);
            _scroll = Math.Max(0, Math.Min(_scroll, max));
        }

        public void EnsureVisible(int k)
        {
            int rh = RowHeight, rowTop = k * rh, hArea = Area.Height;
            // Sull'ultimo contatore mostra anche la riga "nuovo"
            int rowBottom = rowTop + (k == F.Counters.Count - 1 ? 2 * rh : rh);
            if (rowTop < _scroll) _scroll = rowTop;
            else if (rowBottom > _scroll + hArea) _scroll = rowBottom - hArea;
            ClampScroll();
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            _scroll -= (int)(e.Delta / 120f * RowHeight);
            ClampScroll();
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            int k = RowAt(e.Location);
            if (k < 0 || ZoneAt(e.Location) != null) return; // sui pulsanti agisce il click

            bool isDouble = k == _lastClickRow
                          && (DateTime.Now - _lastClick).TotalMilliseconds <= SystemInformation.DoubleClickTime;
            _lastClickRow = k;
            _lastClick = DateTime.Now;
            F.GoTo(k);
            if (isDouble)
            {
                _lastClickRow = -1;
                F.ShowCounter();
                return;
            }
            _dragFrom = k;
            _dragStart = e.Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int rowBefore = RowAt(Mouse);
            base.OnMouseMove(e);
            if (RowAt(e.Location) != rowBefore) Invalidate();

            if (_dragFrom < 0 || (e.Button & MouseButtons.Left) == 0) return;
            if (!_dragging && Math.Abs(e.Y - _dragStart.Y) > S(6)) _dragging = true;
            if (!_dragging) return;

            // Scorrimento automatico vicino ai bordi
            var area = Area;
            if (e.Y < area.Top + S(20)) _scroll -= S(10);
            else if (e.Y > area.Bottom - S(20)) _scroll += S(10);
            ClampScroll();

            int pos = (e.Y - area.Top + _scroll + RowHeight / 2) / RowHeight;
            _dropAt = Math.Max(0, Math.Min(F.Counters.Count, pos));
            Cursor = Cursors.SizeNS;
            Invalidate();
        }

        // A fine trascinamento il rilascio non deve premere pulsanti
        protected override bool ClickEnabled() => !_dragging;

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging && _dropAt >= 0)
            {
                int dest = _dropAt > _dragFrom ? _dropAt - 1 : _dropAt;
                F.MoveTo(_dragFrom, dest);
            }
            _dragFrom = -1;
            _dropAt = -1;
            _dragging = false;
            Cursor = Cursors.Default;
            Invalidate();
        }
    }

    // ===================== Vista impostazioni =====================
    // Stessa logica di tastiera: ↑↓ voce, ←→ valore, Invio esegue
    internal sealed class SettingsView : ViewBase
    {
        private const int ItemCount = 6;
        private int _sel;

        public SettingsView(MainForm f) : base(f) { }

        private int RowHeight => S(54);
        private int RowsTop => S(58) + S(8);

        private static bool IsOption(int item) => item < 4;

        private static readonly string[] HistoryOptions =
            Array.ConvertAll(Settings.HistorySizes, n => n.ToString(System.Globalization.CultureInfo.InvariantCulture));

        private static string[] Options(int item) =>
            item == 0 ? T.NegativesOptions : item == 1 ? T.ThemeOptions : item == 2 ? T.LanguageOptions : HistoryOptions;

        private int OptionValue(int item) =>
            item == 0 ? (F.Prefs.AllowNegatives ? 0 : 1)
            : item == 1 ? Math.Max(0, Array.IndexOf(Theme.Codes, F.Prefs.Theme))
            : item == 2 ? Math.Max(0, Array.IndexOf(T.Codes, F.Prefs.Language))
            : Math.Max(0, Array.IndexOf(Settings.HistorySizes, F.Prefs.HistorySize));

        private void SetOption(int item, int v)
        {
            if (item == 0) F.SetAllowNegatives(v == 0);
            else if (item == 1) F.SetTheme(Theme.Codes[v]);
            else if (item == 2) F.SetLanguage(T.Codes[v]);
            else F.SetHistorySize(Settings.HistorySizes[v]);
            Invalidate();
        }

        public void MoveSelection(int d)
        {
            _sel = Math.Max(0, Math.Min(ItemCount - 1, _sel + d));
            Invalidate();
        }

        public void ChangeValue(int d)
        {
            if (!IsOption(_sel)) return;
            int n = Options(_sel).Length;
            int v = Math.Max(0, Math.Min(n - 1, OptionValue(_sel) + d));
            if (v != OptionValue(_sel)) SetOption(_sel, v);
        }

        public void Execute()
        {
            if (IsOption(_sel)) SetOption(_sel, (OptionValue(_sel) + 1) % Options(_sel).Length);
            else if (_sel == 4) F.ExportCsv();
            else F.CopyToClipboard();
        }

        protected override void Draw(Graphics g)
        {
            int w = ClientSize.Width;
            var rTitle = DrawTopBar(g, T.BackLabel, "Esc", F.CloseSettings);
            using (var f = MakeFont(17, true))
                TextRenderer.DrawText(g, T.SettingsTitle, f, rTitle, Palette.Foreground,
                    TextFlags | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            using (var p = new Pen(Palette.Separator)) g.DrawLine(p, 0, S(58) - 1, w, S(58) - 1);

            DrawItem(g, 0, T.Negatives, T.NegativesDesc);
            DrawItem(g, 1, T.Theme, T.ThemeDesc);
            DrawItem(g, 2, T.Language, T.LanguageDesc);
            DrawItem(g, 3, T.HistorySize, T.HistorySizeDesc);
            DrawItem(g, 4, T.Export, T.ExportDesc);
            DrawItem(g, 5, T.Copy, T.CopyDesc);

            DrawBottomBar(g, T.HintsSettings);
        }

        private Rectangle ItemRect(int item) =>
            new Rectangle(S(8), RowsTop + item * RowHeight + S(3), ClientSize.Width - S(16), RowHeight - S(6));

        private void DrawItem(Graphics g, int item, string title, string description)
        {
            var r = ItemRect(item);
            bool sel = item == _sel;
            DrawRowBackground(g, r, sel, r.Contains(Mouse));

            int pb = S(34), py = r.Top + (r.Height - pb) / 2, right = r.Right - S(10);
            int controlsLeft;
            if (IsOption(item))
            {
                // Selettore a segmenti, il valore attivo è evidenziato
                var opts = Options(item);
                int v = OptionValue(item);
                int[] size = new int[opts.Length];
                int tot = 0;
                using (var f = MakeFont(14, true))
                    for (int k = 0; k < opts.Length; k++)
                    {
                        size[k] = TextRenderer.MeasureText(g, opts[k], f, Size.Empty, TextFlags).Width + S(opts.Length > 3 ? 16 : 24);
                        tot += size[k] + (k > 0 ? S(4) : 0);
                    }
                int x = right - tot;
                controlsLeft = x;
                for (int k = 0; k < opts.Length; k++)
                {
                    int optionIndex = k;
                    DrawButton(g, new Rectangle(x, py, size[k], pb), opts[k], null,
                        () => { _sel = item; SetOption(item, optionIndex); }, primary: k == v);
                    x += size[k] + S(4);
                }
            }
            else
            {
                var rb = new Rectangle(right - S(130), py, S(130), pb);
                controlsLeft = rb.Left;
                DrawButton(g, rb, item == 4 ? T.ExportButton : T.CopyButton, sel ? T.KeyEnter : null,
                    item == 4 ? (Action)F.ExportCsv : F.CopyToClipboard, primary: sel);
            }

            var rt = Rectangle.FromLTRB(r.Left + S(16), r.Top + S(10), controlsLeft - S(12), r.Top + r.Height / 2 + S(2));
            var rd = Rectangle.FromLTRB(r.Left + S(16), r.Top + r.Height / 2 + S(2), controlsLeft - S(12), r.Bottom - S(8));
            using (var f = MakeFont(15, true))
                TextRenderer.DrawText(g, title, f, rt, Palette.Foreground, TextFlags | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            using (var f = MakeFont(12))
                TextRenderer.DrawText(g, description, f, rd, Palette.Muted, TextFlags | TextFormatFlags.Top | TextFormatFlags.EndEllipsis);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            for (int v = 0; v < ItemCount; v++)
                if (ItemRect(v).Contains(e.Location) && _sel != v)
                {
                    _sel = v;
                    Invalidate();
                }
        }
    }
}
