using Microsoft.Data.SqlClient;
using MindMoney;

public partial class Parcours : IDisposable
{
    readonly string nom = "MindMoneyTest_" + Guid.NewGuid().ToString("N");
    readonly FinanceService service;
    readonly int cat;
    readonly DateTime jour = DateTime.Today;
    public Parcours()
    {
        service = new(new DatabaseConnection(nom));
        service.Initialiser();
        service.Initialiser();
        cat = service.Lire().Categories.First().IdCategorie;
    }
    public void Dispose()
    {
        // Base éphémère créée exclusivement pour ce test, sans nom configurable.
        using var cn = new SqlConnection(new SqlConnectionStringBuilder
        {
            DataSource = new DatabaseConnection().Instance,
            InitialCatalog = "master",
            IntegratedSecurity = true,
            TrustServerCertificate = true
        }.ConnectionString);
        cn.Open();
        using var cmd = new SqlCommand($"ALTER DATABASE [{nom}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{nom}]", cn);
        cmd.ExecuteNonQuery();
    }
    Situation Faire(Action<Operations> action) => service.Executer(action);
    void Refus(Action<Operations> action) => Assert.Throws<InvalidOperationException>(() => Faire(action));
    Revenu Salaire(decimal montant = 3000) => new(0, "Bourse", montant, jour, null);
    Objectif Projet(decimal cible = 6000) => new(0, "Ordinateur", "Ordinateur", cible, jour, jour.AddMonths(6), "Haute", null, "En cours", null);

    [Fact]
    public void RedemarrageWpf()
    {
#if DEBUG
        string exe = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\bin\Debug\net10.0-windows\MindMoney.exe"));
        foreach (string action in new[] { "--test-ecriture", "--test-lecture" })
        {
            using var processus = System.Diagnostics.Process.Start(exe, action + " " + nom.Split('_')[1])!;
            Assert.True(processus.WaitForExit(30000));
            Assert.Equal(0, processus.ExitCode);
        }
#else
        Faire(o=>o.Sauver(Salaire()));
        Assert.Equal(3000,new FinanceService(new DatabaseConnection(nom)).Lire().Total);
#endif
    }

    [Fact]
    public void Gestion()
    {
        var s = service.Lire();
        Assert.Equal(9, s.Categories.Count);
        Assert.Equal(0, s.Total);
        Assert.Null(s.Prevoir());
        Assert.Throws<SqlException>(() => Faire(o => o.Sauver(new Categorie(0, "  traNSPort ", null))));
        var d = new Depense(0, "Déjeuner", 45, jour, "Espèces", null, cat);
        Refus(o => o.Sauver(d with { Montant = -1 }));
        d = Faire(o => o.Sauver(d)).Depenses.Single();
        Assert.Equal(-45, service.Lire().Disponible);
        Refus(o => o.Sauver(s.Categories.First(), true));
        Assert.Equal(-60, Faire(o => o.Sauver(d with { Montant = 60 })).Total);
        var b = new Budget(0, jour.Month, jour.Year, 50, null);
        Assert.Equal("Dépassement", Faire(o => o.Sauver(b)).DuMois(jour).Single().Etat);
        Assert.Throws<SqlException>(() => Faire(o => o.Sauver(b)));
        Assert.Empty(Faire(o => o.Sauver(d, true)).Depenses);
        Assert.Equal(3000, Faire(o => o.Sauver(Salaire())).Total);
        var autre = new FinanceService(new DatabaseConnection(nom));
        autre.Initialiser();
        Assert.Equal(3000, autre.Lire().Total);
    }

    [Fact]
    public void Epargne()
    {
        Faire(o => o.Sauver(Salaire()));
        Refus(o => o.Sauver(Projet() with { DateFin = jour }));
        var s = Faire(o => o.Sauver(Projet()));
        Assert.Equal(1000, s.Besoin);
        var id = s.Projets.Single().IdObjectif;
        var v = new Versement(0, 1500, jour, id);
        Refus(o => o.Sauver(v with { Montant = 3001 }));
        s = Faire(o => o.Sauver(v));
        Assert.Equal(25, s.Suivre(s.Projets.Single()).Pourcentage);
        v = s.Versements.Single();
        Assert.Equal(0, Faire(o => o.Sauver(v with { Montant = 3000 })).Disponible);
        Assert.Throws<RisqueReserve>(() => Faire(o => o.Sauver(s.Revenus.Single(), true)));
        Faire(o => o.Sauver(Salaire(4000)));
        Refus(o => o.Sauver(v with { IdVersement = 0, Montant = 3001 }));
        s = Faire(o => o.Sauver(v with { IdVersement = 0, Montant = 3000 }));
        Assert.Equal("Atteint", s.Projets.Single().Statut);
        Assert.Equal(1000, s.Disponible);
        s = Faire(o => o.Realiser(id, 5800, cat, jour, "Espèces"));
        Assert.Equal(1200, s.Disponible);
        Assert.Equal(0, s.Reserve);
        Refus(o => o.Realiser(id, 5800, cat, jour, "Espèces"));
        Refus(o => o.Sauver(s.Depenses.Single(), true));
        Refus(o => o.Sauver(v, true));
        int second = Faire(o => o.Sauver(Projet())).Actifs.Single().IdObjectif;
        Faire(o => o.Sauver(new Versement(0, 100, jour, second)));
        Assert.Equal(1200, Faire(o => o.Annuler(second)).Disponible);
        Assert.Equal(3, service.Lire().Versements.Count);
    }
}

