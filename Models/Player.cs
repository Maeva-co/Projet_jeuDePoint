using System.Drawing;

namespace JeuDePoints.Models;

public class Player
{
    public int Id { get; set; }
    public string Name { get; set; }
    public Color Color { get; set; }
    public int Score { get; set; }
    
    public Player(int id, string name, Color color)
    {
        Id = id;
        Name = name;
        Color = color;
        Score = 0;
    }
    
    public void AddScore(int points)
    {
        Score += points;
    }
    
    public void ResetScore()
    {
        Score = 0;
    }
}