using System;
using System.Collections.Generic;
using Npgsql;
using JeuDePoints.Models;

namespace JeuDePoints.Database;

public class DatabaseContext
{
    private readonly string _connectionString;

    public DatabaseContext(string connectionString)
    {
        _connectionString = connectionString;
        Console.WriteLine($"Tentative de connexion a PostgreSQL...");
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        try
        {
            using var conn = new NpgsqlConnection(_connectionString);
            conn.Open();
            Console.WriteLine($"Connexion PostgreSQL etablie!");

            var createTablesSql = @"
                CREATE TABLE IF NOT EXISTS configuration_history (
                    id SERIAL PRIMARY KEY,
                    rows INTEGER NOT NULL,
                    cols INTEGER NOT NULL,
                    player_choice INTEGER DEFAULT 1,
                    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
                );

                CREATE TABLE IF NOT EXISTS game_history (
                    id SERIAL PRIMARY KEY,
                    config_id INTEGER REFERENCES configuration_history(id),
                    winner TEXT,
                    player1_score INTEGER DEFAULT 0,
                    player2_score INTEGER DEFAULT 0,
                    moves_count INTEGER DEFAULT 0,
                    played_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
                );

                -- Mouvements : type 'place' ou 'shot'
                CREATE TABLE IF NOT EXISTS game_moves (
                    id SERIAL PRIMARY KEY,
                    game_id INTEGER REFERENCES game_history(id),
                    move_number INTEGER,
                    player INTEGER,
                    move_type VARCHAR(10) DEFAULT 'place',  -- 'place' | 'shot'
                    row INTEGER,
                    col INTEGER,
                    scored_points INTEGER DEFAULT 0,
                    played_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
                );

                CREATE TABLE IF NOT EXISTS game_lines (
                    id SERIAL PRIMARY KEY,
                    game_id INTEGER REFERENCES game_history(id),
                    player INTEGER,
                    line_points TEXT,
                    scored_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
                );

                -- Tirs au canon
                CREATE TABLE IF NOT EXISTS game_shots (
                    id SERIAL PRIMARY KEY,
                    game_id INTEGER REFERENCES game_history(id),
                    move_number INTEGER,
                    shooter_player INTEGER,           -- joueur qui a tire (1 ou 2)
                    power INTEGER,                    -- puissance 1-9
                    target_row INTEGER,               -- ligne visee calculee
                    hit_row INTEGER DEFAULT -1,       -- ligne touchee (-1 si raté)
                    hit_col INTEGER DEFAULT -1,       -- colonne touchee (-1 si raté)
                    point_destroyed BOOLEAN DEFAULT FALSE,  -- un point a ete detruit ?
                    shot_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
                );
            ";

            using var createCmd = new NpgsqlCommand(createTablesSql, conn);
            createCmd.ExecuteNonQuery();
            Console.WriteLine($"Tables verifiees/creees");

            // Migrations pour les colonnes ajoutees apres coup
            var migrationSql = @"
                DO $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1 FROM information_schema.columns
                        WHERE table_name = 'game_moves' AND column_name = 'scored_points'
                    ) THEN
                        ALTER TABLE game_moves ADD COLUMN scored_points INTEGER DEFAULT 0;
                    END IF;

                    IF NOT EXISTS (
                        SELECT 1 FROM information_schema.columns
                        WHERE table_name = 'game_moves' AND column_name = 'move_type'
                    ) THEN
                        ALTER TABLE game_moves ADD COLUMN move_type VARCHAR(10) DEFAULT 'place';
                    END IF;
                END
                $$;
            ";
            using var migCmd = new NpgsqlCommand(migrationSql, conn);
            migCmd.ExecuteNonQuery();
            Console.WriteLine($"Migrations OK");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"ERREUR PostgreSQL: {ex.Message}");
        }
    }

    // ─── Configuration ──────────────────────────────────────────────────────────

    public void SaveConfiguration(Configuration config)
    {
        try
        {
            using var conn = new NpgsqlConnection(_connectionString);
            conn.Open();
            var sql = @"
                INSERT INTO configuration_history (rows, cols, player_choice, created_at)
                VALUES (@rows, @cols, @player_choice, @created_at)
                RETURNING id;";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@rows", config.Rows);
            cmd.Parameters.AddWithValue("@cols", config.Cols);
            cmd.Parameters.AddWithValue("@player_choice", config.PlayerChoice);
            cmd.Parameters.AddWithValue("@created_at", config.CreatedAt);
            config.Id = Convert.ToInt32(cmd.ExecuteScalar());
            Console.WriteLine($"Configuration sauvegardee ID={config.Id}");
        }
        catch (Exception ex) { Console.WriteLine($"Erreur config: {ex.Message}"); }
    }

    // ─── Debut de partie ────────────────────────────────────────────────────────

    public int SaveGameStart(int configId)
    {
        try
        {
            using var conn = new NpgsqlConnection(_connectionString);
            conn.Open();
            var sql = @"
                INSERT INTO game_history (config_id, played_at)
                VALUES (@config_id, @played_at)
                RETURNING id;";
            using var cmd = new NpgsqlCommand(sql, conn);
            if (configId > 0)
                cmd.Parameters.AddWithValue("@config_id", configId);
            else
                cmd.Parameters.AddWithValue("@config_id", DBNull.Value);
            cmd.Parameters.AddWithValue("@played_at", DateTime.Now);
            int gameId = Convert.ToInt32(cmd.ExecuteScalar());
            Console.WriteLine($"Partie demarree ID={gameId}");
            return gameId;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erreur debut partie: {ex.Message}");
            return -1;
        }
    }

    // ─── Mouvement placement ────────────────────────────────────────────────────

    public void SaveMove(int gameId, int moveNumber, int player, int row, int col, int scoredPoints)
    {
        try
        {
            using var conn = new NpgsqlConnection(_connectionString);
            conn.Open();
            var sql = @"
                INSERT INTO game_moves (game_id, move_number, player, move_type, row, col, scored_points, played_at)
                VALUES (@game_id, @move_number, @player, 'place', @row, @col, @scored_points, @played_at);";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@game_id", gameId);
            cmd.Parameters.AddWithValue("@move_number", moveNumber);
            cmd.Parameters.AddWithValue("@player", player);
            cmd.Parameters.AddWithValue("@row", row);
            cmd.Parameters.AddWithValue("@col", col);
            cmd.Parameters.AddWithValue("@scored_points", scoredPoints);
            cmd.Parameters.AddWithValue("@played_at", DateTime.Now);
            cmd.ExecuteNonQuery();
            Console.WriteLine($"Placement sauvegarde: GameID={gameId}, J{player} ({row},{col})");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"ERREUR sauvegarde mouvement: {ex.Message}");
            Console.WriteLine($"Stack: {ex.StackTrace}");
        }
    }

    // ─── Mouvement tir ──────────────────────────────────────────────────────────

    public void SaveShot(int gameId, int moveNumber, ShotResult shot)
    {
        try
        {
            using var conn = new NpgsqlConnection(_connectionString);
            conn.Open();

            // 1. Enregistrer dans game_moves avec type='shot'
            var sqlMove = @"
                INSERT INTO game_moves (game_id, move_number, player, move_type, row, col, scored_points, played_at)
                VALUES (@game_id, @move_number, @player, 'shot', @row, @col, 0, @played_at);";
            using (var cmd = new NpgsqlCommand(sqlMove, conn))
            {
                cmd.Parameters.AddWithValue("@game_id", gameId);
                cmd.Parameters.AddWithValue("@move_number", moveNumber);
                cmd.Parameters.AddWithValue("@player", shot.ShooterId);
                // row/col = position ciblee
                cmd.Parameters.AddWithValue("@row", shot.CanonRow);
                cmd.Parameters.AddWithValue("@col", shot.PointDestroyed ? shot.HitCol : -1);
                cmd.Parameters.AddWithValue("@played_at", DateTime.Now);
                cmd.ExecuteNonQuery();
            }

            // 2. Enregistrer le detail dans game_shots
            var sqlShot = @"
                INSERT INTO game_shots
                    (game_id, move_number, shooter_player, power, target_row, hit_row, hit_col, point_destroyed, shot_at)
                VALUES
                    (@game_id, @move_number, @shooter, @power, @target_row, @hit_row, @hit_col, @destroyed, @shot_at);";
            using (var cmd = new NpgsqlCommand(sqlShot, conn))
            {
                cmd.Parameters.AddWithValue("@game_id", gameId);
                cmd.Parameters.AddWithValue("@move_number", moveNumber);
                cmd.Parameters.AddWithValue("@shooter", shot.ShooterId);
                cmd.Parameters.AddWithValue("@power", shot.Power);
                cmd.Parameters.AddWithValue("@target_row", shot.CanonRow);
                cmd.Parameters.AddWithValue("@hit_row", shot.HitRow);
                cmd.Parameters.AddWithValue("@hit_col", shot.HitCol);
                cmd.Parameters.AddWithValue("@destroyed", shot.PointDestroyed);
                cmd.Parameters.AddWithValue("@shot_at", DateTime.Now);
                cmd.ExecuteNonQuery();
            }

            string result = shot.PointDestroyed
                ? $"TOUCHE en ({shot.HitRow},{shot.HitCol})"
                : "rate";
            Console.WriteLine($"Tir sauvegarde: J{shot.ShooterId} puissance {shot.Power} => {result}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"ERREUR sauvegarde tir: {ex.Message}");
        }
    }

    // ─── Ligne ──────────────────────────────────────────────────────────────────

    public void SaveLine(int gameId, int player, string linePoints)
    {
        try
        {
            using var conn = new NpgsqlConnection(_connectionString);
            conn.Open();
            var sql = @"
                INSERT INTO game_lines (game_id, player, line_points, scored_at)
                VALUES (@game_id, @player, @line_points, @scored_at);";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@game_id", gameId);
            cmd.Parameters.AddWithValue("@player", player);
            cmd.Parameters.AddWithValue("@line_points", linePoints);
            cmd.Parameters.AddWithValue("@scored_at", DateTime.Now);
            cmd.ExecuteNonQuery();
            Console.WriteLine($"Ligne sauvegardee: J{player} [{linePoints}]");
        }
        catch (Exception ex) { Console.WriteLine($"ERREUR ligne: {ex.Message}"); }
    }

    // ─── Stats temps reel ───────────────────────────────────────────────────────

    public void UpdateGameStats(int gameId, GameState gameState)
    {
        try
        {
            using var conn = new NpgsqlConnection(_connectionString);
            conn.Open();
            var sql = @"
                UPDATE game_history
                SET winner = @winner,
                    player1_score = @p1,
                    player2_score = @p2,
                    moves_count = @moves
                WHERE id = @game_id;";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@game_id", gameId);
            cmd.Parameters.AddWithValue("@winner", (object?)gameState.Winner?.Name ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@p1", gameState.Player1.Score);
            cmd.Parameters.AddWithValue("@p2", gameState.Player2.Score);
            cmd.Parameters.AddWithValue("@moves", gameState.MovesCount);
            cmd.ExecuteNonQuery();
        }
        catch (Exception ex) { Console.WriteLine($"Erreur stats: {ex.Message}"); }
    }

    // ─── Charger derniere partie ────────────────────────────────────────────────

    public SavedGame? LoadLastGame()
    {
        try
        {
            using var conn = new NpgsqlConnection(_connectionString);
            conn.Open();

            var sqlGame = @"
                SELECT gh.id, gh.player1_score, gh.player2_score, gh.moves_count, gh.winner,
                       COALESCE(ch.rows, 10) as rows, COALESCE(ch.cols, 10) as cols
                FROM game_history gh
                LEFT JOIN configuration_history ch ON gh.config_id = ch.id
                WHERE EXISTS (SELECT 1 FROM game_moves gm WHERE gm.game_id = gh.id)
                ORDER BY gh.played_at DESC
                LIMIT 1;";

            int gameId = -1, rows = 10, cols = 10, p1Score = 0, p2Score = 0;
            bool isFinished = false;

            using (var cmd = new NpgsqlCommand(sqlGame, conn))
            using (var reader = cmd.ExecuteReader())
            {
                if (!reader.Read()) { Console.WriteLine("Aucune partie sauvegardee."); return null; }
                gameId = reader.GetInt32(0);
                p1Score = reader.GetInt32(1);
                p2Score = reader.GetInt32(2);
                isFinished = !reader.IsDBNull(4) && reader.GetString(4) != "";
                rows = reader.GetInt32(5);
                cols = reader.GetInt32(6);
            }

            Console.WriteLine($"Chargement partie ID={gameId} ({rows}x{cols})");

            // Charger tous les mouvements (placement ET tirs)
            var moves = new List<SavedMove>();
            var sqlMoves = @"
                SELECT gm.move_number, gm.player, gm.move_type, gm.row, gm.col,
                       gs.power, gs.target_row, gs.hit_row, gs.hit_col, gs.point_destroyed
                FROM game_moves gm
                LEFT JOIN game_shots gs ON gs.game_id = gm.game_id AND gs.move_number = gm.move_number
                WHERE gm.game_id = @game_id
                ORDER BY gm.move_number ASC;";

            using (var cmd = new NpgsqlCommand(sqlMoves, conn))
            {
                cmd.Parameters.AddWithValue("@game_id", gameId);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    string moveType = reader.IsDBNull(2) ? "place" : reader.GetString(2);
                    moves.Add(new SavedMove
                    {
                        MoveNumber = reader.GetInt32(0),
                        Player = reader.GetInt32(1),
                        MoveType = moveType,
                        Row = reader.IsDBNull(3) ? -1 : reader.GetInt32(3),
                        Col = reader.IsDBNull(4) ? -1 : reader.GetInt32(4),
                        // Donnees tir (null si placement)
                        Power = !reader.IsDBNull(5) ? reader.GetInt32(5) : 0,
                        TargetRow = !reader.IsDBNull(6) ? reader.GetInt32(6) : -1,
                        HitRow = !reader.IsDBNull(7) ? reader.GetInt32(7) : -1,
                        HitCol = !reader.IsDBNull(8) ? reader.GetInt32(8) : -1,
                        PointDestroyed = !reader.IsDBNull(9) && reader.GetBoolean(9)
                    });
                }
            }

            Console.WriteLine($"{moves.Count} mouvement(s) charge(s)");
            return new SavedGame
            {
                GameId = gameId,
                Rows = rows,
                Cols = cols,
                Player1Score = p1Score,
                Player2Score = p2Score,
                IsFinished = isFinished,
                Moves = moves
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erreur chargement: {ex.Message}");
            return null;
        }
    }
}

// ─── Modeles de sauvegarde ──────────────────────────────────────────────────

public class SavedGame
{
    public int GameId { get; set; }
    public int Rows { get; set; }
    public int Cols { get; set; }
    public int Player1Score { get; set; }
    public int Player2Score { get; set; }
    public bool IsFinished { get; set; }
    public List<SavedMove> Moves { get; set; } = new();
}

public class SavedMove
{
    public int MoveNumber { get; set; }
    public int Player { get; set; }
    public string MoveType { get; set; } = "place"; // "place" | "shot"
    public int Row { get; set; }
    public int Col { get; set; }
    // Specifique aux tirs
    public int Power { get; set; }
    public int TargetRow { get; set; }
    public int HitRow { get; set; }
    public int HitCol { get; set; }
    public bool PointDestroyed { get; set; }
}