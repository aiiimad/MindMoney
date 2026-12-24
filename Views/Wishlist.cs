using System.Windows.Controls;
using static MindMoney.GestionView;

namespace MindMoney;

public partial class MainWindow
{
    void ConfigurerListe(GestionView vue, TextBox nom, TextBox prix, ComboBox categorie, ComboBox nature, TextBox description, Panel resultat, Func<Achat> saisie, Func<Achat> courant)
    {
        vue.Liste(etat.Achats.Select(a => new LigneAchat(a, etat.Categorie(a.IdCategorie))),
            ("Produit", "Achat.Nom", null), ("Prix", "Achat.Prix", Argent), ("Statut", "Achat.Statut", null), ("Réflexion • 48 h", "Delai", null),
            ("Ajout", "Ajout", "{0:dd/MM/yyyy HH:mm}"), ("Catégorie", "Categorie", null), ("Nature", "Achat.NatureAchat", null));
        vue.Remplir = item =>
        {
            var a = (item as LigneAchat)?.Achat;
            nom.Text = a?.Nom;
            prix.Text = a?.Prix.ToString("F2");
            if (a == null)
                categorie.SelectedIndex = 0;
            else
                categorie.SelectedValue = a.IdCategorie;
            nature.SelectedItem = a?.NatureAchat ?? "Facultatif";
            description.Text = a?.Description;
            resultat.Children.Clear();
            vue.Titre.Text = a == null ? "Nouvel achat • Réflexion conseillée de 48 h" : "Pour simuler ou décider, enregistrez d’abord vos modifications.";
        };
        vue.Crud(() =>
        {
            var a = saisie() with
            {
                IdAchat = (vue.Ligne as LigneAchat)?.Achat.IdAchat ?? 0
            };
            Enregistrer(op => op.Sauver(a));
        }, () =>
        {
            var a = ((LigneAchat)vue.Ligne!).Achat;
            Enregistrer(op => op.Sauver(a, true));
        });
        Bouton(vue.Actions, "Reporter", () =>
        {
            var a = courant();
            Enregistrer(op => op.Decider(a, "Reporté"));
        }, "#935320");
    }
}

