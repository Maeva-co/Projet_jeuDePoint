using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using JeuDePoints.Models;
using JeuDePoints.Controls;
using JeuDePoints.Database;

namespace JeuDePoints;

public partial class FormJeu : Form
{
    private Configuration _config;
    private GameState? _gameState;
    private GameBoardControl? _boardControl;
    private Label? _scorePlayer1Label;
    private Label? _scorePlayer2Label;
    private Label? _turnLabel;
    private DatabaseContext? _dbContext;
    private int _configId;
    private int _currentGameId = -1;
    private int _moveNumber = 0;

    // ─── Constructeurs ────────────────────────────────────────────────────────

    public FormJeu(Configuration config, DatabaseContext dbContext, int configId)
    {
        _config = config;
        _dbContext = dbContext;
        _configId = configId;
        InitializeComponent();
        InitializeGame();
        this.FormClosed += FormJeu_FormClosed;
    }

    public FormJeu(Configuration config, DatabaseContext dbContext, int configId, SavedGame savedGame)
    {
        _config = config;
        _dbContext = dbContext;
        _configId = configId;
        InitializeComponent();
        LoadSavedGame(savedGame);
        this.FormClosed += FormJeu_FormClosed;
    }

    private void FormJeu_FormClosed(object? sender, FormClosedEventArgs e)
    {
        Application.Exit();
    }

    // ─── Nouvelle partie ──────────────────────────────────────────────────────

    private void InitializeGame()
    {
        _gameState = new GameState(_config.Rows, _config.Cols);
        _boardControl?.UpdateGameState(_gameState);

        if (_dbContext != null)
        {
            _currentGameId = _dbContext.SaveGameStart(_configId);
            Console.WriteLine($"=== NOUVELLE PARTIE === GameID: {_currentGameId}");
        }

        _moveNumber = 0;
        UpdateUI();
    }

    // ─── Chargement partie ────────────────────────────────────────────────────

    private void LoadSavedGame(SavedGame savedGame)
    {
        _gameState = new GameState(_config.Rows, _config.Cols);
        _currentGameId = savedGame.GameId;
        _moveNumber = 0;

        Console.WriteLine($"=== CHARGEMENT PARTIE ID={savedGame.GameId} ===");

        // Rejouer tous les mouvements en silence
        foreach (var move in savedGame.Moves)
        {
            if (move.MoveType == "shot")
            {
                // Rejouer le tir : positionner le canon sur la bonne ligne puis tirer
                Canon canon = move.Player == 1 ? _gameState.Canon1 : _gameState.Canon2;
                canon.CurrentRow = move.Row; // TargetRow sauvegarde = ligne du canon
                _gameState.Shoot(move.Power);
            }
            else
            {
                _gameState.PlacePoint(move.Row, move.Col, out _);
            }
            _moveNumber = move.MoveNumber;
        }

        Console.WriteLine($"Etat reconstitue: J1={_gameState.Player1.Score} J2={_gameState.Player2.Score}");

        _boardControl?.UpdateGameState(_gameState);
        UpdateUI();

        MessageBox.Show(
            $"Partie chargee !\n\n" +
            $"Grille : {_config.Rows} x {_config.Cols}\n" +
            $"Mouvements rejoues : {savedGame.Moves.Count}\n" +
            $"Score J1 : {_gameState.Player1.Score}  |  Score J2 : {_gameState.Player2.Score}\n\n" +
            $"Au tour de Joueur {_gameState.CurrentPlayer.Id}.",
            "Partie chargee", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    // ─── Initialisation UI ────────────────────────────────────────────────────

    private void InitializeComponent()
    {
        this.Text = "Jeu de Points - Partie";
        this.WindowState = FormWindowState.Maximized;
        this.BackColor = Color.FromArgb(18, 18, 22);

        // ── Barre du haut ────────────────────────────────────────────────────
        var topPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 60,
            BackColor = Color.FromArgb(28, 28, 32)
        };

        _turnLabel = new Label
        {
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            ForeColor = Color.White,
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Fill
        };

        var btnBack = new Button
        {
            Text = "← QUITTER",
            Size = new Size(100, 40),
            Location = new Point(20, 10),
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            BackColor = Color.FromArgb(80, 80, 90),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        btnBack.FlatAppearance.BorderSize = 0;
        btnBack.Click += BtnBack_Click;

        topPanel.Controls.Add(_turnLabel);
        topPanel.Controls.Add(btnBack);

        // ── Aide canon (sous la barre du haut) ───────────────────────────────
        var helpPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 28,
            BackColor = Color.FromArgb(22, 22, 28)
        };
        var helpLabel = new Label
        {
            Text = "Canon : ↑↓ pour viser la ligne  |  CTRL+1..9 pour tirer (puissance = colonne touchee)",
            Font = new Font("Segoe UI", 8, FontStyle.Italic),
            ForeColor = Color.FromArgb(160, 160, 170),
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Fill
        };
        helpPanel.Controls.Add(helpLabel);

        // ── Barre du bas (scores) ─────────────────────────────────────────────
        var bottomPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 70,
            BackColor = Color.FromArgb(28, 28, 32)
        };

        _scorePlayer1Label = new Label
        {
            Text = "⚫ JOUEUR 1\nScore: 0",
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.FromArgb(40, 40, 45),
            TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(200, 60),
            Location = new Point(20, 5),
            FlatStyle = FlatStyle.Flat
        };

        _scorePlayer2Label = new Label
        {
            Text = "⚪ JOUEUR 2\nScore: 0",
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            ForeColor = Color.FromArgb(220, 220, 220),
            BackColor = Color.FromArgb(40, 40, 45),
            TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(200, 60),
            Location = new Point(this.Width - 220, 5),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
            FlatStyle = FlatStyle.Flat
        };

        bottomPanel.Controls.Add(_scorePlayer1Label);
        bottomPanel.Controls.Add(_scorePlayer2Label);

        // ── Plateau ───────────────────────────────────────────────────────────
        var boardPanel = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.FromArgb(18, 18, 22)
        };

