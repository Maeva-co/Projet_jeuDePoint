using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using JeuDePoints.Utils;

namespace JeuDePoints.Models;

public class GameState
{
    public int Rows { get; private set; }
    public int Cols { get; private set; }
    public GamePoint?[,] Grid { get; private set; }
    public Player Player1 { get; private set; }
    public Player Player2 { get; private set; }
    public Player CurrentPlayer { get; private set; }
    public bool IsGameOver { get; private set; }
    public Player? Winner { get; private set; }
    public int MovesCount { get; private set; }
    public List<Line> CompletedLines { get; private set; }

    // Canons des deux joueurs
    public Canon Canon1 { get; private set; }
    public Canon Canon2 { get; private set; }

    // Cle: "row,col" -> PlayerId proprietaire du point verrouille
    private Dictionary<string, int> _lockedPoints;

    public GameState(int rows, int cols)
    {
        Rows = rows;
        Cols = cols;
        Grid = new GamePoint?[rows + 1, cols + 1];
        CompletedLines = new List<Line>();
        _lockedPoints = new Dictionary<string, int>();

        for (int i = 0; i <= rows; i++)
            for (int j = 0; j <= cols; j++)
                Grid[i, j] = new GamePoint(i, j);

        Player1 = new Player(1, "Joueur 1", Color.FromArgb(255, 255, 255));
        Player2 = new Player(2, "Joueur 2", Color.FromArgb(200, 200, 210));
        CurrentPlayer = Player1;
        IsGameOver = false;
        Winner = null;
        MovesCount = 0;

        Canon1 = new Canon(1, rows, cols);
        Canon2 = new Canon(2, rows, cols);

        Console.WriteLine($"Grille initialisee: {rows}x{cols}");
    }

    // Accesseur canon du joueur courant
    public Canon CurrentCanon => CurrentPlayer.Id == 1 ? Canon1 : Canon2;

    // ────────────────────────────────────────────────────────────────────────
    //  PLACEMENT DE POINT
    // ────────────────────────────────────────────────────────────────────────

    public bool PlacePoint(int row, int col, out List<Line> newLines)
    {
        newLines = new List<Line>();

        Console.WriteLine($"\n=== PLACEMENT POINT ===");
        Console.WriteLine($"Joueur {CurrentPlayer.Id} tente de placer ({row},{col})");

        if (row < 0 || row > Rows || col < 0 || col > Cols)
        {
            Console.WriteLine("Point invalide - hors limites");
            return false;
        }

        if (Grid[row, col]?.PlayerId != null)
        {
            Console.WriteLine($"Point deja occupe par Joueur {Grid[row, col]?.PlayerId}");
            return false;
        }

        string pointKey = $"{row},{col}";
        if (_lockedPoints.TryGetValue(pointKey, out int lockedBy) && lockedBy != CurrentPlayer.Id)
        {
            Console.WriteLine("Point verrouille par l'adversaire - interdit");
            return false;
        }

        Grid[row, col]!.PlayerId = CurrentPlayer.Id;
        MovesCount++;
        Console.WriteLine("Point place");

        var potentialSegments = FindAllSegmentsForPlayer(CurrentPlayer.Id);
        Console.WriteLine($"Segments de 5 trouves: {potentialSegments.Count}");

        foreach (var segment in potentialSegments)
        {
            bool containsNew = segment.Any(p => p.Row == row && p.Col == col);
            if (!containsNew) continue;

            int opponentId = CurrentPlayer.Id == 1 ? 2 : 1;
            bool hasOpponentLocked = segment.Any(p =>
                _lockedPoints.TryGetValue($"{p.Row},{p.Col}", out int oid) && oid == opponentId);
            if (hasOpponentLocked) { Console.WriteLine("  Rejete: point verr. adversaire"); continue; }

            bool alreadyExists = CompletedLines.Any(l => l.IsSameLine(segment));
            if (alreadyExists) { Console.WriteLine("  Rejete: ligne deja existante"); continue; }

            bool isExtension = IsExtensionOfExistingLine(segment, CurrentPlayer.Id);
            if (isExtension) { Console.WriteLine("  Rejete: allongement interdit"); continue; }

            if (segment.Count == 5)
            {
                var newLine = new Line
                {
                    Points = new List<GamePoint>(segment),
                    PlayerId = CurrentPlayer.Id,
                    IsActive = true
                };

                newLines.Add(newLine);
                CompletedLines.Add(newLine);
                CurrentPlayer.AddScore(1);

                Console.WriteLine($"LIGNE CREEE! +1 : {string.Join("->", segment.Select(p => $"({p.Row},{p.Col})"))}");

                foreach (var point in segment)
                {
                    string key = $"{point.Row},{point.Col}";
                    if (!_lockedPoints.ContainsKey(key))
                        _lockedPoints[key] = CurrentPlayer.Id;
                }
            }
        }

        SwitchPlayer();
        return true;
    }

