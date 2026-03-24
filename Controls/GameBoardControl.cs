using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using JeuDePoints.Models;

namespace JeuDePoints.Controls;

public class GameBoardControl : Control
{
    private int _rows;
    private int _cols;
    private int _cellSize = 45;
    private GameState? _gameState;

    private int _offsetX = 70;
    private int _offsetY = 10;

    // Animation tir
    private ShotResult? _lastShot;
    private System.Windows.Forms.Timer? _shotAnimTimer;
    private int   _shotAnimStep    = 0;
    private const int ANIM_STEPS   = 20;   // plus grand = plus lent
    private const int ANIM_INTERVAL = 45;  // ms par pas

    public event EventHandler<PointEventArgs>?       PointClicked;
    public event EventHandler<CanonMoveEventArgs>?   CanonMoveRequested;
    public event EventHandler<ShotRequestEventArgs>? ShotRequested;

    public GameBoardControl(int rows, int cols)
    {
        _rows = rows;
        _cols = cols;
        this.Size         = new Size(70 + _cols * _cellSize + 30 + 70, _rows * _cellSize + 30);
        this.BackColor    = Color.FromArgb(28, 28, 32);
        this.DoubleBuffered = true;
        this.TabStop      = true;
        this.MouseClick  += GameBoardControl_MouseClick;
        this.KeyDown     += GameBoardControl_KeyDown;
    }

    public void UpdateGameState(GameState gs) { _gameState = gs; Invalidate(); }

    public void ShowShot(ShotResult shot)
    {
        _lastShot     = shot;
        _shotAnimStep = 0;
        _shotAnimTimer?.Stop();
        _shotAnimTimer = new System.Windows.Forms.Timer { Interval = ANIM_INTERVAL };
        _shotAnimTimer.Tick += (s, e) =>
        {
            _shotAnimStep++;
            if (_shotAnimStep >= ANIM_STEPS) { _shotAnimTimer!.Stop(); _lastShot = null; }
            Invalidate();
        };
        _shotAnimTimer.Start();
        Invalidate();
    }

    // ── Clavier ──────────────────────────────────────────────────────────────

    private void GameBoardControl_KeyDown(object? sender, KeyEventArgs e)
    {
        if (_gameState == null || _gameState.IsGameOver) return;

        if (e.KeyCode == Keys.Up)
        { CanonMoveRequested?.Invoke(this, new CanonMoveEventArgs(-1)); e.Handled = true; }
        else if (e.KeyCode == Keys.Down)
        { CanonMoveRequested?.Invoke(this, new CanonMoveEventArgs(1)); e.Handled = true; }
        else if (e.Control && e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D9)
        { ShotRequested?.Invoke(this, new ShotRequestEventArgs(e.KeyCode - Keys.D0)); e.Handled = true; }
        else if (e.Control && e.KeyCode >= Keys.NumPad1 && e.KeyCode <= Keys.NumPad9)
        { ShotRequested?.Invoke(this, new ShotRequestEventArgs(e.KeyCode - Keys.NumPad0)); e.Handled = true; }
    }

    private void GameBoardControl_MouseClick(object? sender, MouseEventArgs e)
    {
        if (_gameState == null || _gameState.IsGameOver) return;
        this.Focus();
        int col = (int)Math.Round((e.X - _offsetX) / (double)_cellSize);
        int row = (int)Math.Round((e.Y - _offsetY) / (double)_cellSize);
        if (row >= 0 && row <= _rows && col >= 0 && col <= _cols)
            PointClicked?.Invoke(this, new PointEventArgs(row, col));
    }

