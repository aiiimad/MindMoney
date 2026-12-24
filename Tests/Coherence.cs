using MindMoney;
using Microsoft.Data.SqlClient;

public class Coherence
{
    [Fact]
    public void IndisponibiliteSQL()
    {
        var db = new DatabaseConnection { Instance = @"(localdb)\MindMoneyInstanceInexistante" };
        var erreur = Assert.Throws<SqlException>(() => db.Initialiser());
        Assert.Contains("MSSQLLocalDB", FinanceService.Erreur(erreur));
    }

    [Fact]
    public void NotificationsEtPlan()
    {
        var s = new Situation();
        DateTime date = DateTime.Today;
        DateTime utc = DateTime.UtcNow;
        s.Achats.Add(new(1, "Casque", 350, "Facultatif", utc.AddHours(-49), null, "En réflexion", null, 1, null));
        Assert.Contains(s.Notifications(utc), x => x.Contains("Casque"));
        for (int i = 1; i <= 3; i++)
        {
            s.Revenus.Add(new(i, "Salaire", 3000, date.AddMonths(-i), null));
            s.Depenses.Add(new(i, "Loyer", 2500, date.AddMonths(-i), "Espèces", null, 1));
        }
        s.Projets.Add(new(1, "PC", "Ordinateur", 6000, date, date.AddMonths(6), "Haute", null, "En cours", null));
        Assert.Equal(-500, s.Prevoir()!.Marge);
        Assert.Contains("Repoussez", s.Plan());
        Assert.Equal(6000, new Progression(s.Projets.Single(), 0, date.AddMonths(7)).Mensuel);
        Assert.Empty(s.Repartition(Situation.Mois(date)));
        Assert.Contains(new Situation().Insights(Situation.Mois(date)), x => x.Contains("indisponible"));
    }
}
public partial class Parcours
{
    [Fact]
    public void CrudEtRollback()
    {
        var c = Faire(o => o.Sauver(new Categorie(0, " Sport   collectif ", null))).Categories.First();
        Assert.Equal("Sport collectif", c.Nom);
        Faire(o => o.Sauver(c with { Nom = "Foot" }));
        Faire(o => o.Sauver(c, true));
        var b = Faire(o => o.Sauver(new Budget(0, jour.Month, jour.Year, 2000, cat))).Budgets.Single();
        Assert.Throws<SqlException>(() => Faire(o => o.Sauver(b with { IdBudget = 0 })));
        Faire(o => o.Sauver(b with { MontantLimite = 3000 }));
        Faire(o => o.Sauver(b, true));
        var r = Faire(o => o.Sauver(Salaire())).Revenus.Single();
        Faire(o => o.Sauver(r with { Montant = 4000 }));
        var p = Faire(o => o.Sauver(Projet(300))).Projets.Single();
        Faire(o => o.Sauver(p with { Nom = "Voyage" }));
        var v = Faire(o => o.Sauver(new Versement(0, 300, jour, p.IdObjectif))).Versements.Single();
        Assert.Equal("En cours", Faire(o => o.Sauver(v, true)).Projets.Single().Statut);
        Faire(o => o.Sauver(p, true));
        Faire(o => o.Sauver(r, true));
        var a = Faire(o => o.Sauver(new Achat(0, "Bus", 5, "Essentiel", DateTime.UtcNow, null, "En réflexion", null, cat, null))).Achats.Single();
        var modifie = Faire(o => o.Sauver(a with { Prix = 6 })).Achats.Single();
        Assert.Equal(a.DateAjout, modifie.DateAjout);
        Assert.Throws<InvalidOperationException>(() => Faire(o =>
        {
            o.ConfirmerAchat(modifie, jour, "Espèces");
            throw new InvalidOperationException("Interruption de test après conversion");
        }));
        Assert.Empty(service.Lire().Depenses);
        Assert.Empty(Faire(o => o.Sauver(modifie, true)).Achats);
    }
}
