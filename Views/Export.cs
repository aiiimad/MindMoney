using Microsoft.Win32;
using System.IO;
using System.Text;

namespace MindMoney;

public partial class MainWindow
{
    static void Exporter(string nom, IEnumerable<object?[]> lignes)
    {
        var dialogue = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = $"MindMoney-{nom}.csv" };
        if (dialogue.ShowDialog() != true)
            return;
        using var sortie = new StreamWriter(dialogue.FileName, false, new UTF8Encoding(true));
        foreach (var ligne in lignes)
            sortie.WriteLine(string.Join(";", ligne.Select(Cellule)));
    }

    internal static string Cellule(object? valeur)
    {
        string texte = valeur?.ToString() ?? "";
        if (valeur is string && texte.TrimStart().FirstOrDefault() is '=' or '+' or '-' or '@')
            texte = "'" + texte;
        return "\"" + texte.Replace("\"", "\"\"") + "\"";
    }
    void ExporterStats(List<Flux> flux, List<Poste> postes)
    {
        var lignes = new List<object?[]> { new object[] { "Mois", "Revenus DH", "Dépenses DH" } };
        foreach (var f in flux)
            lignes.Add([f.Date.ToString("yyyy-MM"), f.Entrees, f.Sorties]);
        lignes.Add(["Catégorie", "Montant DH", "Part %"]);
        foreach (var p in postes)
            lignes.Add([p.Nom, p.Total, p.Part]);
        lignes.Add(["Moyenne DH", etat.Moyenne(periode)]);
        foreach (var d in etat.Decisions())
            lignes.Add([d.Key, d.Value]);
        foreach (var p in etat.Projets)
            lignes.Add([p.Nom, p.Statut, etat.Suivre(p).Pourcentage, "%"]);
        Exporter("statistiques", lignes);
    }
    static void ExporterJournal(GestionView vue, bool depense)
    {
        var lignes = new List<object?[]>();
        lignes.Add(depense ? ["Date", "Titre", "DH", "Catégorie", "Paiement", "Description"] : ["Date", "Source", "DH", "Description"]);
        foreach (var item in vue.Table.Items)
        {
            if (item is LigneDepense l)
                lignes.Add([l.D.DateDepense.ToString("d"), l.D.Titre, l.D.Montant, l.Categorie, l.D.ModePaiement, l.D.Description]);
            if (item is Revenu r)
                lignes.Add([r.DateRevenu.ToString("d"), r.Source, r.Montant, r.Description]);
        }
        Exporter(depense ? "depenses" : "revenus", lignes);
    }
}
