namespace MindMoney;

public record Flux(DateTime Date, decimal Entrees, decimal Sorties);
public record Poste(string Nom, decimal Total, decimal Part);
public record Transaction(DateTime Date, string Nom, decimal Valeur);

public partial class Situation
{
    public Flux FluxDuMois(DateTime mois) => new(mois, Revenus.Where(r => Mois(r.DateRevenu) == mois).Sum(r => r.Montant),
        Depenses.Where(d => Mois(d.DateDepense) == mois).Sum(d => d.Montant));
    public List<Poste> Repartition(DateTime mois)
    {
        var depenses = Depenses.Where(d => Mois(d.DateDepense) == mois).ToList();
        decimal total = depenses.Sum(d => d.Montant);
        return depenses.GroupBy(d => d.IdCategorie).Select(g => new Poste(Categorie(g.Key), g.Sum(d => d.Montant), g.Sum(d => d.Montant) * 100 / total))
            .OrderByDescending(p => p.Total).ToList();
    }
    public IEnumerable<Transaction> Journal(DateTime mois) => Depenses.Select(d => new Transaction(d.DateDepense, d.Titre, -d.Montant))
        .Concat(Revenus.Select(r => new Transaction(r.DateRevenu, r.Source, r.Montant))).Where(t => Mois(t.Date) == mois).OrderByDescending(t => t.Date);
    public decimal Moyenne(DateTime mois) => Depenses.Where(d => Mois(d.DateDepense) == mois).Select(d => d.Montant).DefaultIfEmpty().Average();
    public Dictionary<string, decimal> Decisions() => new()
    {
        ["Confirmés"] = Achats.Count(a => a.Statut == "Confirmé"),
        ["Reportés"] = Achats.Count(a => a.Statut == "Reporté"),
        ["Abandonnés"] = Achats.Count(a => a.Statut == "Abandonné"),
        ["Dépenses potentielles évitées (DH)"] = Evite
    };
}
