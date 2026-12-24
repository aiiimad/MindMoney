using System.Windows.Controls;
using static MindMoney.GestionView;

namespace MindMoney;

public partial class MainWindow
{
    Situation etat = new();
    const string Argent = "{0:N2} DH", DateCourte = "{0:dd/MM/yyyy}";


    GestionView Categories()
    {
        var vue = new GestionView("Nouvelle catégorie");
        var nom = vue.Texte("Nom", 100);
        var description = vue.Texte("Description facultative", 255, 330);
        vue.Liste(etat.Categories, ("Catégorie", "Nom", null), ("Description", "Description", null));
        vue.Remplir = item =>
        {
            var c = item as Categorie;
            nom.Text = c?.Nom;
            description.Text = c?.Description;
            vue.Titre.Text = c == null ? "Nouvelle catégorie" : "Modifier la catégorie";
        };
        vue.Crud(() =>
        {
            var c = new Categorie((vue.Ligne as Categorie)?.IdCategorie ?? 0, nom.Text, description.Text);
            Enregistrer(op => op.Sauver(c));
        }, () =>
        {
            var c = (Categorie)vue.Ligne!;
            Enregistrer(op => op.Sauver(c, true));
        });
        return vue;
    }

    GestionView Transactions(bool depense)
    {
        var vue = new GestionView(depense ? "Dépense" : "Revenu");
        var titre = vue.Texte(depense ? "Titre" : "Source");
        var montant = vue.Texte("Montant en DH", 16, 145);
        var date = vue.Date("Date");
        var categorie = depense ? vue.Categories(etat) : null;
        var mode = depense ? vue.Choix("Paiement", Operations.Modes) : null;
        var description = vue.Texte("Description facultative", 500, 285);
        if (depense)
            vue.Liste(etat.Depenses.OrderByDescending(d => d.DateDepense).Select(d => new LigneDepense(d, etat.Categorie(d.IdCategorie))),
                ("Date", "D.DateDepense", DateCourte), ("Titre", "D.Titre", null), ("Montant", "D.Montant", Argent), ("Catégorie", "Categorie", null), ("Paiement", "D.ModePaiement", null), ("Description", "D.Description", null));
        else
            vue.Liste(etat.Revenus.OrderByDescending(r => r.DateRevenu), ("Date", "DateRevenu", DateCourte), ("Source", "Source", null), ("Montant", "Montant", Argent), ("Description", "Description", null));
        vue.Remplir = item =>
        {
            var d = (item as LigneDepense)?.D;
            var r = item as Revenu;
            titre.Text = d?.Titre ?? r?.Source;
            montant.Text = (d?.Montant ?? r?.Montant)?.ToString("F2");
            date.SelectedDate = d?.DateDepense ?? r?.DateRevenu ?? DateTime.Today;
            description.Text = d?.Description ?? r?.Description;
            if (depense)
            {
                if (d == null)
                    categorie!.SelectedIndex = 0;
                else
                    categorie!.SelectedValue = d.IdCategorie;
                mode!.SelectedItem = d?.ModePaiement ?? Operations.Modes[0];
            }
        };
        void Ecrire(bool supprimer)
        {
            if (depense)
            {
                var ancien = (vue.Ligne as LigneDepense)?.D;
                var d = supprimer ? ancien! : new Depense(ancien?.IdDepense ?? 0, titre.Text, Nombre(montant), Jour(date), (string)mode!.SelectedItem, description.Text, Id(categorie!));
                Enregistrer(op => op.Sauver(d, supprimer));
            }
            else
            {
                var ancien = vue.Ligne as Revenu;
                var r = supprimer ? ancien! : new Revenu(ancien?.IdRevenu ?? 0, titre.Text, Nombre(montant), Jour(date), description.Text);
                Enregistrer(op => op.Sauver(r, supprimer));
            }
        }
        vue.Crud(() => Ecrire(false), () => Ecrire(true));
        vue.Recherche(etat, depense);
        Bouton(vue.Actions, "Exporter en CSV", () => ExporterJournal(vue, depense), "#174B3C");
        return vue;
    }
}



