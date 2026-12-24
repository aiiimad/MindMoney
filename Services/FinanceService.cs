using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace MindMoney;

public partial class Situation
{
    public List<Categorie> Categories { get; } = [];
    public List<Depense> Depenses { get; } = [];
    public List<Revenu> Revenus { get; } = [];
    public List<Budget> Budgets { get; } = [];
    public List<Objectif> Projets { get; } = [];
    public List<Versement> Versements { get; } = [];
    public List<Achat> Achats { get; } = [];

    public Situation()
    {
    }
    public Situation(Repository r)
    {
        Categories = r.Lire<Categorie>();
        Depenses = r.Lire<Depense>();
        Revenus = r.Lire<Revenu>();
        Budgets = r.Lire<Budget>();
        Projets = r.Lire<Objectif>();
        Versements = r.Lire<Versement>();
        Achats = r.Lire<Achat>();
    }
    public string Categorie(int? id) => id == null ? "Global" : Categories.Single(c => c.IdCategorie == id).Nom;
    public decimal Total => Revenus.Sum(r => r.Montant) - Depenses.Sum(d => d.Montant);
    public IEnumerable<Objectif> Actifs => Projets.Where(p => p.Statut is "En cours" or "Atteint");
    public decimal Capital(Objectif p) => Versements.Where(v => v.IdObjectif == p.IdObjectif).Sum(v => v.Montant);
    public decimal Reserve => Actifs.Sum(Capital);
    public decimal Disponible => Total - Reserve;
    public static DateTime Mois(DateTime date) => new(date.Year, date.Month, 1);
    public static string Dh(decimal valeur) => $"{valeur:N2} DH";
}

public class RisqueReserve(string message) : Exception(message);

public class FinanceService(DatabaseConnection db)
{
    public Situation Lire() => db.Transaction(r => new Situation(r));
    public void Initialiser() => db.Initialiser();

    // Relire dans la transaction évite de valider un versement sur un ancien solde.
    public Situation Executer(Action<Operations> action, bool accepterRisque = false) =>
        db.Transaction(repo =>
        {
            var avant = new Situation(repo);
            action(new Operations(repo, avant));
            var apres = new Situation(repo);
            if (!accepterRisque && apres.Reserve > 0 && apres.Disponible < 0 && apres.Disponible < avant.Disponible)
                throw new RisqueReserve($"Disponible après opération : {Situation.Dh(apres.Disponible)}. Vos réserves ne seraient plus couvertes. Choisissez Non pour réduire un versement ou corriger la saisie. Continuer malgré ce déficit ?");
            return apres;
        });

    public static string Erreur(Exception e) => e switch
    {
        SqlException { Number: 2601 or 2627 } => "Ce nom de catégorie ou ce budget mensuel existe déjà.",
        SqlException { Number: 547 } sql when sql.Message.Contains("MM_Depenses_2") =>
            "Mode de paiement refusé par la base. Redémarrez MindMoney pour actualiser les modes acceptés.",
        SqlException { Number: 547 } sql => $"La base a refusé cette opération. Détail de la contrainte :\n{sql.Message}",
        SqlException sql => $"SQL Server ({sql.Number}) • Vérifiez MSSQLLocalDB puis réessayez.\n{sql.Message}",
        _ => e.Message
    };
}

public partial class Operations(Repository repo, Situation etat)
{
    public static readonly string[] Modes = ["Espèces", "Carte bancaire", "Virement", "Autre"];
    static void Verifier(bool ok, string message)
    {
        if (!ok)
            throw new InvalidOperationException(message);
    }
    public static void Montant(decimal m) => Verifier(m > 0 && m <= 9999999999.99m && decimal.Round(m, 2) == m, "Saisissez un montant positif avec au plus deux décimales (maximum 9 999 999 999,99 DH).");
    static string Texte(string s, int taille = 150)
    {
        s = s.Trim();
        Verifier(s.Length > 0 && s.Length <= taille, $"Texte obligatoire, limité à {taille} caractères.");
        return s;
    }
    static void DateReelle(DateTime date) => Verifier(date.Date <= DateTime.Today, "La date d’une opération réelle ne peut pas être future.");
    public int Sauver(Categorie c, bool suppression = false)
    {
        string nom = Texte(Regex.Replace(c.Nom, @"\s+", " "), 100);
        if (suppression)
            Verifier(!etat.Depenses.Any(x => x.IdCategorie == c.IdCategorie) && !etat.Budgets.Any(x => x.IdCategorie == c.IdCategorie) && !etat.Achats.Any(x => x.IdCategorie == c.IdCategorie), "Catégorie utilisée par une dépense, un budget ou un achat. Réaffectez les éléments modifiables avant suppression. Les liens historiques sont protégés.");
        return repo.Ecrire(c with
        {
            Nom = nom
        }, suppression);
    }
    public int Sauver(Revenu r, bool suppression = false)
    {
        Montant(r.Montant);
        DateReelle(r.DateRevenu);
        return repo.Ecrire(r with
        {
            Source = Texte(r.Source)
        }, suppression);
    }
    public int Sauver(Depense d, bool suppression = false)
    {
        Montant(d.Montant);
        DateReelle(d.DateDepense);
        Verifier(Modes.Contains(d.ModePaiement), "Choisissez un mode de paiement.");
        Verifier(etat.Categories.Any(c => c.IdCategorie == d.IdCategorie), "Cette catégorie n’existe plus. Actualisez les données et choisissez une catégorie valide.");
        Verifier(!etat.Projets.Any(p => p.IdDepenseRealisation == d.IdDepense) && !etat.Achats.Any(a => a.IdDepense == d.IdDepense), "Dépense liée à un projet réalisé ou à un achat confirmé. Modification et suppression bloquées.");
        return repo.Ecrire(d with
        {
            Titre = Texte(d.Titre)
        }, suppression);
    }
}

