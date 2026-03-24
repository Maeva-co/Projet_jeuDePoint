using System;
using System.Drawing;
using System.Windows.Forms;
using JeuDePoints.Models;
using JeuDePoints.Database;

namespace JeuDePoints;

public partial class FormMain : Form
{
    private DatabaseContext? _dbContext;
    private Configuration _currentConfig;
    private int _currentConfigId;

    public FormMain()
    {
        Console.WriteLine("FormMain - Debut du constructeur");
        InitializeComponent();

        var connString = "Host=localhost;Username=postgres;Password=1401;Database=jeudepoints";
        _dbContext = new DatabaseContext(connString);
        _currentConfig = new Configuration();
        _currentConfigId = 0;

        Console.WriteLine("FormMain - Fin du constructeur");
    }

    private void InitializeComponent()
    {
        this.Text = "Jeu de Points";
        this.Size = new Size(1000, 700);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = Color.FromArgb(18, 18, 22);
        this.FormBorderStyle = FormBorderStyle.FixedSingle;
        this.MaximizeBox = false;

        var mainPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(18, 18, 22)
        };

        var titleLabel = new Label
        {
            Text = "⚫ JEU DE POINTS ⚪",
            Font = new Font("Segoe UI", 32, FontStyle.Bold),
            ForeColor = Color.FromArgb(220, 220, 220),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(600, 80),
            Location = new Point((this.Width - 600) / 2, 60)
        };

        var buttonPanel = new Panel
        {
            Size = new Size(400, 420),
            BackColor = Color.FromArgb(30, 30, 35),
            Location = new Point((this.Width - 400) / 2, 180)
        };

        // Bouton COMMENCER
        var btnStart = new Button
        {
            Text = "▶  COMMENCER",
            Size = new Size(280, 65),
            Location = new Point(60, 30),
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            BackColor = Color.FromArgb(0, 120, 215),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        btnStart.FlatAppearance.BorderSize = 0;
        btnStart.FlatAppearance.MouseOverBackColor = Color.FromArgb(0, 100, 180);
        btnStart.Click += BtnStart_Click;

        // Bouton CHARGER PARTIE
        var btnLoad = new Button
        {
            Text = "📂  CHARGER PARTIE",
            Size = new Size(280, 65),
            Location = new Point(60, 110),
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            BackColor = Color.FromArgb(0, 160, 100),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        btnLoad.FlatAppearance.BorderSize = 0;
        btnLoad.FlatAppearance.MouseOverBackColor = Color.FromArgb(0, 130, 80);
        btnLoad.Click += BtnLoad_Click;

        // Bouton PARAMETRES
        var btnParams = new Button
        {
            Text = "⚙  PARAMÈTRES",
            Size = new Size(280, 65),
            Location = new Point(60, 190),
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            BackColor = Color.FromArgb(60, 60, 70),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        btnParams.FlatAppearance.BorderSize = 0;
        btnParams.Click += BtnParams_Click;

        // Bouton QUITTER
        var btnQuit = new Button
        {
            Text = "✖  QUITTER",
            Size = new Size(280, 65),
            Location = new Point(60, 270),
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            BackColor = Color.FromArgb(200, 60, 60),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        btnQuit.FlatAppearance.BorderSize = 0;
        btnQuit.Click += (s, e) => Application.Exit();

        buttonPanel.Controls.AddRange(new Control[] { btnStart, btnLoad, btnParams, btnQuit });

        mainPanel.Controls.Add(titleLabel);
        mainPanel.Controls.Add(buttonPanel);

        this.Controls.Add(mainPanel);

        this.Resize += (s, e) =>
        {
            titleLabel.Location = new Point((this.Width - 600) / 2, 60);
            buttonPanel.Location = new Point((this.Width - 400) / 2, 180);
        };
    }

    private void BtnStart_Click(object? sender, EventArgs e)
    {
        if (_dbContext != null)
        {
            var formJeu = new FormJeu(_currentConfig, _dbContext, _currentConfigId);
            formJeu.Show();
            this.Hide();
        }
    }

    private void BtnLoad_Click(object? sender, EventArgs e)
    {
        if (_dbContext == null) return;

        var savedGame = _dbContext.LoadLastGame();

        if (savedGame == null)
        {
            MessageBox.Show(
                "Aucune partie sauvegardee trouvee.\n\nJouez d'abord une partie pour pouvoir la charger.",
                "Charger Partie",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        string status = savedGame.IsFinished ? "terminee" : "en cours";
        var confirm = MessageBox.Show(
            $"Derniere partie trouvee :\n\n" +
            $"   Grille : {savedGame.Rows} x {savedGame.Cols}\n" +
            $"   Mouvements : {savedGame.Moves.Count}\n" +
            $"   Score J1 : {savedGame.Player1Score}   |   Score J2 : {savedGame.Player2Score}\n" +
            $"   Statut : {status}\n\n" +
            $"Voulez-vous charger cette partie ?",
            "Charger Partie",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm == DialogResult.Yes)
        {
            var config = new Configuration
            {
                Rows = savedGame.Rows,
                Cols = savedGame.Cols
            };
            var formJeu = new FormJeu(config, _dbContext, 0, savedGame);
            formJeu.Show();
            this.Hide();
        }
    }

    private void BtnParams_Click(object? sender, EventArgs e)
    {
        if (_dbContext != null)
        {
            var formParams = new FormParametres(_currentConfig, _dbContext);
            if (formParams.ShowDialog() == DialogResult.OK)
            {
                _currentConfig = formParams.Configuration;
                _currentConfigId = _currentConfig.Id;
            }
        }
    }
}