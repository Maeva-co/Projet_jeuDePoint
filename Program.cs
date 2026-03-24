using System;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace JeuDePoints;

static class Program
{
    [DllImport("kernel32.dll")]
    static extern bool AllocConsole();
    
    [STAThread]
    static void Main()
    {
        // Forcer l'ouverture de la console
        AllocConsole();
        Console.WriteLine("=== DÉMARRAGE DE L'APPLICATION ===");
        Console.WriteLine($"Heure: {DateTime.Now}");
        
        try
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new FormMain());
        }
        catch (Exception ex)
        {
            Console.WriteLine($"ERREUR FATALE: {ex.Message}");
            Console.WriteLine(ex.StackTrace);
            MessageBox.Show($"Erreur: {ex.Message}", "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        
        Console.WriteLine("=== FIN DE L'APPLICATION ===");
    }
}