    // ────────────────────────────────────────────────────────────────────────
    //  TIR DE CANON
    //
    //  Principe :
    //    ROW touchee  = Canon.CurrentRow   (choisi par les fleches haut/bas)
    //    COL touchee  = Canon.GetTargetCol(power)  (regle de 3 sur la puissance)
    //
    //  J1 : puissance 1 = col 0  (bord gauche),  puissance 9 = col Cols (bord droit)
    //  J2 : puissance 1 = col Cols (bord droit), puissance 9 = col 0  (bord gauche)
    //
    //  La trajectoire est un ARC parabolique dans l'ANIMATION seulement.
    //  Le calcul de l'impact ne parcourt PAS les cases intermediaires :
    //  seul le point (HitRow, HitCol) est examine.
    // ────────────────────────────────────────────────────────────────────────

    public ShotResult Shoot(int power)
    {
        int shooterId = CurrentPlayer.Id;
        Canon canon   = CurrentCanon;

        // La row touchee est la position courante du canon (choisie par le joueur)
        int hitRow = canon.CurrentRow;
        // La col touchee depend uniquement de la puissance
        int hitCol = canon.GetTargetCol(power);

        Console.WriteLine($"\n=== TIR DE CANON ===");
        Console.WriteLine($"J{shooterId} | canon row={hitRow} | puissance={power} => col={hitCol}");
        Console.WriteLine($"Impact cible: ({hitRow}, {hitCol})");

        var result = new ShotResult
        {
            ShooterId      = shooterId,
            CanonRow       = hitRow,
            Power          = power,
            HitRow         = hitRow,
            HitCol         = hitCol,
            PointDestroyed = false
        };

        if (hitRow < 0 || hitRow > Rows || hitCol < 0 || hitCol > Cols)
        {
            Console.WriteLine("Impact hors limites - aucun effet");
            SwitchPlayer();
            return result;
        }

        var target = Grid[hitRow, hitCol];
        result.HitPlayerId = target?.PlayerId;

        if (target?.PlayerId == null)
        {
            Console.WriteLine($"({hitRow},{hitCol}) vide - aucun effet");
        }
        else if (target.PlayerId == shooterId)
        {
            Console.WriteLine($"({hitRow},{hitCol}) propre point - aucun effet");
        }
        else
        {
            // Point adverse
            bool isLocked = _lockedPoints.ContainsKey($"{hitRow},{hitCol}");
            if (isLocked)
            {
                Console.WriteLine($"({hitRow},{hitCol}) protege par une ligne - aucun effet");
            }
            else
            {
                Console.WriteLine($"TOUCHE ! Point adverse ({hitRow},{hitCol}) supprime !");
                Grid[hitRow, hitCol]!.PlayerId = null;
                result.PointDestroyed = true;
            }
        }

        SwitchPlayer();
        return result;
    }

    // ────────────────────────────────────────────────────────────────────────
    //  DEPLACEMENT DU CANON
    // ────────────────────────────────────────────────────────────────────────

    public void MoveCurrentCanon(int direction)
    {
        CurrentCanon.Move(direction);
        Console.WriteLine($"Canon J{CurrentPlayer.Id} -> ligne {CurrentCanon.CurrentRow}");
    }

    // ────────────────────────────────────────────────────────────────────────
    //  HELPERS PRIVES
    // ────────────────────────────────────────────────────────────────────────

    private void SwitchPlayer()
    {
        CurrentPlayer = (CurrentPlayer == Player1) ? Player2 : Player1;
        Console.WriteLine($"Tour J{CurrentPlayer.Id} | J1={Player1.Score} J2={Player2.Score}");

        // La partie se termine uniquement quand TOUTES les intersections sont occupees
        // (les tirs ne comptent pas, on compte les cases reellement remplies)
        int occupied = 0;
        for (int r = 0; r <= Rows; r++)
            for (int c = 0; c <= Cols; c++)
                if (Grid[r, c]?.PlayerId != null) occupied++;

        if (occupied >= (Rows + 1) * (Cols + 1))
        {
            IsGameOver = true;
            DetermineWinner();
            Console.WriteLine($"PARTIE TERMINEE! Grille pleine ({occupied} points)");
        }
    }

