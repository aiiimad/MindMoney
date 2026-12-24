namespace MindMoney;

public record LigneAchat(Achat Achat, string Categorie) : System.ComponentModel.INotifyPropertyChanged
{
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    public void Actualiser() => PropertyChanged?.Invoke(this, new(nameof(Delai)));
    public DateTime Ajout => DateTime.SpecifyKind(Achat.DateAjout, DateTimeKind.Utc).ToLocalTime();
    public string Delai => Situation.Delai(Achat, DateTime.UtcNow);
}
public partial class Situation
{
    public static string Delai(Achat a, DateTime utc)
    {
        if (a.NatureAchat != "Facultatif" || a.Statut is "Confirmé" or "Abandonné")
            return "—";
        var reste = a.DateAjout.AddHours(48) - utc;
        return reste <= TimeSpan.Zero ? "Terminé" : $"{(int)reste.TotalHours} h {reste.Minutes:00} min";
    }
    public decimal Evite => Achats.Where(a => a.Statut == "Abandonné").Sum(a => a.Prix);
}
public partial class Operations
{
    public int Sauver(Achat a, bool supprimer = false)
    {
        if (supprimer)
        {
            Verifier(etat.Achats.Any(x => x.IdAchat == a.IdAchat && x.Statut != "Confirmé"), "Suppression impossible pour un achat confirmé.");
            return repo.Ecrire(a, true);
        }
        Valider(a);
        var ancien = a.IdAchat == 0 ? null : Ouvert(a.IdAchat);
        return repo.Ecrire(a with
        {
            Nom = a.Nom.Trim(),
            DateAjout = ancien?.DateAjout ?? DateTime.UtcNow,
            DateDecision = ancien?.DateDecision,
            Statut = ancien?.Statut ?? "En réflexion",
            IdDepense = null
        });
    }
    public void Decider(Achat a, string choix)
    {
        Verifier(choix is "Reporté" or "Abandonné", "Choix invalide.");
        if (a.IdAchat != 0)
            a = Ouvert(a.IdAchat);
        else
            a = a with
            {
                DateAjout = DateTime.UtcNow
            };
        Valider(a);
        repo.Ecrire(a with
        {
            Statut = choix,
            DateDecision = DateTime.UtcNow,
            IdDepense = null
        });
    }
}

