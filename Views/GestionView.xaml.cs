using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace MindMoney;

public partial class GestionView : UserControl
{
    public Action<object?>? Remplir;

    public object? Ligne => Table.SelectedItem;
    public GestionView(string titre)
    {
        InitializeComponent();
        Titre.Text = titre;
    }
    void Selection(object sender, SelectionChangedEventArgs e) => Remplir?.Invoke(Ligne);
    public void Nouveau()
    {
        Table.SelectedItem = null;
        Remplir?.Invoke(null);
    }
    public void Liste<T>(IEnumerable<T> source, params (string entete, string chemin, string? format)[] colonnes)
    {
        foreach (var (titre, chemin, format) in colonnes)
            Table.Columns.Add(new DataGridTextColumn { Header = titre, Binding = new Binding(chemin) { StringFormat = format }, SortMemberPath = chemin });
        Table.ItemsSource = new ObservableCollection<T>(source);
        ((System.Collections.Specialized.INotifyCollectionChanged)Table.Items).CollectionChanged += (_, _) => EtatVide();
        EtatVide();
    }
    void EtatVide() => Vide.Visibility = Table.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

    public T Champ<T>(string libelle, T controle, double largeur = 178, bool filtre = false) where T : Control
    {
        var bloc = new StackPanel { Margin = new Thickness(4, 5, 9, 6), Width = largeur };
        bloc.Children.Add(new Label { Content = libelle, Target = controle });
        bloc.Children.Add(controle);
        (filtre ? Filtres : Champs).Children.Add(bloc);
        return controle;
    }
    public TextBox Texte(string label, int max = 150, double largeur = 205) => Champ(label, new TextBox { MaxLength = max }, largeur);
    public DatePicker Date(string label) => Champ(label, new DatePicker { SelectedDate = DateTime.Today }, 160);
    public ComboBox Choix(string label, string[] valeurs) => Champ(label, new ComboBox { ItemsSource = valeurs, SelectedIndex = 0 });
    public ComboBox Categories(Situation s, bool global = false, bool filtre = false)
    {
        var liste = s.Categories.OrderBy(c => c.Nom).ToList();
        if (global)
            liste.Insert(0, new Categorie(0, filtre ? "Toutes" : "Global", null));
        return Champ("Catégorie", new ComboBox { ItemsSource = liste, DisplayMemberPath = "Nom", SelectedValuePath = "IdCategorie", SelectedIndex = 0 }, 165, filtre);
    }
    public static int Id(ComboBox liste) => liste.SelectedValue as int? ?? throw new InvalidOperationException("Créez ou sélectionnez une catégorie.");
    public static DateTime Jour(DatePicker champ) => champ.SelectedDate ?? throw new InvalidOperationException("Sélectionnez une date valide.");
    public static decimal Nombre(TextBox champ)
    {
        if (!decimal.TryParse(champ.Text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var valeur))
            throw new InvalidOperationException("Montant incorrect. Exemple : 125,50");
        return valeur;
    }
    public static Button Bouton(Panel parent, string texte, Action action, string couleur = "#087F5B")
    {
        var bouton = new Button { VerticalAlignment = VerticalAlignment.Center, Content = texte, Background = (Brush)new BrushConverter().ConvertFromString(couleur)! };
        bouton.Click += (_, _) =>
        {
            try
            {
                action();
            }
            catch (Exception e) { MessageBox.Show(FinanceService.Erreur(e), "MindMoney", MessageBoxButton.OK, MessageBoxImage.Warning); }
        };
        parent.Children.Add(bouton);
        return bouton;
    }
    public void Crud(Action sauver, Action supprimer)
    {
        var valider = Bouton(Actions, "Ajouter", sauver);
        Bouton(Actions, "Réinitialiser", Nouveau, "#536B60");
        var retrait = Bouton(Actions, "Supprimer", () =>
        {
            if (MessageBox.Show("Supprimer définitivement la ligne sélectionnée ?", "MindMoney", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes)
                supprimer();
        }, "#B43C43");
        retrait.IsEnabled = false;
        Table.SelectionChanged += (_, _) =>
        {
            retrait.IsEnabled = Ligne != null;
            valider.Content = Ligne == null ? "Ajouter" : "Modifier";
        };
        Nouveau();
    }
    public void Recherche(Situation s, bool depense)
    {
        var texte = Champ(depense ? "Titre" : "Source", new TextBox(), 150, true);
        var debut = Champ("Du", new DatePicker(), 205, true);
        var fin = Champ("Au", new DatePicker(), 205, true);
        var min = Champ("Min. DH", new TextBox(), 92, true);
        var max = Champ("Max. DH", new TextBox(), 92, true);
        var cat = depense ? Categories(s, true, true) : null;
        var mode = depense ? Champ("Paiement", new ComboBox { ItemsSource = (string[])["Tous", .. Operations.Modes], SelectedIndex = 0 }, 154, true) : null;
        Bouton(Filtres, "Filtrer", () =>
        {
            var bas = min.Text.Trim() == "" ? decimal.MinValue : Nombre(min);
            var haut = max.Text.Trim() == "" ? decimal.MaxValue : Nombre(max);
            if (bas > haut || debut.SelectedDate > fin.SelectedDate)
                throw new InvalidOperationException("Intervalle inversé.");
            bool Correspond(string nom, DateTime date, decimal montant) => nom.Contains(texte.Text.Trim(), StringComparison.CurrentCultureIgnoreCase)
                && date >= (debut.SelectedDate ?? DateTime.MinValue) && date <= (fin.SelectedDate ?? DateTime.MaxValue) && montant >= bas && montant <= haut;
            Table.Items.Filter = item => item switch
            {
                LigneDepense l => Correspond(l.D.Titre, l.D.DateDepense, l.D.Montant) && (Id(cat!) == 0 || Id(cat!) == l.D.IdCategorie) && (mode!.SelectedIndex == 0 || (string)mode.SelectedItem == l.D.ModePaiement),
                Revenu r => Correspond(r.Source, r.DateRevenu, r.Montant),
                _ => true
            };
            EtatVide();
        });
        Bouton(Filtres, "Effacer les filtres", () =>
        {
            texte.Clear();
            min.Clear();
            max.Clear();
            debut.SelectedDate = fin.SelectedDate = null;
            if (depense)
                cat!.SelectedIndex = mode!.SelectedIndex = 0;
            Table.Items.Filter = null;
            Table.Items.SortDescriptions.Clear();
            EtatVide();
        }, "#536B60");
    }
}
public record LigneDepense(Depense D, string Categorie);




