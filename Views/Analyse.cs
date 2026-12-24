using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using static MindMoney.Situation;
using static MindMoney.GestionView;

namespace MindMoney;

public partial class MainWindow
{
    DateTime periode = Mois(DateTime.Today);
    static readonly string[] couleurs = ["#0D966D", "#FF9964", "#7185DC", "#AD75C6", "#4AB5A2", "#B94B60", "#C49A2B", "#597564", "#526287"];
    static Brush Teinte(string couleur) => (Brush)new BrushConverter().ConvertFromString(couleur)!;

    AnalyseView Analyse(bool statistiques)
    {
        var vue = new AnalyseView(periode, choix => { periode = choix; Afficher(); });
        var flux = etat.FluxDuMois(periode);
        vue.Disponible.Text = Dh(etat.Disponible);
        vue.Total.Text = Dh(etat.Total);
        vue.Reserve.Text = Dh(etat.Reserve);
        if (etat.Disponible < 0) vue.Disponible.Foreground = Teinte("#FFCEBC");

        void Indicateur(string libelle, decimal valeur, string icone, string fond, string couleur)
        {
            var bloc = Carte(vue.Chiffres);
            var ligne = new DockPanel();
            bloc.Children.Add(ligne);
            var badge = new Border
            {
                Background = Teinte(fond), CornerRadius = new CornerRadius(12), Width = 39, Height = 39,
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 11, 0),
                Child = new TextBlock { Text = icone, FontFamily = new FontFamily("Segoe MDL2 Assets"),
                    FontSize = 18, Foreground = Teinte(couleur), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
            ligne.Children.Add(badge);
            var infos = new StackPanel();
            ligne.Children.Add(infos);
            Note(infos, libelle, 13, "#587268").Margin = new Thickness(0);
            var montant = new TextBlock { Text = Dh(valeur), FontSize = 20, FontWeight = FontWeights.SemiBold, Foreground = Teinte("#183A32") };
            infos.Children.Add(new Viewbox { Child = montant, StretchDirection = StretchDirection.DownOnly, Height = 30, HorizontalAlignment = HorizontalAlignment.Left });
        }
        Indicateur("Revenus", flux.Entrees, "\uE898", "#D8F8E9", "#057856");
        Indicateur("Dépenses", flux.Sorties, "\uE896", "#FFE8DB", "#BC5021");
        Indicateur("Dépense moyenne", etat.Moyenne(periode), "\uE9D2", "#EDE8FF", "#7151B1");
        var global = etat.DuMois(periode).FirstOrDefault(b => b.Budget.IdCategorie == null);
        var budget = Carte(vue.Plafond);
        if (global != null)
            IndicateurBudget(budget, global);
        else
        {
            var ligne = new WrapPanel();
            budget.Children.Add(ligne);
            Note(ligne, "Aucun budget global ce mois-ci.", 15, "#536B60").VerticalAlignment = VerticalAlignment.Center;
            Bouton(ligne, "Définir un budget", () => Menu.SelectedIndex = 4);
        }
        var historique = Enumerable.Range(-5, 6).Select(i => etat.FluxDuMois(periode.AddMonths(i))).ToList();
        var postes = etat.Repartition(periode);
        Histogramme(Carte(vue.Evolution), historique);
        Anneau(Carte(vue.Parts), postes);
        if (statistiques)
        {
            var achats = Carte(vue.Rapport);
            Note(achats, "Wishlist   /   toutes périodes", 18);
            foreach (var ligne in etat.Decisions())
                Note(achats, $"{ligne.Key}   •   {ligne.Value:0.##}");
            Note(achats, "Les achats abandonnés ne constituent pas une épargne.", 14, "#536B60");
            Bouton(vue.Periode, "Exporter en CSV", () => ExporterStats(historique, postes));
        }
        else
        {
            var infos = Carte(vue.Rapport);
            Note(infos, "MindMoney Insights   /   " + periode.ToString("MMMM yyyy"), 18, "#087F5B");
            foreach (string texte in etat.Insights(periode))
                Note(infos, texte);
            Note(infos, "Alertes du jour", 17);
            foreach (var texte in alertes.DefaultIfEmpty("Aucune alerte en cours."))
                Note(infos, texte, 14, "#A34521");
            var journal = Carte(vue.Rapport);
            Note(journal, "Dernières transactions du mois", 18);
            var operations = etat.Journal(periode).Take(6).ToList();
            if (operations.Count == 0)
                Note(journal, "Aucune opération ce mois-ci.");
            foreach (var t in operations)
                Note(journal, $"{t.Date:dd MMM}     {t.Nom}     {t.Valeur:+#,##0.00;-#,##0.00} DH", 15, t.Valeur < 0 ? "#AB4B26" : "#087F5B");
        }
        Note(vue.Rapport, statistiques ? "Progression des projets" : "Projets actifs", 18);
        var cartes = new WrapPanel();
        vue.Rapport.Children.Add(cartes);
        foreach (var p in statistiques ? etat.Projets : etat.Actifs)
            CarteProjet(cartes, p);
        if (cartes.Children.Count == 0)
            Note(cartes, "Créez votre premier objectif dans Mes projets.");
        return vue;
    }

    static void Histogramme(Panel bloc, List<Flux> flux)
    {
        Note(bloc, "Flux sur six mois", 18);
        var legende = new WrapPanel();
        bloc.Children.Add(legende);
        Note(legende, "●  Revenus", 13, "#057856");
        Note(legende, "   ●  Dépenses", 13, "#BB5324");
        decimal maximum = flux.Max(f => Math.Max(f.Entrees, f.Sorties));
        if (maximum == 0)
        {
            Note(bloc, "Enregistrez un revenu ou une dépense pour suivre les flux.", 14, "#587268");
            return;
        }

        var graphique = new Grid { Margin = new Thickness(4, 12, 4, 3) };
        bloc.Children.Add(graphique);
        var grille = new Grid { Height = 118, VerticalAlignment = VerticalAlignment.Top };
        graphique.Children.Add(grille);
        foreach (var position in new[] { VerticalAlignment.Top, VerticalAlignment.Center, VerticalAlignment.Bottom })
            grille.Children.Add(new Border { Height = 1, Background = Teinte("#E6EDEA"), VerticalAlignment = position });

        var colonnes = new UniformGrid { Columns = 6 };
        graphique.Children.Add(colonnes);
        foreach (var f in flux)
        {
            var mois = new StackPanel { Background = Brushes.Transparent,
                ToolTip = $"{f.Date:MMMM yyyy}\nRevenus   {Dh(f.Entrees)}\nDépenses   {Dh(f.Sorties)}" };
            colonnes.Children.Add(mois);
            var barres = new StackPanel { Height = 118, Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            mois.Children.Add(barres);
            void Mesure(decimal valeur, int couleur)
            {
                barres.Children.Add(new Border { Background = Teinte(couleurs[couleur]), Width = 12,
                    CornerRadius = new CornerRadius(5,5,1,1), Margin = new Thickness(2,0,2,0),
                    Height = (double)(118 * valeur / maximum), VerticalAlignment = VerticalAlignment.Bottom });
            }
            Mesure(f.Entrees, 0);
            Mesure(f.Sorties, 1);
            Note(mois, f.Date.ToString("MMM").TrimEnd('.'), 12, "#50685F").TextAlignment = TextAlignment.Center;
        }
        Note(bloc, $"Maximum   {Dh(maximum)}    •    Survolez un mois pour le détail", 12, "#577367");
    }
    static void Anneau(Panel bloc, List<Poste> postes)
    {
        Note(bloc, "Dépenses par catégorie", 18);
        var dessin = new Canvas { Height = 140, Width = 140, Margin = new Thickness(0, 4, 0, 4) };
        bloc.Children.Add(dessin);
        var centre = new TextBlock { Width = 100, TextAlignment = TextAlignment.Center, FontWeight = FontWeights.SemiBold,
            Foreground = Teinte("#164D3E"), FontSize = 20, Text = postes.Count == 0 ? "0 DH" : $"{postes[0].Part:N0} %" };
        Canvas.SetLeft(centre, 20);
        Canvas.SetTop(centre, 55);
        dessin.Children.Add(centre);
        if (postes.Count == 0)
        {
            var cercle = new Ellipse { Width = 112, Height = 112, StrokeThickness = 18, Stroke = Teinte("#E3F0EB") };
            Canvas.SetLeft(cercle, 14);
            Canvas.SetTop(cercle, 14);
            dessin.Children.Add(cercle);
            Note(bloc, "Aucune dépense ce mois-ci.", 14, "#536B60");
            return;
        }
        centre.ToolTip = "Premier poste • " + postes[0].Nom;
        double angle = -Math.PI / 2;
        Point Position(double a) => new(70 + 56 * Math.Cos(a), 70 + 56 * Math.Sin(a));
        int index = 0;
        foreach (var poste in postes)
        {
            var couleur = couleurs[index++ % couleurs.Length];
            double fin = angle + 2 * Math.PI * (double)poste.Part / 100;
            Shape arc;
            if (postes.Count == 1)
            {
                arc = new Ellipse { Width = 112, Height = 112 };
                Canvas.SetLeft(arc, 14);
                Canvas.SetTop(arc, 14);
            }
            else
            {
                var figure = new PathFigure { StartPoint = Position(angle) };
                figure.Segments.Add(new ArcSegment(Position(fin), new Size(56, 56), 0, poste.Part > 50, SweepDirection.Clockwise, true));
                arc = new Path { Data = new PathGeometry([figure]) };
            }
            arc.Stroke = Teinte(couleur);
            arc.StrokeThickness = 18;
            arc.ToolTip = poste.Nom;
            dessin.Children.Add(arc);
            angle = fin;
            var ligne = new DockPanel();
            bloc.Children.Add(ligne);
            Note(ligne, "●", 14, couleur);
            var montant = Note(ligne, Dh(poste.Total), 14);
            DockPanel.SetDock(montant, Dock.Right);
            Note(ligne, $"{poste.Nom}   {poste.Part:N1} %", 13, "#385549");
        }
    }
}
