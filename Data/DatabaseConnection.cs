using System.Data;
using System.IO;
using Microsoft.Data.SqlClient;

namespace MindMoney;

public class DatabaseConnection(string catalogue = "MindMoneyDB")
{
    public string Instance { get; init; } = Environment.GetEnvironmentVariable("MINDMONEY_INSTANCE") ?? @"(localdb)\MSSQLLocalDB";

    private SqlConnection Ouvrir(string baseSql)
    {
        var chaine = new SqlConnectionStringBuilder
        {
            DataSource = Instance,
            InitialCatalog = baseSql,
            IntegratedSecurity = true,
            TrustServerCertificate = true,
            ConnectTimeout = 15,
            ApplicationName = "MindMoney"
        };
        var connexion = new SqlConnection(chaine.ConnectionString);
        try
        {
            connexion.Open();
            return connexion;
        }
        catch { connexion.Dispose(); throw; }
    }

    public void Initialiser()
    {
        using var master = Ouvrir("master");
        using var verifier = new SqlCommand("SELECT DB_ID(@nom)", master);
        verifier.Parameters.AddWithValue("@nom", catalogue);
        using SqlDataReader lecteur = verifier.ExecuteReader();
        lecteur.Read();
        bool creer = lecteur.IsDBNull(0);
        lecteur.Close();
        if (creer)
        {
            using var constructeur = new SqlCommandBuilder();
            var sql = "CREATE DATABASE " + constructeur.QuoteIdentifier(catalogue);
            // Les instances LocalDB d'un profil partagent le même répertoire MDF par défaut.
            if (catalogue == "MindMoneyDB" && !Instance.Equals(@"(localdb)\MSSQLLocalDB", StringComparison.OrdinalIgnoreCase))
            {
                string dossier = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MindMoney");
                Directory.CreateDirectory(dossier);
                string chemin = Path.Combine(dossier, $"MindMoneyDB_{Guid.NewGuid():N}").Replace("'", "''");
                // CREATE DATABASE attend des littéraux de chemin. Seuls le profil Windows et un GUID sont utilisés.
                sql += $" ON PRIMARY (NAME=MindMoneyData, FILENAME=N'{chemin}.mdf')" +
                       $" LOG ON (NAME=MindMoneyLog, FILENAME=N'{chemin}.ldf')";
            }
            using var commande = new SqlCommand(sql, master);
            commande.ExecuteNonQuery();
        }
        Transaction(repo =>
        {
            // La réparation et la recréation des contraintes sont atomiques.
            foreach (string fichier in new[] { "repair-encoding.sql", "schema.sql", "seed.sql" })
                repo.Script(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Database", fichier)));
            return true;
        });
    }

    public T Transaction<T>(Func<Repository, T> action)
    {
        using var connexion = Ouvrir(catalogue);
        using SqlTransaction transaction = connexion.BeginTransaction(IsolationLevel.Serializable);
        var resultat = action(new Repository(connexion, transaction));
        transaction.Commit();
        return resultat; // Dispose annule toute transaction interrompue avant Commit.
    }
}
