using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static MindMoney.GestionView;
using static MindMoney.Situation;

namespace MindMoney;

public partial class MainWindow
{
    static TextBlock Note(Panel parent, string contenu, double taille = 14, string couleur = "#22342E")
    {
        var texte = new TextBlock
        {
            Text = contenu,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(4, 4, 4, 5),
            FontSize = taille,
            FontWeight = taille >= 17 ? FontWeights.SemiBold : FontWeights.Normal,
            Foreground = (Brush)new BrushConverter().ConvertFromString(couleur)!
        };
        parent.Children.Add(texte);
        return texte;
    }
    static StackPanel Carte(Panel parent, double largeur = double.NaN)
    {
        var panneau = new StackPanel();
        parent.Children.Add(new Border { Style = (Style)Application.Current.FindResource("Carte"), Child = panneau, Width = largeur });
        return panneau;
    }
    static void Barre(Panel parent, decimal pourcentage, bool budget = false)
    {
        var couleur = !budget || pourcentage < 80 ? "#087F5B" : pourcentage <= 100 ? "#D87815" : "#C63243";
        parent.Children.Add(new ProgressBar { Value = (double)Math.Min(100, pourcentage), Foreground = (Brush)new BrushConverter().ConvertFromString(couleur)! });
    }
    static void IndicateurBudget(Panel parent, SuiviBudget b)
    {
        Note(parent, $"{b.Nom}  ·  {b.Budget.Mois:00}/{b.Budget.Annee}    {b.Pourcentage:N2} %   {b.Etat}", 17, b.Pourcentage > 100 ? "#B32536" : b.Pourcentage >= 80 ? "#A44D08" : "#174B3C");
        Barre(parent, b.Pourcentage, true);
        Note(parent, $"{Dh(b.Consomme)} sur {Dh(b.Budget.MontantLimite)}   •   Reste {Dh(b.Reste)}");
    }
    GestionView Budgets()
    {
        var vue = new GestionView("Plafond mensuel");
        var periode = vue.Date("Mois (jour ignoré)");
        var cat = vue.Categories(etat, true);
        var montant = vue.Texte("Limite en DH", 16);
        var liste = etat.Budgets.OrderByDescending(b => b.Annee).ThenByDescending(b => b.Mois).Select(etat.Suivi).ToList();
        vue.Liste(liste, ("Année", "Budget.Annee", null), ("Mois", "Budget.Mois", null), ("Catégorie", "Nom", null), ("Limite", "Budget.MontantLimite", Argent), ("Consommé", "Consomme", Argent), ("Reste", "Reste", Argent), ("État", "Etat", null));
        foreach (var b in liste)
            IndicateurBudget(Carte(vue.Suite), b);
        vue.Remplir = item =>
        {
            var b = (item as SuiviBudget)?.Budget;
            montant.Text = b?.MontantLimite.ToString("F2");
            periode.SelectedDate = b == null ? DateTime.Today : new DateTime(b.Annee, b.Mois, 1);
            cat.SelectedValue = b?.IdCategorie ?? 0;
        };
        vue.Crud(() =>
        {
            var date = Jour(periode);
            var b = new Budget((vue.Ligne as SuiviBudget)?.Budget.IdBudget ?? 0, date.Month, date.Year, Nombre(montant), Id(cat) == 0 ? null : Id(cat));
            Enregistrer(op => op.Sauver(b));
        }, () =>
        {
            var b = ((SuiviBudget)vue.Ligne!).Budget;
            Enregistrer(op => op.Sauver(b, true));
        });
        return vue;
    }
}
