using System.Globalization;
using System.Windows.Controls;

namespace MindMoney;

public partial class AnalyseView : UserControl
{
    public AnalyseView(DateTime periode, Action<DateTime> changer)
    {
        InitializeComponent();
        Mois.ItemsSource = CultureInfo.CurrentCulture.DateTimeFormat.MonthNames.Take(12);
        Mois.SelectedIndex = periode.Month - 1;
        Annee.ItemsSource = Enumerable.Range(2, 9998);
        Annee.SelectedItem = periode.Year;
        void Selection(object sender, SelectionChangedEventArgs e) => changer(new DateTime((int)Annee.SelectedItem, Mois.SelectedIndex + 1, 1));
        Mois.SelectionChanged += Selection;
        Annee.SelectionChanged += Selection;
    }
}

