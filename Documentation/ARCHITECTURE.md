# Architecture de MindMoney

## Trois couches

| Dossier | Responsabilité |
|---|---|
| App, MainWindow, Views | Ressources, navigation, événements, champs et actualisation après validation. |
| Resources/Styles | Theme.xaml, styles des boutons, des grilles, des cartes, du menu et des contrôles. |
| Models | Entites.cs regroupe les sept records C# immuables. Les paramètres de leurs constructeurs reprennent exactement les colonnes. |
| Services | FinanceService coordonne une transaction. Situation expose une photographie des sept listes et les calculs. Operations regroupe les validations et écritures. |
| Data | DatabaseConnection ouvre la connexion et initialise la base. Repositories/Repository assure le CRUD paramétré. |
| Database | schema.sql définit les relations et index. seed.sql initialise les catégories sans données financières. |
| Tests | xUnit, calculs isolés et parcours sur LocalDB. |
| Documentation | Cahier original, schémas, guide, rapport, tests et présentation. |

Deux UserControls réutilisables évitent neuf copies de la même structure XAML. GestionView regroupe formulaire, filtres et grille. AnalyseView organise les indicateurs. Chaque module configure ses champs dans le fichier correspondant de Views. Le mot-clé partial sépare les méthodes d’une même classe par sujet. Les propriétés de modèles restent accessibles au Binding sans imposer un framework MVVM.

## Parcours d’une dépense

1. Le bouton Ajouter de Views/Transactions.cs lit les champs sur le thread WPF. Une modification reprend la clé sélectionnée.
2. MainWindow.Enregistrer désactive les commandes pendant le traitement SQL sur une tâche de fond.
3. FinanceService.Executer ouvre une transaction Serializable et relit les données. Operations.Sauver vérifie le titre, le montant, la date, le paiement et les liens historiques.
4. Repository.Ecrire choisit la table via une liste fermée de types. Il paramètre les valeurs, récupère l’identité via OUTPUT INSERTED et renvoie la clé. La clé zéro distingue une création. Les lectures utilisent SqlDataAdapter, DataTable et le constructeur du record. Un SqlDataReader vérifie la présence de la base.
5. La situation est relue avant Commit. Si une réserve est menacée, une exception annule la transaction. Le choix explicite de poursuivre réexécute l’opération dans une nouvelle transaction. Une erreur ultérieure ne laisse aucune écriture partielle.
6. Le thread WPF affiche de nouvelles ObservableCollection et actualise les alertes. Les écrans non visibles sont reconstruits à la navigation. Le code ne transmet aucun contrôle WPF au thread SQL.

## Relations

```mermaid
erDiagram
    Categories ||--o{ Depenses : classe
    Categories o|--o{ Budgets : cible
    Categories ||--o{ AchatsEnvisages : classe
    Objectifs ||--o{ Versements : recoit
    Depenses o|--o| Objectifs : realise
    Depenses o|--o| AchatsEnvisages : confirme
```

Les clés étrangères utilisent la suppression restrictive. Deux index uniques filtrés séparent les budgets globaux et catégoriels. Les liens vers les dépenses sont uniques lorsqu’ils sont renseignés. Chaque statut de clôture doit correspondre à la présence du lien SQL. La règle de cumul des versements est vérifiée dans la transaction en C#.

## Séquence de réalisation

```mermaid
sequenceDiagram
    actor U as Utilisateur
    participant V as Vue
    participant F as FinanceService
    participant R as Repository
    participant B as LocalDB
    U->>V: Coût réel et confirmation
    V->>F: Realiser
    F->>B: BEGIN TRANSACTION
    F->>R: Relire le projet et les versements
    R->>B: SELECT
    alt Projet atteint et paramètres valides
        F->>R: Créer la dépense
        R->>B: INSERT OUTPUT IdDepense
        F->>R: Associer la dépense et clôturer
        R->>B: UPDATE Objectifs
        F->>B: COMMIT après contrôle des réserves
        F-->>V: Nouvelle situation
    else Erreur ou refus
        F->>B: ROLLBACK par Dispose
        F-->>V: Message explicatif
    end
```

## Règles de calcul

Le total est la différence cumulée des revenus et des dépenses. Les versements des projets en cours ou atteints composent la réserve. Le disponible soustrait cette réserve au total, même si le résultat devient négatif. Modifier un versement restaure son ancien montant dans le disponible et le reste avant contrôle.

La mensualité divise le reste par l’écart en mois calendaires entre la plus tardive des dates de début et d’aujourd’hui et la fin, avec un minimum de un. Un retard devient donc un besoin immédiat. L’échéance proche commence à 30 jours. La prévision exige au moins un mouvement par mois sur les trois mois civils complets précédents. Une simulation retranche une seule fois le prix de la capacité d’un mois type. Le délai de réflexion suit DateAjout en UTC, y compris après report.

## Limites de conception

Le dépôt relit les sept tables pour simplifier les contrôles d’une petite base personnelle. Un historique volumineux justifierait une pagination et des agrégats SQL. Le schéma peut compléter des tables absentes et ses contraintes nommées. Il ne convertit pas automatiquement les colonnes incompatibles d’une ancienne application. Le poste Windows assure l’isolement du profil. Les CSV exportés restent lisibles en clair.
