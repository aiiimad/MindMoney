using System.Windows;
using System.Windows.Controls;
using static MindMoney.GestionView;
using static MindMoney.Situation;

namespace MindMoney;

public partial class MainWindow
{
    int projetOuvert;
    static bool Confirmer(string texte) => MessageBox.Show(texte, "MindMoney", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
    void CarteProjet(Panel parent, Objectif p)
    {
        var carte = Carte(parent, 300);
        var suivi = etat.Suivre(p);
        string icone = p.TypeProjet switch
        {
            "Voyage" or "Vacances" => "✈",
            "Ordinateur" => "💻",
            "Téléphone" => "📱",
            "Formation" => "🎓",
            "Événement" => "📅",
            "Permis de conduire" => "🚗",
            _ => "◎"
        };
        Note(carte, $"{icone}  {p.Nom}", 18, "#174B3C");
        Note(carte, $"{p.Statut}  •  {p.DateFin:d}  •  {suivi.Pourcentage:N1} %");
        Barre(carte, suivi.Pourcentage);
        Note(carte, $"{Dh(suivi.Economise)} sur {Dh(p.MontantCible)}");
        if (p.Statut is "Atteint" or "En cours")
            Note(carte, $"Reste {Dh(suivi.Reste)} • {Dh(suivi.Mensuel)}/mois", 14, "#087F5B");
    }

    GestionView Projets()
    {
        var vue = new GestionView("Planifier un projet");
        var nom = vue.Texte("Nom");
        var type = vue.Choix("Type ou texte libre", ["Voyage", "Vacances", "Ordinateur", "Téléphone", "Formation", "Événement", "Permis de conduire", "Autre"]);
        type.IsEditable = true;
        var cible = vue.Texte("Cible en DH", 16, 140);
        var debut = vue.Date("Début");
        var fin = vue.Date("Échéance");
        var priorite = vue.Choix("Priorité", ["Faible", "Moyenne", "Haute"]);
        var description = vue.Texte("Description facultative", 500, 310);
        vue.Liste(etat.Projets, ("Projet", "Nom", null), ("Type", "TypeProjet", null), ("Cible", "MontantCible", Argent), ("Échéance", "DateFin", DateCourte), ("Priorité", "Priorite", null), ("Statut", "Statut", null));
        var detail = new StackPanel();
        vue.Suite.Children.Add(detail);
        var plan = Carte(vue.Suite);
        Note(plan, "Planification   •   Disponible " + Dh(etat.Disponible), 18);
        Note(plan, etat.Plan());
        var cartes = new WrapPanel();
        vue.Suite.Children.Add(cartes);
        foreach (var p in etat.Projets)
            CarteProjet(cartes, p);
        vue.Remplir = item =>
        {
            var p = item as Objectif;
            projetOuvert = p?.IdObjectif ?? 0;
            nom.Text = p?.Nom;
            type.Text = p?.TypeProjet ?? "Voyage";
            cible.Text = p?.MontantCible.ToString("F2");
            debut.SelectedDate = p?.DateDebut ?? DateTime.Today;
            fin.SelectedDate = p?.DateFin ?? DateTime.Today.AddMonths(6);
            priorite.SelectedItem = p?.Priorite ?? "Moyenne";
            description.Text = p?.Description;
            detail.Children.Clear();
            if (p != null)
                Historique(detail, p);
        };
        int precedent = projetOuvert;
        vue.Crud(() =>
        {
            var p = new Objectif(projetOuvert, nom.Text, type.Text, Nombre(cible), Jour(debut), Jour(fin), (string)priorite.SelectedItem, description.Text, "En cours", null);
            Enregistrer(op => op.Sauver(p));
        }, () =>
        {
            var p = (Objectif)vue.Ligne!;
            Enregistrer(op => op.Sauver(p, true));
        });
        vue.Table.SelectedItem = etat.Projets.Find(p => p.IdObjectif == precedent);
        return vue;
    }

    void Historique(Panel detail, Objectif p)
    {
        var vue = new GestionView("Versements   /   " + p.Nom);
        detail.Children.Add(vue);
        var montant = vue.Texte("Montant en DH", 16);
        var date = vue.Date("Versement du");
        vue.Liste(etat.Versements.Where(v => v.IdObjectif == p.IdObjectif), ("Date", "DateVersement", DateCourte), ("Montant", "Montant", Argent));
        if (p.Statut is "Annulé" or "Réalisé")
        {
            vue.Champs.Visibility = Visibility.Collapsed;
            Note(vue.Actions, "Projet clôturé • Historique conservé");
            return;
        }
        vue.Remplir = item =>
        {
            montant.Text = (item as Versement)?.Montant.ToString("F2");
            date.SelectedDate = (item as Versement)?.DateVersement ?? DateTime.Today;
        };
        vue.Crud(() =>
        {
            var v = new Versement((vue.Ligne as Versement)?.IdVersement ?? 0, Nombre(montant), Jour(date), p.IdObjectif);
            Enregistrer(op => op.Sauver(v));
        }, () =>
        {
            var v = (Versement)vue.Ligne!;
            Enregistrer(op => op.Sauver(v, true));
        });
        Bouton(vue.Actions, "Annuler le projet", () =>
        {
            if (Confirmer("Clôturer le projet et libérer sa réserve ?"))
                Enregistrer(op => op.Annuler(p.IdObjectif));
        }, "#935320");
        if (p.Statut != "Atteint")
            return;
        var final = new GestionView("Réalisation • Enregistrer la dépense réelle");
        final.Table.Visibility = Visibility.Collapsed;
        final.Vide.Visibility = Visibility.Collapsed;
        final.Compteur.Visibility = Visibility.Collapsed;
        detail.Children.Add(final);
        var prix = final.Texte("Coût réel en DH", 16);
        prix.Text = p.MontantCible.ToString("F2");
        var cat = final.Categories(etat);
        var jour = final.Date("Date réelle");
        var paiement = final.Choix("Paiement", Operations.Modes);
        Bouton(final.Actions, "Réaliser le projet", () =>
        {
            decimal cout = Nombre(prix);
            int id = Id(cat);
            var quand = Jour(jour);
            string mode = (string)paiement.SelectedItem;
            if (Confirmer($"Dépenser {Dh(cout)} et libérer {Dh(etat.Capital(p))} de réserve ?"))
                Enregistrer(op => op.Realiser(p.IdObjectif, cout, id, quand, mode));
        });
    }
}

