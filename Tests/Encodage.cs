using Microsoft.Data.SqlClient;
using MindMoney;

public partial class Parcours
{
    [Fact]
    public void ReparerAncienImportEtAccepterLesEspeces()
    {
        using (var cn = new SqlConnection(new SqlConnectionStringBuilder
        {
            DataSource = new DatabaseConnection().Instance,
            InitialCatalog = nom, IntegratedSecurity = true, TrustServerCertificate = true
        }.ConnectionString))
        {
            cn.Open();
            // Reproduire l'import historique uniquement dans la base temporaire du test.
            var schema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Database", "schema.sql"));
            string ancien = schema.Replace("é", "\u00C3\u00A9").Replace("è", "\u00C3\u00A8");
            using var commande = new SqlCommand("""
                ALTER TABLE dbo.Depenses DROP CONSTRAINT MM_Depenses_2;
                ALTER TABLE dbo.Objectifs DROP CONSTRAINT MM_Objectifs_4;
                ALTER TABLE dbo.AchatsEnvisages DROP CONSTRAINT MM_AchatsEnvisages_5;
                UPDATE dbo.Categories SET Nom=N'Sant'+NCHAR(195)+NCHAR(169) WHERE Nom=N'Santé';
                UPDATE dbo.Categories SET Nom=NCHAR(195)+NCHAR(8240)+N'tudes' WHERE Nom=N'Études';
                """, cn);
            commande.ExecuteNonQuery();
            commande.CommandText = ancien;
            commande.ExecuteNonQuery();
        }

        var depense = new Depense(0, "Café", 12.50m, jour, "Espèces", null, cat);
        var erreur = Assert.Throws<SqlException>(() => Faire(o => o.Sauver(depense)));
        Assert.Equal(547, erreur.Number);
        Assert.Contains("paiement", FinanceService.Erreur(erreur));
        service.Initialiser();
        service.Initialiser();
        var s = Faire(o => o.Sauver(depense));
        Assert.Equal("Espèces", s.Depenses.Single().ModePaiement);
        Assert.Contains(s.Categories, c => c.Nom == "Santé");
        Assert.Contains(s.Categories, c => c.Nom == "Études");
        var p = Faire(o => o.Sauver(Projet())).Projets.Single();
        Faire(o => o.Annuler(p.IdObjectif));
        var a = new Achat(0, "Thé", 5, "Facultatif", DateTime.UtcNow, null, "En réflexion", null, cat, null);
        Assert.Single(Faire(o => o.Sauver(a)).Achats);
    }
}
