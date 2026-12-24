using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using static MindMoney.GestionView;

namespace MindMoney;

public partial class MainWindow : Window
{
    readonly FinanceService service = new(new DatabaseConnection(
#if DEBUG
        BaseVerification()
#endif
    ));
    readonly string[] pages = ["Tableau de bord", "Dépenses", "Revenus", "Catégories", "Budgets", "Mes projets", "Smart Purchase", "Wishlist", "Statistiques"];
    bool pret;
    string[] alertes = [];
    public MainWindow()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture;
        InitializeComponent();
        string[] icones = ["\uE80F", "\uE896", "\uE898", "\uE8EC", "\uE8C7", "\uE7C1", "\uE7BF", "\uEB51", "\uE9D2"];
        for (int i = 0; i < pages.Length; i++)
        {
            var ligne = new StackPanel { Orientation = Orientation.Horizontal };
            ligne.Children.Add(new TextBlock { Text = icones[i], FontSize = 17, FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets"), Width = 30, VerticalAlignment = VerticalAlignment.Center });
            ligne.Children.Add(new TextBlock { Text = pages[i] });
            var option = new ListBoxItem { Content = ligne };
            System.Windows.Automation.AutomationProperties.SetName(option, pages[i]);
            if (i is 4 or 6 or 8) option.Margin = new Thickness(1, 7, 1, 2);
            Menu.Items.Add(option);
        }
        SizeChanged += (_, _) => Compte.Visibility = ActualHeight < 650 ? Visibility.Collapsed : Visibility.Visible;
        Menu.SelectedIndex = 0;
        Loaded += (_, _) => Charger();
        var minute = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        minute.Tick += (_, _) =>
        {
            if (!pret || !Racine.IsEnabled)
                return;
            var anciens = alertes;
            ActualiserAlertes();
            if (Corps.Content is AnalyseView && !anciens.SequenceEqual(alertes))
                Afficher();
            if (Page.Text == "Wishlist" && Corps.Content is GestionView liste)
            foreach (var ligne in liste.Table.Items.OfType<LigneAchat>())
                ligne.Actualiser();
        };
        minute.Start();
        Closed += (_, _) => minute.Stop();
    }
    void Naviguer(object sender, SelectionChangedEventArgs e)
    {
        if (!pret || Menu.SelectedIndex < 0)
            return;
        Defilement.ScrollToTop();
        Afficher();
    }
    void Notifications(object sender, RoutedEventArgs e)
    {
        Bandeau.Visibility = Bandeau.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
    }
    void ActualiserAlertes()
    {
        alertes = etat.Notifications(DateTime.UtcNow).ToArray();

        Badge.Background = Teinte(alertes.Length > 0 ? "#FFE4CA" : "#DBF7E9");
        NombreAlertes.Foreground = Teinte(alertes.Length > 0 ? "#973F12" : "#086142");
        NombreAlertes.Text = alertes.Length.ToString();
        Message.Text = alertes.Length == 0 ? "Aucune alerte en cours." : string.Join("\n", alertes);
    }
    void Afficher()
    {
        Succes.Text = "";
        Page.Text = pages[Menu.SelectedIndex];
        ActualiserAlertes();
        Bandeau.Visibility = Visibility.Collapsed;
        Corps.Content = Page.Text switch
        {
            "Tableau de bord" => Analyse(false),
            "Statistiques" => Analyse(true),
            "Dépenses" => Transactions(true),
            "Revenus" => Transactions(false),
            "Budgets" => Budgets(),
            "Mes projets" => Projets(),
            "Smart Purchase" => Achats(false),
            "Wishlist" => Achats(true),
            _ => Categories()
        };
    }
    async void Charger()
    {
        Racine.IsEnabled = false;
        Page.Text = "Connexion à LocalDB…";
        try
        {
            etat = await Task.Run(() => { service.Initialiser(); return service.Lire(); });
            pret = true;
            Afficher();
#if DEBUG
            if (Environment.GetCommandLineArgs().Contains("--verifier"))
                VerifierVues();
            else if (BaseVerification() != "MindMoneyDB")
                await TesterPersistance();
#endif
        }
        catch (Exception e)
        {
#if DEBUG
            if (BaseVerification() != "MindMoneyDB" || Environment.GetCommandLineArgs().Contains("--verifier"))
            {
                System.IO.File.WriteAllText(System.IO.Path.Combine(AppContext.BaseDirectory, "erreur.log"), e.ToString());
                Application.Current.Shutdown(1);
                return;
            }
#endif
            pret = false;
            Page.Text = "Connexion indisponible";
            var panneau = new StackPanel();
            panneau.Children.Add(new TextBlock { Text = FinanceService.Erreur(e), TextWrapping = TextWrapping.Wrap });
            Bouton(panneau, "Réessayer", Charger);
            Corps.Content = panneau;
        }
        finally { Racine.IsEnabled = true; }
    }
    async void Enregistrer(Action<Operations> action)
    {
        Racine.IsEnabled = false;
        Succes.Text = "";
        try
        {
            var avant = etat;
            try
            {
                etat = await Task.Run(() => service.Executer(action));
            }
            catch (RisqueReserve risque)
            {
                if (MessageBox.Show(this, risque.Message, "Réserves en danger", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
                    return;
                etat = await Task.Run(() => service.Executer(action, true));
            }
            Afficher();
            Succes.Text = "✓  Enregistré";
            if (etat.Disponible < 0)
                Bandeau.Visibility = Visibility.Visible;
            if (etat.Actifs.Any(p => p.Statut == "Atteint" && !avant.Actifs.Any(a => a.IdObjectif == p.IdObjectif && a.Statut == "Atteint")))
                MessageBox.Show(this, "Félicitations, votre objectif est financé !", "MindMoney");
        }
        catch (Exception e) { MessageBox.Show(this, FinanceService.Erreur(e), "MindMoney", MessageBoxButton.OK, MessageBoxImage.Warning); }
        finally { Racine.IsEnabled = true; }
    }
}
