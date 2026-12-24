#if DEBUG
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace MindMoney;

public partial class MainWindow
{
    static string BaseVerification()
    {
        var args = Environment.GetCommandLineArgs();
        return args.Length == 3 && args[1] is "--test-ecriture" or "--test-lecture" && Guid.TryParseExact(args[2], "N", out var id)
            ? "MindMoneyTest_" + id.ToString("N") : "MindMoneyDB";
    }
    async Task TesterPersistance()
    {
        Racine.IsEnabled = false;
        if (Environment.GetCommandLineArgs()[1] == "--test-ecriture" && etat.Revenus.Count == 0)
            etat = await Task.Run(() => service.Executer(o => o.Sauver(new Revenu(0, "Test fermeture", 123.45m, DateTime.Today, null))));
        Afficher();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Application.Current.Shutdown(etat.Total == 123.45m && etat.Revenus.Single().Source == "Test fermeture" ? 0 : 1);
    }

    // Contrôle visuel optionnel, données fictives en mémoire uniquement.
    async void VerifierVues()
    {
        string dossier = Path.Combine(AppContext.BaseDirectory, "Verification");
        Directory.CreateDirectory(dossier);
        string trace = Path.Combine(dossier, "resultat.txt");
        File.WriteAllText(trace, "Connexion réussie\n");
        try
        {
            Racine.IsHitTestVisible = false;
            Menu.Focusable = false;
            var jour = DateTime.Today;
            etat = new Situation();
            etat.Categories.AddRange([new(1, "Transport", null), new(2, "Alimentation", null)]);
            etat.Depenses.AddRange([new(1, "Train", 180, jour, "Carte bancaire", null, 1), new(2, "Déjeuner", 60, jour, "Espèces", null, 2)]);
            for (int i = 0; i < 6; i++)
                etat.Revenus.Add(new(i + 1, "Salaire", 3000, jour.AddMonths(-i), null));
            etat.Budgets.Add(new(1, jour.Month, jour.Year, 290, null));
            etat.Projets.Add(new(1, "Nouvel ordinateur", "Ordinateur", 6000, jour, jour.AddMonths(6), "Haute", null, "Atteint", null));
            etat.Versements.Add(new(1, 6000, jour, 1));
            etat.Achats.Add(new(1, "Chaussures", 600, "Facultatif", DateTime.UtcNow.AddHours(-50), null, "En réflexion", null, 1, null));
            foreach (int largeur in new[] { 1200, 900 })
            {
                Width = largeur;
                Height = largeur == 1200 ? 670 : 560;
                for (int i = 0; i < pages.Length; i++)
                {
                    Menu.SelectedIndex = i;
                    Afficher();
                    if (Corps.Content is GestionView g && g.Table.Items.Count > 0)
                        g.Table.SelectedIndex = 0;
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    UpdateLayout();
                    var image = new RenderTargetBitmap((int)Racine.ActualWidth, (int)Racine.ActualHeight, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
                    image.Render(Racine);
                    var png = new PngBitmapEncoder();
                    png.Frames.Add(BitmapFrame.Create(image));
                    using var fichier = File.Create(Path.Combine(dossier, $"{largeur}-{i}.png"));
                    png.Save(fichier);
                    File.AppendAllText(trace, $"{largeur} {Page.Text} OK\n");
                }
            }
            Application.Current.Shutdown(0);
        }
        catch (Exception e)
        {
            File.AppendAllText(trace, e.ToString());
            Application.Current.Shutdown(1);
        }
    }
}
#endif

