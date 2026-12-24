# Guide de soutenance

## Proposition de présentation à deux, huit minutes

**Othmane, trois minutes.** Présenter le problème, le tableau de bord et l’architecture. Saisir une bourse, définir un budget puis ajouter une dépense. Sélectionner la ligne, modifier le montant et montrer le changement de budget. Ouvrir le schéma des relations dans ARCHITECTURE.md.

**Aimad, trois minutes.** Créer un ordinateur de 6 000 DH à six mois. Montrer la mensualité puis un versement. Simuler les chaussures, ajouter à la Wishlist, abandonner puis effectuer séparément un versement. Expliquer l’impact sur le disponible. Utiliser le scénario du README pour terminer le financement.

**Ensemble, deux minutes.** Comparer les soldes avant et après réalisation. Montrer le test de rollback, les résultats de dotnet test et les limites des prévisions. Prévoir une copie de bin/Livraison et une instance de démonstration indépendante du compte personnel.

## Montrer le code

1. **C# et objets.** Dans Models/Entites.cs, les records regroupent les valeurs d’une ligne. Le constructeur renseigne les propriétés et `with` crée une copie modifiée. Les méthodes de Situation centralisent les calculs et Operations protège les écritures.
2. **WPF et XAML.** MainWindow héberge un ContentControl. SelectionChanged du menu change son contenu. GestionView contient une grille et des panneaux dont les champs sont adaptés au module. Les Click passent par la méthode Bouton.
3. **Binding.** Une colonne utilise un chemin tel que D.Montant. Une ObservableCollection fournit les lignes. Un filtre modifie la vue WPF et conserve la collection source. Le MultiBinding affiche simultanément le nombre visible et le nombre total.

```xml
<MultiBinding StringFormat="{}{0} ligne(s) sur {1}">
    <Binding ElementName="Table" Path="Items.Count"/>
    <Binding ElementName="Table" Path="ItemsSource.Count"/>
</MultiBinding>
```

4. **ADO.NET.** SqlConnection représente la session SQL. SqlCommand transporte la requête et ses paramètres. SqlDataReader lit le résultat de DB_ID en avant seul. SqlDataAdapter remplit une DataTable utilisée pour construire les objets. Montrer Repository.Lire puis Ecrire. Le CRUD correspond à INSERT, SELECT, UPDATE et DELETE. OUTPUT INSERTED restitue l’identité créée.
5. **SQL relationnel.** Une catégorie peut classer plusieurs dépenses. Une clé étrangère empêche une référence orpheline. Un projet possède plusieurs versements. La valeur NULL dans Budget.IdCategorie indique le plafond global. Un index filtré n’impose l’unicité des dépenses de réalisation qu’aux liens renseignés.
6. **Transaction.** Dans DatabaseConnection.Transaction, toutes les requêtes partagent une seule connexion et la même SqlTransaction.

```csharp
using var transaction = connexion.BeginTransaction(IsolationLevel.Serializable);
var resultat = action(new Repository(connexion, transaction));
transaction.Commit();
return resultat;
```

Si l’action échoue, Dispose libère la transaction sans Commit et SQL Server annule les écritures. Dans Tests/Coherence.cs, une exception provoquée après conversion démontre que la dépense est annulée. Le niveau Serializable empêche deux traitements concurrents de valider silencieusement des états incompatibles.

## Questions probables

**Pourquoi conserver le versement quand le projet est réalisé ?** Il constitue l’historique. Seuls les projets en cours ou atteints entrent dans la réserve. La dépense réelle est ainsi déduite une seule fois.

**Pourquoi decimal ?** Les montants sont représentés en base dix et gardent les centimes. SQL utilise DECIMAL(12,2). Le passage en double est limité au dessin des graphiques.

**Que devient un achat abandonné ?** Il entre dans le total potentiel évité. Le disponible reste identique. Réserver cette somme nécessite une opération volontaire.

**Comment éviter une double confirmation ?** Relire le statut dans la transaction, vérifier qu’il est encore ouvert, insérer la dépense et associer sa clé. La transaction suivante rencontre le statut Confirmé.

**Que se passe-t-il si le mois précédent vaut zéro ?** Le service indique l’absence de comparaison pour éviter une division par zéro. Les autres indicateurs restent disponibles.

**Comment fonctionne la prévision ?** Trois mois complets avec au moins un mouvement chacun. Soustraire les dépenses moyennes des revenus moyens puis le besoin mensuel des projets. L’estimation dépend de la qualité de l’historique.

**Pourquoi ce dépôt générique ?** Les sept tables partagent une identité et un CRUD simple. La liste des types autorisés limite les noms SQL possibles. L’inconvénient est que les noms et types des paramètres des records doivent rester alignés avec le schéma.

**Pourquoi effectuer le travail SQL en arrière-plan ?** La fenêtre peut continuer à se redessiner pendant l’attente. Les champs sont lus avant Task.Run. La mise à jour visuelle a lieu après await.

**Quelle amélioration prioritaire ?** Ajouter des agrégats SQL et une pagination si le volume augmente, puis automatiser les dialogues et l’export CSV.
