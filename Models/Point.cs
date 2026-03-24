namespace JeuDePoints.Models;

public class GamePoint
{
    public int Row { get; set; }
    public int Col { get; set; }
    public int? PlayerId { get; set; }
    
    public GamePoint(int row, int col)
    {
        Row = row;
        Col = col;
        PlayerId = null;
    }
    
    public override string ToString()
    {
        return $"({Row}, {Col})";
    }
    
    public override bool Equals(object? obj)
    {
        if (obj is GamePoint other)
        {
            return Row == other.Row && Col == other.Col;
        }
        return false;
    }
    
    public override int GetHashCode()
    {
        return HashCode.Combine(Row, Col);
    }
}