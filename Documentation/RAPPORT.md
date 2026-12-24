# MindMoney • Rapport de réalisation

EMSI, Programmation .NET, 4IIR groupe 11, année 2026–2027  
EL MATLINI Othmane & Aimad CHARAF

## Problématique

Comment savoir si un achat reste compatible avec un projet futur lorsque l’argent réservé figure encore dans le solde ? MindMoney rend visibles les flux mensuels, le solde cumulé et les engagements d’épargne. Son second objectif est d’introduire un temps de réflexion avant la dépense.

## Démarche

L’analyse des 19 pages du cahier des charges a conduit à conserver sept tables et une application locale mono-utilisateur. Le développement suit les douze phases décrites dans SUIVI_PROJET.md. WPF associe des composants XAML réutilisables et des gestionnaires C#. Les traitements SQL sont regroupés dans un dépôt ADO.NET. L’architecture et les diagrammes figurent dans ARCHITECTURE.md.

## Résultats par besoin

| Périmètre | Réalisation |
|---|---|
| BF01 à BF06 | Navigation, périodes, revenus, dépenses, catégories, recherche, tri, budgets avec quatre seuils. |
| BF07 à BF09 | Cartes de projets, versements, historiques, financement, réalisation et annulation. Prévision sur trois mois. |
| BF10 et BF11 | Simulation, projection des plafonds, décisions et délai de 48 h persistant. |
| BF12 à BF14 | Histogrammes et anneau WPF, ratios mensuels, alertes internes et observations conditionnelles. |
| BF15 | Export des deux journaux et du rapport statistique au format CSV UTF-8. |

## Analyse d’un cas vérifié

Sur une base de test, 7 000 DH de revenus et 6 000 DH réservés laissent 1 000 DH disponibles. Une dépense finale de 5 800 DH fait passer le total à 1 200 DH. Le projet réalisé sort de la réserve. Les 200 DH inutilisés redeviennent disponibles. La seconde réalisation est refusée et la dépense protégée.

Une deuxième expérience simule un achat à 600 DH. Aucun mouvement ne persiste pendant la simulation. L’abandon augmente le cumul potentiel évité de 600 DH et laisse le disponible inchangé. Le test d’interruption de conversion vérifie que les deux écritures SQL sont annulées ensemble.

## Validation et perspectives

La suite de 12 tests inclut des opérations sur des bases LocalDB éphémères et un redémarrage de l’application. Les neuf vues ont été rendues à deux tailles. TESTS.md distingue les résultats mesurés et la recette interactive restante.

Les prévisions supposent que les mouvements saisis sont représentatifs. Le logiciel ne déduit pas les opérations oubliées. Les évolutions prioritaires seraient la pagination des historiques, une sauvegarde guidée et une validation ergonomique sur plusieurs résolutions et niveaux de zoom.
