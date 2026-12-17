using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ContatoreApp
{
    // Area cliccabile disegnata a mano (pulsanti, strisce, righe...)
    internal sealed class Zona
    {
        public Rectangle R;
        public readonly Action Azione;
        public readonly bool Mano;
        public Zona(Rectangle r, Action azione, bool mano = true) { R = r; Azione = azione; Mano = mano; }
    }

    internal enum Icona { Su, Giu, Piu }

    internal abstract class VistaBase : Control
    {
        protected const TextFormatFlags Base = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
        protected readonly FormPrincipale F;
        protected readonly List<Zona> Zone = new List<Zona>();
        protected Point Mouse = new Point(-1, -1);
        private Zona _premuta;

        protected VistaBase(FormPrincipale f)
        {
            F = f;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Dock = DockStyle.Fill;
        }

        protected static int S(float v) => Program.S(v);

        protected static Font Fnt(float px, bool grassetto = false) =>
            new Font("Segoe UI", S(px), grassetto ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);

        protected abstract void Disegna(Graphics g);

        protected override void OnPaint(PaintEventArgs e)
        {
            Zone.Clear();
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Colori.Sfondo);
            Disegna(e.Graphics);
        }

        protected Zona ZonaIn(Point p)
        {
            for (int i = Zone.Count - 1; i >= 0; i--)
                if (Zone[i].R.Contains(p)) return Zone[i];
            return null;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var prima = ZonaIn(Mouse);
            Mouse = e.Location;
            var dopo = ZonaIn(Mouse);
            if (prima != dopo) Invalidate();
            Cursor = dopo != null && dopo.Mano ? Cursors.Hand : Cursors.Default;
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
            _premuta = e.Button == MouseButtons.Left ? ZonaIn(e.Location) : null;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            var z = _premuta;
            _premuta = null;
            if (e.Button != MouseButtons.Left || z == null || !ClickAbilitato()) return;
            if (z.R.Contains(e.Location) && z.Azione != null) z.Azione();
        }

        protected virtual bool ClickAbilitato() => true;

        public static GraphicsPath Arrotondato(Rectangle r, int raggio)
        {
            var p = new GraphicsPath();
            int d = raggio * 2;
            if (d <= 0 || r.Width < d || r.Height < d) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        protected static void Riempi(Graphics g, Rectangle r, int raggio, Color c)
        {
            using (var p = Arrotondato(r, raggio))
            using (var b = new SolidBrush(c))
                g.FillPath(b, p);
        }

        protected static void Bordo(Graphics g, Rectangle r, int raggio, Color c, bool tratteggiato = false)
        {
            using (var p = Arrotondato(r, raggio))
            using (var pen = new Pen(c, Math.Max(1, S(1))))
            {
                if (tratteggiato) pen.DashStyle = DashStyle.Dash;
                g.DrawPath(pen, p);
            }
        }

        // Pulsante con etichetta e, se c'è spazio, il tasto rapido in grigio; restituisce il colore di sfondo
        protected Color Pulsante(Graphics g, Rectangle r, string testo, string tasto, Action azione,
                                 bool primario = false, bool abilitato = true, bool pericolo = false, float px = 14)
        {
            bool hover = abilitato && r.Contains(Mouse);
            Color sfondo = primario ? (hover ? Colori.AccentoHover : Colori.Accento)
                                    : (hover ? Colori.PulsanteHover : Colori.Pulsante);
            Color colTesto = !abilitato ? Colori.Chiaro : primario ? Color.White : pericolo ? Colori.Pericolo : Colori.Testo;
            Riempi(g, r, S(6), sfondo);

            if (!string.IsNullOrEmpty(testo))
                using (var f = Fnt(px, true))
                using (var fk = Fnt(px - 2))
                {
                    var st = TextRenderer.MeasureText(g, testo, f, Size.Empty, Base);
                    var sk = Size.Empty;
                    int gap = S(8);
                    if (!string.IsNullOrEmpty(tasto))
                    {
                        sk = TextRenderer.MeasureText(g, tasto, fk, Size.Empty, Base);
                        if (st.Width + gap + sk.Width > r.Width - S(12)) sk = Size.Empty;
                    }
                    int tot = st.Width + (sk.IsEmpty ? 0 : gap + sk.Width);
                    int x = r.Left + Math.Max(0, (r.Width - tot) / 2);
                    TextRenderer.DrawText(g, testo, f, new Rectangle(x, r.Top, Math.Min(st.Width + 2, r.Width), r.Height),
                                          colTesto, Base | TextFormatFlags.VerticalCenter);
                    if (!sk.IsEmpty)
                        TextRenderer.DrawText(g, tasto, fk, new Rectangle(x + st.Width + gap, r.Top, sk.Width + 2, r.Height),
                                              primario ? Colori.AccentoTenue : Colori.Tenue, Base | TextFormatFlags.VerticalCenter);
                }
            if (abilitato) Zone.Add(new Zona(r, azione));
            return sfondo;
        }

        protected static void DisegnaIcona(Graphics g, Icona icona, int x, int yMezzo, int larg, Color col)
        {
            int dy = Math.Max(2, larg / 4);
            using (var pen = new Pen(col, Math.Max(2, S(2))))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                if (icona == Icona.Su)
                    g.DrawLines(pen, new[] { new Point(x, yMezzo + dy), new Point(x + larg / 2, yMezzo - dy), new Point(x + larg, yMezzo + dy) });
                else if (icona == Icona.Giu)
                    g.DrawLines(pen, new[] { new Point(x, yMezzo - dy), new Point(x + larg / 2, yMezzo + dy), new Point(x + larg, yMezzo - dy) });
                else
                {
                    g.DrawLine(pen, x, yMezzo, x + larg, yMezzo);
                    g.DrawLine(pen, x + larg / 2, yMezzo - larg / 2, x + larg / 2, yMezzo + larg / 2);
                }
            }
        }

        // Ingranaggio disegnato a mano (nessuna dipendenza da font di simboli)
        protected static void DisegnaIngranaggio(Graphics g, Rectangle r, Color col, Color fondo)
        {
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f, R = 7f * Program.Scala;
            using (var pen = new Pen(col, 3.4f * Program.Scala))
                for (int k = 0; k < 8; k++)
                {
                    double a = k * Math.PI / 4;
                    float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                    g.DrawLine(pen, cx + c * R * 0.6f, cy + s * R * 0.6f, cx + c * R * 1.25f, cy + s * R * 1.25f);
                }
            using (var b = new SolidBrush(col)) g.FillEllipse(b, cx - R, cy - R, 2 * R, 2 * R);
            float ri = 3f * Program.Scala;
            using (var b = new SolidBrush(fondo)) g.FillEllipse(b, cx - ri, cy - ri, 2 * ri, 2 * ri);
        }

        // Barra superiore comune: pulsante a sinistra; a destra "+ Nuovo" (opzionale), impostazioni, guida.
        // Restituisce lo spazio libero centrale.
        protected Rectangle BarraSuperiore(Graphics g, string testoSx, string tastoSx, Action azioneSx, bool conNuovo = true)
        {
            int w = ClientSize.Width, m = S(12), bh = S(34);
            var rSx = new Rectangle(m, m, S(118), bh);
            Pulsante(g, rSx, testoSx, tastoSx, azioneSx);

            var rAiuto = new Rectangle(w - m - bh, m, bh, bh);
            Pulsante(g, rAiuto, "?", null, F.Aiuto);

            var rImp = new Rectangle(rAiuto.Left - S(6) - bh, m, bh, bh);
            bool attiva = F.VistaAttiva == Vista.Impostazioni;
            var fondo = Pulsante(g, rImp, "", null, F.AlternaImpostazioni, primario: attiva);
            DisegnaIngranaggio(g, rImp, attiva ? Color.White : Colori.Testo, fondo);

            int destra = rImp.Left;
            if (conNuovo)
            {
                var rNuovo = new Rectangle(rImp.Left - S(6) - S(112), m, S(112), bh);
                Pulsante(g, rNuovo, T.Nuovo, "N", F.Nuovo);
                destra = rNuovo.Left;
            }
            return Rectangle.FromLTRB(rSx.Right + S(12), m, destra - S(12), m + bh);
        }

        // Riga di suggerimenti in basso (o l'avviso temporaneo, se presente); restituisce la sua area
        protected Rectangle BarraInferiore(Graphics g, string suggerimenti)
        {
            int w = ClientSize.Width, h = ClientSize.Height, m = S(12);
            var r = Rectangle.FromLTRB(m, h - S(34), w - m, h);
            using (var p = new Pen(Colori.Separatore)) g.DrawLine(p, 0, r.Top, w, r.Top);
            bool avviso = F.TestoAvviso != null;
            using (var f = Fnt(12, avviso))
                TextRenderer.DrawText(g, avviso ? F.TestoAvviso : suggerimenti, f, r, avviso ? Colori.Accento : Colori.Tenue,
                    Base | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            return r;
        }

        // Riga selezionabile in stile lista (sfondo, barra d'accento se selezionata, bordo altrimenti)
        protected void SfondoRiga(Graphics g, Rectangle r, bool selezionata, bool hover)
        {
            Riempi(g, r, S(8), selezionata ? Colori.Selezione : hover ? Colori.RigaHover : Colori.Sfondo);
            if (selezionata) Riempi(g, new Rectangle(r.X, r.Y + S(8), S(4), r.Height - S(16)), S(2), Colori.Accento);
            else Bordo(g, r, S(8), Colori.Separatore);
        }
    }

    // ===================== Vista del singolo contatore =====================
    internal sealed class VistaSingola : VistaBase
    {
        private DateTime _ultimoClickNome = DateTime.MinValue;

        public VistaSingola(FormPrincipale f) : base(f) { }

        protected override void Disegna(Graphics g)
        {
            int w = ClientSize.Width, m = S(12);
            var c = F.Corrente;
            int i = F.Indice, n = F.Contatori.Count;

            BarraSuperiore(g, T.Lista, "L", F.MostraLista);

            // Contatore precedente (sopra): ↑ o click
            var rPrec = new Rectangle(m, m + S(34) + S(8), w - 2 * m, S(36));
            if (i > 0) Striscia(g, rPrec, F.Contatori[i - 1].Nome, FormPrincipale.Testo(F.Contatori[i - 1].Valore), Icona.Su, () => F.Vai(-1));

            // Nome (doppio click per rinominare) e posizione
            var rNome = new Rectangle(m, rPrec.Bottom + S(6), w - 2 * m, S(40));
            using (var f = Fnt(26, true))
                TextRenderer.DrawText(g, c.Nome, f, rNome, Colori.Testo,
                    Base | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            Zone.Add(new Zona(rNome, ClickNome, false));
            var rPos = new Rectangle(m, rNome.Bottom, w - 2 * m, S(16));
            if (n > 1)
                using (var f = Fnt(12))
                    TextRenderer.DrawText(g, T.Posizione(i + 1, n), f, rPos, Colori.Tenue,
                        Base | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            // Dal basso: suggerimenti, contatore successivo (o "nuovo"), reset
            var rHint = BarraInferiore(g, T.SuggerimentiSingola);
            var rSucc = new Rectangle(m, rHint.Top - S(6) - S(36), w - 2 * m, S(36));
            if (i < n - 1) Striscia(g, rSucc, F.Contatori[i + 1].Nome, FormPrincipale.Testo(F.Contatori[i + 1].Valore), Icona.Giu, () => F.Vai(+1));
            else Striscia(g, rSucc, T.NuovoContatore, null, Icona.Piu, F.Nuovo);

            var rReset = new Rectangle((w - S(150)) / 2, rSucc.Top - S(8) - S(32), S(150), S(32));
            Pulsante(g, rReset, T.Reset, "0", F.Reset, px: 14);

            // Centro: −1 a sinistra, valore, +1 a destra
            int top = rPos.Bottom + S(6), bottom = rReset.Top - S(6);
            int bw = Math.Min(S(100), w / 5), bh = Math.Max(S(40), Math.Min(bottom - top, S(150)));
            int by = top + (bottom - top - bh) / 2;
            var rMeno = new Rectangle(m, by, bw, bh);
            var rPiu = new Rectangle(w - m - bw, by, bw, bh);
            Pulsante(g, rMeno, "−1", "←", () => F.Cambia(-1), abilitato: F.PuoDiminuire(c), px: 20);
            Pulsante(g, rPiu, "+1", "→", () => F.Cambia(+1), primario: true, px: 20);
            DisegnaValore(g, Rectangle.FromLTRB(rMeno.Right + S(8), top, rPiu.Left - S(8), bottom), FormPrincipale.Testo(c.Valore));
        }

        // Striscia cliccabile con icona, testo e (opzionale) valore
        private void Striscia(Graphics g, Rectangle r, string testo, string valore, Icona icona, Action azione)
        {
            bool hover = r.Contains(Mouse);
            if (hover) Riempi(g, r, S(8), Colori.Pulsante);
            Color col = hover ? Colori.Testo : Colori.Tenue;
            string t = valore == null ? testo : testo + "   " + valore;
            using (var f = Fnt(14))
            {
                int cw = S(12), gap = S(10);
                int tw = Math.Min(TextRenderer.MeasureText(g, t, f, Size.Empty, Base).Width, r.Width - S(60));
                int x0 = r.X + (r.Width - cw - gap - tw) / 2;
                DisegnaIcona(g, icona, x0, r.Y + r.Height / 2, cw, col);
                TextRenderer.DrawText(g, t, f, new Rectangle(x0 + cw + gap, r.Y, tw + 2, r.Height), col,
                    Base | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
            Zone.Add(new Zona(r, azione));
        }

        // Il carattere si riduce finché il numero sta nello spazio disponibile
        private static void DisegnaValore(Graphics g, Rectangle r, string testo)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            float px = Math.Min(r.Height * 0.8f, Program.S(150));
            while (true)
            {
                using (var f = new Font("Segoe UI", Math.Max(px, 10f), FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    var sz = TextRenderer.MeasureText(g, testo, f, Size.Empty, Base);
                    if ((sz.Width <= r.Width * 0.95f && sz.Height <= r.Height) || px <= 10f)
                    {
                        TextRenderer.DrawText(g, testo, f, r, Colori.Testo,
                            Base | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                        return;
                    }
                }
                px -= 4f;
            }
        }

        private void ClickNome()
        {
            if ((DateTime.Now - _ultimoClickNome).TotalMilliseconds <= SystemInformation.DoubleClickTime)
            {
                _ultimoClickNome = DateTime.MinValue;
                F.Rinomina();
            }
            else _ultimoClickNome = DateTime.Now;
        }
    }

    // ===================== Vista elenco =====================
    // Selezione, +1/-1/elimina per riga, riordino con trascinamento, riga finale "nuovo contatore"
    internal sealed class VistaLista : VistaBase
    {
        private int _scroll;
        private int _trascinaDa = -1, _rilascioA = -1;
        private bool _trascinando;
        private Point _inizioTrascina;
        private int _ultimaRigaClick = -1;
        private DateTime _ultimoClick = DateTime.MinValue;

        public VistaLista(FormPrincipale f) : base(f) { }

        private int AltezzaRiga => S(54);
        private Rectangle Area => Rectangle.FromLTRB(0, S(58), ClientSize.Width, Math.Max(S(58), ClientSize.Height - S(34)));

        protected override void Disegna(Graphics g)
        {
            int w = ClientSize.Width, n = F.Contatori.Count;

            var rTitolo = BarraSuperiore(g, T.Indietro, "Esc", F.MostraSingola);
            using (var f = Fnt(17, true))
                TextRenderer.DrawText(g, T.Contatori(n), f, rTitolo, Colori.Testo,
                    Base | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            var area = Area;
            using (var p = new Pen(Colori.Separatore)) g.DrawLine(p, 0, area.Top - 1, w, area.Top - 1);
            LimitaScroll();

            var stato = g.Save();
            g.SetClip(area);
            int rh = AltezzaRiga;
            for (int k = 0; k <= n; k++) // k == n: riga "nuovo contatore"
            {
                int y = area.Top + k * rh - _scroll;
                if (y + rh < area.Top || y > area.Bottom) continue;
                int primaZona = Zone.Count;
                var r = new Rectangle(S(8), y + S(3), w - S(16), rh - S(6));
                if (k < n) DisegnaRiga(g, k, r, area);
                else RigaNuovo(g, r, area);
                // I pulsanti di righe tagliate sono cliccabili solo nella parte visibile
                for (int z = primaZona; z < Zone.Count; z++) Zone[z].R = Rectangle.Intersect(Zone[z].R, area);
            }
            if (_trascinando && _rilascioA >= 0)
            {
                int yl = area.Top + _rilascioA * rh - _scroll;
                using (var p = new Pen(Colori.Accento, S(3))) g.DrawLine(p, S(8), yl, w - S(8), yl);
            }
            g.Restore(stato);

            // Indicatore di scorrimento
            int contenuto = (n + 1) * rh;
            if (contenuto > area.Height && area.Height > 0)
            {
                int ht = Math.Max(S(24), area.Height * area.Height / contenuto);
                int yt = area.Top + (area.Height - ht) * _scroll / (contenuto - area.Height);
                Riempi(g, new Rectangle(w - S(6), yt, S(4), ht), S(2), Colori.Chiaro);
            }

            BarraInferiore(g, T.SuggerimentiLista);
        }

        private void DisegnaRiga(Graphics g, int k, Rectangle r, Rectangle area)
        {
            var c = F.Contatori[k];
            bool sel = k == F.Indice;
            bool hover = r.Contains(Mouse) && area.Contains(Mouse) && !_trascinando;
            bool trascinata = _trascinando && k == _trascinaDa;
            SfondoRiga(g, r, sel, hover || trascinata);

            // Maniglia di trascinamento (6 puntini)
            int hx = r.Left + S(13), hy = r.Top + r.Height / 2, d = Math.Max(2, S(3));
            using (var b = new SolidBrush(hover || trascinata ? Colori.Tenue : Colori.Chiaro))
                for (int col = 0; col < 2; col++)
                    for (int riga = -1; riga <= 1; riga++)
                        g.FillEllipse(b, hx + col * S(6), hy + riga * S(6) - d / 2, d, d);

            // Pulsanti
            int pb = S(34), py = r.Top + (r.Height - pb) / 2;
            var rDel = new Rectangle(r.Right - S(8) - S(36), py, S(36), pb);
            var rPiu = new Rectangle(rDel.Left - S(12) - S(46), py, S(46), pb);
            var rMeno = new Rectangle(rPiu.Left - S(6) - S(46), py, S(46), pb);
            int idx = k;
            Pulsante(g, rMeno, "−1", null, () => F.CambiaIndice(idx, -1), abilitato: F.PuoDiminuire(c));
            Pulsante(g, rPiu, "+1", null, () => F.CambiaIndice(idx, +1), primario: sel);
            Pulsante(g, rDel, "×", null, () => F.EliminaIndice(idx), abilitato: F.Contatori.Count > 1, pericolo: true, px: 20);

            // Valore e nome
            using (var fv = Fnt(20, true))
            using (var fn = Fnt(15, sel))
            {
                string t = FormPrincipale.Testo(c.Valore);
                var sz = TextRenderer.MeasureText(g, t, fv, Size.Empty, Base);
                int vw = Math.Max(S(56), sz.Width + S(4));
                var rv = new Rectangle(rMeno.Left - S(12) - vw, r.Top, vw, r.Height);
                TextRenderer.DrawText(g, t, fv, rv, Colori.Testo, Base | TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                var rn = Rectangle.FromLTRB(r.Left + S(30), r.Top, rv.Left - S(10), r.Bottom);
                TextRenderer.DrawText(g, c.Nome, fn, rn, Colori.Testo,
                    Base | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        private void RigaNuovo(Graphics g, Rectangle r, Rectangle area)
        {
            bool hover = r.Contains(Mouse) && area.Contains(Mouse) && !_trascinando;
            if (hover) Riempi(g, r, S(8), Colori.RigaHover);
            Bordo(g, r, S(8), Colori.Chiaro, true);
            Color col = hover ? Colori.Testo : Colori.Tenue;
            string testo = T.NuovoContatore;
            using (var f = Fnt(14))
            using (var fk = Fnt(12))
            {
                int cw = S(12), gap = S(10);
                int tw = TextRenderer.MeasureText(g, testo, f, Size.Empty, Base).Width;
                int kw = TextRenderer.MeasureText(g, "N", fk, Size.Empty, Base).Width;
                int x0 = r.X + (r.Width - cw - gap - tw - gap - kw) / 2;
                DisegnaIcona(g, Icona.Piu, x0, r.Y + r.Height / 2, cw, col);
                TextRenderer.DrawText(g, testo, f, new Rectangle(x0 + cw + gap, r.Y, tw + 2, r.Height), col, Base | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g, "N", fk, new Rectangle(x0 + cw + gap + tw + gap, r.Y, kw + 2, r.Height), Colori.Tenue, Base | TextFormatFlags.VerticalCenter);
            }
            Zone.Add(new Zona(r, F.Nuovo));
        }

        private int RigaIn(Point p)
        {
            var area = Area;
            if (!area.Contains(p)) return -1;
            int k = (p.Y - area.Top + _scroll) / AltezzaRiga;
            return k >= 0 && k < F.Contatori.Count ? k : -1;
        }

        private void LimitaScroll()
        {
            int max = Math.Max(0, (F.Contatori.Count + 1) * AltezzaRiga - Area.Height);
            _scroll = Math.Max(0, Math.Min(_scroll, max));
        }

        public void AssicuraVisibile(int k)
        {
            int rh = AltezzaRiga, alto = k * rh, hArea = Area.Height;
            // Sull'ultimo contatore mostra anche la riga "nuovo"
            int basso = alto + (k == F.Contatori.Count - 1 ? 2 * rh : rh);
            if (alto < _scroll) _scroll = alto;
            else if (basso > _scroll + hArea) _scroll = basso - hArea;
            LimitaScroll();
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            _scroll -= (int)(e.Delta / 120f * AltezzaRiga);
            LimitaScroll();
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            int k = RigaIn(e.Location);
            if (k < 0 || ZonaIn(e.Location) != null) return; // sui pulsanti agisce il click

            bool doppio = k == _ultimaRigaClick
                          && (DateTime.Now - _ultimoClick).TotalMilliseconds <= SystemInformation.DoubleClickTime;
            _ultimaRigaClick = k;
            _ultimoClick = DateTime.Now;
            F.VaiA(k);
            if (doppio)
            {
                _ultimaRigaClick = -1;
                F.MostraSingola();
                return;
            }
            _trascinaDa = k;
            _inizioTrascina = e.Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int rigaPrima = RigaIn(Mouse);
            base.OnMouseMove(e);
            if (RigaIn(e.Location) != rigaPrima) Invalidate();

            if (_trascinaDa < 0 || (e.Button & MouseButtons.Left) == 0) return;
            if (!_trascinando && Math.Abs(e.Y - _inizioTrascina.Y) > S(6)) _trascinando = true;
            if (!_trascinando) return;

            // Scorrimento automatico vicino ai bordi
            var area = Area;
            if (e.Y < area.Top + S(20)) _scroll -= S(10);
            else if (e.Y > area.Bottom - S(20)) _scroll += S(10);
            LimitaScroll();

            int pos = (e.Y - area.Top + _scroll + AltezzaRiga / 2) / AltezzaRiga;
            _rilascioA = Math.Max(0, Math.Min(F.Contatori.Count, pos));
            Cursor = Cursors.SizeNS;
            Invalidate();
        }

        // A fine trascinamento il rilascio non deve premere pulsanti
        protected override bool ClickAbilitato() => !_trascinando;

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_trascinando && _rilascioA >= 0)
            {
                int dest = _rilascioA > _trascinaDa ? _rilascioA - 1 : _rilascioA;
                F.SpostaA(_trascinaDa, dest);
            }
            _trascinaDa = -1;
            _rilascioA = -1;
            _trascinando = false;
            Cursor = Cursors.Default;
            Invalidate();
        }
    }

    // ===================== Vista impostazioni =====================
    // Stessa logica di tastiera: ↑↓ voce, ←→ valore, Invio esegue
    internal sealed class VistaImpostazioni : VistaBase
    {
        private const int NumVoci = 5;
        private int _sel;

        public VistaImpostazioni(FormPrincipale f) : base(f) { }

        private int AltezzaRiga => S(60);
        private int TopRighe => S(58) + S(8);

        private static bool EOpzione(int voce) => voce < 3;

        private static string[] Opzioni(int voce) => voce == 0 ? T.OpzioniNegativi : voce == 1 ? T.OpzioniTema : T.OpzioniLingua;

        private int ValoreOpzione(int voce) =>
            voce == 0 ? (F.Imp.Negativi ? 0 : 1)
            : voce == 1 ? Math.Max(0, Array.IndexOf(Tema.Codici, F.Imp.Tema))
            : Math.Max(0, Array.IndexOf(T.Codici, F.Imp.Lingua));

        private void ImpostaOpzione(int voce, int v)
        {
            if (voce == 0) F.ImpostaNegativi(v == 0);
            else if (voce == 1) F.ImpostaTema(Tema.Codici[v]);
            else F.ImpostaLingua(T.Codici[v]);
            Invalidate();
        }

        public void Muovi(int d)
        {
            _sel = Math.Max(0, Math.Min(NumVoci - 1, _sel + d));
            Invalidate();
        }

        public void CambiaValore(int d)
        {
            if (!EOpzione(_sel)) return;
            int n = Opzioni(_sel).Length;
            int v = Math.Max(0, Math.Min(n - 1, ValoreOpzione(_sel) + d));
            if (v != ValoreOpzione(_sel)) ImpostaOpzione(_sel, v);
        }

        public void Esegui()
        {
            if (EOpzione(_sel)) ImpostaOpzione(_sel, (ValoreOpzione(_sel) + 1) % Opzioni(_sel).Length);
            else if (_sel == 3) F.EsportaCsv();
            else F.CopiaAppunti();
        }

        protected override void Disegna(Graphics g)
        {
            int w = ClientSize.Width;
            var rTitolo = BarraSuperiore(g, T.Indietro, "Esc", F.ChiudiImpostazioni, conNuovo: false);
            using (var f = Fnt(17, true))
                TextRenderer.DrawText(g, T.Impostazioni, f, rTitolo, Colori.Testo,
                    Base | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            using (var p = new Pen(Colori.Separatore)) g.DrawLine(p, 0, S(58) - 1, w, S(58) - 1);

            Voce(g, 0, T.Negativi, T.NegativiDesc);
            Voce(g, 1, T.Tema, T.TemaDesc);
            Voce(g, 2, T.Lingua, T.LinguaDesc);
            Voce(g, 3, T.Esporta, T.EsportaDesc);
            Voce(g, 4, T.Copia, T.CopiaDesc);

            BarraInferiore(g, T.SuggerimentiImpostazioni);
        }

        private Rectangle RettangoloVoce(int voce) =>
            new Rectangle(S(8), TopRighe + voce * AltezzaRiga + S(3), ClientSize.Width - S(16), AltezzaRiga - S(6));

        private void Voce(Graphics g, int voce, string titolo, string descrizione)
        {
            var r = RettangoloVoce(voce);
            bool sel = voce == _sel;
            SfondoRiga(g, r, sel, r.Contains(Mouse));

            int pb = S(34), py = r.Top + (r.Height - pb) / 2, destra = r.Right - S(10);
            int sinistraControlli;
            if (EOpzione(voce))
            {
                // Selettore a segmenti, il valore attivo è evidenziato
                var opz = Opzioni(voce);
                int v = ValoreOpzione(voce);
                int[] larg = new int[opz.Length];
                int tot = 0;
                using (var f = Fnt(14, true))
                    for (int k = 0; k < opz.Length; k++)
                    {
                        larg[k] = TextRenderer.MeasureText(g, opz[k], f, Size.Empty, Base).Width + S(24);
                        tot += larg[k] + (k > 0 ? S(4) : 0);
                    }
                int x = destra - tot;
                sinistraControlli = x;
                for (int k = 0; k < opz.Length; k++)
                {
                    int val = k;
                    Pulsante(g, new Rectangle(x, py, larg[k], pb), opz[k], null,
                        () => { _sel = voce; ImpostaOpzione(voce, val); }, primario: k == v);
                    x += larg[k] + S(4);
                }
            }
            else
            {
                var rb = new Rectangle(destra - S(130), py, S(130), pb);
                sinistraControlli = rb.Left;
                Pulsante(g, rb, voce == 3 ? T.EsportaPulsante : T.CopiaPulsante, sel ? T.TInvio : null,
                    voce == 3 ? (Action)F.EsportaCsv : F.CopiaAppunti, primario: sel);
            }

            var rt = Rectangle.FromLTRB(r.Left + S(16), r.Top + S(10), sinistraControlli - S(12), r.Top + r.Height / 2 + S(2));
            var rd = Rectangle.FromLTRB(r.Left + S(16), r.Top + r.Height / 2 + S(2), sinistraControlli - S(12), r.Bottom - S(8));
            using (var f = Fnt(15, true))
                TextRenderer.DrawText(g, titolo, f, rt, Colori.Testo, Base | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            using (var f = Fnt(12))
                TextRenderer.DrawText(g, descrizione, f, rd, Colori.Tenue, Base | TextFormatFlags.Top | TextFormatFlags.EndEllipsis);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            for (int v = 0; v < NumVoci; v++)
                if (RettangoloVoce(v).Contains(e.Location) && _sel != v)
                {
                    _sel = v;
                    Invalidate();
                }
        }
    }
}
