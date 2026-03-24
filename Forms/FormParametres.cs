using System;
using System.Drawing;
using System.Windows.Forms;
using JeuDePoints.Models;
using JeuDePoints.Database;

namespace JeuDePoints;

public partial class FormParametres : Form
{
    public Configuration Configuration { get; private set; }
    private DatabaseContext _dbContext;
    
    private NumericUpDown? numRows;
    private NumericUpDown? numCols;
    private ComboBox? cmbPlayer;
    private Button? btnConfirm;
    private Button? btnCancel;

    public FormParametres(Configuration config, DatabaseContext dbContext)
    {
        Configuration = config;
        _dbContext = dbContext;
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        this.Text = "Paramètres du Jeu";
        this.Size = new Size(600, 600);
        this.StartPosition = FormStartPosition.CenterParent;
        this.BackColor = Color.FromArgb(28, 28, 32);
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        
        var titleLabel = new Label
        {
            Text = "⚙ CONFIGURATION DU JEU",
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            ForeColor = Color.FromArgb(220, 220, 220),
            Location = new Point(25, 20),
            Size = new Size(550, 40),
            TextAlign = ContentAlignment.MiddleCenter
        };
        
        var separator = new Panel
        {
            Location = new Point(25, 70),
            Size = new Size(540, 2),
            BackColor = Color.FromArgb(80, 80, 90)
        };
        
        var contentPanel = new Panel
        {
            Location = new Point(25, 85),
            Size = new Size(540, 380),
            BackColor = Color.FromArgb(35, 35, 40)
        };
        
        var lblRows = new Label
        {
            Text = "📏 Nombre de lignes :",
            Location = new Point(30, 30),
            Size = new Size(200, 35),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 12),
            TextAlign = ContentAlignment.MiddleLeft
        };
        
