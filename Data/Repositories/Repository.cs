using System.Data;
using Microsoft.Data.SqlClient;

namespace MindMoney;

// Les noms SQL viennent exclusivement des sept records, jamais des champs de saisie.
public class Repository(SqlConnection connexion, SqlTransaction transaction)
{
    static readonly Dictionary<Type, string> Tables = new()
    {
        [typeof(Categorie)] = "Categories",
        [typeof(Depense)] = "Depenses",
        [typeof(Revenu)] = "Revenus",
        [typeof(Budget)] = "Budgets",
        [typeof(Objectif)] = "Objectifs",
        [typeof(Versement)] = "Versements",
        [typeof(Achat)] = "AchatsEnvisages"
    };

    internal void Script(string sql)
    {
        using var commande = new SqlCommand(sql, connexion, transaction);
        commande.ExecuteNonQuery();
    }

    public List<T> Lire<T>()
    {
        var constructeur = typeof(T).GetConstructors().Single();
        var noms = constructeur.GetParameters().Select(p => p.Name!).ToArray();
        using var commande = new SqlCommand($"SELECT {string.Join(",", noms)} FROM dbo.{Tables[typeof(T)]} ORDER BY {noms[0]} DESC", connexion, transaction);
        using var adaptateur = new SqlDataAdapter(commande);
        var table = new DataTable();
        adaptateur.Fill(table);
        return table.AsEnumerable().Select(ligne => (T)constructeur.Invoke(
            noms.Select(n => ligne.IsNull(n) ? null : ligne[n]).ToArray())).ToList();
    }

    internal int Ecrire<T>(T valeur, bool supprimer = false)
    {
        var type = typeof(T);
        string table = "dbo." + Tables[type];
        var noms = type.GetConstructors().Single().GetParameters().Select(p => p.Name!).ToArray();
        string cle = noms[0];
        var champs = noms.Skip(1);
        using var commande = new SqlCommand("", connexion, transaction);
        foreach (string nom in noms)
        {
            var propriete = type.GetProperty(nom)!;
            var parametre = commande.Parameters.AddWithValue("@" + nom, propriete.GetValue(valeur) ?? DBNull.Value);
            if (nom is "DateDecision" or "DateAjout")
                parametre.SqlDbType = SqlDbType.DateTime2;
            else if (propriete.PropertyType == typeof(DateTime))
                parametre.SqlDbType = SqlDbType.Date;
        }
        int id = (int)commande.Parameters["@" + cle].Value;
        if (supprimer)
            commande.CommandText = $"DELETE FROM {table} OUTPUT DELETED.{cle} WHERE {cle}=@{cle}";
        else if (id == 0)
            commande.CommandText = $"INSERT INTO {table} ({string.Join(",", champs)}) OUTPUT INSERTED.{cle} VALUES ({string.Join(",", champs.Select(n => "@" + n))})";
        else
            commande.CommandText = $"UPDATE {table} SET {string.Join(",", champs.Select(n => n + "=@" + n))} OUTPUT INSERTED.{cle} WHERE {cle}=@{cle}";
        return commande.ExecuteScalar() as int? ?? throw new InvalidOperationException("Ligne introuvable. Actualisez les données.");
    }
}
