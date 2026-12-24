namespace MindMoney;

public record Categorie(int IdCategorie, string Nom, string? Description);

public record Depense(int IdDepense, string Titre, decimal Montant, DateTime DateDepense, string ModePaiement, string? Description, int IdCategorie);

public record Revenu(int IdRevenu, string Source, decimal Montant, DateTime DateRevenu, string? Description);

public record Budget(int IdBudget, int Mois, int Annee, decimal MontantLimite, int? IdCategorie);

public record Objectif(int IdObjectif, string Nom, string TypeProjet, decimal MontantCible, DateTime DateDebut, DateTime DateFin, string Priorite, string? Description, string Statut, int? IdDepenseRealisation);

public record Versement(int IdVersement, decimal Montant, DateTime DateVersement, int IdObjectif);

public record Achat(int IdAchat, string Nom, decimal Prix, string NatureAchat, DateTime DateAjout, DateTime? DateDecision, string Statut, string? Description, int IdCategorie, int? IdDepense);
