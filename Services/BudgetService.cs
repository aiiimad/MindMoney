namespace MindMoney;

public record SuiviBudget(Budget Budget, string Nom, decimal Consomme)
{
    public decimal Reste => Budget.MontantLimite - Consomme;
    public decimal Pourcentage => Consomme * 100 / Budget.MontantLimite;
    public string Etat => Pourcentage switch { < 80 => "Maîtrisé", < 100 => "Avertissement", 100 => "Entièrement consommé", _ => "Dépassement" };
}
public partial class Situation
{
    public SuiviBudget Suivi(Budget b) => new(b, Categorie(b.IdCategorie), Depenses
        .Where(d => d.DateDepense.Month == b.Mois && d.DateDepense.Year == b.Annee && (b.IdCategorie == null || b.IdCategorie == d.IdCategorie)).Sum(d => d.Montant));
    public IEnumerable<SuiviBudget> DuMois(DateTime date) => Budgets.Where(b => b.Annee == date.Year && b.Mois == date.Month).Select(Suivi);
}
public partial class Operations
{
    public int Sauver(Budget b, bool supprimer = false)
    {
        Montant(b.MontantLimite);
        Verifier(b.Mois is >= 1 and <= 12 && b.Annee is >= 1 and <= 9999, "Mois ou année invalide.");
        return repo.Ecrire(b, supprimer);
    }
}