        _boardControl = new GameBoardControl(_config.Rows, _config.Cols)
        {
            Dock = DockStyle.None,
            Location = new Point(0, 0)
        };

        // ── Cablage des evenements ────────────────────────────────────────────
        _boardControl.PointClicked      += OnPointClicked;
        _boardControl.CanonMoveRequested += OnCanonMoveRequested;
        _boardControl.ShotRequested      += OnShotRequested;

        boardPanel.Controls.Add(_boardControl);

        this.Controls.Add(boardPanel);
        this.Controls.Add(bottomPanel);
        this.Controls.Add(helpPanel);
        this.Controls.Add(topPanel);

        this.Shown  += (s, e) => { CenterBoard(); _boardControl?.Focus(); };
        this.Resize += (s, e) =>
        {
            CenterBoard();
            if (_scorePlayer2Label != null)
                _scorePlayer2Label.Location = new Point(this.Width - 220, 5);
        };
    }

    // ─── Evenements de jeu ────────────────────────────────────────────────────

    /// <summary>Clic sur la grille = placement de point.</summary>
    private void OnPointClicked(object? sender, GameBoardControl.PointEventArgs e)
    {
        if (_gameState == null || _gameState.IsGameOver) return;

        int playerId = _gameState.CurrentPlayer.Id;
        Console.WriteLine($"\n=== PLACEMENT: J{playerId} -> ({e.Row},{e.Col}) ===");

        if (_gameState.PlacePoint(e.Row, e.Col, out var newLines))
        {
            _moveNumber++;

            if (_currentGameId > 0 && _dbContext != null)
            {
                _dbContext.SaveMove(_currentGameId, _moveNumber, playerId,
                    e.Row, e.Col, newLines.Count);

                foreach (var line in newLines)
                {
                    string pts = string.Join(";", line.Points.Select(p => $"{p.Row},{p.Col}"));
                    _dbContext.SaveLine(_currentGameId, playerId, pts);
                }

                _dbContext.UpdateGameStats(_currentGameId, _gameState);
            }

            _boardControl?.UpdateGameState(_gameState);
            UpdateUI();

            if (newLines.Count > 0)
            {
                string name = playerId == 1 ? "Joueur 1" : "Joueur 2";
                _turnLabel!.Text = $"✨ {name} a marque {newLines.Count} point(s) ! ✨";
                var t = new System.Windows.Forms.Timer { Interval = 1500 };
                t.Tick += (s, ev) => { UpdateUI(); t.Stop(); };
                t.Start();
            }

            if (_gameState.IsGameOver) EndGame();
        }
    }

    /// <summary>Fleche haut/bas = deplacer le canon du joueur courant.</summary>
    private void OnCanonMoveRequested(object? sender, GameBoardControl.CanonMoveEventArgs e)
    {
        if (_gameState == null || _gameState.IsGameOver) return;
        _gameState.MoveCurrentCanon(e.Direction);
        _boardControl?.UpdateGameState(_gameState);
        // Pas de changement de tour : juste une mise a jour visuelle
    }

    /// <summary>CTRL+chiffre = tir du canon du joueur courant.</summary>
    private void OnShotRequested(object? sender, GameBoardControl.ShotRequestEventArgs e)
    {
        if (_gameState == null || _gameState.IsGameOver) return;

        int playerId = _gameState.CurrentPlayer.Id;
        Canon canon = playerId == 1 ? _gameState.Canon1 : _gameState.Canon2;

        Console.WriteLine($"\n=== TIR: J{playerId} ligne={canon.CurrentRow} puissance={e.Power} ===");

        // Executer le tir dans le modele
        ShotResult result = _gameState.Shoot(e.Power);

        _moveNumber++;

        // Sauvegarde en base
        if (_currentGameId > 0 && _dbContext != null)
        {
            _dbContext.SaveShot(_currentGameId, _moveNumber, result);
            _dbContext.UpdateGameStats(_currentGameId, _gameState);
        }

        // Lancer l'animation AVANT de mettre a jour l'etat (pour que la balle soit visible)
        _boardControl?.ShowShot(result);

        // Mettre a jour apres un delai correspondant a la duree de l'animation
        int animDuration = 20 * 80 + 200; // SHOT_ANIM_STEPS * INTERVAL + marge
        var t = new System.Windows.Forms.Timer { Interval = animDuration };
        t.Tick += (s, ev) =>
        {
            _boardControl?.UpdateGameState(_gameState);
            UpdateUI();

            string who = playerId == 1 ? "Joueur 1" : "Joueur 2";
            if (result.PointDestroyed)
            {
                _turnLabel!.Text = $"💥 {who} a detruit un point adverse !";
                var t2 = new System.Windows.Forms.Timer { Interval = 1500 };
                t2.Tick += (s2, ev2) => { UpdateUI(); t2.Stop(); };
                t2.Start();
            }

            if (_gameState.IsGameOver) EndGame();
            t.Stop();
        };
        t.Start();
    }

    // ─── UI ───────────────────────────────────────────────────────────────────

    private void UpdateUI()
    {
        if (_gameState == null) return;

        string sym  = _gameState.CurrentPlayer.Id == 1 ? "⚫" : "⚪";
        string name = _gameState.CurrentPlayer.Id == 1 ? "Joueur 1" : "Joueur 2";
        _turnLabel!.Text = $"{sym} Tour de {name}";
        _turnLabel.ForeColor = _gameState.CurrentPlayer.Id == 1
            ? Color.White : Color.FromArgb(200, 200, 210);

        _scorePlayer1Label!.Text = $"⚫ JOUEUR 1\nScore: {_gameState.Player1.Score}";
        _scorePlayer2Label!.Text = $"⚪ JOUEUR 2\nScore: {_gameState.Player2.Score}";
    }

    private void EndGame()
    {
        if (_gameState == null) return;

        if (_currentGameId > 0 && _dbContext != null)
            _dbContext.UpdateGameStats(_currentGameId, _gameState);

        string msg = _gameState.Winner != null
            ? $"Victoire !\n\n{_gameState.Winner.Name} gagne !\n\n" +
              $"Score final :\nJoueur 1 : {_gameState.Player1.Score}\n" +
              $"Joueur 2 : {_gameState.Player2.Score}"
            : $"Match nul !\n\nScore : {_gameState.Player1.Score} - {_gameState.Player2.Score}";

        var res = MessageBox.Show(msg + "\n\nRejouer ?", "Fin de partie",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        if (res == DialogResult.Yes)
        {
            _gameState.Reset();
            _moveNumber = 0;
            if (_dbContext != null)
                _currentGameId = _dbContext.SaveGameStart(_configId);
            _boardControl?.UpdateGameState(_gameState);
            UpdateUI();
        }
        else
        {
            new FormMain().Show();
            this.Close();
        }
    }

    private void BtnBack_Click(object? sender, EventArgs e)
    {
        if (MessageBox.Show(
            "Quitter la partie ?\n\nVos progres sont automatiquement sauvegardes.",
            "Quitter", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            new FormMain().Show();
            this.Close();
        }
    }

    private void CenterBoard()
    {
        if (_boardControl == null) return;
        var panel = this.Controls[0] as Panel;
        if (panel != null)
        {
            _boardControl.Location = new Point(
                Math.Max(0, (panel.Width  - _boardControl.Width)  / 2),
                Math.Max(0, (panel.Height - _boardControl.Height) / 2));
        }
    }
}