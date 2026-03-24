-- Table pour l'historique des configurations
CREATE TABLE IF NOT EXISTS configuration_history (
    id SERIAL PRIMARY KEY,
    rows INTEGER NOT NULL,
    cols INTEGER NOT NULL,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Table pour l'historique des parties (plus tard)
CREATE TABLE IF NOT EXISTS game_history (
    id SERIAL PRIMARY KEY,
    config_id INTEGER REFERENCES configuration_history(id),
    winner TEXT,
    played_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);



-- Ajouter la colonne player_choice si elle n'existe pas
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 
        FROM information_schema.columns 
        WHERE table_name = 'configuration_history' 
        AND column_name = 'player_choice'
    ) THEN
        ALTER TABLE configuration_history 
        ADD COLUMN player_choice INTEGER DEFAULT 1;
    END IF;
END $$;

-- Vérifier la structure de la table
SELECT column_name, data_type, is_nullable 
FROM information_schema.columns 
WHERE table_name = 'configuration_history';




-- Supprimer les tables existantes
DROP TABLE IF EXISTS game_history CASCADE;
DROP TABLE IF EXISTS configuration_history CASCADE;

-- Table pour l'historique des configurations
CREATE TABLE configuration_history (
    id SERIAL PRIMARY KEY,
    rows INTEGER NOT NULL,
    cols INTEGER NOT NULL,
    player_choice INTEGER DEFAULT 1,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Table pour l'historique des parties
CREATE TABLE game_history (
    id SERIAL PRIMARY KEY,
    config_id INTEGER REFERENCES configuration_history(id),
    winner TEXT,
    player1_score INTEGER DEFAULT 0,
    player2_score INTEGER DEFAULT 0,
    moves_count INTEGER DEFAULT 0,
    played_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Table pour les détails des coups (optionnel, pour analyse)
CREATE TABLE game_moves (
    id SERIAL PRIMARY KEY,
    game_id INTEGER REFERENCES game_history(id),
    move_number INTEGER,
    player INTEGER,
    row INTEGER,
    col INTEGER,
    played_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Fonction pour enregistrer une partie
CREATE OR REPLACE FUNCTION save_game(
    p_config_id INTEGER,
    p_winner TEXT,
    p_player1_score INTEGER,
    p_player2_score INTEGER,
    p_moves_count INTEGER
) RETURNS INTEGER AS $$
DECLARE
    v_game_id INTEGER;
BEGIN
    INSERT INTO game_history (config_id, winner, player1_score, player2_score, moves_count)
    VALUES (p_config_id, p_winner, p_player1_score, p_player2_score, p_moves_count)
    RETURNING id INTO v_game_id;
    
    RETURN v_game_id;
END;
$$ LANGUAGE plpgsql;

-- Fonction pour enregistrer un coup
CREATE OR REPLACE FUNCTION save_move(
    p_game_id INTEGER,
    p_move_number INTEGER,
    p_player INTEGER,
    p_row INTEGER,
    p_col INTEGER
) RETURNS VOID AS $$
BEGIN
    INSERT INTO game_moves (game_id, move_number, player, row, col)
    VALUES (p_game_id, p_move_number, p_player, p_row, p_col);
END;
$$ LANGUAGE plpgsql;