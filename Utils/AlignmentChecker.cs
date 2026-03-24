using JeuDePoints.Models;
using System.Collections.Generic;

namespace JeuDePoints.Utils;

public static class AlignmentChecker
{
    private const int ALIGNMENT_NEEDED = 5;
    
    public static List<List<GamePoint>> CheckAllLinesForPoint(GameState gameState, int row, int col, int playerId)
    {
        var allLines = new List<List<GamePoint>>();
        
        // Vérifier les 4 directions
        CheckDirection(gameState, row, col, playerId, 1, 0, allLines); // Horizontal
        CheckDirection(gameState, row, col, playerId, 0, 1, allLines); // Vertical
        CheckDirection(gameState, row, col, playerId, 1, 1, allLines); // Diagonale \
        CheckDirection(gameState, row, col, playerId, 1, -1, allLines); // Diagonale /
        
        return allLines;
    }
    
    private static void CheckDirection(GameState gameState, int row, int col, int playerId, int deltaRow, int deltaCol, List<List<GamePoint>> allLines)
    {
        // Collecter tous les points alignés dans cette direction
        var allPoints = new List<GamePoint>();
        
        // Aller dans la direction positive
        int r = row;
        int c = col;
        while (IsValidPoint(gameState, r, c) && gameState.Grid[r, c]?.PlayerId == playerId)
        {
            allPoints.Add(new GamePoint(r, c));
            r += deltaRow;
            c += deltaCol;
        }
        
        // Aller dans la direction négative
        r = row - deltaRow;
        c = col - deltaCol;
        while (IsValidPoint(gameState, r, c) && gameState.Grid[r, c]?.PlayerId == playerId)
        {
            allPoints.Insert(0, new GamePoint(r, c));
            r -= deltaRow;
            c -= deltaCol;
        }
        
        // Si on a au moins 5 points, trouver tous les segments de 5 points consécutifs
        if (allPoints.Count >= ALIGNMENT_NEEDED)
        {
            for (int i = 0; i <= allPoints.Count - ALIGNMENT_NEEDED; i++)
            {
                var segment = new List<GamePoint>();
                for (int j = 0; j < ALIGNMENT_NEEDED; j++)
                {
                    segment.Add(allPoints[i + j]);
                }
                allLines.Add(segment);
            }
        }
    }
    
    private static bool IsValidPoint(GameState gameState, int row, int col)
    {
        return row >= 0 && row <= gameState.Rows && col >= 0 && col <= gameState.Cols;
    }
}