    private bool IsExtensionOfExistingLine(List<GamePoint> candidate, int playerId)
    {
        if (candidate.Count < 2) return false;

        int caDr = Math.Sign(candidate[1].Row - candidate[0].Row);
        int caDc = Math.Sign(candidate[1].Col - candidate[0].Col);

        foreach (var existing in CompletedLines)
        {
            if (existing.PlayerId != playerId || existing.Points.Count < 2) continue;

            int exDr = Math.Sign(existing.Points[1].Row - existing.Points[0].Row);
            int exDc = Math.Sign(existing.Points[1].Col - existing.Points[0].Col);

            bool sameDir = (exDr == caDr && exDc == caDc) || (exDr == -caDr && exDc == -caDc);
            if (!sameDir) continue;

            bool share = candidate.Any(cp =>
                existing.Points.Any(ep => ep.Row == cp.Row && ep.Col == cp.Col));
            if (share) return true;
        }
        return false;
    }

    private List<List<GamePoint>> FindAllSegmentsForPlayer(int playerId)
    {
        var all = new List<List<GamePoint>>();

        for (int r = 0; r <= Rows; r++)
            for (int c = 0; c <= Cols; c++)
                if (Grid[r, c]?.PlayerId == playerId)
                {
                    CheckAndAdd(r, c, playerId,  1,  0, all);
                    CheckAndAdd(r, c, playerId,  0,  1, all);
                    CheckAndAdd(r, c, playerId,  1,  1, all);
                    CheckAndAdd(r, c, playerId,  1, -1, all);
                }

        var unique = new List<List<GamePoint>>();
        foreach (var seg in all)
            if (!unique.Any(u => SegEq(u, seg)))
                unique.Add(seg);
        return unique;
    }

    private void CheckAndAdd(int sr, int sc, int playerId, int dr, int dc,
        List<List<GamePoint>> result)
    {
        var pts = new List<GamePoint>();

        int r = sr, c = sc;
        while (r >= 0 && r <= Rows && c >= 0 && c <= Cols && Grid[r, c]?.PlayerId == playerId)
        { pts.Add(new GamePoint(r, c)); r += dr; c += dc; }

        r = sr - dr; c = sc - dc;
        while (r >= 0 && r <= Rows && c >= 0 && c <= Cols && Grid[r, c]?.PlayerId == playerId)
        { pts.Insert(0, new GamePoint(r, c)); r -= dr; c -= dc; }

        if (pts.Count >= 5)
            for (int i = 0; i <= pts.Count - 5; i++)
                result.Add(pts.GetRange(i, 5).Select(p => new GamePoint(p.Row, p.Col)).ToList());
    }

    private bool SegEq(List<GamePoint> a, List<GamePoint> b)
    {
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
            if (a[i].Row != b[i].Row || a[i].Col != b[i].Col) return false;
        return true;
    }

    public bool IsPointLocked(int row, int col) =>
        _lockedPoints.ContainsKey($"{row},{col}");

    public int GetLockedPointOwner(int row, int col)
    {
        _lockedPoints.TryGetValue($"{row},{col}", out int id);
        return id;
    }

    private void DetermineWinner()
    {
        if (Player1.Score > Player2.Score)      Winner = Player1;
        else if (Player2.Score > Player1.Score) Winner = Player2;
        else                                    Winner = null;
    }

    public void Reset()
    {
        for (int i = 0; i <= Rows; i++)
            for (int j = 0; j <= Cols; j++)
                Grid[i, j] = new GamePoint(i, j);

        Player1.ResetScore();
        Player2.ResetScore();
        CurrentPlayer = Player1;
        IsGameOver    = false;
        Winner        = null;
        MovesCount    = 0;
        CompletedLines.Clear();
        _lockedPoints.Clear();
        Canon1.Reset(Rows, Cols);
        Canon2.Reset(Rows, Cols);
        Console.WriteLine("Partie reinitialisee");
    }
}

// ── ShotResult ───────────────────────────────────────────────────────────────

public class ShotResult
{
    public int  ShooterId      { get; set; }
    /// <summary>Ligne du canon = ROW du point d'impact.</summary>
    public int  CanonRow       { get; set; }
    public int  Power          { get; set; }
    public int  HitRow         { get; set; }
    public int  HitCol         { get; set; }
    public int? HitPlayerId    { get; set; }
    public bool PointDestroyed { get; set; }
}

// ── Line ─────────────────────────────────────────────────────────────────────

public class Line
{
    public List<GamePoint> Points   { get; set; } = new();
    public int             PlayerId { get; set; }
    public bool            IsActive { get; set; }

    public bool IsSameLine(List<GamePoint> other)
    {
        if (Points.Count != other.Count) return false;

        bool fwd = true;
        for (int i = 0; i < Points.Count; i++)
            if (Points[i].Row != other[i].Row || Points[i].Col != other[i].Col)
            { fwd = false; break; }
        if (fwd) return true;

        bool rev = true;
        for (int i = 0; i < Points.Count; i++)
            if (Points[i].Row != other[other.Count - 1 - i].Row ||
                Points[i].Col != other[other.Count - 1 - i].Col)
            { rev = false; break; }
        return rev;
    }
}