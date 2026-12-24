using System.Windows;
using System.Windows.Controls;
using static MindMoney.GestionView;
using static MindMoney.Situation;

namespace MindMoney;

public partial class MainWindow
{
    GestionView Achats(bool wishlist)
    {
        var vue = new GestionView(wishlist ? "Achats envisagés" : "Avant de dépenser");
        var nom = vue.Texte("Produit");
        var prix = vue.Texte("Prix en DH", 16, 140);
        var categorie = vue.Categories(etat);
        var nature = vue.Choix("Nature", ["Facultatif", "Essentiel"]);
        var description = vue.Texte("Description facultative", 500);
        var date = vue.Date("Date si confirmé");
        var mode = vue.Choix("Paiement si confirmé", Operations.Modes);
        var resultat = new StackPanel();
        vue.Suite.Children.Add(resultat);
        Achat Saisie() => new(0, nom.Text.Trim(), Nombre(prix), (string)nature.SelectedItem, DateTime.UtcNow, null, "En réflexion", description.Text, Id(categorie), null);
        Achat Courant()
        {
            var a = Saisie();
            if (vue.Ligne is not LigneAchat ligne)
                return a;
            var ancien = ligne.Achat;
            if (ancien.Nom != a.Nom || ancien.Prix != a.Prix || ancien.IdCategorie != a.IdCategorie || ancien.NatureAchat != a.NatureAchat || (ancien.Description ?? "") != a.Description)
                throw new InvalidOperationException("Enregistrez les modifications avec Modifier ou réinitialisez le formulaire.");
            return ancien;
        }
        nom.TextChanged += (_, _) => resultat.Children.Clear();
        prix.TextChanged += (_, _) => resultat.Children.Clear();
        nature.SelectionChanged += (_, _) => resultat.Children.Clear();
        categorie.SelectionChanged += (_, _) => resultat.Children.Clear();
        date.SelectedDateChanged += (_, _) => resultat.Children.Clear();
        void Simulation()
        {
            resultat.Children.Clear();
            string texte = etat.Simuler(Courant(), Jour(date));
            var carte = Carte(resultat);
            Note(carte, "Simulation   /   sans enregistrement", 18, "#087F5B");
            Note(carte, texte, 16);
            resultat.UpdateLayout();
            resultat.BringIntoView();
        }
        Bouton(vue.Actions, "Simuler", Simulation);
        if (!wishlist)
        {
            vue.Suite.Children.Add(new AchatIllustration());
            vue.Table.Visibility = vue.Compteur.Visibility = vue.Vide.Visibility = Visibility.Collapsed;
            Bouton(vue.Actions, "Ajouter à la Wishlist", () =>
            {
                var a = Saisie();
                Enregistrer(op => op.Sauver(a));
            }, "#174B3C");
        }
        else
            ConfigurerListe(vue, nom, prix, categorie, nature, description, resultat, Saisie, Courant);
        Bouton(vue.Actions, "Confirmer l’achat", () =>
        {
            var a = Courant();
            var jour = Jour(date);
            string paiement = (string)mode.SelectedItem;
            if (Confirmer(etat.Simuler(a, jour) + $"\nCréer la dépense du {jour:d} par {paiement} ?"))
                Enregistrer(op => op.ConfirmerAchat(a, jour, paiement));
        });
        Bouton(vue.Actions, "Abandonner", () =>
        {
            var a = Courant();
            if (Confirmer($"Classer « {a.Nom} » parmi les dépenses potentielles évitées ? Aucun versement ne sera créé."))
                Enregistrer(op => op.Decider(a, "Abandonné"));
        }, "#A03B44");
        if (!wishlist)
            Bouton(vue.Actions, "Effacer", Afficher, "#536B60");
        return vue;
    }
}
