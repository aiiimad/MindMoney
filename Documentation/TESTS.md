# Vérifications du 24 décembre 2026

Windows, .NET SDK 10.0.402, SQL Server LocalDB 17.0.1000.7. Restauration et compilation réussies avec zéro erreur et zéro avertissement. Publication Release dans bin/Livraison. La base principale contient uniquement les catégories de départ au moment de la livraison.

## Reproduire

```powershell
dotnet restore
dotnet build
dotnet test --no-build
dotnet run --project MindMoney.csproj --no-restore -- --verifier
```

Les **12 cas xUnit** passent. Un parcours comporte plusieurs assertions. Les tests SQL créent des bases MindMoneyTest_ suivies d’un GUID et les suppriment à la fin. Le test de redémarrage Debug exécute deux processus distincts. Le mode --verifier est réservé à Debug. Il initialise LocalDB, puis remplace en mémoire les données affichées par des exemples fictifs sans écriture financière. Les 18 captures et le journal se trouvent dans bin/Debug/net10.0-windows/Verification.

| Test | Résultat observé |
|---|---|
| T01 | Dépense de 45 enregistrée, disponible à −45. |
| T02 | Montant négatif rejeté par le service. |
| T03 | Montant modifié à 60, solde à −60. |
| T04 | Dialogue Windows testé sur la version Release. Non conserve 60 DH en base. Oui supprime la dépense, somme contrôlée à 0 DH. |
| T05 | Revenu de 3 000, total de 3 000 après retrait de la dépense. |
| T06 | Dépenses de 60 pour 50 de plafond, état Dépassement. Tests distincts à 79, 80, 100 et 101 %. Un avertissement orange apparaît sur la capture du tableau de bord. |
| T07 | Cible de 6 000 à six mois, besoin mensuel de 1 000. |
| T08 | Versement de 1 500, progression de 25 %. Modification à 3 000 autorisée avec l’ancien montant. |
| T09 | Capital de 6 000, statut Atteint et réserve maintenue. |
| T10 | Simulation de chaussures à 600, disponible inchangé à 3 000 et liste SQL vide. |
| T11 | Confirmation unique, disponible à 2 400. Une nouvelle tentative est refusée. |
| T12 | Abandon compté pour 600 potentiellement évités, disponible inchangé. |
| T13 | Coût réel de 5 800 sur un total de 7 000. Reste 1 200, réserve nulle. |
| T14 | Annulation du second projet, retour à 1 200 disponibles et historique conservé. |
| T15 | Deux lancements Debug, revenu de 123,45 retrouvé au second démarrage. |
| T16 | Instance LocalDB inexistante, exception SQL interceptée et message français avec MSSQLLocalDB. Le clic Réessayer reste manuel. |
| T17 | 47 h encore en attente, délai terminé à 48 h. Une entrée de 49 h déclenche l’alerte. |

## Contrôles complémentaires

Un parcours supplémentaire par Windows UI Automation a piloté les boutons Ajouter, Modifier et Supprimer sur une instance temporaire distincte. Les montants ont été vérifiés par sqlcmd à chaque étape de T01, T03 et T04. Cette vérification a révélé une collision de nom de fichier MDF entre deux instances. Les bases personnalisées utilisent désormais des fichiers uniques et les douze tests passent de nouveau après correction.

Les tests couvrent aussi la double initialisation, un historique vide, les doublons de catégorie avec casse et espaces, les doublons de budget global et catégoriel, les références protégées, les dates invalides, les dépassements du disponible et de la cible, la baisse de réserve après suppression, la double réalisation, la tentative de suppression d’une dépense liée, l’alerte de déficit et le rollback après interruption volontaire d’une confirmation. Une capacité de 500 pour un besoin de 1 000 donne une marge de −500 et une suggestion de report.

Les neuf écrans ont été rendus en 1 200 × 670 et 900 × 560 unités WPF. Le contrôle sélectionne également la première ligne des grilles contenant des données. La revue visuelle a conduit à corriger les libellés du menu et les indications de date.

## Recette interactive restante

1. Sur une instance de démonstration, suivre le scénario du README. Tester les saisies clavier et les MessageBox en choisissant successivement Non et Oui, y compris le déficit de réserve.
2. Combiner catégorie, date, montant, paiement et titre. Trier par montant puis réinitialiser. Exporter un nom contenant des guillemets, une virgule, un accent et un point-virgule. Rouvrir les trois CSV et contrôler le séparateur.
3. Vérifier le défilement à 1280 × 720 avec mise à l’échelle Windows à 125 % et 150 %. Tester le calendrier, le contraste et la navigation clavier.
4. Pour tester la reprise, lancer depuis un terminal configuré pour une instance de test inexistante, créer puis démarrer cette instance et cliquer sur Réessayer. Ne jamais arrêter une instance utilisée par un autre travail.

Les tests automatisés ne pilotent pas tous les clics de ces scénarios.

