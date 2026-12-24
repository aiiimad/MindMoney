# MindMoney

*Dépenser intelligemment, économiser consciemment, réaliser ses projets.*

EMSI • Programmation .NET • 4IIR, groupe 11 • 2026–2027  
EL MATLINI Othmane & Aimad CHARAF

MindMoney est une application Windows mono-utilisateur de gestion financière en dirhams. Elle fonctionne localement avec le compte Windows et sans service en ligne. Aucun compte bancaire ni mot de passe à renseigner.

## Installation et lancement

1. Sous Windows, installer le SDK .NET 10 si nécessaire. Le fichier global.json accepte les bandes de fonctionnalités 10.0 à partir de 10.0.100. Sur ce poste, le SDK retenu est 10.0.402.
2. Installer Microsoft SQL Server Express LocalDB. Sur le poste du projet, le média se trouve dans `C:\SQL2025\Evaluation_ENU\1033_ENU_LP\x64\Setup\x64\SQLLOCALDB.MSI`. Sur un autre PC, utiliser le média SQL Server Express de Microsoft et sélectionner LocalDB. Exécuter le MSI avec les droits administrateur, puis rouvrir le terminal.
3. Ouvrir le dossier contenant MindMoney.sln dans VS Code. L’extension C# est facultative. Dans PowerShell, utiliser les commandes suivantes.

```powershell
dotnet --version
dotnet --list-sdks
sqllocaldb info
sqllocaldb start MSSQLLocalDB
sqllocaldb info MSSQLLocalDB
dotnet restore
dotnet build
dotnet run --project MindMoney.csproj
```

La première restauration nécessite NuGet ou un cache complet. Les lancements ultérieurs peuvent utiliser `dotnet run --project MindMoney.csproj --no-build`. Pour distribuer le programme, lancer `dotnet publish MindMoney.csproj -c Release -o bin/Livraison`, puis conserver **tout** le dossier Livraison avec MindMoney.exe, les DLL et Database. Le destinataire a besoin du runtime .NET Desktop 10 et de LocalDB.

### Base locale

Au démarrage, Data/DatabaseConnection.cs ouvre master sur `(localdb)\MSSQLLocalDB` en authentification Windows, crée MindMoneyDB si nécessaire, puis applique Database/schema.sql et Database/seed.sql dans une transaction. Seules neuf catégories sont fournies. Le marqueur de base MindMoneySeed évite de recréer les catégories supprimées. Pour utiliser une autre instance LocalDB déjà préparée dans cette session PowerShell, définir `$env:MINDMONEY_INSTANCE = '(localdb)\MonInstance'` avant de lancer le programme. Les nouvelles bases des instances personnalisées reçoivent des noms de fichiers uniques sous `%LOCALAPPDATA%\MindMoney`. Supprimer la variable pour revenir au réglage initial. Ne pas utiliser de serveur distant.

### Utilisation

- **Tableau de bord** et **Statistiques** partagent la période sélectionnée. Le disponible, les réserves, les projets et les décisions de la Wishlist restent cumulatifs. Survoler l’anneau pour identifier les postes.
- **Revenus**, **Dépenses** et **Catégories** proposent la saisie puis la sélection pour modifier. Réinitialiser revient à une nouvelle entrée. Cliquer sur les titres de colonnes pour trier. Les filtres combinent les critères. Le CSV reprend les lignes visibles, en UTF-8 et séparées par des points-virgules.
- **Budgets** accepte une limite globale ou une catégorie par mois. Le jour du calendrier est ignoré. Le plafond déclenche des alertes à 80 %, 100 % et au-delà.
- **Mes projets** propose un type modifiable. Sélectionner un projet dans le tableau pour accéder aux versements. Le statut est calculé. Un projet financé peut être réalisé avec le coût réel. Un projet avec versements peut être annulé pour libérer sa réserve. L’historique reste consultable.
- **Smart Purchase** simule sans écrire. Renseigner le paiement et la date pour confirmer. Un abandon est compté comme dépense potentielle évitée. **Wishlist** conserve les décisions. Enregistrer les modifications avant de décider. Le délai facultatif de 48 h est indicatif. Le bouton Notifications affiche les alertes du jour.
- Chaque suppression demande confirmation. Les dépenses liées sont protégées. Une catégorie référencée impose de réaffecter les références modifiables ou de conserver la catégorie. Si le disponible devient insuffisant, choisir Non pour revoir un versement ou la saisie avant de poursuivre.

## Démonstration fictive

Sur une base vide, saisir une bourse de 3 000 DH et un budget global de 2 000 DH. Dépenser 180 DH de transport et 60 DH de repas. Créer « Nouvel ordinateur », 6 000 DH, échéance dans six mois. Le besoin est de 1 000 DH/mois. Réserver 1 000 DH. Le total reste à 2 760 DH et le disponible passe à 1 760 DH.

Simuler des chaussures facultatives à 600 DH. Le disponible simulé vaut 1 160 DH. Ajouter à la Wishlist puis abandonner. Le disponible reste de 1 760 DH. Réserver séparément 600 DH au projet. Ajouter deux autres revenus réels de 3 000 DH pour poursuivre la démonstration, puis verser le reste de 4 400 DH. Réaliser à 5 800 DH. Le solde total et le disponible valent chacun **2 960 DH**, la réserve vaut zéro.

## Dépannage

| Symptôme | Action |
|---|---|
| Terminal sans sqllocaldb | Rouvrir PowerShell ou lancer `& 'C:\Program Files\Microsoft SQL Server\170\Tools\Binn\SqlLocalDB.exe' info` pour la version 17. |
| Erreur d’installation 1603 | Relancer le MSI en administrateur. |
| Connexion impossible | Vérifier le compte Windows, le nom de l’instance et son état via sqllocaldb. Démarrer l’instance et cliquer sur Réessayer. |
| NU1301 | Vérifier l’accès à NuGet au premier restore. |
| Compilation bloquée sur un EXE | Fermer l’application avant de reconstruire. |
| Estimation indisponible | Il faut au moins une opération dans chacun des trois derniers mois civils complets. |
| Base initialisée ailleurs | Vérifier MINDMONEY_INSTANCE et le profil Windows. Ne jamais supprimer les fichiers MDF pour résoudre ce problème. |

## Repères

WPF et XAML → services C# → dépôt ADO.NET avec Microsoft.Data.SqlClient → SQL Server LocalDB. Voir [architecture](Documentation/ARCHITECTURE.md), [tests](Documentation/TESTS.md), [journal](Documentation/SUIVI_PROJET.md), [rapport](Documentation/RAPPORT.md), [guide oral](Documentation/GUIDE_SOUTENANCE.md) et [diaporama](Documentation/Soutenance.pptx). Le [PDF original](Documentation/Cahier_des_charges_MindMoney.pdf) est conservé tel quel. Le dépôt Git est local. Aucune publication GitHub automatique.

