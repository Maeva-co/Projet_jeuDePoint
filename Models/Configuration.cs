namespace JeuDePoints.Models;

public class Configuration
{
    public int Id { get; set; }
    public int Rows { get; set; } = 10;  // par défaut
    public int Cols { get; set; } = 10;  // par défaut
    public int PlayerChoice { get; set; } = 1; // 1 = Joueur 1, 2 = Joueur 2
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}