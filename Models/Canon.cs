namespace JeuDePoints.Models;

/// <summary>
/// Represente le canon d'un joueur.
///
/// LOGIQUE :
///   - Fleches haut/bas  => deplace CurrentRow (la ROW que la balle touchera).
///   - CTRL+chiffre 1-9  => puissance => calcule la COL d'atterrissage.
///
///   J1 (gauche -> droite) :  puissance 1 = col 0,     puissance 9 = col Cols
///   J2 (droite -> gauche) :  puissance 1 = col Cols,  puissance 9 = col 0
///
///   Calcul (partie entiere) :
///     col_j1 = Floor( (power - 1) / 8.0 * Cols )
///     col_j2 = Cols - col_j1
///
///   La trajectoire est parabolique (arc) : la balle monte puis retombe
///   directement sur (CurrentRow, hitCol). Elle ne s'arrete PAS sur les
///   cases intermediaires — seul le point d'impact final compte.
/// </summary>
public class Canon
{
    public int PlayerId   { get; set; }
    public int Rows       { get; set; }
    public int Cols       { get; set; }

    /// <summary>Ligne courante du canon = ROW que la balle va toucher.</summary>
    public int CurrentRow { get; set; }

    public Canon(int playerId, int rows, int cols)
    {
        PlayerId   = playerId;
        Rows       = rows;
        Cols       = cols;
        CurrentRow = rows / 2;
    }

    /// <summary>
    /// Retourne la COLONNE touchee par un tir de puissance donnee.
    /// La ROW touchee est toujours CurrentRow.
    /// </summary>
    public int GetTargetCol(int power)
    {
        power = Math.Max(1, Math.Min(9, power));

        int col = (int)Math.Floor((power - 1) / 8.0 * Cols);
        col = Math.Max(0, Math.Min(Cols, col));

        if (PlayerId == 2)
            col = Cols - col;

        return col;
    }

    /// <summary>Deplace le canon : direction = -1 (haut) ou +1 (bas).</summary>
    public void Move(int direction)
    {
        CurrentRow = Math.Max(0, Math.Min(Rows, CurrentRow + direction));
    }

    public void Reset(int rows, int cols)
    {
        Rows       = rows;
        Cols       = cols;
        CurrentRow = rows / 2;
    }
}