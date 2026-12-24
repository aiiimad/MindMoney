namespace MindMoney;

public partial class Situation
{
    public IEnumerable<string> Insights(DateTime mois)
    {
        var avant = FluxDuMois(mois.AddMonths(-1)).Sorties;
        var actuel = FluxDuMois(mois).Sorties;
        if (avant > 0)
            yield return $"Évolution des dépenses sur un mois : {(actuel - avant) * 100 / avant:+0.##;-0.##;0} %.";
        else
            yield return "Aucune dépense le mois précédent. Comparaison en pourcentage indisponible.";
        if (Repartition(mois).FirstOrDefault() is Poste poste)
            yield return $"{poste.Nom} représente {poste.Part:N1} % des dépenses.";
        foreach (var b in DuMois(mois))
            yield return $"{b.Nom} • Budget utilisé à {b.Pourcentage:N1} %.";
        foreach (var p in Actifs.Where(p => p.Statut == "En cours"))
            yield return $"{p.Nom} • Encore {Dh(Suivre(p).Reste)} à financer.";
        int nb = Achats.Count(a => a.Statut == "Abandonné" && a.NatureAchat == "Facultatif" && a.DateDecision is DateTime date && Mois(DateTime.SpecifyKind(date, DateTimeKind.Utc).ToLocalTime()) == mois);
        if (nb > 0)
            yield return $"Achats facultatifs abandonnés sur la période : {nb}.";
    }
    public IEnumerable<string> Notifications(DateTime utc)
    {
        var jour = utc.ToLocalTime().Date;
        if (Disponible < 0)
            yield return $"Disponible négatif ({Dh(Disponible)}). Vérifiez les opérations et les versements réservés.";
        foreach (var b in DuMois(jour).Where(b => b.Pourcentage >= 80))
            yield return $"{b.Nom} • {b.Etat} ({b.Pourcentage:N1} %).";
        foreach (var p in Actifs)
        {
            if (p.Statut == "Atteint")
                yield return $"{p.Nom} • Objectif atteint, prêt à réaliser.";
            else if (p.DateFin < jour)
                yield return $"{p.Nom} • Échéance dépassée le {p.DateFin:d}.";
            else if (p.DateFin <= jour.AddDays(30))
                yield return $"{p.Nom} • Échéance proche le {p.DateFin:d}.";
        }
        foreach (var a in Achats.Where(a => Delai(a, utc) == "Terminé"))
            yield return $"{a.Nom} • 48 h écoulées. Confirmez, reportez ou abandonnez dans la Wishlist.";
    }
}
