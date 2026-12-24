namespace MindMoney;

public record Progression(Objectif Projet, decimal Economise, DateTime AujourdHui)
{
    public decimal Reste => Math.Max(0, Projet.MontantCible - Economise);
    public decimal Pourcentage => Economise * 100 / Projet.MontantCible;
    public decimal Mensuel
    {
        get
        {
            if (Projet.Statut is "Réalisé" or "Annulé")
                return 0;
            var debut = Projet.DateDebut > AujourdHui ? Projet.DateDebut : AujourdHui;
            var fin = Projet.DateFin;
            int mois = Math.Max(1, (fin.Year - debut.Year) * 12 + fin.Month - debut.Month);
            return Reste / mois;
        }
    }
}
public record Estimation(decimal Revenus, decimal Depenses, decimal Besoin)
{
    public decimal Capacite => Revenus - Depenses;
    public decimal Marge => Capacite - Besoin;
}
public partial class Situation
{
    public Progression Suivre(Objectif p) => new(p, Capital(p), DateTime.Today);
    public decimal Besoin => Actifs.Sum(p => Suivre(p).Mensuel);
    public Estimation? Prevoir()
    {
        var mois = Mois(DateTime.Today);
        decimal entrees = 0, sorties = 0;
        for (int i = 1; i <= 3; i++)
        {
            var periode = mois.AddMonths(-i);
            var revenus = Revenus.Where(r => Mois(r.DateRevenu) == periode).Sum(r => r.Montant);
            var depenses = Depenses.Where(d => Mois(d.DateDepense) == periode).Sum(d => d.Montant);
            if (revenus == 0 && depenses == 0)
                return null;
            entrees += revenus;
            sorties += depenses;
        }
        return new(entrees / 3, sorties / 3, Besoin);
    }
    public string Plan()
    {
        var estimation = Prevoir();
        string texte = $"Besoin mensuel des projets actifs : {Dh(Besoin)}. Historique des trois derniers mois complets. ";
        if (estimation == null)
            return texte + "Estimation indisponible";
        return texte + $"Revenus moyens {Dh(estimation.Revenus)} • Dépenses moyennes {Dh(estimation.Depenses)} • Capacité estimée {Dh(estimation.Capacite)} • Marge estimée {Dh(estimation.Marge)}."
            + (estimation.Marge < 0 ? " Repoussez une échéance, revoyez le coût du projet ou réduisez vos dépenses facultatives." : "");
    }
}
public partial class Operations
{
    Objectif Actif(int id) => etat.Actifs.SingleOrDefault(p => p.IdObjectif == id) ?? throw new InvalidOperationException("Projet clôturé ou introuvable.");
    public int Sauver(Objectif p, bool supprimer = false)
    {
        var actuel = p.IdObjectif == 0 ? null : Actif(p.IdObjectif);
        if (supprimer)
        {
            Verifier(actuel != null && etat.Capital(p) == 0, "Annulez le projet pour libérer la réserve et conserver son historique.");
            return repo.Ecrire(p, true);
        }
        Montant(p.MontantCible);
        Verifier(p.DateFin.Date > p.DateDebut.Date, "La fin doit être postérieure au début.");
        Verifier(!etat.Versements.Any(v => v.IdObjectif == p.IdObjectif && v.DateVersement < p.DateDebut), "Un versement précède cette date de début.");
        decimal capital = etat.Capital(p);
        Verifier(capital <= p.MontantCible, "Cible inférieure au capital déjà réservé.");
        return repo.Ecrire(p with
        {
            Nom = Texte(p.Nom),
            TypeProjet = Texte(p.TypeProjet, 50),
            Statut = capital == p.MontantCible ? "Atteint" : "En cours",
            IdDepenseRealisation = null
        });
    }
    public int Sauver(Versement v, bool supprimer = false)
    {
        var p = Actif(v.IdObjectif);
        decimal ancien = v.IdVersement == 0 ? 0 : etat.Versements.Single(x => x.IdVersement == v.IdVersement && x.IdObjectif == v.IdObjectif).Montant;
        decimal autres = etat.Capital(p) - ancien;
        if (!supprimer)
        {
            Montant(v.Montant);
            DateReelle(v.DateVersement);
            Verifier(v.DateVersement >= p.DateDebut, "Versement antérieur au début du projet.");
            Verifier(v.Montant <= etat.Disponible + ancien, "Solde disponible insuffisant.");
            Verifier(autres + v.Montant <= p.MontantCible, "Versement supérieur au reste à financer.");
        }
        var id = repo.Ecrire(v, supprimer);
        decimal nouveau = autres + (supprimer ? 0 : v.Montant);
        repo.Ecrire(p with
        {
            Statut = nouveau == p.MontantCible ? "Atteint" : "En cours"
        });
        return id;
    }
    public void Annuler(int id) => repo.Ecrire(Actif(id) with { Statut = "Annulé" });
    public void Realiser(int id, decimal prix, int categorie, DateTime date, string mode)
    {
        var p = Actif(id);
        Verifier(p.Statut == "Atteint", "Terminez le financement avant la réalisation.");
        Verifier(date >= p.DateDebut && !etat.Versements.Any(v => v.IdObjectif == id && v.DateVersement > date), "La réalisation doit suivre les versements.");
        int depense = Sauver(new Depense(0, p.Nom, prix, date, mode, p.Description, categorie));
        repo.Ecrire(p with
        {
            Statut = "Réalisé",
            IdDepenseRealisation = depense
        });
    }
}