    // ── Dessin ───────────────────────────────────────────────────────────────

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode     = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        DrawGrid(g);
        DrawCompletedLines(g);
        DrawPoints(g);
        DrawBorder(g);
        DrawCanons(g);
        DrawShotAnimation(g);
    }

    private void DrawGrid(Graphics g)
    {
        using var pen = new Pen(Color.FromArgb(80, 80, 90), 1.5f);
        for (int r = 0; r <= _rows; r++)
            g.DrawLine(pen, _offsetX, _offsetY + r * _cellSize,
                            _offsetX + _cols * _cellSize, _offsetY + r * _cellSize);
        for (int c = 0; c <= _cols; c++)
            g.DrawLine(pen, _offsetX + c * _cellSize, _offsetY,
                            _offsetX + c * _cellSize, _offsetY + _rows * _cellSize);
    }

    private void DrawCompletedLines(Graphics g)
    {
        if (_gameState == null) return;
        foreach (var line in _gameState.CompletedLines)
        {
            if (line.Points.Count < 2) continue;
            Color c = line.PlayerId == 1 ? Color.FromArgb(255,100,100) : Color.FromArgb(100,255,100);
            using var pen = new Pen(c, 3);
            var f = line.Points[0]; var l = line.Points[^1];
            g.DrawLine(pen, _offsetX + f.Col*_cellSize, _offsetY + f.Row*_cellSize,
                            _offsetX + l.Col*_cellSize, _offsetY + l.Row*_cellSize);
        }
    }

    private void DrawPoints(Graphics g)
    {
        if (_gameState == null) return;
        for (int row = 0; row <= _rows; row++)
        for (int col = 0; col <= _cols; col++)
        {
            int x = _offsetX + col * _cellSize;
            int y = _offsetY + row * _cellSize;
            var pt = _gameState.Grid[row, col];
            bool locked = _gameState.IsPointLocked(row, col);

            if (pt?.PlayerId != null)
            {
                if (locked)
                {
                    Color oc = pt.PlayerId == 1 ? Color.FromArgb(220,80,80) : Color.FromArgb(80,220,80);
                    using var b = new SolidBrush(oc);
                    using var p = new Pen(Color.White, 1.5f);
                    g.FillEllipse(b, x-6, y-6, 12, 12);
                    g.DrawEllipse(p, x-6, y-6, 12, 12);
                }
                else
                {
                    Color pc = pt.PlayerId == 1 ? Color.FromArgb(255,255,255) : Color.FromArgb(200,200,210);
                    using var glow  = new SolidBrush(Color.FromArgb(80, pc));
                    using var brush = new SolidBrush(pc);
                    g.FillEllipse(glow,  x-8, y-8, 16, 16);
                    g.FillEllipse(brush, x-5, y-5, 10, 10);
                }
            }
            else
            {
                using var dot = new SolidBrush(Color.FromArgb(100,100,110));
                g.FillEllipse(dot, x-3, y-3, 6, 6);
            }
        }
    }

    private void DrawBorder(Graphics g)
    {
        using var pen = new Pen(Color.FromArgb(100,100,120), 2);
        g.DrawRectangle(pen, _offsetX-2, _offsetY-2, _cols*_cellSize+4, _rows*_cellSize+4);
    }

    // ── Canons ───────────────────────────────────────────────────────────────

    private void DrawCanons(Graphics g)
    {
        if (_gameState == null) return;
        DrawSingleCanon(g, _gameState.Canon1, isLeft:true,
            isActive: _gameState.CurrentPlayer.Id == 1,
            col: Color.FromArgb(255, 120, 120));
        DrawSingleCanon(g, _gameState.Canon2, isLeft:false,
            isActive: _gameState.CurrentPlayer.Id == 2,
            col: Color.FromArgb(120, 255, 120));
    }

    private void DrawSingleCanon(Graphics g, Canon canon, bool isLeft, bool isActive, Color col)
    {
        int cx = isLeft ? _offsetX - 35 : _offsetX + _cols * _cellSize + 35;
        int cy = _offsetY + canon.CurrentRow * _cellSize;

        Color body = isActive ? col : Color.FromArgb(100, 100, 110);

        if (isActive)
        {
            using var glow = new SolidBrush(Color.FromArgb(50, col));
            g.FillEllipse(glow, cx-22, cy-22, 44, 44);
        }

        using (var bb = new SolidBrush(body))
        {
            g.FillRectangle(bb, cx-14, cy-10, 28, 20);
            var tip = isLeft
                ? new Point[]{ new(cx+14,cy-6), new(cx+26,cy), new(cx+14,cy+6) }
                : new Point[]{ new(cx-14,cy-6), new(cx-26,cy), new(cx-14,cy+6) };
            g.FillPolygon(bb, tip);
        }

        using var wb = new SolidBrush(Color.FromArgb(60,60,70));
        using var wp = new Pen(body, 1.5f);
        g.FillEllipse(wb, cx-12, cy+8, 10, 10); g.DrawEllipse(wp, cx-12, cy+8, 10, 10);
        g.FillEllipse(wb, cx+2,  cy+8, 10, 10); g.DrawEllipse(wp, cx+2,  cy+8, 10, 10);

        // Ligne de vise (tirets) sur la ROW courante du canon
        if (isActive)
        {
            using var dash = new Pen(Color.FromArgb(70, col), 1) { DashStyle = DashStyle.Dash };
            g.DrawLine(dash, _offsetX, cy, _offsetX + _cols * _cellSize, cy);
        }

        // Fleches deplacement
        if (isActive)
        {
            using var ap = new Pen(Color.FromArgb(160, col), 2);
            if (canon.CurrentRow > 0)
            {
                g.DrawLine(ap, cx, cy-18, cx, cy-30);
                g.DrawLine(ap, cx-5, cy-25, cx, cy-30);
                g.DrawLine(ap, cx+5, cy-25, cx, cy-30);
            }
            if (canon.CurrentRow < _rows)
            {
                g.DrawLine(ap, cx, cy+19, cx, cy+31);
                g.DrawLine(ap, cx-5, cy+26, cx, cy+31);
                g.DrawLine(ap, cx+5, cy+26, cx, cy+31);
            }
        }

        if (isActive)
        {
            using var font  = new Font("Segoe UI", 7, FontStyle.Bold);
            using var brush = new SolidBrush(Color.White);
            string lbl = isLeft ? "J1" : "J2";
            var sz = g.MeasureString(lbl, font);
            g.DrawString(lbl, font, brush, cx - sz.Width/2, cy - sz.Height/2);
        }
    }

    // ── Animation parabolique ────────────────────────────────────────────────
    //
    //  La balle part du canon et atterrit directement sur (HitRow, HitCol).
    //  Trajectoire en arc : monte au milieu puis redescend.
    //  Elle ne s'arrete PAS sur les cases intermediaires.
    // ────────────────────────────────────────────────────────────────────────

    private void DrawShotAnimation(Graphics g)
    {
        if (_lastShot == null || _gameState == null) return;

        float t = (float)_shotAnimStep / ANIM_STEPS;   // progresse de 0 a 1

        bool fromLeft = _lastShot.ShooterId == 1;

        // Depart : bord de la pointe du canon
        int startX = fromLeft
            ? _offsetX - 26
            : _offsetX + _cols * _cellSize + 26;
        int startY = _offsetY + _lastShot.CanonRow * _cellSize;

        // Arrivee : case d'impact exacte
        int endX = _offsetX + _lastShot.HitCol * _cellSize;
        int endY = _offsetY + _lastShot.HitRow * _cellSize;

        // Interpolation X lineaire
        float bx = startX + (endX - startX) * t;

        // Parabole Y : arc negatif (la balle monte) au milieu
        float arcH = -Math.Abs(endX - startX) * 0.28f;
        float by   = startY + (endY - startY) * t + arcH * 4f * t * (1f - t);

        // Trainee
        for (int k = 1; k <= 6; k++)
        {
            float tt = Math.Max(0f, t - k * 0.035f);
            float tx = startX + (endX - startX) * tt;
            float ty = startY + (endY - startY) * tt + arcH * 4f * tt * (1f - tt);
            int alpha = (int)(110 * (1f - k / 6f));
            Color tc  = fromLeft ? Color.FromArgb(alpha,255,200,50) : Color.FromArgb(alpha,50,200,255);
            using var tb = new SolidBrush(tc);
            int r = Math.Max(1, 4 - k);
            g.FillEllipse(tb, tx - r, ty - r, r*2, r*2);
        }

        // Balle
        Color ballColor = fromLeft ? Color.FromArgb(255,220,60) : Color.FromArgb(60,220,255);
        using (var glow = new SolidBrush(Color.FromArgb(70, ballColor)))
            g.FillEllipse(glow, bx-10, by-10, 20, 20);
        using (var ball = new SolidBrush(ballColor))
            g.FillEllipse(ball, bx-6, by-6, 12, 12);

        // Explosion a l'impact (15% finaux)
        if (_lastShot.PointDestroyed && t >= 0.85f)
        {
            float boom = (t - 0.85f) / 0.15f;
            int   rad  = (int)(22 * boom);
            using var eb = new SolidBrush(Color.FromArgb((int)(200*(1-boom)), 255, 160, 0));
            using var ep = new Pen(Color.FromArgb((int)(255*(1-boom)), 255, 80, 0), 2);
            g.FillEllipse(eb, endX-rad, endY-rad, rad*2, rad*2);
            g.DrawEllipse(ep, endX-rad, endY-rad, rad*2, rad*2);
        }
    }

    // ── EventArgs ────────────────────────────────────────────────────────────

    public class PointEventArgs : EventArgs
    {
        public int Row { get; }
        public int Col { get; }
        public PointEventArgs(int row, int col) { Row = row; Col = col; }
    }

    public class CanonMoveEventArgs : EventArgs
    {
        public int Direction { get; }  // -1 haut, +1 bas
        public CanonMoveEventArgs(int d) { Direction = d; }
    }

    public class ShotRequestEventArgs : EventArgs
    {
        public int Power { get; }
        public ShotRequestEventArgs(int p) { Power = p; }
    }
}