        numRows = new NumericUpDown
        {
            Location = new Point(240, 30),
            Size = new Size(120, 35),
            Minimum = 5,
            Maximum = 50,
            Value = Configuration.Rows,
            BackColor = Color.FromArgb(50, 50, 55),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11),
            BorderStyle = BorderStyle.FixedSingle
        };
        
        var lblCols = new Label
        {
            Text = "📏 Nombre de colonnes :",
            Location = new Point(30, 85),
            Size = new Size(200, 35),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 12),
            TextAlign = ContentAlignment.MiddleLeft
        };
        
        numCols = new NumericUpDown
        {
            Location = new Point(240, 85),
            Size = new Size(120, 35),
            Minimum = 5,
            Maximum = 50,
            Value = Configuration.Cols,
            BackColor = Color.FromArgb(50, 50, 55),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11),
            BorderStyle = BorderStyle.FixedSingle
        };
        
        var lblPlayer = new Label
        {
            Text = "🎮 Votre camp :",
            Location = new Point(30, 140),
            Size = new Size(200, 35),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 12),
            TextAlign = ContentAlignment.MiddleLeft
        };
        
        cmbPlayer = new ComboBox
        {
            Location = new Point(240, 140),
            Size = new Size(200, 35),
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = Color.FromArgb(50, 50, 55),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11),
            FlatStyle = FlatStyle.Flat
        };
        cmbPlayer.Items.AddRange(new[] { "⚫ Joueur 1 (Noir) - Commence", "⚪ Joueur 2 (Blanc)" });
        cmbPlayer.SelectedIndex = Configuration.PlayerChoice - 1;
        
        var infoLabel = new Label
        {
            Text = $"📐 Grille actuelle : {Configuration.Rows} × {Configuration.Cols}",
            Location = new Point(30, 200),
            Size = new Size(480, 35),
            ForeColor = Color.FromArgb(150, 150, 160),
            Font = new Font("Segoe UI", 11),
            TextAlign = ContentAlignment.MiddleLeft
        };
        
        numRows.ValueChanged += (s, e) => {
            infoLabel.Text = $"📐 Grille sélectionnée : {(int)numRows.Value} × {(int)numCols.Value}";
        };
        numCols.ValueChanged += (s, e) => {
            infoLabel.Text = $"📐 Grille sélectionnée : {(int)numRows.Value} × {(int)numCols.Value}";
        };
        
        var totalPointsLabel = new Label
        {
            Text = $"⚫ Total de points : {(Configuration.Rows + 1) * (Configuration.Cols + 1)} intersections",
            Location = new Point(30, 245),
            Size = new Size(480, 35),
            ForeColor = Color.FromArgb(100, 200, 100),
            Font = new Font("Segoe UI", 10),
            TextAlign = ContentAlignment.MiddleLeft
        };
        
        numRows.ValueChanged += (s, e) => {
            int rows = (int)numRows.Value;
            int cols = (int)numCols.Value;
            totalPointsLabel.Text = $"⚫ Total de points : {(rows + 1) * (cols + 1)} intersections";
        };
        numCols.ValueChanged += (s, e) => {
            int rows = (int)numRows.Value;
            int cols = (int)numCols.Value;
            totalPointsLabel.Text = $"⚫ Total de points : {(rows + 1) * (cols + 1)} intersections";
        };
        
        var ruleLabel = new Label
        {
            Text = "🏆 RÈGLE : Alignez 5 points en premier pour marquer !",
            Location = new Point(30, 295),
            Size = new Size(480, 40),
            ForeColor = Color.FromArgb(200, 180, 100),
            Font = new Font("Segoe UI", 10, FontStyle.Italic),
            TextAlign = ContentAlignment.MiddleLeft
        };
        
        contentPanel.Controls.AddRange(new Control[] { 
            lblRows, numRows, 
            lblCols, numCols, 
            lblPlayer, cmbPlayer, 
            infoLabel, totalPointsLabel, ruleLabel
        });
        
        var buttonPanel = new Panel
        {
            Location = new Point(25, 480),
            Size = new Size(540, 70),
            BackColor = Color.Transparent
        };
        
        btnConfirm = new Button
        {
            Text = "✓ CONFIRMER",
            Location = new Point(150, 10),
            Size = new Size(120, 45),
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            BackColor = Color.FromArgb(0, 120, 215),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        btnConfirm.FlatAppearance.BorderSize = 0;
        btnConfirm.Click += BtnConfirm_Click;
        
        btnCancel = new Button
        {
            Text = "✖ ANNULER",
            Location = new Point(290, 10),
            Size = new Size(120, 45),
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            BackColor = Color.FromArgb(80, 80, 90),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        btnCancel.FlatAppearance.BorderSize = 0;
        btnCancel.Click += (s, e) => this.Close();
        
        buttonPanel.Controls.AddRange(new Control[] { btnConfirm, btnCancel });
        
        this.Controls.AddRange(new Control[] { titleLabel, separator, contentPanel, buttonPanel });
    }

    private void BtnConfirm_Click(object? sender, EventArgs e)
    {
        try
        {
            if (numRows != null && numCols != null && cmbPlayer != null)
            {
                if (numRows.Value < 5 || numCols.Value < 5)
                {
                    MessageBox.Show("La grille doit être d'au moins 5×5 !", 
                        "Valeur invalide", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                
                Configuration.Rows = (int)numRows.Value;
                Configuration.Cols = (int)numCols.Value;
                Configuration.PlayerChoice = cmbPlayer.SelectedIndex + 1;
                Configuration.CreatedAt = DateTime.Now;
                
                _dbContext.SaveConfiguration(Configuration);
                
                string playerName = Configuration.PlayerChoice == 1 ? "Joueur 1 (Noir)" : "Joueur 2 (Blanc)";
                MessageBox.Show(
                    $"✅ Configuration sauvegardée !\n\n" +
                    $"📐 Grille : {Configuration.Rows} × {Configuration.Cols}\n" +
                    $"🎮 Votre camp : {playerName}\n" +
                    $"⚫ Total points : {(Configuration.Rows + 1) * (Configuration.Cols + 1)}",
                    "Succès", 
                    MessageBoxButtons.OK, 
                    MessageBoxIcon.Information);
            }
            
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"❌ Erreur : {ex.Message}\n\n" +
                $"Vérifiez que PostgreSQL est démarré.",
                "Erreur", 
                MessageBoxButtons.OK, 
                MessageBoxIcon.Error);
        }
    }
}