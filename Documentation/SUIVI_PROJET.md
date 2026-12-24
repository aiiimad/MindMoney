# Journal MindMoney
1. PDF de 19 pages lu. Dépôt vide, SDK 10 et 11. global.json sélectionne 10.0.402. Solution WPF et SqlClient 6.1.4 compilés sans diagnostic après restauration NuGet hors bac à sable.
2. LocalDB 17 installé après élévation (MSI 1603). DatabaseConnection et Repository ajoutés. SET QUOTED_IDENTIFIER ON corrige l'erreur 1934 des index filtrés. Scripts exécutés deux fois, neuf catégories sur MindMoneyDB et sur MindMoneyTests de l'instance par défaut.
3. GestionView, Transactions, MainWindow et FinanceService. Grille triable, sélection, formulaires, recherche et validation. Contrôle SQL sérialisable du disponible.
4. BudgetService et Budgets. Correction du filtre C#, catégorie ajoutée au jeu de test et Pkcs de test mis à jour. 5 tests réussis.
5. EpargneService et Projets. Historique, clôture transactionnelle, échéances et prévision sur trois mois complets. Un mois minimum pour les échéances dépassées.
6. SmartPurchase et SimulationService. Simulation en mémoire, budgets avant/après et confirmation transactionnelle. Les 7 tests précédents passent sur LocalDB.
7. Wishlist et WishlistService. Décisions persistantes et horodatage UTC pour les 48 h.
8. AnalyseView, Analyse et StatistiqueService. Anneau et histogrammes WPF, journal et CSV. Les 8 tests incluant les décisions d'achat passent.
9. InsightService, notifications dans le bandeau et le tableau de bord. Comparaison avec le mois précédent protégée.
10. Theme.xaml centralise les styles. Menu avec icônes Segoe MDL2 et sélection, indicateurs, tableaux et cartes adaptatives.
11. 12 tests réussis, dont redémarrage WPF et panne SQL. 18 rendus de fenêtres. Corrections du contraste, des dates en français et de la mise à jour des délais.
12. README, architecture et diagrammes, rapport, guide de soutenance et diaporama de neuf diapositives. Nouvelle compilation réussie sans avertissement et 12 tests sur 12. Lancement Release vérifié par Windows UI Automation sur la base initiale. Aucun dépôt distant Git configuré. Voir TESTS.md pour la recette restante.
Contrôle final de la publication. Correction SQL 5170 sur la seconde instance par isolation des fichiers. T01, T03 et T04 validés via les boutons WPF et les deux réponses de confirmation, contrôlées dans SQL. Archive de 47 fichiers vérifiée.
Refonte WPF. Menu, formulaires, solde illustré, diagrammes et illustration Smart Purchase. Les vues Dashboard.png et SmartPurchase.png utilisent des données fictives. 18 rendus vérifiés par le programme et 12 tests réussis.
Correction de l’import SQL mal encodé. Réparation transactionnelle des contrôles de paiement et de statut et des libellés Santé et Études. 13 tests Release réussis, dont la reproduction de l’erreur 547 avec Espèces.
