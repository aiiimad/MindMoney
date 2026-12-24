namespace MindMoney;

public partial class Situation
{
    public string Simuler(Achat achat, DateTime date)
    {
        Operations.Valider(achat);
        decimal prix = achat.Prix;
        var estimation = Prevoir();
        var lignes = new List<string>{
            $"{achat.Nom}  •  {achat.NatureAchat}  •  {Dh(prix)}",
            $"Disponible : {Dh(Disponible)} → {Dh(Disponible-prix)}",
            $"Budgets restants de {date:MMMM yyyy}"
        };
        bool alerte = false;
        foreach (int? id in new int?[] { null, achat.IdCategorie })
        {
            var budget = DuMois(date).SingleOrDefault(b => b.Budget.IdCategorie == id);
            if (budget == null)
                lignes.Add(Categorie(id) + " • Aucun plafond fixé");
            else
            {
                var apres = budget with
                {
                    Consomme = budget.Consomme + prix
                };
                lignes.Add($"{budget.Nom} : {Dh(budget.Reste)} → {Dh(apres.Reste)} ({apres.Pourcentage:N1} %, {apres.Etat})");
                alerte |= apres.Pourcentage >= 80;
            }
        }
        lignes.Add(estimation == null ? "Capacité d’épargne : Estimation indisponible (trois mois complets nécessaires)." :
            $"Capacité estimée du mois type : {Dh(estimation.Capacite)} → {Dh(estimation.Capacite - prix)}. Marge après projets : {Dh(estimation.Marge - prix)}.");
        lignes.Add($"Projets actifs : {Actifs.Count()} • Besoin mensuel {Dh(Besoin)}. Disponible après achat et versements prévus : {Dh(Disponible - prix - Besoin)}.");
        lignes.Add(Disponible < prix ? "Attention, solde disponible négatif après achat." : alerte ? "Attention au plafond budgétaire." : Disponible - prix < Besoin || estimation?.Marge < prix ? "Cet achat pourrait retarder vos projets." : "Le disponible couvre cet achat. Les prévisions restent indicatives.");
        if (achat.NatureAchat == "Facultatif")
            lignes.Add("Accordez-vous 48 h de réflexion dans la Wishlist.");
        return string.Join("\n", lignes);
    }
}
public partial class Operations
{
    public static void Valider(Achat a)
    {
        Texte(a.Nom);
        Montant(a.Prix);
        Verifier(a.NatureAchat is "Essentiel" or "Facultatif", "Nature invalide.");
    }
    public void ConfirmerAchat(Achat a, DateTime date, string mode)
    {
        Valider(a);
        if (a.IdAchat != 0)
            a = Ouvert(a.IdAchat);
        else
            a = a with
            {
                DateAjout = DateTime.UtcNow
            };
        int id = Sauver(new Depense(0, a.Nom, a.Prix, date, mode, a.Description, a.IdCategorie));
        repo.Ecrire(a with
        {
            Statut = "Confirmé",
            DateDecision = DateTime.UtcNow,
            IdDepense = id
        });
    }
    Achat Ouvert(int id) => etat.Achats.SingleOrDefault(a => a.IdAchat == id && a.Statut is "En réflexion" or "Reporté")
        ?? throw new InvalidOperationException("Achat déjà clôturé ou introuvable.");
}
